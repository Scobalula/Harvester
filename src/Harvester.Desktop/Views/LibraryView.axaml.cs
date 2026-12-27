using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Harvester.Desktop.ViewModels;

namespace Harvester.Desktop.Views;

/// <summary>
/// Shows the custom content that can be added to a pack.
/// </summary>
public partial class LibraryView : UserControl
{
    private LibraryViewModel Library => (LibraryViewModel)DataContext!;

    /// <summary>
    /// Creates the view.
    /// </summary>
    public LibraryView()
    {
        InitializeComponent();
        ItemList.AddHandler(KeyDownEvent, OnItemKeyDown, RoutingStrategies.Tunnel);
    }

    /// <inheritdoc/>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        SearchBox.Focus();
    }

    private void OnItemTapped(object? sender, TappedEventArgs e)
    {
        if (e.Source is StyledElement { DataContext: ContentItem item })
        {
            Library.Toggle(item);
        }
    }

    private void OnItemKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.Space or Key.Enter && ItemList.SelectedItem is ContentItem item)
        {
            Library.Toggle(item);
            e.Handled = true;
        }
    }

    private void OnLinesOpened(object? sender, EventArgs e)
    {
        LinesBox.Focus();
    }

    private void OnAddLines(object? sender, RoutedEventArgs e)
    {
        Library.AddLines(LinesBox.Text ?? string.Empty);
        LinesBox.Clear();
        LinesButton.Flyout!.Hide();
    }

    private void OnAddSounds(object? sender, RoutedEventArgs e)
    {
        Library.Toggle(Library.SuggestedSound!);
    }
}
