using Marketplace.Api.Dtos;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController, Authorize, Route("api/cart")]
public class CartController(CartService cart) : ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<CartDto>> Get() => await cart.GetAsync(CurrentUserId);

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> Add(CartItemRequest r)
    {
        await cart.AddAsync(CurrentUserId, r.ProductId, r.Quantity);
        return await cart.GetAsync(CurrentUserId);
    }

    [HttpPut("items/{productId:int}")]
    public async Task<ActionResult<CartDto>> SetQuantity(int productId, QuantityRequest r)
    {
        await cart.SetQuantityAsync(CurrentUserId, productId, r.Quantity);
        return await cart.GetAsync(CurrentUserId);
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<ActionResult<CartDto>> Remove(int productId)
    {
        await cart.RemoveAsync(CurrentUserId, productId);
        return await cart.GetAsync(CurrentUserId);
    }
}
