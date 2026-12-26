using System.Globalization;
using Harvester.Gdt;

namespace Harvester;

internal sealed class AnimationReferences(string sdk)
{
    private static readonly string[] NoteGroups = ["customnote", "startupnote", "shutdownnote", "fx_customnote", "fx_startupnote", "fx_shutdownnote", "sound_customnote", "sound_startupnote", "sound_shutdownnote"];

    private readonly Dictionary<string, AnimationExport?> _exports = new(StringComparer.OrdinalIgnoreCase);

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

        var anchors = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        bool additive = type == "additive";
        bool complete = false;
        int? frameCount = null;
        if (entry.Text("filename") is { Length: > 0 } filename)
        {
            string path = Path.GetFullPath(filename, Path.Combine(sdk, "xanim_export"));
            var export = File.Exists(path) ? GetExport(path) : null;
            files.Add(new SourceFile(owner, path, export == null));
            if (export != null)
            {
                frameCount = export.FrameCount;
                ReadKeys(path, export, export.Keys, anchors, additive, fileReferences);
                complete = true;
            }

            string sidecar = path + ".NT_EXPORT";
            bool hasSidecar = File.Exists(sidecar);
            if (hasSidecar || entry.Number("useNtExportFile") != 0)
            {
                if (hasSidecar && export != null)
                {
                    ReadKeys(sidecar, export, AnimationExport.ReadSidecar(sidecar), anchors, additive, fileReferences);
                    files.Add(new SourceFile(owner, sidecar, false));
                }
                else
                {
                    files.Add(new SourceFile(owner, sidecar, true));
                    complete = false;
                }
            }
        }

        files.Add(new SourceFile(owner, Path.Combine(sdk, "source_data", "modelmatch.csv"), false));
        return ReadGdtNotes(entry, anchors, frameCount, complete, additive);
    }

    private AnimationExport? GetExport(string path)
    {
        if (!_exports.TryGetValue(path, out var export))
        {
            try
            {
                export = AnimationExport.Read(path);
            }
            catch (InvalidDataException error)
            {
                throw new InvalidDataException($"Cannot read XAnim export '{path}'. {error.Message}", error);
            }

            _exports.Add(path, export);
        }

        return export;
    }

    private static void ReadKeys(string path, AnimationExport export, IReadOnlyList<AnimationKey> keys, Dictionary<string, int> anchors, bool additive, List<FileReference> references)
    {
        foreach (var key in keys)
        {
            if (!export.Frames.TryGetValue(key.Frame, out int frame))
            {
                continue;
            }

            ReadNote(key.Name.Trim(), out string action, out string parameter);
            AddAnchor(anchors, parameter, frame);
            if ((!additive || frame > 0) && ReadTarget(action, parameter) is { } target)
            {
                references.Add(new FileReference(path, $"notetrack frame {key.Frame}", target, true));
            }
        }
    }

    private static IReadOnlyList<AssetReference> ReadGdtNotes(GdtEntry entry, Dictionary<string, int> anchors, int? frameCount, bool complete, bool additive)
    {
        var references = new List<AssetReference>();
        foreach (string group in NoteGroups)
        {
            bool custom = group.EndsWith("customnote", StringComparison.Ordinal);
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

                if (action.Equals("None", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string parameter = entry.Text(prefix + "actionparam1");
                int frame = 0;
                if (custom)
                {
                    string? value = Convert.ToString(entry.Fields.GetValueOrDefault(prefix + "frame"), CultureInfo.InvariantCulture);
                    if (string.IsNullOrEmpty(value))
                    {
                        continue;
                    }

                    string anchor = entry.Text(prefix + "useexistingnote");
                    if (anchor.Length == 0)
                    {
                        frame = ReadFrame(value);
                    }
                    else if (!anchors.TryGetValue(anchor, out frame))
                    {
                        if (complete)
                        {
                            throw new InvalidDataException($"XAnim '{entry.Name}' has no notetrack '{anchor}' for '{prefix}useexistingnote'.");
                        }

                        frame = ReadFrame(value);
                    }
                }

                if (frame < 0 || frame >= frameCount)
                {
                    continue;
                }

                if (custom)
                {
                    AddAnchor(anchors, parameter, frame);
                }

                if ((!additive || frame > 0) && ReadTarget(action, parameter) is { } target)
                {
                    references.Add(new AssetReference(entry.Id, prefix + "actionparam1", target) { IsOptional = true });
                }
            }
        }

        return references;
    }

    private static void AddAnchor(Dictionary<string, int> anchors, string parameter, int frame)
    {
        if (parameter.Length > 0 && (!anchors.TryGetValue(parameter, out int previous) || frame > previous))
        {
            anchors[parameter] = frame;
        }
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

    private static int ReadFrame(string value)
    {
        var text = value.AsSpan().TrimStart();
        int length = text.Length > 0 && text[0] is '+' or '-' ? 1 : 0;
        while (length < text.Length && char.IsAsciiDigit(text[length]))
        {
            length++;
        }

        return int.TryParse(text[..length], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int frame) ? frame : 0;
    }
}
