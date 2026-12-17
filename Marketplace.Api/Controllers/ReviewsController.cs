using Marketplace.Api.Data;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Controllers;

[ApiController, Route("api")]
public class ReviewsController(AppDbContext db) : ApiControllerBase
{
    /// <summary>Читать отзывы может любой, в том числе гость.</summary>
    [HttpGet("products/{productId:int}/reviews")]
    public async Task<ActionResult<List<ReviewDto>>> GetForProduct(int productId)
    {
        if (!await db.Products.AnyAsync(p => p.Id == productId))
            throw new ApiException("Товар не найден", 404);

        return await db.Reviews.AsNoTracking()
            .Where(r => r.ProductId == productId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReviewDto(r.Id, r.ProductId, r.User.Login, r.Rating, r.Text, r.CreatedAt))
            .ToListAsync();
    }

    /// <summary>Писать отзыв - только авторизованный пользователь.</summary>
    [HttpPost("products/{productId:int}/reviews"), Authorize]
    public async Task<ActionResult<ReviewDto>> Create(int productId, ReviewRequest r)
    {
        if (r.Rating < 1 || r.Rating > 5) throw new ApiException("Оценка должна быть от 1 до 5");
        var text = (r.Text ?? "").Trim();
        if (text.Length == 0) throw new ApiException("Напишите текст отзыва");
        if (text.Length > 2000) throw new ApiException("Отзыв слишком длинный (максимум 2000 символов)");

        if (!await db.Products.AnyAsync(p => p.Id == productId))
            throw new ApiException("Товар не найден", 404);
        if (await db.Reviews.AnyAsync(x => x.ProductId == productId && x.UserId == CurrentUserId))
            throw new ApiException("Вы уже оставляли отзыв на этот товар", 409);

        var review = new Review
        {
            ProductId = productId,
            UserId = CurrentUserId,
            Rating = r.Rating,
            Text = text,
            CreatedAt = DateTime.UtcNow
        };
        db.Reviews.Add(review);
        await db.SaveChangesAsync();

        var login = await db.Users.Where(u => u.Id == CurrentUserId).Select(u => u.Login).FirstAsync();
        return Ok(new ReviewDto(review.Id, productId, login, review.Rating, review.Text, review.CreatedAt));
    }

    /// <summary>Админ удаляет некорректные отзывы.</summary>
    [HttpDelete("reviews/{id:int}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var review = await db.Reviews.FindAsync(id) ?? throw new ApiException("Отзыв не найден", 404);
        db.Reviews.Remove(review);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
