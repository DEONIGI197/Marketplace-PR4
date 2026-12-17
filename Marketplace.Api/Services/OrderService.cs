using Marketplace.Api.Data;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

/// <summary>
/// Вся логика оформления заказа живёт здесь, на сервере:
/// проверка остатков, правило 600 ₽, снимок цен, списание со склада.
/// </summary>
public class OrderService(AppDbContext db, CartService carts)
{
    /// <summary>Доставка по адресу доступна, если сумма заказа не меньше этого порога.</summary>
    public const decimal DeliveryMinTotal = 600m;

    private record OrderLine(int ProductId, int Quantity);

    // ---------- Оформление ----------

    public async Task<OrderDto> CheckoutCartAsync(int userId, CheckoutRequest r)
    {
        var cart = await carts.GetOrCreateAsync(userId);
        if (cart.Items.Count == 0) throw new ApiException("Корзина пуста");

        var lines = cart.Items.Select(i => new OrderLine(i.ProductId, i.Quantity)).ToList();
        return await CreateAsync(userId, lines, r.DeliveryMethod, r.Address, r.PickupPointId, clearCart: true);
    }

    public Task<OrderDto> BuyNowAsync(int userId, BuyNowRequest r) =>
        CreateAsync(userId, new List<OrderLine> { new(r.ProductId, r.Quantity) },
            r.DeliveryMethod, r.Address, r.PickupPointId, clearCart: false);

    private async Task<OrderDto> CreateAsync(
        int userId, List<OrderLine> lines, DeliveryMethod method,
        string? address, int? pickupPointId, bool clearCart)
    {
        if (!Enum.IsDefined(method)) throw new ApiException("Неизвестный способ получения");

        await using var tx = await db.Database.BeginTransactionAsync();

        var ids = lines.Select(l => l.ProductId).ToList();
        var products = await db.Products.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

        var items = new List<OrderItem>();
        decimal total = 0;

        foreach (var line in lines)
        {
            if (line.Quantity < 1) throw new ApiException("Количество должно быть не меньше 1");
            if (!products.TryGetValue(line.ProductId, out var product))
                throw new ApiException("Товар не найден", 404);
            if (!product.IsAvailable)
                throw new ApiException($"Товар «{product.Name}» сейчас нельзя купить");
            if (product.Stock < line.Quantity)
                throw new ApiException($"Товара «{product.Name}» на складе только {product.Stock} шт.");

            product.Stock -= line.Quantity; // списываем остаток
            items.Add(new OrderItem
            {
                ProductId = product.Id,
                Quantity = line.Quantity,
                PriceAtPurchase = product.Price // снимок цены на момент покупки
            });
            total += product.Price * line.Quantity;
        }

        string? deliveryAddress = null;
        int? pvzId = null;

        if (method == DeliveryMethod.Delivery)
        {
            if (total < DeliveryMinTotal)
                throw new ApiException($"Доставка доступна от {DeliveryMinTotal:0} ₽. Выберите самовывоз из ПВЗ");
            if (string.IsNullOrWhiteSpace(address))
                throw new ApiException("Укажите адрес доставки");
            deliveryAddress = address.Trim();
        }
        else
        {
            if (pickupPointId == null) throw new ApiException("Выберите пункт выдачи");
            var exists = await db.PickupPoints.AnyAsync(p => p.Id == pickupPointId && p.IsActive);
            if (!exists) throw new ApiException("Выбранный пункт выдачи не найден", 404);
            pvzId = pickupPointId;
        }

        var status = await db.OrderStatuses.FirstAsync(s => s.Name == OrderStatusNames.Created);
        var order = new Order
        {
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
            StatusId = status.Id,
            DeliveryMethod = method,
            DeliveryAddress = deliveryAddress,
            PickupPointId = pvzId,
            TotalAmount = total,
            Items = items
        };
        db.Orders.Add(order);

        if (clearCart)
        {
            var cart = await db.Carts.Include(c => c.Items).FirstAsync(c => c.UserId == userId);
            db.CartItems.RemoveRange(cart.Items);
        }

        try
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ApiException("Остаток товара только что изменился, попробуйте ещё раз", 409);
        }

        return ToDto(await LoadAsync(order.Id));
    }

    // ---------- Чтение ----------

    public async Task<List<OrderDto>> ListForUserAsync(int userId, bool newestFirst) =>
        await ListAsync(Query().Where(o => o.UserId == userId), newestFirst);

    public async Task<List<OrderDto>> ListAllAsync(int? statusId, bool newestFirst)
    {
        var q = Query();
        if (statusId.HasValue) q = q.Where(o => o.StatusId == statusId.Value);
        return await ListAsync(q, newestFirst);
    }

    public async Task<OrderDto> GetAsync(int orderId, int userId, bool isAdmin)
    {
        var order = await Query().FirstOrDefaultAsync(o => o.Id == orderId);
        // Чужой заказ обычному пользователю не показываем: для него его "не существует".
        if (order == null || (!isAdmin && order.UserId != userId))
            throw new ApiException("Заказ не найден", 404);
        return ToDto(order);
    }

    // ---------- Админ: смена статуса ----------

    public async Task<OrderDto> ChangeStatusAsync(int orderId, int statusId)
    {
        var order = await db.Orders
            .Include(o => o.Status)
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == orderId)
            ?? throw new ApiException("Заказ не найден", 404);

        var newStatus = await db.OrderStatuses.FindAsync(statusId)
                        ?? throw new ApiException("Такого статуса нет", 404);

        var wasCancelled = order.Status.Name == OrderStatusNames.Cancelled;
        if (wasCancelled && newStatus.Id != order.StatusId)
            throw new ApiException("Отменённый заказ нельзя вернуть в работу");

        // При отмене возвращаем товар на склад.
        if (!wasCancelled && newStatus.Name == OrderStatusNames.Cancelled)
            foreach (var item in order.Items)
                item.Product.Stock += item.Quantity;

        order.StatusId = newStatus.Id;
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            throw new ApiException("Остаток товара только что изменился, повторите действие", 409);
        }

        return ToDto(await LoadAsync(orderId));
    }

    // ---------- Внутреннее ----------

    private IQueryable<Order> Query() => db.Orders.AsNoTracking()
        .Include(o => o.User)
        .Include(o => o.Status)
        .Include(o => o.PickupPoint)
        .Include(o => o.Items).ThenInclude(i => i.Product);

    private Task<Order> LoadAsync(int id) => Query().FirstAsync(o => o.Id == id);

    private static async Task<List<OrderDto>> ListAsync(IQueryable<Order> q, bool newestFirst)
    {
        q = newestFirst
            ? q.OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            : q.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id);
        return (await q.ToListAsync()).Select(ToDto).ToList();
    }

    private static OrderDto ToDto(Order o) => new(
        o.Id, o.User.Login, o.CreatedAt, o.Status.Name, o.DeliveryMethod,
        o.DeliveryAddress, o.PickupPointId,
        o.PickupPoint == null ? null : $"{o.PickupPoint.Name}, {o.PickupPoint.Address}",
        o.TotalAmount,
        o.Items.OrderBy(i => i.Id)
            .Select(i => new OrderItemDto(i.ProductId, i.Product.Name, i.Quantity,
                i.PriceAtPurchase, i.PriceAtPurchase * i.Quantity))
            .ToList());
}
