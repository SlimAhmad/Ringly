using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using Ringly.Client.Blazor.Tests.Acceptance.Components;

namespace Ringly.Client.Blazor.Tests.Acceptance;

// A small Blazor app, and a browser with a pretend microphone and camera to open it in.
public sealed class BrowserFixture : IAsyncLifetime
{
    private WebApplication? application;
    private IPlaywright? playwright;
    private IBrowser? browser;

    public async Task InitializeAsync()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(BrowserFixture).Assembly.GetName().Name,
            ContentRootPath = AppContext.BaseDirectory,
            EnvironmentName = "Development"
        });

        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        builder.Services.AddRinglyPhone(options => options.Server = "ws://localhost:8088/ws");
        this.application = builder.Build();
        this.application.UseAntiforgery();
        this.application.MapStaticAssets();
        this.application.MapRazorComponents<App>().AddInteractiveServerRenderMode();
        await this.application.StartAsync();
        this.playwright = await Playwright.CreateAsync();

        this.browser = await this.playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Args =
            [
                "--use-fake-device-for-media-stream",
                "--use-fake-ui-for-media-stream",
                "--autoplay-policy=no-user-gesture-required"
            ]
        });
    }

    public async Task<PhonePage> OpenPhoneAsync(bool allowMicrophone = true)
    {
        IBrowserContext context = await this.browser!.NewContextAsync(new BrowserNewContextOptions
        {
            Permissions = ["microphone", "camera"]
        });

        IPage page = await context.NewPageAsync();
        await page.AddInitScriptAsync(PhonePage.WatchConnectionsScript);

        if (!allowMicrophone)
        {
            await page.AddInitScriptAsync(PhonePage.RefuseMicrophoneScript);
        }

        await page.GotoAsync(this.application!.Urls.First());

        return new PhonePage(context, page);
    }

    public async Task DisposeAsync()
    {
        if (this.browser is not null)
        {
            await this.browser.DisposeAsync();
        }

        this.playwright?.Dispose();

        if (this.application is not null)
        {
            await this.application.DisposeAsync();
        }
    }
}
