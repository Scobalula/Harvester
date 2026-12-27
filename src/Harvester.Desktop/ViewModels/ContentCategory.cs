namespace Harvester.Desktop.ViewModels;

/// <summary>
/// Content shown together in the sidebar.
/// </summary>
/// <param name="Name">The name of the category.</param>
/// <param name="Icon">The icon font character.</param>
/// <param name="Types">The asset types in the category.</param>
/// <param name="Items">The content in the category.</param>
public sealed record ContentCategory(string Name, string Icon, IReadOnlyList<string> Types, IReadOnlyList<ContentItem> Items);
