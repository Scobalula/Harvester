using Harvester.Gdt;

namespace Harvester.Definitions;

internal sealed class AnimationDefinition(FieldTargets targets, SourcePaths paths) : Definition(targets)
{
    private static readonly OrderedDictionary<string, int> NoteGroups = new()
    {
        ["customnote"]         = 50,
        ["startupnote"]        = 10,
        ["shutdownnote"]       = 10,
        ["fx_customnote"]      = 20,
        ["fx_startupnote"]     = 10,
        ["fx_shutdownnote"]    = 10,
        ["sound_customnote"]   = 20,
        ["sound_startupnote"]  = 10,
        ["sound_shutdownnote"] = 10
    };

    private static readonly Dictionary<string, string> MultiplayerModels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mp_torso"]    = "torso",
        ["mp_legs"]     = "legs",
        ["mp_fullbody"] = "fullbody"
    };

    private readonly Dictionary<string, IReadOnlyList<AnimationKey>?> _exports = new(StringComparer.OrdinalIgnoreCase);

    public override DefinitionContents Read(Asset owner, GdtEntry entry)
    {
        var contents = base.Read(owner, entry);
        string model = entry.Text("model");
        if (MultiplayerModels.TryGetValue(entry.Text("type"), out string? multiplayerModel))
        {
            contents.Files.Add(new SourceFile(owner, paths.FindSdk("source_data/multiplayerstabilizers.csv"), false));
            if (model.Length == 0)
            {
                model = $"anim_dependancies/character_models/mp/{multiplayerModel}.XMODEL_BIN";
            }
        }

        if (model.Length > 0)
        {
            string path = paths.FindModelExport(model);
            contents.Files.Add(new SourceFile(owner, path, false));
        }

        if (entry.Text("filename") is { Length: > 0 } filename)
        {
            string path = paths.FindAnimationExport(filename);
            var keys = File.Exists(path) ? ReadExport(path) : null;
            contents.Files.Add(new SourceFile(owner, path, keys == null));
            if (keys != null)
            {
                AddReferences(path, keys, contents.FileReferences);
            }

            string sidecar = path + ".NT_EXPORT";
            if (File.Exists(sidecar))
            {
                AddReferences(sidecar, AnimationExport.ReadSidecar(sidecar), contents.FileReferences);
                contents.Files.Add(new SourceFile(owner, sidecar, false));
            }
            else if (entry.Number("useNtExportFile") != 0)
            {
                contents.Files.Add(new SourceFile(owner, sidecar, true));
            }
        }

        contents.Files.Add(new SourceFile(owner, paths.FindSdk("source_data/modelmatch.csv"), false));
        contents.References.AddRange(ReadGdtNotes(entry));
        return contents;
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
        foreach ((string group, int count) in NoteGroups)
        {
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
