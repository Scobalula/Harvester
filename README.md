![Harvester](assets/banner.png)

Exports custom assets from the Black Ops III Mod Tools.

## Usage

Open `Harvester.exe`, tick what you want to export and press Export.

![The Harvester window](assets/screenshot.png)

It checks GitHub for a newer version when it opens.

It also works from a terminal:

```
Harvester export xmodel,my_model D:\Packs\my_pack
Harvester export my_package.zpkg soundalias,my_sounds.csv D:\Packs\my_pack
Harvester export assets.txt D:\Packs\my_pack
Harvester export --separate first.zpkg second.zpkg D:\Packs\my_packs
Harvester build D:\Packs\my_pack
Harvester build --zip D:\Packs\my_pack
Harvester list xmodel,my_model
```

`export` writes the assets to a new folder. `build` turns that folder into a 7z. `list` only shows the assets.

`--zip`, or Build a zip in the window, builds a zip instead. It builds faster, but is larger.

`--separate`, or Separate packs in the window, exports each asset or package to its own pack. What they share goes in a `_shared` pack, which people need as well. Export packs that share content together.

`assets.txt` has one asset per line:

```
xmodel,my_model
material,mc/mtl_my_material
scriptparsetree,scripts/zm/my_script.gsc
rawfile,ui/uieditor/menus/hud/my_hud.lua
soundalias,my_sounds.csv
```

Put these in the pack folder before building to describe it:

- `package.json`
- `README.md`
- `LICENSE.txt`

`package.json` only needs a name:

```json
{
  "name": "My Pack",
  "version": "1.0",
  "author": "Me",
  "description": "What it contains",
  "website": "https://example.com"
}
```

Run `Harvester --help` for all options.

## Libraries

- [ANGLE](https://github.com/google/angle) (BSD)
- [Avalonia](https://github.com/AvaloniaUI/Avalonia) (MIT)
- [CallOfFile](https://github.com/Scobalula/CallOfFile) (MIT)
- [Fluent Emoji](https://github.com/microsoft/fluentui-emoji), for the icon and banner (MIT)
- [HarfBuzz](https://github.com/harfbuzz/harfbuzz) (MIT)
- [K4os.Compression.LZ4](https://github.com/MiloszKrajewski/K4os.Compression.LZ4) (MIT)
- [MicroCom](https://github.com/kekekeks/MicroCom) (MIT)
- [Microsoft.Data.Sqlite](https://github.com/dotnet/efcore) (MIT)
- [SharpCompress](https://github.com/adamhathcock/sharpcompress) (MIT)
- [Skia](https://skia.org) (BSD)
- [SkiaSharp](https://github.com/mono/SkiaSharp) (MIT)
- [Spectre.Console](https://github.com/spectreconsole/spectre.console) (MIT)
- [SQLite](https://sqlite.org) (public domain)
- [SQLitePCLRaw](https://github.com/ericsink/SQLitePCL.raw) (Apache 2.0)
- [SteamKit2](https://github.com/SteamRE/SteamKit) (LGPL 2.1)

Run `Harvester licenses` to read the licenses.

## AI

Agentic AI was part of the development process. If that is problematic, you are welcome to not use this project.
