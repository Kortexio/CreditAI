using System.Net.Http.Headers;
using CreditAI.API.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.IntegrationTests;

public sealed class DevelopmentAuthenticationTests
{
    [Fact]
    public async Task DevelopmentHandler_WithDevBearerToken_ShouldAuthenticateWithAllRoles()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOptions();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
        var provider = services.BuildServiceProvider();

        var handler = new DevelopmentAuthenticationHandler(
            provider.GetRequiredService<IOptionsMonitor<AuthenticationSchemeOptions>>(),
            provider.GetRequiredService<ILoggerFactory>(),
            System.Text.Encodings.Web.UrlEncoder.Default,
            provider.GetRequiredService<IConfiguration>());

        var scheme = new AuthenticationScheme(
            DevelopmentAuthenticationHandler.SchemeName,
            null,
            typeof(DevelopmentAuthenticationHandler));

        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            DevelopmentAuthenticationHandler.DevBearerToken).ToString();

        await handler.InitializeAsync(scheme, context);
        var result = await handler.AuthenticateAsync();

        Assert.True(result.Succeeded);
        var roles = result.Principal!.FindAll("roles").Select(c => c.Value).ToList();
        Assert.Contains("Analyst", roles);
        Assert.Contains("Supervisor", roles);
        Assert.Contains("Auditor", roles);
    }
}
