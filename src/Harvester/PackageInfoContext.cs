using System.Text.Json.Serialization;

namespace Harvester;

[JsonSerializable(typeof(PackageInfo))]
internal sealed partial class PackageInfoContext : JsonSerializerContext;
