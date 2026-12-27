using System.Text.Json;

namespace Harvester.Files;

internal sealed class BehaviorTreeAsset(SourcePaths paths) : AiFileAsset(paths, "behavior")
{
    private static readonly string[] Attributes = ["children", "id", "type", "interruptName", "scriptFunction", "cooldownmin", "cooldownmax", "percentChance", "actionTimeMax", "ActionName", "ASMStateName", "loopingAction", "actionNotify", "fileName", "StartFunction", "UpdateFunction", "TerminateFunction", "BehaviorStateMachine"];
    private readonly SourcePaths _paths = paths;

    public override bool Read(SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        try
        {
            using var document = JsonDocument.Parse(SourceText.Read(file.Path));
            ReadNode(document.RootElement, file, references, linked);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"Invalid behavior tree '{file.Path}'. {error.Message}", error);
        }

        return true;
    }

    private void ReadNode(JsonElement node, SourceFile file, List<FileReference> references, Queue<SourceFile> linked)
    {
        if (node.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidDataException($"Expected a behavior node in '{file.Path}'.");
        }

        foreach (var property in node.EnumerateObject())
        {
            string? attribute = Array.Find(Attributes, name => name.StartsWith(property.Name, StringComparison.OrdinalIgnoreCase));
            if (attribute == "children" && property.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var child in property.Value.EnumerateArray())
                {
                    ReadNode(child, file, references, linked);
                }
            }
            else if (attribute == "BehaviorStateMachine")
            {
                string name = ReadString(property, file.Path);
                if (name.Length > 0)
                {
                    references.Add(new FileReference(file.Path, property.Name, new Asset("behaviorstatemachine", name), false));
                }
            }
            else if (attribute == "fileName")
            {
                linked.Enqueue(new SourceFile(file.Owner, FindLinkedTree(property, file.Path), true));
                return;
            }
        }
    }

    private string FindLinkedTree(JsonProperty property, string source)
    {
        string path = ExpandEnvironment(ReadString(property, source)).Replace('\\', '/');
        int folder = path.IndexOf("behavior/", StringComparison.OrdinalIgnoreCase);
        if (folder < 0 || folder + "behavior/".Length == path.Length)
        {
            throw new InvalidDataException($"Invalid behavior link '{path}' in '{source}'.");
        }

        return FindAiFile(path[folder..]);
    }

    private static string ReadString(JsonProperty property, string path)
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
            string value = Environment.GetEnvironmentVariable(name) ?? (name == "TA_GAME_PATH" ? _paths.Sdk : string.Empty);
            path = path[..start] + value + path[(end + 1)..];
            start = path.IndexOf("${", start + value.Length, StringComparison.Ordinal);
        }

        return path;
    }
}
