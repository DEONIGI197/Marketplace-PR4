namespace Marketplace.Wpf.Models;

// Модели ответов API (зеркало DTO сервера). Клиент знает только их, а не сущности БД.

public class AuthResponse
{
    public string Token { get; set; } = "";
    public string Login { get; set; } = "";
    public string Role { get; set; } = "";
}

public class CategoryModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class ProductModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public string Description { get; set; } = "";
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string? ImagePath { get; set; }
    public int Stock { get; set; }
    public int? UnitsInPack { get; set; }
    public bool IsAvailable { get; set; }
    public bool CanBuy { get; set; }
    public double Rating { get; set; }
    public int ReviewsCount { get; set; }

    public string RatingText => ReviewsCount == 0 ? "Пока нет оценок" : $"★ {Rating:0.0} ({ReviewsCount})";

    public string StatusText =>
        !IsAvailable ? "Недоступен для покупки" :
        Stock <= 0 ? "Нет в наличии" :
        $"В наличии: {Stock} шт.";

    public bool HasPack => UnitsInPack.HasValue;
    public string PackText => UnitsInPack.HasValue ? $"В упаковке: {UnitsInPack} шт." : "";

    public string AdminLine =>
        $"{Price:N2} ₽ · остаток {Stock} · {(IsAvailable ? "продаётся" : "отключён")} · {CategoryName}";
}

public class ReviewModel
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string UserLogin { get; set; } = "";
    public int Rating { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    public string Header => $"{UserLogin} · {new string('★', Rating)}{new string('☆', 5 - Rating)} · {CreatedAt.ToLocalTime():dd.MM.yyyy HH:mm}";
}

public class CartItemModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public string? ImagePath { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int Stock { get; set; }
    public bool CanBuy { get; set; }
    public decimal LineTotal { get; set; }

    public bool HasProblem => !CanBuy;
    public string ProblemText => Stock <= 0 ? "Нет в наличии" : $"На складе только {Stock} шт.";
}

public class CartModel
{
    public List<CartItemModel> Items { get; set; } = new();
    public decimal Total { get; set; }
}

public class PickupPointModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public bool IsActive { get; set; }

    public string Display => $"{Name} — {Address}";
    public string AdminLine => $"{Name} — {Address}{(IsActive ? "" : "  [отключён]")}";
}

public class OrderItemModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal PriceAtPurchase { get; set; }
    public decimal LineTotal { get; set; }
}

public class OrderModel
{
    public int Id { get; set; }
    public string UserLogin { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "";
    public string DeliveryMethod { get; set; } = "";
    public string? Address { get; set; }
    public int? PickupPointId { get; set; }
    public string? PickupPointName { get; set; }
    public decimal TotalAmount { get; set; }
    public List<OrderItemModel> Items { get; set; } = new();

    public string Title => $"Заказ №{Id}";
    public string DateText => CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
    public string ReceiveText => DeliveryMethod == "Delivery" ? $"Доставка по адресу: {Address}" : $"Самовывоз: {PickupPointName}";
    public int ItemsCount => Items.Sum(i => i.Quantity);
    public string ListLine => $"{DateText} · {Status} · {ItemsCount} шт. · {TotalAmount:N2} ₽";
    public string AdminLine => $"№{Id} · {UserLogin} · {DateText} · {Status} · {TotalAmount:N2} ₽";
}

public class OrderStatusModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
