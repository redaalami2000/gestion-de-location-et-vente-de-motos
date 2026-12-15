using GestionMotos.Models;
using Microsoft.AspNetCore.Identity;

namespace GestionMotos.Data;

public static class SeedData
{
    public static readonly string[] Roles = ["Administrateur", "Gestionnaire", "Caissier", "Client"];

    public static async Task InitialiserAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");

        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));
                if (!result.Succeeded)
                {
                    logger.LogError("Erreur création rôle {Role}: {Errors}", role, string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }

        var adminEmail = configuration["AdminSeed:Email"];
        var adminPassword = configuration["AdminSeed:Password"];
        var adminNom = configuration["AdminSeed:NomComplet"] ?? "Administrateur";

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("Seed admin ignoré: AdminSeed:Email ou AdminSeed:Password non configuré.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                NomComplet = adminNom,
                Actif = true,
                DateCreation = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(admin, adminPassword);
            if (!createResult.Succeeded)
            {
                logger.LogError("Erreur création admin: {Errors}", string.Join(", ", createResult.Errors.Select(e => e.Description)));
                return;
            }

            logger.LogInformation("Compte administrateur de développement créé: {Email}", adminEmail);
        }

        if (!await userManager.IsInRoleAsync(admin, "Administrateur"))
        {
            await userManager.AddToRoleAsync(admin, "Administrateur");
        }
    }
}
