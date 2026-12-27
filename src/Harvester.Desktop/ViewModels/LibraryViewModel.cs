using Harvester.Stock;

namespace Harvester.Desktop.ViewModels;

/// <summary>
/// Finds the custom content that can be added to a pack.
/// </summary>
public sealed class LibraryViewModel : ObservableObject
{
    private const string SoundType = "soundalias";

    private static readonly ContentCategory[] AllCategories =
    [
        new ContentCategory("Everything", "\uE8A9", [], []),
        new ContentCategory("Packages", "\uE7B8", ["package"], []),
        new ContentCategory("Weapons", "\uE81D", ["weapon"], []),
        new ContentCategory("Models", "\uF158", ["xmodel"], []),
        new ContentCategory("Effects", "\uE945", ["fx"], []),
        new ContentCategory("Characters", "\uE77B", ["aitype", "character", "gibcharacterdef"], []),
        new ContentCategory("Vehicles", "\uE804", ["vehicle", "vehiclesounddef", "vehiclefxdef"], []),
        new ContentCategory("Camos", "\uE790", ["weaponcamo"], []),
        new ContentCategory("Animations", "\uE805", ["xanim"], []),
        new ContentCategory("Materials", "\uE81E", ["material"], []),
        new ContentCategory("Images", "\uE8B9", ["image"], []),
        new ContentCategory("Sounds", "\uE767", [SoundType], []),
        new ContentCategory("Other", "\uE712", [], [])
    ];

    private readonly CustomContent _content;
    private readonly PackViewModel _pack;
    private IReadOnlyList<ContentItem> _sounds = [];
    private ContentColumn _sortColumn;
    private bool _isDescending;

    /// <summary>
    /// Gets the categories that have content.
    /// </summary>
    public IReadOnlyList<ContentCategory> Categories
    {
        get;
        private set => Set(ref field, value);
    } = AllCategories;

    /// <summary>
    /// Gets or sets the category to show.
    /// </summary>
    public ContentCategory? SelectedCategory
    {
        get;
        set
        {
            Set(ref field, value);
            Filter();
        }
    } = AllCategories[0];

    /// <summary>
    /// Gets or sets the words names must contain.
    /// </summary>
    public string SearchText
    {
        get;
        set
        {
            Set(ref field, value);
            Filter();
        }
    } = string.Empty;

    /// <summary>
    /// Gets the content that matches the category and search.
    /// </summary>
    public IReadOnlyList<ContentItem> Items
    {
        get;
        private set => Set(ref field, value);
    } = [];

    /// <summary>
    /// Gets the heading of the name column.
    /// </summary>
    public string NameHeading => GetHeading("Name", ContentColumn.Name);

    /// <summary>
    /// Gets the heading of the type column.
    /// </summary>
    public string TypeHeading => GetHeading("Type", ContentColumn.Type);

    /// <summary>
    /// Gets whether the SDK is being searched.
    /// </summary>
    public bool IsLoading
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Gets what to show when there are no items, or null if there are.
    /// </summary>
    public string? Message
    {
        get;
        private set => Set(ref field, value);
    }

    /// <summary>
    /// Sets the SDK to search and the pack to add content to.
    /// </summary>
    /// <param name="sdk">The SDK installation directory.</param>
    /// <param name="catalogue">The catalogue of shipped content.</param>
    /// <param name="pack">The pack being made.</param>
    public LibraryViewModel(string sdk, StockCatalogue catalogue, PackViewModel pack)
    {
        _content = new CustomContent(sdk, catalogue);
        _pack    = pack;
        _pack.Items.CollectionChanged += (_, _) => SuggestSound();
    }

    /// <summary>
    /// Searches the SDK again.
    /// </summary>
    /// <returns>A task that ends when the content is shown.</returns>
    public async Task Refresh()
    {
        if (IsLoading)
        {
            return;
        }

        string? category = null;
        var added        = _pack.Items.ToDictionary(item => item.Line, StringComparer.OrdinalIgnoreCase);
        IsLoading        = true;
        Message          = null;
        try
        {
            var found  = await Task.Run(() => FindCategories(added));
            category   = SelectedCategory?.Name;
            Categories = found;
        }
        catch (Exception error)
        {
            Message = error.Message;
            return;
        }
        finally
        {
            IsLoading = false;
        }

        _sounds          = Categories.FirstOrDefault(found => found.Types.Contains(SoundType))?.Items ?? [];
        SelectedCategory = Categories.FirstOrDefault(found => found.Name == category, Categories[0]);
        SuggestSound();
        _pack.Refresh();
    }

