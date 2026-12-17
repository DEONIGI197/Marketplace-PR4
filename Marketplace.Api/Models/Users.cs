namespace Marketplace.Api.Models;

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

/// <summary>Пользователь. Гость - это неавторизованный запрос, в БД его нет.</summary>
public class AppUser
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public int RoleId { get; set; }
    public Role Role { get; set; } = null!;
}
