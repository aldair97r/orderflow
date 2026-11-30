using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace OrderFlow.Api.Auth;

internal static class DevSeeder
{
    public static readonly Guid StoreId = Guid.Parse("0195a1b2-0000-7000-8000-0000000000a1");

    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        if (await db.Users.AnyAsync())
            return;

        var password = configuration["Seed:Password"] ?? throw new InvalidOperationException("Falta Seed:Password.");

        User[] users =
        [
            new() { Id = Guid.CreateVersion7(), Email = "customer@orderflow.dev", Role = Roles.Customer },
            new() { Id = Guid.CreateVersion7(), Email = "manager@orderflow.dev", Role = Roles.StoreManager, StoreId = StoreId },
        ];
        foreach (var user in users)
            user.PasswordHash = hasher.HashPassword(user, password);

        db.Users.AddRange(users);
        await db.SaveChangesAsync();
    }
}