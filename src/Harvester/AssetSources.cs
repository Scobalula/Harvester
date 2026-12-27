using Harvester.Gdt;

namespace Harvester;

internal sealed class AssetSources(string sdk, string project, string language)
{
    private static readonly string[] LodFields = ["filename", "mediumLod", "lowLod", "lowestLod", "lod4File", "lod5File", "lod6File", "lod7File"];
    private static readonly string[] CollisionLods = ["High", "Medium", "Low", "Lowest", "LOD4", "LOD5", "LOD6", "LOD7"];

    public LensFlareLibrary LensFlares { get; } = new(sdk);

    public SourceFile? FindFileAsset(Asset asset)
    {
        if (asset.Type == "klf" && LensFlares.Find(asset.Name) is { } flare)
        {
            return new SourceFile(asset, flare.Path, true);
        }

        string? path = asset.Type switch
        {
            "sound" or "soundalias" or "soundfile" => asset.Name,
            "fx" => $"fx/{asset.Name}.efx",
            "streamerhint" => $"streamerhints/{asset.Name}.sth",
            "behaviortree" or "behaviorstatemachine" => $"behavior/{asset.Name}",
            "animstatemachine" => $"animstatemachines/{asset.Name}",
            "animmappingtable" or "animselectortable" => $"animtables/{asset.Name}",
            "rawfile" or "scriptparsetree" or "stringtable" or "ttf" or "localize" => asset.Name,
            _ => null
        };

        if (path == null)
        {
            return null;
        }

        string source = asset.Type switch
        {
            "sound" => FindSoundZone(asset.Name),
            "soundalias" => FindSoundTable("aliases", asset.Name),
            "soundfile" => FindSoundFile(asset.Name),
            "stringtable" or "ttf" => FindShared(path),
            "localize" => FindLocalizedStrings(asset.Name),
            "behaviortree" or "behaviorstatemachine" or "animstatemachine" or "animmappingtable" or "animselectortable" => FindAiFile(path),
            _ => FindRaw(path)
        };
        bool parse = asset.Type switch
        {
            "streamerhint" or "animstatemachine" or "soundfile" or "rawfile" or "stringtable" or "ttf" or "localize" => false,
            "scriptparsetree" => Path.GetExtension(path) is not (".gscc" or ".cscc" or ".gshc"),
            _ => true
        };

        return new SourceFile(asset, source, parse);
    }

    public string FindRaw(string relative)
    {
        string path = Path.GetFullPath(relative, project);
        if (File.Exists(path))
        {
            return path;
        }

        return Path.GetFullPath(relative, Path.Combine(sdk, "share", "raw"));
    }

    public string FindAiFile(string relative)
    {
        string path = FindRaw(relative);
        if (File.Exists(path))
        {
            return path;
        }

        string fallback = Path.GetFullPath(relative, sdk);
        return File.Exists(fallback) ? fallback : path;
    }

    public IEnumerable<SourceFile> Read(Asset asset, GdtEntry entry)
    {
        if (asset.Type == "weaponfull")
        {
            yield return new SourceFile(asset, FindRaw("gamedata/weapons/common/attachmenttable.csv"), true);
            yield return new SourceFile(asset, FindRaw("gamedata/weapons/common/attachmentmappingstable.csv"), true);
        }

        foreach (string relative in Paths(entry))
        {
            string path = Path.GetFullPath(relative, sdk);
            yield return new SourceFile(asset, path, false);
        }
    }

