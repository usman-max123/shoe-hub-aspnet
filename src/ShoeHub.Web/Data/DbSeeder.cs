using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShoeHub.Web.Constants;
using ShoeHub.Web.Models;

namespace ShoeHub.Web.Data;

/// <summary>
/// Creates the Admin/Customer roles, the admin account (credentials come from configuration,
/// never from source code) and the starting catalogue. Safe to run on every start-up.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        foreach (var role in new[] { AppRoles.Admin, AppRoles.Customer })
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));
        }

        var email = config["SeedAdmin:Email"];
        var password = config["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("SeedAdmin:Email / SeedAdmin:Password are not configured - admin account was not created.");
        }
        else if (await users.FindByEmailAsync(email) is null)
        {
            var admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var result = await users.CreateAsync(admin, password);
            if (result.Succeeded)
            {
                await users.AddToRoleAsync(admin, AppRoles.Admin);
                db.CustomerProfiles.Add(new CustomerProfile { UserId = admin.Id, FullName = "Administrator" });
                await db.SaveChangesAsync();
                logger.LogInformation("Admin account {Email} created.", email);
            }
            else
            {
                logger.LogError("Could not create admin: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await db.Categories.AnyAsync())
        {
            var running = new Category { Name = "Running", Description = "Lightweight shoes built for speed and long distance." };
            var sneakers = new Category { Name = "Sneakers", Description = "Street-ready everyday sneakers." };
            var casual = new Category { Name = "Casual", Description = "Slip-ons and comfort shoes for all-day wear." };
            var outdoor = new Category { Name = "Outdoor", Description = "Rugged shoes for trails and tough terrain." };
            db.Categories.AddRange(running, sneakers, casual, outdoor);

            Product P(int n, string name, decimal price, Category c, string desc, int stock) => new()
            {
                Name = name, Price = price, Category = c, Description = desc, StockQuantity = stock,
                ImagePath = $"/images/products/shoe{n}.png", IsAvailable = true
            };

            db.Products.AddRange(
                P(1, "Air Runner", 120m, running, "Lightweight running shoe with a cushioned white midsole.", 15),
                P(2, "Sport Sneaker", 95m, sneakers, "Breathable casual sport sneaker for everyday style.", 20),
                P(3, "Classic Leather", 150m, casual, "Premium slip-on with air-cushion heel comfort.", 10),
                P(4, "Run Pro", 130m, running, "Professional grade shoe, durable and comfortable.", 12),
                P(5, "Urban Walk", 110m, casual, "Urban style walking shoe with a springy sole.", 18),
                P(6, "Street Sneaker", 100m, sneakers, "Street style sneaker with an orange accent.", 25),
                P(7, "Runner Elite", 140m, running, "Elite performance runner with a responsive air unit.", 8),
                P(8, "Classic Sport", 125m, sneakers, "Classic sport design in premium suede and nylon.", 14),
                P(9, "Trail Master", 135m, outdoor, "Rugged all-terrain shoe with grippy outsole.", 9),
                P(10, "Urban Glide", 115m, casual, "Smooth everyday sneaker with a bold sole.", 16));

            await db.SaveChangesAsync();
            logger.LogInformation("Seeded categories and products.");
        }
    }
}
