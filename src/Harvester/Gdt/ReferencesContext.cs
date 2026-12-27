using System.Text.Json.Serialization;

namespace Harvester.Gdt;

[JsonSerializable(typeof(Dictionary<string, Dictionary<string, string[]>>))]
internal sealed partial class ReferencesContext : JsonSerializerContext;
