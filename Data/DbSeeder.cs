/*using Models;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;

namespace Data
{
    public class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            if (!await context.Roles.AnyAsync())
            {
                await context.Roles.AddRangeAsync(
                new Role { Id = 1, Name = "Admin", Description = "Полный доступ ко всем функциям системы" },
                    new Role { Id = 2, Name = "Manager", Description = "Управление товарами и заказами" },
                    new Role { Id = 3, Name = "Accountant", Description = "Просмотр отчётов и финансовой статистики" },
                    new Role { Id = 4, Name = "Client", Description = "Покупатель интернет-магазина" }
                );

                await context.SaveChangesAsync();
                Console.WriteLine("✅ Роли созданы");
            }

            // 🔹 2. ПОТОМ создаём ФИЛИАЛЫ
            if (!await context.Branches.AnyAsync())
            {
                await context.Branches.AddRangeAsync(
                    new Branch { Id = 1, Name = "Главный офис", Adress = "г. Москва, ул. Ленина, 1", WorkTime = "8:00-18:00"},
                    new Branch { Id = 2, Name = "Филиал в СПб", Adress = "г. СПб, Невский пр., 10" , WorkTime = "8:00-18:00" }
                );
                await context.SaveChangesAsync();
                Console.WriteLine("✅ Филиалы созданы");
            }

            // 🔹 3. И ТОЛЬКО ПОТОМ создаём ПОЛЬЗОВАТЕЛЕЙ
            if (!await context.Users.AnyAsync())
            {
                var users = new List<User>
        {
            new User
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("123"),
                Email = "admin@cw.ru",
                FirstName = "Иван",
                LastName = "Иванов",
                RoleId = 1,      // ← Должен существовать в Roles
                BranchId = 1     // ← Должен существовать в Branches
            },
            new User
            {
                Username = "manager",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("123"),
                Email = "manager@cw.ru",
                FirstName = "Анна",
                LastName = "Петрова",
                RoleId = 2,      // ← Должен существовать в Roles
                BranchId = 2     // ← Должен существовать в Branches
            },
            new User
            {
                Username = "accountant",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("123"),
                Email = "accountant@cw.ru",
                FirstName = "Сергей",
                LastName = "Сидоров",
                RoleId = 3,      // ← Должен существовать в Roles
                BranchId = 1     // ← Должен существовать в Branches
            }
        };

                await context.Users.AddRangeAsync(users);
                await context.SaveChangesAsync();
                Console.WriteLine("✅ Пользователи созданы");
            }

            if (!await context.Branches.AnyAsync())
            {
                await context.Branches.AddRangeAsync(
                    new Branch { Id = 1, Name = "Главный офис", Adress = "г. Москва, ул. Ленина, 1" },
                    new Branch { Id = 2, Name = "Филиал в Санкт-Петербурге", Adress = "г. СПб, Невский проспект, 10" },
                    new Branch { Id = 3, Name = "Филиал в Екатеринбурге", Adress = "г. Екатеринбург, ул. Мира, 5" }
                );
                await context.SaveChangesAsync();
            }
        }
    }
}*/
