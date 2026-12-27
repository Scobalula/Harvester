using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Harvester.Desktop.ViewModels;
using Harvester.Desktop.Views;

namespace Harvester.Desktop;

/// <summary>
/// The desktop application.
/// </summary>
public sealed class App : Application
{
    /// <summary>
    /// Opens the window and waits for it to close.
    /// </summary>
    /// <returns>The exit code.</returns>
    public static int Run()
    {
        FreeConsole();
        return AppBuilder.Configure<App>().UseWin32().UseSkia().UseHarfBuzz().StartWithClassicDesktopLifetime([], ShutdownMode.OnMainWindowClose);
    }

    /// <inheritdoc/>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <inheritdoc/>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var main           = new MainViewModel();
            desktop.MainWindow = new MainWindow
            {
                DataContext = main
            };

            _ = main.CheckForUpdate();
        }

        base.OnFrameworkInitializationCompleted();
    }

    [DllImport("kernel32.dll")]
    private static extern bool FreeConsole();
}
