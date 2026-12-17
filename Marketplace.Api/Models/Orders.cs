namespace Marketplace.Api.Models;

public enum DeliveryMethod
{
    Pickup = 1,
    Delivery = 2
}

public class PickupPoint
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public class OrderStatus
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public int StatusId { get; set; }
    public OrderStatus Status { get; set; } = null!;
    public DeliveryMethod DeliveryMethod { get; set; }
    public string? DeliveryAddress { get; set; }
    public int? PickupPointId { get; set; }
    public PickupPoint? PickupPoint { get; set; }

    /// <summary>Итог на момент оформления (снимок), чтобы смена цен ничего не ломала.</summary>
    public decimal TotalAmount { get; set; }

    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }

    /// <summary>Цена за штуку НА МОМЕНТ ПОКУПКИ. Не берём из Products!</summary>
    public decimal PriceAtPurchase { get; set; }
}
