# Harvester

Exports custom assets from the Black Ops III Mod Tools.

## Usage

Open `Harvester.exe` and follow the steps, or use it from a terminal:

```
Harvester export xmodel,my_model D:\Packs\my_pack
Harvester export my_package.zpkg soundalias,my_sounds.csv D:\Packs\my_pack
Harvester export assets.txt D:\Packs\my_pack
Harvester list xmodel,my_model
```

`export` writes the assets to a new folder. `list` only shows them.

`assets.txt` has one asset per line:

```
xmodel,my_model
material,mc/mtl_my_material
scriptparsetree,scripts/zm/my_script.gsc
rawfile,ui/uieditor/menus/hud/my_hud.lua
soundalias,my_sounds.csv
```

Run `Harvester --help` for all options.

## Libraries

- [CallOfFile](https://github.com/Scobalula/CallOfFile) (MIT)
- [Fluent Emoji](https://github.com/microsoft/fluentui-emoji) (MIT)
- [K4os.Compression.LZ4](https://github.com/MiloszKrajewski/K4os.Compression.LZ4) (MIT)
- [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore) (MIT)
- [Spectre.Console](https://github.com/spectreconsole/spectre.console) (MIT)
- [SQLite](https://sqlite.org) (public domain)
- [SQLitePCLRaw](https://github.com/ericsink/SQLitePCL.raw) (Apache 2.0)
- [SteamKit2](https://github.com/SteamRE/SteamKit) (LGPL 2.1)

Run `Harvester licenses` to read the licenses.

## AI

Agentic AI was part of the development process. If that is problematic, you are welcome to not use this project.
