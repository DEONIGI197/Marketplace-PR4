using Marketplace.Api.Models;

namespace Marketplace.Api.Dtos;

public record ApiError(string Message);

// Auth
public record RegisterRequest(string Login, string Password, string ConfirmPassword);
public record LoginRequest(string Login, string Password);
public record AuthResponse(string Token, string Login, string Role);

// Catalog
public record CategoryDto(int Id, string Name);
public record CategoryRequest(string Name);

public record ProductDto(
    int Id, string Name, decimal Price, string Description,
    int CategoryId, string CategoryName, string? ImagePath,
    int Stock, int? UnitsInPack, bool IsAvailable, bool CanBuy,
    double Rating, int ReviewsCount);

public record ProductRequest(
    string Name, decimal Price, string Description, int CategoryId,
    string? ImagePath, int Stock, int? UnitsInPack, bool IsAvailable);

// Reviews
public record ReviewDto(int Id, int ProductId, string UserLogin, int Rating, string Text, DateTime CreatedAt);
public record ReviewRequest(int Rating, string Text);

// Cart
public record CartItemDto(
    int ProductId, string ProductName, string? ImagePath, decimal UnitPrice,
    int Quantity, int Stock, bool CanBuy, decimal LineTotal);
public record CartDto(List<CartItemDto> Items, decimal Total);
public record CartItemRequest(int ProductId, int Quantity);
public record QuantityRequest(int Quantity);

// Pickup points
public record PickupPointDto(int Id, string Name, string Address, bool IsActive);
public record PickupPointRequest(string Name, string Address, bool IsActive);

// Orders
public record CheckoutRequest(DeliveryMethod DeliveryMethod, string? Address, int? PickupPointId);
public record BuyNowRequest(int ProductId, int Quantity, DeliveryMethod DeliveryMethod, string? Address, int? PickupPointId);
public record OrderItemDto(int ProductId, string ProductName, int Quantity, decimal PriceAtPurchase, decimal LineTotal);
public record OrderDto(
    int Id, string UserLogin, DateTime CreatedAt, string Status,
    DeliveryMethod DeliveryMethod, string? Address, int? PickupPointId, string? PickupPointName,
    decimal TotalAmount, List<OrderItemDto> Items);
public record OrderStatusDto(int Id, string Name);
public record StatusRequest(int StatusId);
