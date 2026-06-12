using CreditAI.Application.Abstractions;
using CreditAI.Infrastructure.Aml;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Infrastructure.Providers;
using CreditAI.Infrastructure.Providers.Bde;
using CreditAI.Infrastructure.Providers.Bpnet;
using CreditAI.Infrastructure.Providers.Http;
using CreditAI.Infrastructure.Secrets;
using CreditAI.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CreditAI.Infrastructure.Integrations;

public static class IntegrationServiceCollectionExtensions
{
    public static IServiceCollection AddCreditAiIntegrations(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<IntegrationsOptions>(configuration.GetSection(IntegrationsOptions.SectionName));
        services.PostConfigure<Narrative.OllamaOptions>(opts =>
        {
            var enabled = configuration["OLLAMA_ENABLED"];
            if (!string.IsNullOrWhiteSpace(enabled) && bool.TryParse(enabled, out var e))
                opts.Enabled = e;

            var baseUrl = configuration["OLLAMA_BASE_URL"];
            if (!string.IsNullOrWhiteSpace(baseUrl))
                opts.BaseUrl = baseUrl;

            var model = configuration["OLLAMA_MODEL"];
            if (!string.IsNullOrWhiteSpace(model))
                opts.Model = model;
        });

        services.AddSingleton<KeyVaultSecretClient>();
        services.AddSingleton<ISecretResolver, ConfigurationSecretResolver>();
        services.AddSingleton<ClientCertificateLoader>();

        services.AddHttpContextAccessor();
        services.AddScoped<ITenantContext, HttpTenantContext>();
        services.AddScoped<TenantDbConnectionInterceptor>();

        RegisterCrcGateway(services, configuration);
        RegisterCirbeGateway(services, configuration);
        RegisterDataProvider<StubOpenBankingProvider, YapilyOpenBankingProvider>(services, o => o.Yapily);
        RegisterDataProvider<StubOrbisProvider, OrbisDataProvider>(services, o => o.Orbis);
        RegisterDataProvider<StubSabiProvider, SabiDataProvider>(services, o => o.Sabi);
        RegisterDataProvider<StubIesProvider, IesDataProvider>(services, o => o.Ies);
        RegisterDataProvider<StubCreditsafeProvider, CreditsafeDataProvider>(services, o => o.Creditsafe);
        RegisterDataProvider<StubMoodysEdfProvider, MoodysEdfDataProvider>(services, o => o.MoodysEdf);
        RegisterDataProvider<StubEsgRatingsProvider, EsgRatingsDataProvider>(services, o => o.Esg);
        RegisterWorldCheck(services);

        services.AddHostedService<IntegrationsStartupValidator>();

        return services;
    }

    public static IServiceCollection AddCreditAiDbContext(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CreditAiDatabase")
            ?? "Host=localhost;Port=5432;Database=creditai;Username=postgres;Password=postgres";

        services.AddDbContext<CreditAiDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString);
            options.AddInterceptors(sp.GetRequiredService<TenantDbConnectionInterceptor>());
        });

        return services;
    }

    private static void RegisterCirbeGateway(IServiceCollection services, IConfiguration configuration)
    {
        var integrations = configuration.GetSection(IntegrationsOptions.SectionName).Get<IntegrationsOptions>()
            ?? new IntegrationsOptions();

        if (integrations.Cirbe.IsProduction)
        {
            if (string.IsNullOrWhiteSpace(integrations.Cirbe.BaseUrl))
                throw new InvalidOperationException("Integrations:Cirbe:BaseUrl obrigatorio quando Mode=Production.");

            services.AddHttpClient<ICirbeGateway, BdeCirbeGateway>((sp, client) =>
            {
                client.BaseAddress = new Uri(integrations.Cirbe.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(integrations.Cirbe.TimeoutSeconds);
            })
            .ConfigurePrimaryHttpMessageHandler(sp => CreateBpnetHandler(sp));
        }
        else
        {
            services.AddScoped<ICirbeGateway, StubCirbeGateway>();
        }
    }

    private static void RegisterCrcGateway(IServiceCollection services, IConfiguration configuration)
    {
        var integrations = configuration.GetSection(IntegrationsOptions.SectionName).Get<IntegrationsOptions>()
            ?? new IntegrationsOptions();

        if (integrations.Crc.IsProduction)
        {
            if (string.IsNullOrWhiteSpace(integrations.Crc.BaseUrl))
                throw new InvalidOperationException("Integrations:Crc:BaseUrl obrigatorio quando Mode=Production.");

            services.AddHttpClient<ICrcGateway, BpnetCrcGateway>((sp, client) =>
            {
                client.BaseAddress = new Uri(integrations.Crc.BaseUrl.TrimEnd('/') + "/");
                client.Timeout = TimeSpan.FromSeconds(integrations.Crc.TimeoutSeconds);
            })
            .ConfigurePrimaryHttpMessageHandler(sp => CreateBpnetHandler(sp));
        }
        else
        {
            services.AddScoped<ICrcGateway, StubCrcGateway>();
        }
    }

    private static HttpMessageHandler CreateBpnetHandler(IServiceProvider sp)
    {
        var loader = sp.GetRequiredService<ClientCertificateLoader>();
        var cert = loader.LoadBpnetClientCertificateAsync(CancellationToken.None).GetAwaiter().GetResult();

        var handler = new HttpClientHandler();
        if (cert is not null)
            handler.ClientCertificates.Add(cert);
        return handler;
    }

    private static void RegisterDataProvider<TStub, TProd>(
        IServiceCollection services,
        Func<IntegrationsOptions, IntegrationEndpointOptions> selector)
        where TStub : class, IDataProvider
        where TProd : class, IDataProvider
    {
        services.AddScoped<TStub>();

        services.AddHttpClient<TProd>((sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<IntegrationsOptions>>().Value;
            var endpoint = selector(opts);
            client.BaseAddress = new Uri(endpoint.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(endpoint.TimeoutSeconds);
        });

        services.AddScoped<IDataProvider>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<IntegrationsOptions>>().Value;
            var endpoint = selector(opts);
            IDataProvider inner = endpoint.IsProduction
                ? sp.GetRequiredService<TProd>()
                : sp.GetRequiredService<TStub>();

            if (endpoint.IsProduction && string.IsNullOrWhiteSpace(endpoint.BaseUrl))
                throw new InvalidOperationException(
                    $"Integrations endpoint {typeof(TProd).Name} requer BaseUrl em Mode=Production.");

            return new InstrumentedDataProvider(
                inner,
                sp.GetRequiredService<ILogger<InstrumentedDataProvider>>());
        });
    }

    private static void RegisterWorldCheck(IServiceCollection services)
    {
        services.AddHttpClient<WorldCheckScreeningClient>((sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<IntegrationsOptions>>().Value;
            var endpoint = opts.WorldCheck;
            if (!string.IsNullOrWhiteSpace(endpoint.BaseUrl))
                client.BaseAddress = new Uri(endpoint.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(endpoint.TimeoutSeconds);
        });

        services.AddScoped<IWorldCheckScreeningClient>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<IntegrationsOptions>>().Value;
            return opts.WorldCheck.IsProduction
                ? sp.GetRequiredService<WorldCheckScreeningClient>()
                : sp.GetRequiredService<StubWorldCheckScreeningClient>();
        });

        services.AddScoped<StubWorldCheckScreeningClient>();
    }
}
