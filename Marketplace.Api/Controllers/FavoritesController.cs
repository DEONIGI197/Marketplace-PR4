using Marketplace.Api.Data;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Controllers;

[ApiController, Authorize, Route("api/favorites")]
public class FavoritesController(AppDbContext db, CartService cart) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<ProductDto>>> Get()
    {
        var userId = CurrentUserId;
        var productIds = db.Favorites.Where(f => f.UserId == userId).Select(f => f.ProductId);
        var items = await db.Products.AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .Select(ProductMapping.Projection)
            .ToListAsync();
        return items.Select(ProductMapping.Round).OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Добавить в избранное. Повторное добавление ничего не дублирует.</summary>
    [HttpPost("{productId:int}")]
    public async Task<IActionResult> Add(int productId)
    {
        if (!await db.Products.AnyAsync(p => p.Id == productId))
            throw new ApiException("Товар не найден", 404);

        var userId = CurrentUserId;
        if (!await db.Favorites.AnyAsync(f => f.UserId == userId && f.ProductId == productId))
        {
            db.Favorites.Add(new Favorite { UserId = userId, ProductId = productId });
            await db.SaveChangesAsync();
        }
        return NoContent();
    }

    [HttpDelete("{productId:int}")]
    public async Task<IActionResult> Remove(int productId)
    {
        var userId = CurrentUserId;
        var favorite = await db.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId);
        if (favorite != null)
        {
            db.Favorites.Remove(favorite);
            await db.SaveChangesAsync();
        }
        return NoContent();
    }

    /// <summary>Перенести в корзину: кладём 1 шт. в корзину и убираем из избранного.</summary>
    [HttpPost("{productId:int}/to-cart")]
    public async Task<IActionResult> MoveToCart(int productId)
    {
        var userId = CurrentUserId;
        await cart.AddAsync(userId, productId, 1); // если товара нет в наличии - вылетит ошибка, избранное не тронем

        var favorite = await db.Favorites.FirstOrDefaultAsync(f => f.UserId == userId && f.ProductId == productId);
        if (favorite != null)
        {
            db.Favorites.Remove(favorite);
            await db.SaveChangesAsync();
        }
        return NoContent();
    }
}
