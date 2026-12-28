namespace Harvester.Desktop.ViewModels;

/// <summary>
/// A pack folder, or a folder of separate packs, that can be built.
/// </summary>
public sealed class ExportedPackViewModel : ObservableObject
{
    private readonly IReadOnlyList<PackageBuilder> _builders;

    /// <summary>
    /// Gets the folder that was exported or opened.
    /// </summary>
    public string Directory { get; }

    /// <summary>
    /// Gets whether there is only one pack.
    /// </summary>
    public bool IsSingle => _builders.Count == 1;

    /// <summary>
    /// Gets what is missing from the pack or was left out.
    /// </summary>
    public IReadOnlyList<ReportRow> Issues { get; }

    /// <summary>
    /// Gets or sets the name of the package.
    /// </summary>
    public string Name
    {
        get;
        set
        {
            Set(ref field, value);
            Notify(nameof(CanBuild));
        }
    }

    /// <summary>
    /// Gets or sets the version of the package.
    /// </summary>
    public string Version { get; set; }

    /// <summary>
    /// Gets or sets who made the package.
    /// </summary>
    public string Author { get; set; }

    /// <summary>
    /// Gets or sets what the package contains.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the website of the package or its author.
    /// </summary>
    public string Website { get; set; }

    /// <summary>
    /// Gets or sets whether to build a zip instead of a 7z.
    /// </summary>
    public bool IsZip { get; set; }

    /// <summary>
    /// Gets the progress of the build.
    /// </summary>
    public ProgressViewModel Progress { get; } = new("Building");

    /// <summary>
    /// Gets whether the package is being built.
    /// </summary>
    public bool IsBuilding
    {
        get;
        private set
        {
            Set(ref field, value);
            Notify(nameof(CanBuild));
        }
    }

    /// <summary>
    /// Gets whether the package can be built.
    /// </summary>
    public bool CanBuild => !IsBuilding && !string.IsNullOrWhiteSpace(Name);

    /// <summary>
    /// Gets what was exported or built.
    /// </summary>
    public string Status
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets why the package could not be built.
    /// </summary>
    public string? Error
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Reads the details of a pack.
    /// </summary>
    /// <param name="directory">The pack folder, or a folder of separate packs.</param>
    /// <param name="status">What was exported, or that the pack was opened.</param>
    /// <param name="issues">What is missing from the pack or was left out.</param>
    public ExportedPackViewModel(string directory, string status, IReadOnlyList<ReportSection> issues)
    {
        _builders = PackageBuilder.Find(directory);
        Directory = Path.GetFullPath(directory);
        Status    = status;
        Issues    = ReportRow.Create(issues);

        var info    = ReadInfo(_builders[0]);
        Name        = info.Name;
        Version     = info.Version ?? string.Empty;
        Author      = info.Author ?? string.Empty;
        Description = info.Description ?? string.Empty;
        Website     = info.Website ?? string.Empty;
    }

    /// <summary>
    /// Saves the details and builds the package.
    /// </summary>
    /// <returns>A task that ends when the package is written.</returns>
    public async Task Build()
    {
        var packages = _builders.ToDictionary(builder => builder, CreateInfo);
        var format   = IsZip ? PackageFormat.Zip : PackageFormat.SevenZip;

        Error      = null;
        IsBuilding = true;
        try
        {
            Status = await Progress.Run((progress, cancellationToken) => WritePackages(packages, format, progress, cancellationToken));
        }
        catch (OperationCanceledException)
        {
            Error = "Build cancelled";
        }
        catch (Exception error)
        {
            Error = error.Message;
        }
        finally
        {
            IsBuilding = false;
        }
    }

    private static PackageInfo ReadInfo(PackageBuilder builder)
    {
        return File.Exists(builder.InfoPath) ? PackageInfo.Read(builder.InfoPath) : new PackageInfo { Name = Path.GetFileName(builder.PackDirectory), Version = "1.0" };
    }

    private PackageInfo CreateInfo(PackageBuilder builder)
    {
        var info = ReadInfo(builder) with
        {
            Version = GetText(Version),
            Author  = GetText(Author),
            Website = GetText(Website)
        };

        return IsSingle ? info with { Name = Name.Trim(), Description = GetText(Description) } : info;
    }

    private string WritePackages(Dictionary<PackageBuilder, PackageInfo> packages, PackageFormat format, IProgress<int> progress, CancellationToken cancellationToken)
    {
        for (int i = 0; i < _builders.Count; i++)
        {
            packages[_builders[i]].Write(_builders[i].InfoPath);
            _builders[i].Build(format, new PartialProgress(progress, i, _builders.Count), cancellationToken);
        }

        string built = IsSingle ? Path.GetFileName(_builders[0].GetOutputPath(format)) : $"{_builders.Count} packs";
        return $"Built {built}, {_builders.Sum(builder => new FileInfo(builder.GetOutputPath(format)).Length) / 1048576.0:N1} MB";
    }

    private static string? GetText(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
