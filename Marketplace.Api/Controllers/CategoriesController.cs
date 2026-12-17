using Marketplace.Api.Data;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Controllers;

[ApiController, Route("api/categories")]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAll()
    {
        var list = await db.Categories.AsNoTracking().ToListAsync();
        return list.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .Select(c => new CategoryDto(c.Id, c.Name)).ToList();
    }

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<CategoryDto>> Create(CategoryRequest r)
    {
        var name = await ValidateNameAsync(r.Name, null);
        var category = new Category { Name = name };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return Ok(new CategoryDto(category.Id, category.Name));
    }

    [HttpPut("{id:int}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<CategoryDto>> Update(int id, CategoryRequest r)
    {
        var category = await db.Categories.FindAsync(id) ?? throw new ApiException("Категория не найдена", 404);
        category.Name = await ValidateNameAsync(r.Name, id);
        await db.SaveChangesAsync();
        return Ok(new CategoryDto(category.Id, category.Name));
    }

    [HttpDelete("{id:int}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await db.Categories.FindAsync(id) ?? throw new ApiException("Категория не найдена", 404);
        if (await db.Products.AnyAsync(p => p.CategoryId == id))
            throw new ApiException("В категории есть товары. Сначала перенесите их в другую категорию", 409);

        db.Categories.Remove(category);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<string> ValidateNameAsync(string? raw, int? exceptId)
    {
        var name = (raw ?? "").Trim();
        if (name.Length == 0) throw new ApiException("Введите название категории");
        if (name.Length > 100) throw new ApiException("Название категории слишком длинное");
        if (await db.Categories.AnyAsync(c => c.Name == name && c.Id != exceptId))
            throw new ApiException("Такая категория уже есть", 409);
        return name;
    }
}
