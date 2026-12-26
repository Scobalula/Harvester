using CallOfFile;

namespace Harvester;

internal sealed record ModelExportMaterials(IReadOnlyList<string> Regular, IReadOnlyList<string> Siege)
{
    public static ModelExportMaterials? Read(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".xmodel_bin" or ".xmodel_export"))
        {
            return null;
        }

        using var reader = TokenReader.Create(path);
        reader.ReadToken<TokenData>("MODEL");
        uint version = reader.ReadToken<TokenDataUInt>("VERSION").Value;
        if (version > 8 || (version == 8 && extension == ".xmodel_bin"))
        {
            return null;
        }

        var used = new HashSet<int>();
        var names = new List<string>();
        var weighted = new HashSet<uint>();
        uint? weightVertex = null;
        uint? materialCount = null;
        bool readingVertices = false;
        bool readingWeightTable = false;
        foreach (var token in reader.ReadTokens())
        {
            switch (token.Token.Name)
            {
                case "NUMVERTS":
                case "NUMVERTS32":
                    readingVertices = version == 8;
                    break;
                case "NUMFACES":
                    readingVertices = false;
                    weightVertex = null;
                    break;
                case "TRI":
                case "TRI16":
                    used.Add(((TokenDataTri)token).MaterialIndex);
                    break;
                case "NUMMATERIALS":
                    materialCount = ((TokenDataUInt)token).Value;
                    break;
                case "MATERIAL":
                    names.Add(((TokenDataUIntStringX3)token).StringValue1);
                    break;
                case "NUMSWEIGHTS":
                    weighted.Clear();
                    readingWeightTable = true;
                    weightVertex = null;
                    break;
                case "VERT":
                case "VERT32":
                    if (readingVertices || readingWeightTable)
                    {
                        weightVertex = ((TokenDataUInt)token).Value;
                    }

                    break;
                case "SBONES" when readingVertices:
                case "BONES" when readingWeightTable:
                    if (weightVertex is uint vertex && ((TokenDataUInt)token).Value != 0)
                    {
                        weighted.Add(vertex);
                    }

                    break;
            }
        }

        if (materialCount != names.Count || used.Any(index => index < 0 || index >= names.Count))
        {
            throw new InvalidDataException($"Invalid XModel material table in '{path}'.");
        }

        if (weighted.Count == 0)
        {
            return new ModelExportMaterials(used.Order().Select(index => names[index]).ToArray(), []);
        }

        return ReadSiegeMaterials(path, names, weighted);
    }

    private static ModelExportMaterials ReadSiegeMaterials(string path, List<string> names, HashSet<uint> weighted)
    {
        using var reader = TokenReader.Create(path);
        var regular = new HashSet<int>();
        var siege = new HashSet<int>();
        int? material = null;
        foreach (var token in reader.ReadTokens())
        {
            if (token is TokenDataTri face)
            {
                material = face.MaterialIndex;
            }
            else if (material is int index && token is TokenDataUInt vertex && token.Token.Name is "VERT" or "VERT32")
            {
                var targets = weighted.Contains(vertex.Value) ? siege : regular;
                targets.Add(index);
                material = null;
            }
            else if (token.Token.Name == "NUMOBJECTS")
            {
                break;
            }
        }

        return new ModelExportMaterials(regular.Order().Select(index => names[index]).ToArray(), siege.Order().Select(index => names[index]).ToArray());
    }
}
