using Marketplace.Api.Models;
using Marketplace.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace Marketplace.Api.Data;

/// <summary>Начальные данные: роли, статусы, админ, категории, товары, ПВЗ.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, PasswordHasher hasher)
    {
        if (!await db.Roles.AnyAsync())
        {
            db.Roles.AddRange(new Role { Name = RoleNames.Admin }, new Role { Name = RoleNames.User });
            await db.SaveChangesAsync();
        }

        if (!await db.OrderStatuses.AnyAsync())
        {
            db.OrderStatuses.AddRange(OrderStatusNames.All.Select(n => new OrderStatus { Name = n }));
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync())
        {
            var adminRole = await db.Roles.FirstAsync(r => r.Name == RoleNames.Admin);
            db.Users.Add(new AppUser
            {
                Login = "admin",
                PasswordHash = hasher.Hash("admin123"),
                RoleId = adminRole.Id
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Categories.AnyAsync())
        {
            var food = new Category { Name = "Еда" };
            var electronics = new Category { Name = "Электроника" };
            var office = new Category { Name = "Дом и офис" };
            db.Categories.AddRange(food, electronics, office);

            db.Products.AddRange(
                new Product { Name = "Камамбер", Price = 499, Description = "Мягкий сыр с белой плесенью. Любимый сыр праймового Нагиева.", Category = food, ImagePath = "camembert.png", Stock = 25, UnitsInPack = 1 },
                new Product { Name = "Доширак говяжий", Price = 59, Description = "Лапша быстрого приготовления.", Category = food, ImagePath = "doshirak.png", Stock = 200, UnitsInPack = 1 },
                new Product { Name = "Чипсы со вкусом краба", Price = 120, Description = "Большая пачка, 150 г.", Category = food, ImagePath = "chips.png", Stock = 80 },
                new Product { Name = "Механическая клавиатура", Price = 3290, Description = "Красные свитчи, подсветка.", Category = electronics, ImagePath = "keyboard.png", Stock = 3 },
                new Product { Name = "Компьютерная мышь", Price = 790, Description = "Беспроводная, 1600 DPI.", Category = electronics, ImagePath = "mouse.png", Stock = 40 },
                new Product { Name = "Кружка «Я люблю .NET»", Price = 350, Description = "Керамика, 330 мл.", Category = office, ImagePath = "mug.png", Stock = 15, UnitsInPack = 2 },
                new Product { Name = "Блокнот А5", Price = 90, Description = "48 листов, клетка. Закончился на складе.", Category = office, ImagePath = "notebook.png", Stock = 0 });
            await db.SaveChangesAsync();
        }

        if (!await db.PickupPoints.AnyAsync())
        {
            db.PickupPoints.AddRange(
                new PickupPoint { Name = "ПВЗ «Центральный»", Address = "г. Москва, ул. Тверская, 1" },
                new PickupPoint { Name = "ПВЗ «У Ашота»", Address = "г. Москва, пр-т Мира, 25" },
                new PickupPoint { Name = "ПВЗ «Южный»", Address = "г. Москва, Каширское шоссе, 14" });
            await db.SaveChangesAsync();
        }
    }
}
