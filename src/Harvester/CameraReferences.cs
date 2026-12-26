using System.Globalization;
using System.Text.Json;
using Harvester.Gdt;

namespace Harvester;

internal sealed class CameraReferences(string sdk)
{
    private static readonly string[] NoteGroups = ["customnote", "startupnote", "shutdownnote"];

    public IReadOnlyList<AssetReference> Read(Asset owner, GdtEntry entry, List<SourceFile> files)
    {
        string filename = entry.Text("filename").Replace('\\', '/').TrimStart('/');
        if (filename.Length == 0)
        {
            return [];
        }

        string path = Path.GetFullPath(filename, Path.Combine(sdk, "xanim_export"));
        if (!File.Exists(path))
        {
            files.Add(new SourceFile(owner, path, true));
            return [];
        }

        int frameCount = ReadFrameCount(path);
        files.Add(new SourceFile(owner, path, false));
        if (frameCount <= 0)
        {
            return [];
        }

        var references = new List<AssetReference>();
        foreach (string group in NoteGroups)
        {
            bool custom = group == "customnote";
            int count = custom ? 50 : 10;
            int emptySlots = 0;
            for (int i = 0; i < count; i++)
            {
                string prefix = $"{group}{i}";
                string parameterField = prefix + "actionparam1";
                string parameter = entry.Text(parameterField);
                if (parameter.Length == 0)
                {
                    if (++emptySlots == 3)
                    {
                        break;
                    }

                    continue;
                }

                if (parameter.Equals("None", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (custom)
                {
                    string? frameText = Convert.ToString(entry.Fields.GetValueOrDefault(prefix + "frame"), CultureInfo.InvariantCulture);
                    if (string.IsNullOrEmpty(frameText))
                    {
                        continue;
                    }

                    int frame = GdtField.ReadIntegerPrefix(frameText);
                    if (frame < 0 || frame >= frameCount)
                    {
                        continue;
                    }
                }

                emptySlots = 0;
                if (entry.Text(prefix + "action").Contains("fx", StringComparison.OrdinalIgnoreCase))
                {
                    string effect = parameter[..Math.Min(parameter.Length, 511)];
                    if (effect.Contains(".efx", StringComparison.OrdinalIgnoreCase))
                    {
                        effect = effect[..^4];
                    }

                    if (!string.IsNullOrWhiteSpace(effect))
                    {
                        references.Add(new AssetReference(entry.Id, parameterField, Asset.FromEffectName(effect)) { IsOptional = true });
                    }
                }
            }
        }

        return references;
    }

    private static int ReadFrameCount(string path)
    {
        var reader = new Utf8JsonReader(File.ReadAllBytes(path));
        try
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var camera = document.RootElement;
            if (camera.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
            {
                throw new InvalidDataException($"Expected an XCam JSON object or array in '{path}'.");
            }

            if (camera.ValueKind != JsonValueKind.Object || !camera.TryGetProperty("numframes", out var value))
            {
                return 0;
            }

            return value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out long frames) ? unchecked((int)frames) : 0;
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Invalid XCam export '{path}'. {error.Message}", error);
        }
    }
}
