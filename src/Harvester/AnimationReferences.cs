using Harvester.Gdt;

namespace Harvester;

internal sealed class AnimationReferences(string sdk)
{
    private static readonly string[] NoteGroups = ["customnote", "startupnote", "shutdownnote", "fx_customnote", "fx_startupnote", "fx_shutdownnote", "sound_customnote", "sound_startupnote", "sound_shutdownnote"];

    private readonly Dictionary<string, IReadOnlyList<AnimationKey>?> _exports = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<AssetReference> Read(Asset owner, GdtEntry entry, List<SourceFile> files, List<FileReference> fileReferences)
    {
        string type = entry.Text("type").ToLowerInvariant();
        string model = entry.Text("model");
        string? multiplayerModel = type switch
        {
            "mp_torso" => "torso",
            "mp_legs" => "legs",
            "mp_fullbody" => "fullbody",
            _ => null
        };
        if (multiplayerModel != null)
        {
            files.Add(new SourceFile(owner, Path.Combine(sdk, "source_data", "multiplayerstabilizers.csv"), false));
            if (model.Length == 0)
            {
                model = $"anim_dependancies/character_models/mp/{multiplayerModel}.XMODEL_BIN";
            }
        }

        if (model.Length > 0)
        {
            string path = Path.GetFullPath(model, Path.Combine(sdk, "model_export"));
            files.Add(new SourceFile(owner, path, false));
        }

        if (entry.Text("filename") is { Length: > 0 } filename)
        {
            string path = Path.GetFullPath(filename, Path.Combine(sdk, "xanim_export"));
            var keys = File.Exists(path) ? ReadExport(path) : null;
            files.Add(new SourceFile(owner, path, keys == null));
            if (keys != null)
            {
                AddReferences(path, keys, fileReferences);
            }

            string sidecar = path + ".NT_EXPORT";
            if (File.Exists(sidecar))
            {
                AddReferences(sidecar, AnimationExport.ReadSidecar(sidecar), fileReferences);
                files.Add(new SourceFile(owner, sidecar, false));
            }
            else if (entry.Number("useNtExportFile") != 0)
            {
                files.Add(new SourceFile(owner, sidecar, true));
            }
        }

        files.Add(new SourceFile(owner, Path.Combine(sdk, "source_data", "modelmatch.csv"), false));
        return ReadGdtNotes(entry);
    }

    private IReadOnlyList<AnimationKey>? ReadExport(string path)
    {
        if (!_exports.TryGetValue(path, out var keys))
        {
            try
            {
                keys = AnimationExport.Read(path);
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException($"Cannot read XAnim export '{path}'. {error.Message}", error);
            }

            _exports.Add(path, keys);
        }

        return keys;
    }

    private static void AddReferences(string path, IReadOnlyList<AnimationKey> keys, List<FileReference> references)
    {
        foreach (var key in keys)
        {
            ReadNote(key.Name.Trim(), out string action, out string parameter);
            if (ReadTarget(action, parameter) is { } target)
            {
                references.Add(new FileReference(path, $"notetrack frame {key.Frame}", target, true));
            }
        }
    }

    private static IReadOnlyList<AssetReference> ReadGdtNotes(GdtEntry entry)
    {
        var references = new List<AssetReference>();
        foreach (string group in NoteGroups)
        {
            int count = group switch
            {
                "customnote" => 50,
                "fx_customnote" or "sound_customnote" => 20,
                _ => 10
            };
            for (int i = 0; i < count; i++)
            {
                string prefix = $"{group}{i}";
                string action = entry.Text(prefix + "action");
                if (action.Length == 0)
                {
                    break;
                }

                string field = prefix + "actionparam1";
                if (ReadTarget(action, entry.Text(field)) is { } target)
                {
                    references.Add(new AssetReference(entry.Id, field, target) { IsOptional = true });
                }
            }
        }

        return references;
    }

    private static void ReadNote(string text, out string action, out string parameter)
    {
        action = "self notify";
        parameter = text;
        if (text.StartsWith("vox#", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (text.StartsWith("sndnt#", StringComparison.OrdinalIgnoreCase))
        {
            parameter = text[6..];
            return;
        }

        if (text.StartsWith("rmbnt#", StringComparison.OrdinalIgnoreCase))
        {
            action = "rumble";
            parameter = text[6..];
            return;
        }

        if (text.Contains("footstep", StringComparison.OrdinalIgnoreCase) || text.Contains("dogstep", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        int separator = text.IndexOf('#');
        if (separator >= 0)
        {
            action = text[..Math.Min(separator, 127)];
            string remainder = text[(separator + 1)..];
            int end = remainder.IndexOf('#');
            parameter = remainder[..Math.Min(end < 0 ? remainder.Length : end, 127)];
        }
    }

    private static Asset? ReadTarget(string action, string parameter)
    {
        if (string.IsNullOrWhiteSpace(parameter))
        {
            return null;
        }

        bool effect = action.Contains("fx", StringComparison.OrdinalIgnoreCase);
        if (action.Contains("model", StringComparison.OrdinalIgnoreCase) && !effect)
        {
            return new Asset("xmodel", parameter);
        }

        if (action.Contains("impact fx", StringComparison.OrdinalIgnoreCase))
        {
            return new Asset("entityfximpacts", parameter);
        }

        if (action.Contains("tagfx set", StringComparison.OrdinalIgnoreCase))
        {
            return new Asset("tagfx", parameter);
        }

        if (effect)
        {
            return new Asset("fx", parameter);
        }

        if (action.Contains("light", StringComparison.OrdinalIgnoreCase))
        {
            return new Asset("lightdescription", parameter);
        }

        return action.Contains("rumble", StringComparison.OrdinalIgnoreCase) ? new Asset("rumble", parameter) : null;
    }
}
