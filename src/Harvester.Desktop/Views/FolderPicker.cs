using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Harvester.Desktop.Views;

internal static class FolderPicker
{
    public static async Task<string?> Choose(Visual owner, string title)
    {
        var folders = await TopLevel.GetTopLevel(owner)!.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = title });
        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }
}
