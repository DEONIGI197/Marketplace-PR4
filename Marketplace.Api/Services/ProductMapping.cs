using System.Linq.Expressions;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;

namespace Marketplace.Api.Services;

public static class ProductMapping
{
    /// <summary>Проекция товара в DTO. Рейтинг считается как среднее по отзывам, а не хранится.</summary>
    public static readonly Expression<Func<Product, ProductDto>> Projection = p => new ProductDto(
        p.Id, p.Name, p.Price, p.Description,
        p.CategoryId, p.Category.Name, p.ImagePath,
        p.Stock, p.UnitsInPack, p.IsAvailable,
        p.IsAvailable && p.Stock > 0,
        p.Reviews.Average(r => (double?)r.Rating) ?? 0,
        p.Reviews.Count());

    public static ProductDto Round(ProductDto d) => d with { Rating = Math.Round(d.Rating, 1) };
}
