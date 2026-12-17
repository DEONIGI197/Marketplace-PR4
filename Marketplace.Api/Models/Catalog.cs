namespace Marketplace.Api.Models;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public List<Product> Products { get; set; } = new();
}

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public string Description { get; set; } = "";
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    /// <summary>Только имя файла (лежит в wwwroot/images), сама картинка в БД не хранится.</summary>
    public string? ImagePath { get; set; }

    public int Stock { get; set; }
    public int? UnitsInPack { get; set; }
    public bool IsAvailable { get; set; } = true;

    // Рейтинг НЕ хранится: считается как среднее по Reviews.
    public List<Review> Reviews { get; set; } = new();
}

public class Review
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int Rating { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
