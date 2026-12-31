using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Ringly.Client;

namespace Ringly.Samples.Avalonia;

public partial class App : Application
{
    // The Asterisk that docker/ runs. Start the app with another address to use that instead:
    // dotnet run -- wss://calls.example.com/ws
    private const string LocalServer = "ws://localhost:8088/ws";

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (this.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var services = new ServiceCollection();
            services.AddLogging(logging => logging.AddConsole());

            // This is all the setup a phone needs.
            services.AddRinglyPhone(options => options.Server = desktop.Args?.FirstOrDefault() ?? LocalServer)
                .UseAvalonia();

            ServiceProvider provider = services.BuildServiceProvider();
            desktop.MainWindow = new MainWindow { DataContext = provider.GetRequiredService<IRinglyPhone>() };
            desktop.Exit += (_, _) => provider.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
