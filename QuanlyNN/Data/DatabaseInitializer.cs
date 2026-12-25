using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanlyNN.Models;

namespace QuanlyNN.Data;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        var context = services.GetRequiredService<SchoolContext>();
        await context.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { "Admin", "User" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureSucceeded(result, $"Không thể khởi tạo role {role}.");
            }
        }

        var email = configuration["AdminBootstrap:Email"];
        var password = configuration["AdminBootstrap:Password"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            services.GetRequiredService<ILoggerFactory>()
                .CreateLogger(nameof(DatabaseInitializer))
                .LogWarning("Chưa cấu hình AdminBootstrap:Email và AdminBootstrap:Password; chưa tạo tài khoản Admin ban đầu.");
            return;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Phải cấu hình đồng thời AdminBootstrap:Email và AdminBootstrap:Password.");
        }

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(admin, password);
            EnsureSucceeded(result, "Không thể tạo tài khoản Admin ban đầu.");
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var result = await userManager.AddToRoleAsync(admin, "Admin");
            EnsureSucceeded(result, "Không thể gán role Admin cho tài khoản khởi tạo.");
        }
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
