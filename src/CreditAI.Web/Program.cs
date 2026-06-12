using ApexCharts;
using CreditAI.Application;
using CreditAI.Infrastructure;
using CreditAI.Infrastructure.Persistence;
using CreditAI.Web.Authentication;
using CreditAI.Web.Services;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor()
    .AddHubOptions(options => options.MaximumReceiveMessageSize = 10 * 1024 * 1024);
builder.Services.AddCreditAiWebAuthentication(builder.Configuration);
builder.Services.AddMudServices();
builder.Services.AddApexCharts();
builder.Services.AddCreditAiApplication();
builder.Services.AddCreditAiInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ApiAccessTokenHandler>();
var apiClientBuilder = builder.Services.AddHttpClient<CreditAiApiClient>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "https://localhost:7257";
    client.BaseAddress = new Uri(baseUrl);
});
if (builder.Environment.IsDevelopment())
{
    apiClientBuilder.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });
}
apiClientBuilder.AddHttpMessageHandler<ApiAccessTokenHandler>();

var app = builder.Build();

var authOptions = app.Configuration.GetSection(WebAuthenticationOptions.SectionName).Get<WebAuthenticationOptions>()
    ?? new WebAuthenticationOptions();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();
app.Use(async (context, next) =>
{
    var ancestors = app.Configuration.GetSection("FinSight:EmbedAncestors").Get<string[]>();
    if (ancestors is { Length: > 0 })
        context.Response.Headers.ContentSecurityPolicy = $"frame-ancestors 'self' {string.Join(' ', ancestors)}";
    await next();
});
app.UseAuthentication();
app.UseAuthorization();

app.MapCreditAiAccountEndpoints();

if (!authOptions.IsEntraMode && !app.Environment.IsEnvironment("Testing"))
    await IdentityAuthenticationExtensions.SeedCreditAiIdentityAsync(app.Services, app.Configuration, app.Environment);

app.MapBlazorHub();
app.MapRazorPages();
app.MapFallbackToPage("/_Host");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CreditAiDbContext>();
    db.Database.Migrate();
}

app.Run();

public partial class Program { }
