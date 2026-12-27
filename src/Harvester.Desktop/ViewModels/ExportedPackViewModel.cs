namespace Harvester.Desktop.ViewModels;

/// <summary>
/// A pack folder that can be built into one file.
/// </summary>
public sealed class ExportedPackViewModel : ObservableObject
{
    private readonly PackageBuilder _builder;

    /// <summary>
    /// Gets the name of the pack folder.
    /// </summary>
    public string Title => Path.GetFileName(_builder.PackDirectory);

    /// <summary>
    /// Gets the pack folder.
    /// </summary>
    public string Directory => _builder.PackDirectory;

    /// <summary>
    /// Gets how much was exported, or an empty string if the pack was opened.
    /// </summary>
    public string Summary { get; }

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
    /// Gets what is happening, or the name and size of the built package.
    /// </summary>
    public string Status
    {
        get;
        private set => Set(ref field, value);
    } = string.Empty;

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
    /// <param name="builder">The builder of the pack.</param>
    /// <param name="summary">How much was exported.</param>
    /// <param name="issues">What is missing from the pack or was left out.</param>
    public ExportedPackViewModel(PackageBuilder builder, string summary, IReadOnlyList<ReportSection> issues)
    {
        _builder = builder;
        Summary  = summary;
        Issues   = ReportRow.Create(issues);

        var info    = File.Exists(builder.InfoPath) ? PackageInfo.Read(builder.InfoPath) : new PackageInfo { Name = Title, Version = "1.0" };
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
        var info = new PackageInfo
        {
            Name        = Name.Trim(),
            Version     = GetText(Version),
            Author      = GetText(Author),
            Description = GetText(Description),
            Website     = GetText(Website)
        };

        Error      = null;
        Status     = "Building, this can take a few minutes...";
        IsBuilding = true;
        try
        {
            Status = await Task.Run(() => WritePackage(info));
        }
        catch (Exception error)
        {
            Error  = error.Message;
            Status = string.Empty;
        }
        finally
        {
            IsBuilding = false;
        }
    }

    private string WritePackage(PackageInfo info)
    {
        info.Write(_builder.InfoPath);
        _builder.Build();
        return $"Built {Path.GetFileName(_builder.OutputPath)}, {new FileInfo(_builder.OutputPath).Length / 1048576.0:N1} MB";
    }

    private static string? GetText(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
