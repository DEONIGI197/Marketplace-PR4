using Marketplace.Api.Data;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Controllers;

[ApiController, Route("api/products")]
public class ProductsController(AppDbContext db) : ControllerBase
{
    /// <summary>Каталог. Доступен гостям. Поиск по названию + фильтры по категории и цене.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> GetAll(
        string? search, int? categoryId, decimal? minPrice, decimal? maxPrice)
    {
        var q = db.Products.AsNoTracking().AsQueryable();
        if (categoryId.HasValue) q = q.Where(p => p.CategoryId == categoryId.Value);
        if (minPrice.HasValue) q = q.Where(p => p.Price >= minPrice.Value);
        if (maxPrice.HasValue) q = q.Where(p => p.Price <= maxPrice.Value);

        var items = await q.Select(ProductMapping.Projection).ToListAsync();

        // Поиск делаем в памяти: LIKE в SQLite не различает регистр только у латиницы, с кириллицей будут проблемы.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            items = items.Where(p => p.Name.Contains(s, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        return items.Select(ProductMapping.Round)
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id) => await LoadDtoAsync(id);

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ProductDto>> Create(ProductRequest r)
    {
        await ValidateAsync(r);
        var product = new Product();
        Apply(product, r);
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return Ok(await LoadDtoAsync(product.Id));
    }

    [HttpPut("{id:int}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ProductDto>> Update(int id, ProductRequest r)
    {
        var product = await db.Products.FindAsync(id) ?? throw new ApiException("Товар не найден", 404);
        await ValidateAsync(r);
        Apply(product, r);
        await db.SaveChangesAsync();
        return Ok(await LoadDtoAsync(id));
    }

    private async Task<ProductDto> LoadDtoAsync(int id)
    {
        var dto = await db.Products.AsNoTracking().Where(p => p.Id == id)
            .Select(ProductMapping.Projection).FirstOrDefaultAsync();
        return dto == null ? throw new ApiException("Товар не найден", 404) : ProductMapping.Round(dto);
    }

    private async Task ValidateAsync(ProductRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) throw new ApiException("Введите название товара");
        if (r.Name.Trim().Length > 200) throw new ApiException("Название товара слишком длинное");
        if (r.Price <= 0) throw new ApiException("Цена должна быть больше нуля");
        if (r.Stock < 0) throw new ApiException("Остаток на складе не может быть отрицательным");
        if (r.UnitsInPack is < 1) throw new ApiException("Количество штук в упаковке должно быть не меньше 1");
        if (!await db.Categories.AnyAsync(c => c.Id == r.CategoryId)) throw new ApiException("Категория не найдена");
    }

    private static void Apply(Product p, ProductRequest r)
    {
        p.Name = r.Name.Trim();
        p.Price = r.Price;
        p.Description = (r.Description ?? "").Trim();
        p.CategoryId = r.CategoryId;
        // В БД храним только имя файла, без путей.
        p.ImagePath = string.IsNullOrWhiteSpace(r.ImagePath) ? null : Path.GetFileName(r.ImagePath.Trim());
        p.Stock = r.Stock;
        p.UnitsInPack = r.UnitsInPack;
        p.IsAvailable = r.IsAvailable;
    }
}
