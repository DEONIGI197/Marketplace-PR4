using Marketplace.Api.Data;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Controllers;

[ApiController, Authorize, Route("api/orders")]
public class OrdersController(OrderService orders) : ApiControllerBase
{
    /// <summary>Оформить всю корзину.</summary>
    [HttpPost("from-cart")]
    public async Task<ActionResult<OrderDto>> FromCart(CheckoutRequest r) =>
        await orders.CheckoutCartAsync(CurrentUserId, r);

    /// <summary>"Купить сейчас": один товар, минуя корзину.</summary>
    [HttpPost("buy-now")]
    public async Task<ActionResult<OrderDto>> BuyNow(BuyNowRequest r) =>
        await orders.BuyNowAsync(CurrentUserId, r);

    /// <summary>История заказов текущего пользователя. sort = newest (по умолчанию) | oldest.</summary>
    [HttpGet]
    public async Task<ActionResult<List<OrderDto>>> GetMine(string sort = "newest") =>
        await orders.ListForUserAsync(CurrentUserId, newestFirst: sort != "oldest");

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> GetById(int id) =>
        await orders.GetAsync(id, CurrentUserId, User.IsInRole(RoleNames.Admin));
}

[ApiController, Authorize(Roles = RoleNames.Admin), Route("api/admin")]
public class AdminOrdersController(OrderService orders, AppDbContext db) : ControllerBase
{
    [HttpGet("orders")]
    public async Task<ActionResult<List<OrderDto>>> GetAll(int? statusId, string sort = "newest") =>
        await orders.ListAllAsync(statusId, newestFirst: sort != "oldest");

    [HttpPut("orders/{id:int}/status")]
    public async Task<ActionResult<OrderDto>> ChangeStatus(int id, StatusRequest r) =>
        await orders.ChangeStatusAsync(id, r.StatusId);

    [HttpGet("order-statuses")]
    public async Task<ActionResult<List<OrderStatusDto>>> GetStatuses() =>
        await db.OrderStatuses.AsNoTracking().OrderBy(s => s.Id)
            .Select(s => new OrderStatusDto(s.Id, s.Name)).ToListAsync();
}
