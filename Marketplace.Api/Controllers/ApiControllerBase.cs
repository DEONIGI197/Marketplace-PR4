using Marketplace.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Marketplace.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Id текущего пользователя из JWT-токена.</summary>
    protected int CurrentUserId => int.Parse(User.FindFirst(TokenService.UserIdClaim)!.Value);
}
