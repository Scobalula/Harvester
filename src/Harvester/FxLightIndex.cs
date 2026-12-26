using Harvester.Gdt;

namespace Harvester;

internal sealed class FxLightIndex(string sdk, string project)
{
    private Dictionary<string, FxLightSource>? _lights;

    public FxLightSource? Find(string name)
    {
        if (!char.IsAsciiDigit(name[^1]))
        {
            return null;
        }

        _lights ??= ReadLights();
        return _lights.GetValueOrDefault(name);
    }

    private Dictionary<string, FxLightSource> ReadLights()
    {
        var lights = new Dictionary<string, FxLightSource>(StringComparer.OrdinalIgnoreCase);
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string root in new[] { Path.Combine(project, "fx"), Path.Combine(sdk, "share", "raw", "fx") })
        {
            if (!Directory.Exists(root))
            {
                continue;
            }

            foreach (string path in Directory.EnumerateFiles(root, "*.efx", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase))
            {
                if (!paths.Add(Path.GetRelativePath(root, path)))
                {
                    continue;
                }

                string text = FileDependencies.ReadText(path);
                if (!text.Contains("dynamicLight2", StringComparison.Ordinal))
                {
                    continue;
                }

                var tokens = new SourceTokens(text, "{};");
                while (tokens.MoveNext())
                {
                    if (tokens.Is("dynamicLight2"))
                    {
                        foreach (var block in FxLightBlocks.Read(tokens, path))
                        {
                            lights.TryAdd(block.GetAssetName(), new FxLightSource(path, block.Cookie));
                        }
                    }
                }
            }
        }

        return lights;
    }
}
