namespace Marketplace.Api.Models;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string User = "User";
}

public static class OrderStatusNames
{
    public const string Created = "Оформлен";
    public const string Processing = "В обработке";
    public const string Shipped = "Передан в доставку";
    public const string ReadyForPickup = "Готов к выдаче";
    public const string Received = "Получен";
    public const string Cancelled = "Отменён";

    public static readonly string[] All =
        { Created, Processing, Shipped, ReadyForPickup, Received, Cancelled };
}
