using Avalonia.Controls;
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
        ContentToggle.Attach(ItemList, item => Library.Toggle(item));
    }

    /// <inheritdoc/>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        SearchBox.Focus();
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
}
