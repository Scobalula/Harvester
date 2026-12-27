using System.Collections.ObjectModel;
using Harvester.Stock;

namespace Harvester.Desktop.ViewModels;

/// <summary>
/// The pack being made.
/// </summary>
public sealed class PackViewModel : ObservableObject
{
    private const int ResolveDelay = 250;

    private readonly string _sdk;
    private readonly StockCatalogue _catalogue;
    private string _summary = Describe(0, 0);
    private int _version;

    /// <summary>
    /// Gets the content that was added.
    /// </summary>
    public ObservableCollection<ContentItem> Items { get; } = [];

    /// <summary>
    /// Gets whether nothing was added.
    /// </summary>
    public bool IsEmpty => Items.Count == 0;

    /// <summary>
    /// Gets the name to use when none was entered.
    /// </summary>
    public string SuggestedName => Items.Select(item => Path.GetFileNameWithoutExtension(item.Name)).FirstOrDefault(name => name.Length > 0, "pack");

    /// <summary>
    /// Gets the name of the new directory.
    /// </summary>
    public string TargetName => Path.GetFileName(Target);

    /// <summary>
    /// Gets or sets the entered name.
    /// </summary>
    public string Name
    {
        get;
        set
        {
            Set(ref field, value);
            Notify(nameof(TargetName));
        }
    } = string.Empty;

    /// <summary>
    /// Gets or sets the folder to put the pack in.
    /// </summary>
    public string Folder
    {
        get;
        set
        {
            Set(ref field, value);
            Notify(nameof(TargetName));
            Notify(nameof(CanExport));
        }
    } = AppContext.BaseDirectory;

    /// <summary>
    /// Gets or sets whether to export each item to its own pack, with what they share in another pack.
    /// </summary>
    public bool IsSeparate
    {
        get;
        set => Set(ref field, value);
    }

    /// <summary>
    /// Gets the new directory the pack is exported to.
    /// </summary>
    public string Target
    {
        get
        {
            string name      = Name.Trim().Length > 0 ? Name.Trim() : SuggestedName;
            string directory = Path.Combine(Folder, name);
            for (int i = 2; Directory.Exists(directory); i++)
            {
                directory = Path.Combine(Folder, $"{name}_{i}");
            }

            return directory;
        }
    }

    /// <summary>
    /// Gets the custom definitions and files the content uses.
    /// </summary>
    public IReadOnlyList<ReportRow> Contents
    {
        get;
        private set => Set(ref field, value);
    } = [];

    /// <summary>
    /// Gets what is missing or could not be read.
    /// </summary>
    public IReadOnlyList<ReportRow> Issues
    {
        get;
        private set => Set(ref field, value);
    } = [];

    /// <summary>
    /// Gets sounds named after the pack that are not in it.
    /// </summary>
    public ContentItem? SuggestedSound
    {
        get;
        internal set => Set(ref field, value);
    }

    /// <summary>
    /// Gets how many definitions and files are in the pack.
    /// </summary>
    public int ContentCount
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets how many issues were found.
    /// </summary>
    public int IssueCount
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets why the pack could not be read or exported.
    /// </summary>
    public string? Error
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets whether the content is being read.
    /// </summary>
    public bool IsResolving
    {
        get;
        private set
        {
            Set(ref field, value);
            Notify(nameof(IsBusy));
            Notify(nameof(CanExport));
            Notify(nameof(Status));
        }
    }

    /// <summary>
    /// Gets the progress of the export.
    /// </summary>
    public ProgressViewModel Progress { get; } = new("Exporting");

    /// <summary>
    /// Gets whether the pack is being exported.
    /// </summary>
    public bool IsExporting
    {
        get;
        private set
        {
            Set(ref field, value);
            Notify(nameof(IsBusy));
            Notify(nameof(CanExport));
            Notify(nameof(IsEditable));
        }
    }

    /// <summary>
    /// Gets whether the content is being read or exported.
    /// </summary>
    public bool IsBusy => IsResolving || IsExporting;

    /// <summary>
    /// Gets what is happening, or how much is in the pack.
    /// </summary>
    public string Status => IsResolving ? "Reading..." : _summary;

    /// <summary>
    /// Gets whether there is something to export.
    /// </summary>
    public bool CanExport => !IsBusy && ContentCount > 0 && !string.IsNullOrWhiteSpace(Folder);

    /// <summary>
    /// Gets the pack that was exported or opened, or null while making one.
    /// </summary>
    public ExportedPackViewModel? Exported
    {
        get;
        private set
        {
            Set(ref field, value);
            Notify(nameof(IsEditable));
        }
    }

    /// <summary>
    /// Gets whether content can be added or removed.
    /// </summary>
    public bool IsEditable => Exported == null && !IsExporting;

    /// <summary>
    /// Starts an empty pack.
    /// </summary>
    /// <param name="sdk">The SDK installation directory.</param>
    /// <param name="catalogue">The catalogue of shipped content.</param>
    public PackViewModel(string sdk, StockCatalogue catalogue)
    {
        _sdk       = sdk;
        _catalogue = catalogue;
    }

