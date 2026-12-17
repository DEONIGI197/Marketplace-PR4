using Marketplace.Api.Data;
using Marketplace.Api.Dtos;
using Marketplace.Api.Models;
using Marketplace.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Controllers;

[ApiController, Route("api/auth")]
public class AuthController(AppDbContext db, PasswordHasher hasher, TokenService tokens) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest r)
    {
        var login = (r.Login ?? "").Trim();
        var password = r.Password ?? "";

        if (login.Length < 3 || login.Length > 50)
            throw new ApiException("Логин должен содержать от 3 до 50 символов");
        if (password.Length < 6)
            throw new ApiException("Пароль должен содержать не меньше 6 символов");
        if (password != r.ConfirmPassword)
            throw new ApiException("Пароли не совпадают");
        if (await db.Users.AnyAsync(u => u.Login == login))
            throw new ApiException("Такой логин уже занят", 409);

        var role = await db.Roles.FirstAsync(x => x.Name == RoleNames.User);
        var user = new AppUser { Login = login, PasswordHash = hasher.Hash(password), RoleId = role.Id };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        user.Role = role;
        return Ok(new AuthResponse(tokens.Create(user), user.Login, role.Name));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest r)
    {
        var login = (r.Login ?? "").Trim();
        var user = await db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Login == login);

        // Одно и то же сообщение для "нет логина" и "неверный пароль", чтобы не подсказывать, какие логины существуют.
        if (user == null || !hasher.Verify(r.Password ?? "", user.PasswordHash))
            throw new ApiException("Неверный логин или пароль", 401);

        return Ok(new AuthResponse(tokens.Create(user), user.Login, user.Role.Name));
    }
}
