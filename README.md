# CC Progress

A small [SMAPI](https://smapi.io) mod for Stardew Valley 1.6 that shows how far along your Community Centre is, without walking over there and opening every bundle scroll.

- **A subtle corner line.** Faint text in the top-left: `CC 8/30  (1/6 rooms)  F8`, ending with the key that opens the panel. It turns green with a `*` when you're carrying something an unfinished bundle needs. It hides during cutscenes, on the Joja route, and once the Community Centre is done.
- **A panel of clickable bundles (F8).** One row per room with a progress bar and its bundles as the game's own bundle icons. Finished bundles show the completed flower. Click a bundle to open just that one: how many slots are left, and every item with its icon and quality, with donated ones crossed out. Only one bundle is open at a time, and it remembers the last one you opened. Bundles you can add to right now get a small green marker.

It reads bundle data from your save, so remixed bundles work. It's read-only: it never changes your save, and it doesn't affect Steam achievements (Stardew doesn't turn those off for mods).

## Install

1. Install [SMAPI](https://smapi.io).
2. Download the latest release and unzip it into `Stardew Valley/Mods`.
3. Launch the game through SMAPI.

## Config

`Mods/CC Progress/config.json` is created the first time you run the game:

| Setting | Default | What it does |
|---|---|---|
| `ToggleKey` | `F8` | Opens and closes the panel. Any [SMAPI keybind](https://stardewvalleywiki.com/Modding:Player_Guide/Key_Bindings) works, e.g. `"LeftShift + C"`, or several: `"F8, LeftShift + C"`. |
| `ShowHudLine` | `true` | Shows the faint progress line in the top-left corner. |

On a Mac the top-row keys control media by default, so press **fn + F8**, or set another key like `"LeftShift + C"`.

Works on Windows, macOS and Linux: it's the same mod on every platform.

## Build from source

You need the .NET SDK (6 or newer) and Stardew Valley with SMAPI installed.

```sh
dotnet test     # core logic tests
dotnet build    # builds and copies the mod into your game's Mods folder
```

[ModBuildConfig](https://www.nuget.org/packages/Pathoschild.Stardew.ModBuildConfig) finds your game automatically on Windows, macOS and Linux. If it can't, pass the path: `dotnet build -p:GamePath="C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley"`.

`src/CcProgress.Core` has all of the parsing, counting and inventory-matching logic, with no game references, and it's covered by the tests in `tests/`. `src/CcProgress` is the thin SMAPI layer that reads game state and draws.

## Licence

MIT
