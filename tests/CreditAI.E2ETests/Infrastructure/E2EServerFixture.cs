extern alias Api;
extern alias Web;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace CreditAI.E2ETests.Infrastructure;

public sealed class E2EServerFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;
    private WebApplicationFactory<Api::Program>? _apiFactory;
    private WebApplicationFactory<Web::Program>? _webFactory;

    public bool IsAvailable { get; private set; }

    public string WebBaseUrl { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        try
        {
            _postgres = new PostgreSqlBuilder()
                .WithImage("postgres:16-alpine")
                .Build();
            await _postgres.StartAsync();
        }
        catch (Exception ex) when (IsDockerUnavailable(ex))
        {
            IsAvailable = false;
            return;
        }

        var connectionString = _postgres!.GetConnectionString();

        _apiFactory = new WebApplicationFactory<Api::Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:CreditAiDatabase", connectionString);
                builder.UseSetting("Authentication:Mode", "Development");
                builder.UseSetting("Auth:AdminPassword", "ChangeMe@1234");
                builder.UseSetting("Llm:Enabled", "false");
                                builder.UseKestrel();
                builder.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
            });

        _ = _apiFactory.CreateClient();
        var apiBaseUrl = _apiFactory.Server.GetServerAddress().TrimEnd('/');

        _webFactory = new WebApplicationFactory<Web::Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:CreditAiDatabase", connectionString);
                builder.UseSetting("Authentication:Mode", "Development");
                builder.UseSetting("Auth:AdminPassword", "ChangeMe@1234");
                builder.UseSetting("Api:BaseUrl", apiBaseUrl);
                builder.UseSetting("Llm:Enabled", "false");
                                builder.UseKestrel();
                builder.UseSetting(WebHostDefaults.ServerUrlsKey, "http://127.0.0.1:0");
            });

        _ = _webFactory.CreateClient();
        WebBaseUrl = _webFactory.Server.GetServerAddress().TrimEnd('/');
        IsAvailable = true;
    }

    public async Task DisposeAsync()
    {
        if (_webFactory is not null)
            await _webFactory.DisposeAsync();

        if (_apiFactory is not null)
            await _apiFactory.DisposeAsync();

        if (_postgres is not null)
            await _postgres.DisposeAsync();
    }

    private static bool IsDockerUnavailable(Exception ex) =>
        ex is ArgumentException argument
            && argument.Message.Contains("Docker", StringComparison.OrdinalIgnoreCase);
}

internal static class E2EServerAddressExtensions
{
    public static string GetServerAddress(this IServer server)
    {
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses;
        if (addresses is null || addresses.Count == 0)
            throw new InvalidOperationException("Kestrel server address is not available.");

        return addresses.First();
    }
}
