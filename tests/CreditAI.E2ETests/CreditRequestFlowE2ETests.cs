using CreditAI.E2ETests.Infrastructure;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace CreditAI.E2ETests;

[Collection("E2E")]
[Trait("Category", "E2E")]
public sealed class CreditRequestFlowE2ETests
{
    private readonly E2EServerFixture _servers;

    public CreditRequestFlowE2ETests(E2EServerFixture servers) => _servers = servers;

    [SkippableFact]
    public async Task Login_ShouldOpenDashboard()
    {
        Skip.IfNot(_servers.IsAvailable, "Docker is required for E2E server hosting.");

        await using var browser = await CreateBrowserAsync();
        var page = await NewAuthenticatedPageAsync(browser);

        await page.GotoAsync($"{_servers.WebBaseUrl}/");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Executive Credit Dashboard" })).ToBeVisibleAsync();
    }

    [SkippableFact]
    public async Task SubmitCreditRequest_WithHumanReview_ShouldAllowApproval()
    {
        Skip.IfNot(_servers.IsAvailable, "Docker is required for E2E server hosting.");

        var purpose = $"E2E-{Guid.NewGuid():N}"[..20];

        await using var browser = await CreateBrowserAsync();
        var page = await NewAuthenticatedPageAsync(browser);

        await page.GotoAsync($"{_servers.WebBaseUrl}/requests");
        await page.GetByLabel("Finalidade").FillAsync(purpose);
        await page.GetByRole(AriaRole.Checkbox, new() { Name = "Enviar para revisão humana" }).CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Submeter pedido" }).ClickAsync();

        await Expect(page.Locator(".alert-success")).ToContainTextAsync("revisão humana", new() { Timeout = 15000 });

        await page.GetByRole(AriaRole.Link, new() { Name = "Revisão humana" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Fila de revisão significativa" })).ToBeVisibleAsync();

        var approveButton = page.GetByRole(AriaRole.Button, new() { Name = "Aprovar" }).First;
        await Expect(approveButton).ToBeVisibleAsync(new() { Timeout = 15000 });
        await approveButton.ClickAsync();

        await Expect(page.Locator(".alert-info")).ToContainTextAsync("Decisão registada", new() { Timeout = 15000 });
        await Expect(page.Locator(".alert-info")).ToContainTextAsync("APPROVED");
    }

    private static async Task<IBrowser> CreateBrowserAsync()
    {
        var playwright = await Playwright.CreateAsync();
        return await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
    }

    private async Task<IPage> NewAuthenticatedPageAsync(IBrowser browser)
    {
        var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync($"{_servers.WebBaseUrl}/Identity/Account/Login");
        await page.GetByLabel("Email").FillAsync("admin@creditai.local");
        await page.GetByLabel("Password").FillAsync("ChangeMe@1234");
        await page.GetByRole(AriaRole.Button, new() { Name = "Entrar na plataforma" }).ClickAsync();
        await page.WaitForURLAsync(url => !url.Contains("/Identity/Account/Login", StringComparison.OrdinalIgnoreCase));
        return page;
    }
}
