using Microsoft.AspNetCore.Identity;

namespace AdventurersGuild.Data;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { GuildRoles.Guildmaster, GuildRoles.GuildMember })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException($"Unable to create the '{role}' role: {string.Join(", ", result.Errors.Select(error => error.Description))}");
                }
            }
        }

        var email = configuration["Guildmaster:Email"];
        var password = configuration["Guildmaster:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogInformation("Guildmaster bootstrap skipped because Guildmaster:Email and Guildmaster:Password were not supplied.");
            return;
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException($"Unable to create the configured Guildmaster: {string.Join(", ", createResult.Errors.Select(error => error.Description))}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, GuildRoles.Guildmaster))
        {
            var roleResult = await userManager.AddToRoleAsync(user, GuildRoles.Guildmaster);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException($"Unable to assign the Guildmaster role: {string.Join(", ", roleResult.Errors.Select(error => error.Description))}");
            }
        }
    }
}
