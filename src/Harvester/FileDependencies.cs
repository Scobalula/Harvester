using System.Text.Json;
using Harvester.Gdt;

namespace Harvester;

internal sealed class FileDependencies(string sdk, string project, AssetSources sources, GdtDatabase database)
{
    private static readonly string[] BehaviorAttributes = ["children", "id", "type", "interruptName", "scriptFunction", "cooldownmin", "cooldownmax", "percentChance", "actionTimeMax", "ActionName", "ASMStateName", "loopingAction", "actionNotify", "fileName", "StartFunction", "UpdateFunction", "TerminateFunction", "BehaviorStateMachine"];
    private readonly FxLightIndex _lights = new(sdk, project);
    private readonly SoundReferences _sounds = new(sources);

    public SourceFile? FindEmbeddedLight(Asset asset)
    {
        var light = _lights.Find(asset.Name);
        return light == null ? null : new SourceFile(asset, light.Path, true);
    }

    public bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        switch (file.Owner.Type)
        {
            case "fx":
                new FxReferences(file.Path, ReadText(file.Path), references, database).Read();
                return true;
            case "sound":
                _sounds.Read(file, references, linked);
                return true;
            case "soundalias":
                SoundReferences.ReadAliases(file.Owner, file.Path, references);
                return true;
            case "lightdescription":
                if (_lights.Find(file.Owner.Name)?.Cookie is { } cookie)
                {
                    references.Add(new FileReference(file.Path, "dynamicLight2", new Asset("light", cookie), true));
                }

                return true;
            case "klf":
                var flare = sources.LensFlares.Find(file.Owner.Name)!;
                AddLensFlareImage(file, "grimeName", flare.Grime, references);
                foreach (string texture in flare.Textures)
                {
                    AddLensFlareImage(file, "textureName", texture, references);
                }

                return true;
            case "animmappingtable":
                ReadAnimations(file.Path, references);
                return true;
            case "behaviortree":
                ReadBehavior(file, references, linked);
                return true;
            case "scriptparsetree":
                ReadInserts(file, linked);
                return true;
            case "animselectortable":
                string path = sources.FindAiFile("animtables/ast_definitions.json");
                if (File.Exists(path))
                {
                    linked.Enqueue(new SourceFile(file.Owner, path, false));
                }

                return true;
            default:
                return false;
        }
    }

    internal static string ReadText(string path)
    {
        string text = File.ReadAllText(path);
        int end = text.IndexOf('\0');
        return end < 0 ? text : text[..end];
    }

    private static void AddLensFlareImage(SourceFile file, string field, string image, List<FileReference> references)
    {
        if (!string.IsNullOrWhiteSpace(image) && !image.Equals("$white", StringComparison.OrdinalIgnoreCase))
        {
            references.Add(new FileReference(file.Path, field, new Asset("image", image), false));
        }
    }

    private void ReadInserts(SourceFile file, Queue<SourceFile> linked)
    {
        var tokens = new SourceTokens(ReadText(file.Path), ";");
        while (tokens.MoveNext())
        {
            if (!tokens.Quoted && tokens.Value.Equals("#insert", StringComparison.OrdinalIgnoreCase) && tokens.MoveNext())
            {
                linked.Enqueue(new SourceFile(file.Owner, sources.FindRaw(tokens.Value), true));
            }
        }
    }

    private static void ReadAnimations(string path, List<FileReference> references)
    {
        string text = ReadText(path);
        if (text.Contains('"') || text.Contains(';'))
        {
            throw new InvalidDataException($"Invalid animation mapping table '{path}'.");
        }

        using var rows = new StringReader(text);
        int line = 0;
        while (rows.ReadLine() is { } row)
        {
            line++;
            string[] columns = row.Split(',');
            if (columns[0].Length <= 2 || columns[0][0] == '#')
            {
                continue;
            }

            foreach (string animation in columns.Skip(1))
            {
                if (animation.Length > 2 && animation[0] != '#' && !string.IsNullOrWhiteSpace(animation))
                {
                    references.Add(new FileReference(path, $"line {line} ({columns[0]})", new Asset("xanim", animation), true));
                }
            }
        }
    }

    private void ReadBehavior(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        try
        {
            using var document = JsonDocument.Parse(ReadText(file.Path));
            ReadBehavior(document.RootElement, file, references, linked);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Invalid behavior tree '{file.Path}'. {error.Message}", error);
        }
    }

    private void ReadBehavior(JsonElement node, SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        if (node.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException($"Expected a behavior node in '{file.Path}'.");
        }

        foreach (var property in node.EnumerateObject())
        {
            string? attribute = Array.Find(BehaviorAttributes, name => name.StartsWith(property.Name, StringComparison.OrdinalIgnoreCase));
            switch (attribute)
            {
                case "children" when property.Value.ValueKind == JsonValueKind.Array:
                    foreach (var child in property.Value.EnumerateArray())
                    {
                        ReadBehavior(child, file, references, linked);
                    }

                    break;
                case "fileName":
                    string path = ExpandEnvironment(ReadBehaviorString(property, file.Path)).Replace('\\', '/');
                    int folder = path.IndexOf("behavior/", StringComparison.OrdinalIgnoreCase);
                    if (folder < 0 || folder + "behavior/".Length == path.Length)
                    {
                        throw new InvalidDataException($"Invalid behavior link '{path}' in '{file.Path}'.");
                    }

                    linked.Enqueue(new SourceFile(file.Owner, sources.FindAiFile(path[folder..]), true));
                    return;
                case "BehaviorStateMachine":
                    string name = ReadBehaviorString(property, file.Path);
                    if (name.Length > 0)
                    {
                        references.Add(new FileReference(file.Path, property.Name, new Asset("behaviorstatemachine", name), false));
                    }

                    break;
            }
        }
    }

    private static string ReadBehaviorString(JsonProperty property, string path)
    {
        if (property.Value.ValueKind != JsonValueKind.String)
        {
            throw new InvalidDataException($"Expected a string for '{property.Name}' in '{path}'.");
        }

        return property.Value.GetString()!;
    }

    private string ExpandEnvironment(string path)
    {
        int start = path.IndexOf("${", StringComparison.Ordinal);
        while (start >= 0)
        {
            int end = path.IndexOf('}', start + 2);
            if (end < 0)
            {
                break;
            }

            string name = path[(start + 2)..end];
            string value = Environment.GetEnvironmentVariable(name) ?? (name == "TA_GAME_PATH" ? sdk : string.Empty);
            path = path[..start] + value + path[(end + 1)..];
            start = path.IndexOf("${", start + value.Length, StringComparison.Ordinal);
        }

        return path;
    }
}
