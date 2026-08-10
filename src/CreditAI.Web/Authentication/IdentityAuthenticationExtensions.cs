using System.Security.Claims;
using CreditAI.Application.Security;
using CreditAI.Infrastructure.Authentication;
using CreditAI.Web.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CreditAI.Web.Authentication;

public static class IdentityAuthenticationExtensions
{
    public static IServiceCollection AddCreditAiIdentityAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CreditAiDatabase")
            ?? throw new InvalidOperationException("ConnectionStrings:CreditAiDatabase é obrigatória.");

        services.AddDbContext<AuthDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AuthDbContext>()
            .AddDefaultTokenProviders()
            .AddDefaultUI();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Identity/Account/Login";
            options.LogoutPath = "/Identity/Account/Logout";
            options.AccessDeniedPath = "/Identity/Account/AccessDenied";
            options.SlidingExpiration = true;
            options.ExpireTimeSpan = TimeSpan.FromDays(14);
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Events.OnRedirectToLogin = context =>
            {
                var path = context.Request.Path.Value ?? string.Empty;
                if (path.StartsWith("/Identity/Account/Login", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.Redirect("/Identity/Account/Login");
                    return Task.CompletedTask;
                }

                var returnUrl = ReturnUrlNormalizer.Normalize(
                    context.Request.Path + context.Request.QueryString);
                context.Response.Redirect(
                    $"/Identity/Account/Login?returnUrl={Uri.EscapeDataString(returnUrl)}");
                return Task.CompletedTask;
            };
            options.Events.OnSignedIn = async context =>
            {
                var userManager = context.HttpContext.RequestServices
                    .GetRequiredService<UserManager<ApplicationUser>>();
                var user = await userManager.GetUserAsync(context.Principal!);
                if (user is null)
                    return;

                var roles = await userManager.GetRolesAsync(user);
                var signingKey = context.HttpContext.RequestServices
                    .GetRequiredService<IConfiguration>()["Authentication:DevelopmentSigningKey"]
                    ?? DevelopmentApiToken.DefaultSigningKey;
                var token = DevelopmentApiToken.Create(user.Email ?? user.UserName ?? "unknown", roles, signingKey);
                context.Properties.StoreTokens(
                [
                    new AuthenticationToken { Name = "access_token", Value = token }
                ]);
            };
        });

        services.AddScoped<AuthenticationStateProvider, RevalidatingIdentityAuthenticationStateProvider>();
        services.AddCreditAiWebAuthorization();
        return services;
    }

    public static WebApplication MapCreditAiIdentityAccountEndpoints(this WebApplication app)
    {
        app.MapGet("/account/login", (string? returnUrl) =>
        {
            var target = ReturnUrlNormalizer.Normalize(returnUrl);
            return Results.Redirect($"/Identity/Account/Login?returnUrl={Uri.EscapeDataString(target)}");
        }).AllowAnonymous();

        app.MapGet("/account/logout", () => Results.Redirect("/Identity/Account/Logout")).AllowAnonymous();

        return app;
    }

    public static async Task SeedCreditAiIdentityAsync(
        IServiceProvider services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles =
        [
            CreditAiRoles.Admin,
            CreditAiRoles.Analyst,
            CreditAiRoles.Supervisor,
            CreditAiRoles.Auditor,
            CreditAiRoles.RiskValidator,
            CreditAiRoles.AmlOfficer
        ];

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var adminEmail = configuration["Auth:AdminEmail"] ?? "admin@creditai.local";
        var adminPassword = configuration["Auth:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminPassword))
            adminPassword = "ChangeMe@1234";
        var adminName = configuration["Auth:AdminFullName"] ?? "CreditAI Administrator";

        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = adminName,
                EmailConfirmed = true,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(admin, adminPassword);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Falha ao criar utilizador admin: {errors}");
            }
        }
        else if (environment.IsDevelopment())
        {
            await userManager.ResetAccessFailedCountAsync(admin);
            if (await userManager.IsLockedOutAsync(admin))
                await userManager.SetLockoutEndDateAsync(admin, null);

            var token = await userManager.GeneratePasswordResetTokenAsync(admin);
            var resetResult = await userManager.ResetPasswordAsync(admin, token, adminPassword);
            if (!resetResult.Succeeded)
            {
                var errors = string.Join("; ", resetResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Falha ao sincronizar password admin: {errors}");
            }
        }

        foreach (var role in roles)
        {
            if (!await userManager.IsInRoleAsync(admin, role))
                await userManager.AddToRoleAsync(admin, role);
        }
    }
}
