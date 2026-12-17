using Marketplace.Api.Data;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Controllers;

[ApiController, Route("api/pickup-points")]
public class PickupPointsController(AppDbContext db) : ControllerBase
{
    /// <summary>Активные ПВЗ для выбора при оформлении заказа.</summary>
    [HttpGet]
    public async Task<ActionResult<List<PickupPointDto>>> GetActive() =>
        await db.PickupPoints.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Id)
            .Select(p => new PickupPointDto(p.Id, p.Name, p.Address, p.IsActive)).ToListAsync();

    /// <summary>Все ПВЗ (для админки).</summary>
    [HttpGet("all"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<List<PickupPointDto>>> GetAll() =>
        await db.PickupPoints.AsNoTracking().OrderBy(p => p.Id)
            .Select(p => new PickupPointDto(p.Id, p.Name, p.Address, p.IsActive)).ToListAsync();

    [HttpPost, Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<PickupPointDto>> Create(PickupPointRequest r)
    {
        Validate(r);
        var point = new PickupPoint { Name = r.Name.Trim(), Address = r.Address.Trim(), IsActive = r.IsActive };
        db.PickupPoints.Add(point);
        await db.SaveChangesAsync();
        return Ok(new PickupPointDto(point.Id, point.Name, point.Address, point.IsActive));
    }

    [HttpPut("{id:int}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<PickupPointDto>> Update(int id, PickupPointRequest r)
    {
        Validate(r);
        var point = await db.PickupPoints.FindAsync(id) ?? throw new ApiException("ПВЗ не найден", 404);
        point.Name = r.Name.Trim();
        point.Address = r.Address.Trim();
        point.IsActive = r.IsActive;
        await db.SaveChangesAsync();
        return Ok(new PickupPointDto(point.Id, point.Name, point.Address, point.IsActive));
    }

    [HttpDelete("{id:int}"), Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var point = await db.PickupPoints.FindAsync(id) ?? throw new ApiException("ПВЗ не найден", 404);
        if (await db.Orders.AnyAsync(o => o.PickupPointId == id))
            throw new ApiException("ПВЗ используется в заказах. Отключите его вместо удаления", 409);

        db.PickupPoints.Remove(point);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static void Validate(PickupPointRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.Name)) throw new ApiException("Введите название ПВЗ");
        if (string.IsNullOrWhiteSpace(r.Address)) throw new ApiException("Введите адрес ПВЗ");
    }
}
