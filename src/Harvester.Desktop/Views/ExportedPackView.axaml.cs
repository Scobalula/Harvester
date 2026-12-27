using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Harvester.Desktop.ViewModels;

namespace Harvester.Desktop.Views;

/// <summary>
/// Shows an exported pack and the details to build it with.
/// </summary>
public partial class ExportedPackView : UserControl
{
    /// <summary>
    /// Creates the view.
    /// </summary>
    public ExportedPackView()
    {
        InitializeComponent();
    }

    private void OnOpenFolder(object? sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo(((ExportedPackViewModel)DataContext!).Directory) { UseShellExecute = true });
    }

    private void OnBack(object? sender, RoutedEventArgs e)
    {
        GetPack().Edit();
    }

    private void OnNewPack(object? sender, RoutedEventArgs e)
    {
        GetPack().Clear();
    }

    private PackViewModel GetPack()
    {
        return (PackViewModel)this.FindAncestorOfType<PackView>()!.DataContext!;
    }
}
