using Harvester.Stock;

namespace Harvester.Desktop.ViewModels;

/// <summary>
/// The state of the main window.
/// </summary>
public sealed class MainViewModel : ObservableObject
{
    /// <summary>
    /// Gets the SDK in use, or null until one is chosen.
    /// </summary>
    public string? Sdk
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets the custom content of the SDK.
    /// </summary>
    public LibraryViewModel? Library
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets the pack being made.
    /// </summary>
    public PackViewModel? Pack
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets why the chosen directory cannot be used.
    /// </summary>
    public string? Error
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets the newer release, or null if there is none.
    /// </summary>
    public AppRelease? Update
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Opens the SDK set by the Mod Tools if there is one.
    /// </summary>
    public MainViewModel()
    {
        if (SdkDirectory.IsValid(SdkDirectory.Default))
        {
            Open(SdkDirectory.Default!);
        }
    }

    /// <summary>
    /// Switches to another SDK.
    /// </summary>
    /// <param name="directory">The Black Ops III directory.</param>
    public void Open(string directory)
    {
        if (!SdkDirectory.IsValid(directory))
        {
            Error = $"{directory} does not have the Mod Tools in it.";
            return;
        }

        string sdk    = SdkDirectory.Find(directory);
        var catalogue = new StockCatalogue(sdk);

        Error   = null;
        Sdk     = sdk;
        Pack    = new PackViewModel(sdk, catalogue);
        Library = new LibraryViewModel(sdk, catalogue, Pack);
        _ = Library.Refresh();
    }

    /// <summary>
    /// Looks for a newer release.
    /// </summary>
    /// <returns>A task that ends when the check is done.</returns>
    public async Task CheckForUpdate()
    {
        Update = await AppRelease.FindNewer();
    }
}
