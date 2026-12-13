using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UsersService.Data;
using UsersService.Models;

namespace UsersService.Services;

public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<UsersDbContext>();
        var hasher = services.GetRequiredService<IPasswordHasher<User>>();
        var config = services.GetRequiredService<IConfiguration>();

        await context.Database.EnsureCreatedAsync();

        var email = (config["Admin:Email"]
            ?? throw new InvalidOperationException("Admin email missing."))
            .Trim().ToLowerInvariant();

        var password = config["Admin:Password"]
            ?? throw new InvalidOperationException("Admin password missing.");

        var existing = await context.Users
            .FirstOrDefaultAsync(u => u.Email == email);

        if (existing != null)
        {
            if (existing.Role != "Admin")
                throw new InvalidOperationException("Admin email already in use.");

            return;
        }

        var admin = new User
        {
            FullName = "System Administrator",
            Email = email,
            Role = "Admin"
        };

        admin.PasswordHash = hasher.HashPassword(admin, password);

        context.Users.Add(admin);
        await context.SaveChangesAsync();
    }
}
