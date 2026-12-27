using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Harvester.Desktop.ViewModels;

namespace Harvester.Desktop.Views;

/// <summary>
/// The main window.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// Creates the window.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OnChooseSdk(object? sender, RoutedEventArgs e)
    {
        string? folder = await FolderPicker.Choose(this, "Choose the Black Ops III folder");
        if (folder != null)
        {
            ((MainViewModel)DataContext!).Open(folder);
        }
    }

    private void OnUpdate(object? sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo(((MainViewModel)DataContext!).Update!.Url) { UseShellExecute = true });
    }

    private void OnMinimize(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void OnMaximize(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void OnClose(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
