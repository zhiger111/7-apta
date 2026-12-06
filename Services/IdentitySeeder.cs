using CampusIdentity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;

namespace CampusIdentity.Services;
public class IdentitySeeder(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<IdentitySeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var role in new[] { "Admin", "Student" })
            if (!await roles.RoleExistsAsync(role))
                Ensure(await roles.CreateAsync(new IdentityRole(role)), $"Create role {role}");

        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Admin bootstrap skipped. Set Admin__Email and Admin__Password to provision an administrator.");
            return;
        }
        var admin = await users.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = "Campus", LastName = "Admin" };
            Ensure(await users.CreateAsync(admin, password), "Create bootstrap admin");
        }
        if (!await users.IsInRoleAsync(admin, "Admin")) Ensure(await users.AddToRoleAsync(admin, "Admin"), "Assign Admin role");
    }
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    static void Ensure(IdentityResult result, string operation)
    {
        if (!result.Succeeded) throw new InvalidOperationException($"{operation} failed: {string.Join("; ", result.Errors.Select(e => e.Description))}");
    }
}
