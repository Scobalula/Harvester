using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Harvester.Desktop.ViewModels;

namespace Harvester.Desktop.Views;

internal static class ContentToggle
{
    public static void Attach(ListBox list, Action<ContentItem> toggle)
    {
        list.Tapped += (_, e) =>
        {
            if (e.Source is StyledElement { DataContext: ContentItem item })
            {
                toggle(item);
            }
        };

        list.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key is Key.Space or Key.Enter && list.SelectedItem is ContentItem item)
            {
                toggle(item);
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
    }
}