    public IEnumerable<SourceFile> ReadSoundBanks(Asset asset)
    {
        string prefix = SoundReferences.ZoneName(asset.Name) + "." + SoundReferences.BankLanguage(asset.Name, language) + ".";
        string root = Path.Combine(project, "zone", "snd");
        if (Directory.Exists(root))
        {
            foreach (string path in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                string extension = Path.GetExtension(path);
                if ((extension.Equals(".sabl", StringComparison.OrdinalIgnoreCase) || extension.Equals(".sabs", StringComparison.OrdinalIgnoreCase)) && Path.GetFileName(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    yield return new SourceFile(asset, path, false);
                }
            }
        }
    }

    public string FindSoundTable(string folder, string relative)
    {
        return FindSoundSource(folder, relative);
    }

    private string FindSoundSource(string folder, string relative)
    {
        string normalized = relative.Replace('\\', '/');
        string[] candidates =
        [
            Path.Combine(project, language, "sound", folder, normalized),
            Path.Combine(project, "sound", folder, normalized),
            Path.Combine(sdk, "share", "raw", "sound", folder, normalized)
        ];
        return candidates.FirstOrDefault(File.Exists) ?? candidates[^1];
    }

    private string FindSoundZone(string name)
    {
        string relative = Path.Combine("sound", "zoneconfig", SoundReferences.ZoneName(name) + ".szc");
        string projectPath = Path.GetFullPath(relative, project);
        return File.Exists(projectPath) ? projectPath : Path.GetFullPath(relative, Path.Combine(sdk, "share", "raw"));
    }

    private string FindSoundFile(string relative)
    {
        string normalized = relative.Replace('\\', '/');
        var candidates = new List<string>();
        if (language != "all")
        {
            string locale = SoundReferences.LanguageCode(language);
            candidates.Add(Path.Combine(project, "soundloc_assets", locale, normalized));
            candidates.Add(Path.Combine(sdk, "soundloc_assets", locale, normalized));
        }

        candidates.Add(Path.Combine(project, "sound_assets", normalized));
        candidates.Add(Path.Combine(sdk, "sound_assets", normalized));
        candidates.Add(Path.Combine(project, "soundloc_assets", normalized));
        candidates.Add(Path.Combine(sdk, "soundloc_assets", normalized));
        return candidates.FirstOrDefault(File.Exists) ?? candidates[^1];
    }

    public IEnumerable<ModelSource> ReadModel(Asset asset, GdtEntry entry)
    {
        string map = entry.Text("CollisionMap");
        string mapPath = FindRaw(Path.Combine("collmaps", map.Length == 0 ? entry.Name + ".map" : map));
        if (map.Length > 0 || File.Exists(mapPath))
        {
            yield return new ModelSource(new SourceFile(asset, mapPath, true), "CollisionMap", true);
        }

        string collisionLod = entry.Text("BulletCollisionLOD");
        string? lodPath = null;
        for (int i = 0; i < LodFields.Length; i++)
        {
            string key = LodFields[i];
            string auto = "autogen" + char.ToUpperInvariant(key[0]) + key[1..].Replace("File", "");
            if (i > 0 && entry.Number(auto) != 0)
            {
                if (lodPath != null && collisionLod.Equals(CollisionLods[i], StringComparison.OrdinalIgnoreCase))
                {
                    yield return new ModelSource(new SourceFile(asset, lodPath, true), "BulletCollisionLOD", true);
                }

                continue;
            }

            if (entry.Text(key) is { Length: > 0 } file)
            {
                lodPath = ModelPath(file);
                bool collision = collisionLod.Equals(CollisionLods[i], StringComparison.OrdinalIgnoreCase);
                yield return new ModelSource(new SourceFile(asset, lodPath, true), key, collision);
            }
        }

        if (collisionLod.Equals("Custom", StringComparison.OrdinalIgnoreCase) && entry.Text("BulletCollisionFile") is { Length: > 0 } collisionFile)
        {
            yield return new ModelSource(new SourceFile(asset, ModelPath(collisionFile), true), "BulletCollisionFile", true);
        }

        if (entry.Text("hitBoxModel") is { Length: > 0 } hitBox)
        {
            yield return new ModelSource(new SourceFile(asset, ModelPath(hitBox), false), "hitBoxModel", false);
        }
    }

    private IEnumerable<string> Paths(GdtEntry entry)
    {
        if (GdtDatabase.WeaponTypes.Contains(entry.Gdf) && entry.Text("weaponType") is "bullet" or "projectile" or "gas")
        {
            if (entry.Text("aiVsAiAccuracyGraph") is { Length: > 0 } ai)
            {
                yield return FindRaw(Path.Combine("accuracy", "aivsai", ai));
            }

            if (entry.Text("aiVsPlayerAccuracyGraph") is { Length: > 0 } player)
            {
                yield return FindRaw(Path.Combine("accuracy", "aivsplayer", player));
            }
        }

        switch (entry.Gdf)
        {
            case "emblem":
                if (entry.Text("emblemMap") is { Length: > 0 } emblem)
                {
                    yield return emblem.Split(',')[0];
                }

                break;
            case "bonuszmdata":
                if (entry.Text("weaponsTable") is { Length: > 0 } weapons)
                {
                    yield return FindRaw(Path.Combine("gamedata", "tables", "cpzm", weapons));
                }

                break;
            case "vehiclesounddef":
                if (entry.Text("engineGraph") is { Length: > 0 } engine)
                {
                    yield return FindRaw(Path.Combine("vehicle", engine));
                }

                break;
            case "image":
                foreach (string path in ImagePaths(entry))
                {
                    yield return path;
                }

                break;
            case "light":
                if (entry.Text("cookieImage") is { Length: > 0 } cookie)
                {
                    yield return cookie.Split(',')[0];
                }

                break;
            case "vehicle":
                foreach (string key in new[] { "accelGraph", "steerGraph" })
                {
                    if (entry.Text(key) is { Length: > 0 } graph)
                    {
                        yield return FindRaw(Path.Combine("vehicle", graph));
                    }
                }

                break;
            case "rumble":
                foreach (string key in new[] { "highRumbleFile", "lowRumbleFile" })
                {
                    if (entry.Text(key) is { Length: > 0 } graph)
                    {
                        yield return FindRaw(Path.Combine("rumble", graph));
                    }
                }

                break;
        }
    }

    private string ModelPath(string relative)
    {
        return Path.GetFullPath(relative, Path.Combine(sdk, "model_export"));
    }

    private string FindLocalizedStrings(string name)
    {
        string file = name;
        if (name.StartsWith('@'))
        {
            int separator = name.IndexOf('/');
            file = separator < 0 ? "_" : name[1..separator];
        }

        string relative = Path.Combine("localizedstrings", file + ".str");
        string raw = Path.Combine(sdk, "share", "raw");
        string[] candidates =
        [
            Path.Combine(project, language, relative),
            Path.Combine(project, "english", relative),
            Path.Combine(project, relative),
            Path.Combine(raw, language, relative),
            Path.Combine(raw, "english", relative),
            Path.Combine(raw, relative)
        ];
        return Path.GetFullPath(candidates.FirstOrDefault(File.Exists) ?? candidates[^1]);
    }

    private string FindShared(string relative)
    {
        string path = Path.GetFullPath(relative, project);
        if (File.Exists(path))
        {
            return path;
        }

        path = Path.GetFullPath(relative, Path.Combine(sdk, "share"));
        return File.Exists(path) ? path : Path.GetFullPath(relative, Path.Combine(sdk, "share", "raw"));
    }

    private static IEnumerable<string> ImagePaths(GdtEntry entry)
    {
        if (entry.Text("mipMask") is { Length: > 0 } mask)
        {
            yield return mask.Split(',')[0];
        }

        string[] fields = entry.Text("type") == "composite" ? ["compositeImage1", "compositeImage2", "compositeImage3", "compositeImage4"] : ["baseImage"];
        foreach (string field in fields)
        {
            string path = entry.Text(field).Split(',')[0];
            if (path.Length == 0)
            {
                continue;
            }

            string extension = Path.GetExtension(path);
            string stem = path[..^extension.Length];
            if (entry.Text("imageType") == "Cube" && !extension.Equals(".dds", StringComparison.OrdinalIgnoreCase) && stem.EndsWith("_ft", StringComparison.OrdinalIgnoreCase))
            {
                foreach (string face in new[] { "rt", "lf", "bk", "ft", "up", "dn" })
                {
                    yield return stem[..^2] + face + extension;
                }
            }
            else
            {
                yield return path;
            }
        }
    }
}