    /// <summary>
    /// Adds an item to the pack, or removes it if it was added.
    /// </summary>
    /// <param name="item">The item to add or remove.</param>
    public void Toggle(ContentItem item)
    {
        _pack.Toggle(item);
    }

    /// <summary>
    /// Sorts by a column, or reverses the order if it is already sorted by it.
    /// </summary>
    /// <param name="column">The column to sort by.</param>
    public void Sort(ContentColumn column)
    {
        _isDescending = column == _sortColumn && !_isDescending;
        _sortColumn   = column;
        Notify(nameof(NameHeading));
        Notify(nameof(TypeHeading));
        Filter();
    }

    /// <summary>
    /// Adds the lines of a zone file to the pack.
    /// </summary>
    /// <param name="text">The lines, which may have comments.</param>
    public void AddLines(string text)
    {
        var known = Categories[0].Items.ToDictionary(item => item.Line, StringComparer.OrdinalIgnoreCase);
        foreach (string line in text.Split('\n').Select(line => line.Split("//")[0].Trim()).Where(line => line.Length > 0))
        {
            var item = known.GetValueOrDefault(line) ?? CreateItem(line);
            if (!_pack.Items.Any(added => added.Line.Equals(line, StringComparison.OrdinalIgnoreCase)))
            {
                _pack.Toggle(item);
            }
        }
    }

    private static ContentItem CreateItem(string line)
    {
        int comma = line.IndexOf(',');
        return comma < 0 ? new ContentItem(line, string.Empty, line) : new ContentItem(line, line[..comma], line[(comma + 1)..]);
    }

    private List<ContentCategory> FindCategories(Dictionary<string, ContentItem> added)
    {
        var packages = _content.FindPackages().Select(path => new ContentItem(path, "package", path)).ToList();
        var assets   = _content.Search(string.Empty).Select(asset => new ContentItem($"{asset}", asset.Type, asset.Name)).ToList();
        var sounds   = _content.FindSoundAliases().Select(path => new ContentItem($"{SoundType},{path}", SoundType, path)).ToList();
        var items    = packages.Concat(assets).Concat(sounds).Select(item => added.GetValueOrDefault(item.Line, item)).ToList();
        var types    = items.ToLookup(item => item.Type);

        var other      = types.Select(group => group.Key).Except(AllCategories.SelectMany(category => category.Types)).ToList();
        var categories = AllCategories[1..^1].Append(AllCategories[^1] with { Types = other });
        var found      = categories.Select(category => category with { Items = category.Types.SelectMany(type => types[type]).ToList() }).Where(category => category.Items.Count > 0);
        return [AllCategories[0] with { Items = items }, .. found];
    }

    private void Filter()
    {
        if (SelectedCategory == null)
        {
            return;
        }

        string[] words = SearchText.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Items   = Order(SelectedCategory.Items.Where(item => words.All(word => item.Name.Contains(word, StringComparison.OrdinalIgnoreCase)))).ToList();
        Message = Items.Count > 0 ? null : "No results";
    }

    private IEnumerable<ContentItem> Order(IEnumerable<ContentItem> items)
    {
        if (_sortColumn == ContentColumn.None)
        {
            return items;
        }

        Func<ContentItem, string> key = _sortColumn == ContentColumn.Name ? item => item.Name : item => item.Type;
        return _isDescending ? items.OrderByDescending(key, StringComparer.OrdinalIgnoreCase) : items.OrderBy(key, StringComparer.OrdinalIgnoreCase);
    }

    private string GetHeading(string title, ContentColumn column)
    {
        if (column != _sortColumn)
        {
            return title;
        }

        return _isDescending ? $"{title} \u2193" : $"{title} \u2191";
    }

    private void SuggestSound()
    {
        _pack.SuggestedSound = _sounds.FirstOrDefault(sound => !sound.IsInPack && Path.GetFileNameWithoutExtension(sound.Name).Equals(_pack.SuggestedName, StringComparison.OrdinalIgnoreCase));
    }
}
