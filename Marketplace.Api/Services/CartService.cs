using Marketplace.Api.Data;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Services;

public class CartService(AppDbContext db)
{
    public async Task<Cart> GetOrCreateAsync(int userId)
    {
        var cart = await db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart != null) return cart;

        cart = new Cart { UserId = userId };
        db.Carts.Add(cart);
        await db.SaveChangesAsync();
        return cart;
    }

    public async Task<CartDto> GetAsync(int userId)
    {
        var cart = await GetOrCreateAsync(userId);
        var items = await db.CartItems.AsNoTracking()
            .Include(i => i.Product)
            .Where(i => i.CartId == cart.Id)
            .OrderBy(i => i.Id)
            .ToListAsync();

        var dtos = items.Select(i => new CartItemDto(
            i.ProductId, i.Product.Name, i.Product.ImagePath, i.Product.Price,
            i.Quantity, i.Product.Stock,
            i.Product.IsAvailable && i.Product.Stock >= i.Quantity,
            i.Product.Price * i.Quantity)).ToList();

        return new CartDto(dtos, dtos.Sum(d => d.LineTotal));
    }

    public async Task AddAsync(int userId, int productId, int quantity)
    {
        if (quantity < 1) throw new ApiException("Количество должно быть не меньше 1");

        var product = await db.Products.FindAsync(productId)
                      ?? throw new ApiException("Товар не найден", 404);
        if (!product.IsAvailable || product.Stock <= 0)
            throw new ApiException("Этот товар сейчас нельзя купить");

        var cart = await GetOrCreateAsync(userId);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var newQuantity = (item?.Quantity ?? 0) + quantity;

        // Нельзя положить в корзину больше, чем есть на складе (никаких 1488 клавиатур при остатке 3).
        if (newQuantity > product.Stock)
            throw new ApiException($"На складе только {product.Stock} шт.");

        if (item == null) cart.Items.Add(new CartItem { ProductId = productId, Quantity = newQuantity });
        else item.Quantity = newQuantity;

        await db.SaveChangesAsync();
    }

    public async Task SetQuantityAsync(int userId, int productId, int quantity)
    {
        if (quantity < 1) throw new ApiException("Количество должно быть не меньше 1");

        var cart = await GetOrCreateAsync(userId);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId)
                   ?? throw new ApiException("Товара нет в корзине", 404);

        var product = await db.Products.FindAsync(productId)
                      ?? throw new ApiException("Товар не найден", 404);
        if (!product.IsAvailable) throw new ApiException("Этот товар сейчас нельзя купить");
        if (quantity > product.Stock) throw new ApiException($"На складе только {product.Stock} шт.");

        item.Quantity = quantity;
        await db.SaveChangesAsync();
    }

    public async Task RemoveAsync(int userId, int productId)
    {
        var cart = await GetOrCreateAsync(userId);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        if (item == null) return;

        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
    }
}