    /// <summary>
    /// Adds an item, or removes it if it was added.
    /// </summary>
    /// <param name="item">The item to add or remove.</param>
    public void Toggle(ContentItem item)
    {
        if (!IsEditable)
        {
            return;
        }

        item.IsInPack = !item.IsInPack;
        if (item.IsInPack)
        {
            Items.Add(item);
        }
        else
        {
            Items.Remove(item);
        }

        Refresh();
    }

    /// <summary>
    /// Starts another pack.
    /// </summary>
    public void Clear()
    {
        foreach (var item in Items)
        {
            item.IsInPack = false;
        }

        Items.Clear();
        Name     = string.Empty;
        Exported = null;
        Refresh();
    }

    /// <summary>
    /// Returns to the content of the exported pack.
    /// </summary>
    public void Edit()
    {
        Exported = null;
        Notify(nameof(TargetName));
    }

    /// <summary>
    /// Opens a pack that was exported before.
    /// </summary>
    /// <param name="directory">The pack folder.</param>
    public void Open(string directory)
    {
        try
        {
            Exported = new ExportedPackViewModel(directory, "Ready to build", []);
            Error    = null;
        }
        catch (Exception error)
        {
            Error = error.Message;
        }
    }

    /// <summary>
    /// Finds everything the content uses again.
    /// </summary>
    public async void Refresh()
    {
        int version = ++_version;
        Notify(nameof(IsEmpty));
        Notify(nameof(SuggestedName));
        Notify(nameof(TargetName));
        Error = null;
        if (IsEmpty)
        {
            Show(null);
            IsResolving = false;
            return;
        }

        IsResolving = true;
        await Task.Delay(ResolveDelay);
        if (version != _version)
        {
            return;
        }

        ResolutionReport? report = null;
        string? message          = null;
        string[] lines           = GetLines();
        try
        {
            report = await Task.Run(() => Resolve(lines));
        }
        catch (Exception error)
        {
            message = error.Message;
        }

        if (version == _version)
        {
            Show(report);
            Error       = message;
            IsResolving = false;
        }
    }

    /// <summary>
    /// Exports the pack to its directory.
    /// </summary>
    /// <returns>A task that ends when the pack is written.</returns>
    public async Task Export()
    {
        if (Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            Error = $"'{Name}' cannot be used as a folder name.";
            return;
        }

        string[] lines   = GetLines();
        string directory = Target;
        bool isSeparate  = IsSeparate;
        Error            = null;
        IsExporting      = true;
        try
        {
            Exported = await Progress.Run((progress, cancellationToken) => WritePacks(lines, directory, isSeparate, progress, cancellationToken));
        }
        catch (OperationCanceledException)
        {
            Error = "Export cancelled";
        }
        catch (Exception error)
        {
            Error = error.Message;
        }
        finally
        {
            IsExporting = false;
        }
    }

    private string[] GetLines()
    {
        return Items.Select(item => item.Line).ToArray();
    }

    private ResolutionReport Resolve(string[] lines)
    {
        var requests = new AssetRequests(_sdk, _sdk).Read(lines, AssetRequests.PackageClass);
        return new ResolutionReport(_sdk, _catalogue, new AssetResolver(_sdk, _sdk, "all").Resolve(requests));
    }

    private Dictionary<string, Resolution> ResolveSeparately(string[] lines, CancellationToken cancellationToken)
    {
        var resolutions = new Dictionary<string, Resolution>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, assets) in AssetRequests.Separate(lines))
        {
            cancellationToken.ThrowIfCancellationRequested();
            resolutions.Add(name, Resolve([.. assets]).Resolution);
        }

        return resolutions;
    }

    private ExportedPackViewModel WritePacks(string[] lines, string directory, bool isSeparate, IProgress<int> progress, CancellationToken cancellationToken)
    {
        var report = Resolve(lines);
        var packs  = WriteFiles(directory, exporter => isSeparate ? exporter.ExportSeparately(ResolveSeparately(lines, cancellationToken), directory, progress, cancellationToken) : [exporter.Export(report.Resolution, directory, progress, cancellationToken)]);

        string text = Describe(packs.Sum(pack => pack.Definitions.Count), packs.Sum(pack => pack.Files.Count));
        return new ExportedPackViewModel(directory, isSeparate ? $"Exported {packs.Count} packs, {text}" : $"Exported {text}", [.. report.Issues, .. report.GetExportIssues(packs)]);
    }

    private IReadOnlyList<ExportResult> WriteFiles(string directory, Func<PackExporter, IReadOnlyList<ExportResult>> export)
    {
        try
        {
            return export(new PackExporter(_sdk, _catalogue));
        }
        catch (OperationCanceledException) when (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
            throw;
        }
    }

    private void Show(ResolutionReport? report)
    {
        int definitions = report?.Definitions.Count ?? 0;
        int files       = report?.Files.Count ?? 0;
        Contents        = report == null ? [] : ReportRow.Create([new ReportSection("Definitions", false, report.Definitions), new ReportSection("Files", false, report.Files)]);
        Issues          = report == null ? [] : ReportRow.Create(report.Issues);
        IssueCount      = report?.Issues.Sum(section => section.Lines.Count) ?? 0;
        ContentCount    = definitions + files;
        _summary        = Describe(definitions, files);
    }

    private static string Describe(int definitions, int files)
    {
        return $"{definitions:N0} definitions, {files:N0} files";
    }
}
