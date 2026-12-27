using Avalonia.Controls;
using Avalonia.Interactivity;
using Harvester.Desktop.ViewModels;

namespace Harvester.Desktop.Views;

/// <summary>
/// Shows the pack being made.
/// </summary>
public partial class PackView : UserControl
{
    private PackViewModel Pack => (PackViewModel)DataContext!;

    /// <summary>
    /// Creates the view.
    /// </summary>
    public PackView()
    {
        InitializeComponent();
        ContentToggle.Attach(AddedList, item => Pack.Toggle(item));
    }

    private void OnAddSounds(object? sender, RoutedEventArgs e)
    {
        Pack.Toggle(Pack.SuggestedSound!);
    }

    private async void OnChooseFolder(object? sender, RoutedEventArgs e)
    {
        Pack.Folder = await FolderPicker.Choose(this, "Choose where to put the pack") ?? Pack.Folder;
    }

    private async void OnOpenPack(object? sender, RoutedEventArgs e)
    {
        string? folder = await FolderPicker.Choose(this, "Choose the folder of an exported pack");
        if (folder != null)
        {
            Pack.Open(folder);
        }
    }
}
