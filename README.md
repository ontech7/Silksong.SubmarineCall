# Submarine Call

A Hollow Knight: Silksong mod for the Sea of Sorrow DLC.

**Download: [Nexus Mods](https://www.nexusmods.com/hollowknightsilksong/mods/1539)**

![The beastlings in their submarine look carry Hornet back to the submarine](media/preview.gif)

The Beastling Call doesn't work on the Sea of Sorrow islands. With this mod it
does: the beastlings dig out of the ground as usual, but here they look like
little submarines, as if they were wearing diving suits. They take Hornet back
to the submarine, wherever it is docked. From there you travel as usual.

- Works on every island and on the Pharloom Bay pier.
- The little submarines are a reskin of the regular beastlings: same animation,
  new look. The sprites are built into the DLL, so you won't find any image
  files in the zip.
- On the main map nothing changes: the beastlings keep their normal look and
  still take you to the Bell Beast.
- Before you unlock the submarine, the call stays blocked on the islands, same
  as the base game.
- The game's own rules still apply: no call during cutscenes or in places
  where the game forbids it.

## Requirements

- Hollow Knight: Silksong with the Sea of Sorrow DLC
- [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (5.4.23 or newer, `win_x64`)

## Installation

1. Install BepInEx 5 in the game folder and start the game once.
2. Download the mod from [Nexus Mods](https://www.nexusmods.com/hollowknightsilksong/mods/1539/?tab=files)
   and extract the zip into the game folder, so you get
   `Hollow Knight Silksong/BepInEx/plugins/SubmarineCall/SubmarineCall.dll`.
3. Start the game from Steam as usual. No launcher is needed.

Vortex installs it the same way through the "Mod manager download" button.

Can be added or removed at any time: it doesn't write anything into your save.
To uninstall, delete `BepInEx/plugins/SubmarineCall`.

Built for game version 1.1 with the Sea of Sorrow DLC. A game update that
changes the Beastling Call may need a new version of the mod.

## Configuration

`BepInEx/config/ontech7.silksong.submarinecall.cfg` is created on first launch.

| Setting | Default | |
|---|---|---|
| `General.Enabled` | `true` | Turn the island call off without uninstalling. |
| `Sprites.ExportTemplate` | `false` | Export the beastling frames, to draw your own sprites. |

## Custom sprites

The submarines are built into the DLL. To use your own drawing:

1. Set `ExportTemplate = true` and start the game. The template appears in
   `BepInEx/SubmarineCall/template`: `template_sheet.png` (30 frames, 6×5 grid)
   and `template_guide.png` (the cyan box in each cell is the visible area).
2. Draw over `template_sheet.png`, keeping the grid, on a transparent background.
3. Save it as `submarine_children_sheet.png` next to `SubmarineCall.dll`.

`tools/SheetPrep` fixes up images that come back resized or without
transparency, and reports parts drawn outside the visible area:

```
dotnet run --project tools/SheetPrep -- drawing.png template_guide.png submarine_children_sheet.png preview.png
```

## Building

The project references the game's own assemblies, so you need the game and
BepInEx installed. If the game is not in the default Steam folder, pass its
path:

```
dotnet build src/SubmarineCall -c Release -p:SilksongDir="D:\Games\Hollow Knight Silksong"
```

Add `-p:CopyToGame=true` to copy the DLL into the game's plugins folder.
`build/package.ps1` builds the release zip into `dist/`.

## How it works

The call is the `Silk Specials` state machine on Hornet. The mod patches three
places:

- `NoTeleportRegion.GetTeleportBlockedState`: lifts only the zone block on the
  islands, and only when the submarine is unlocked.
- `GetFastTravelScene`: on the islands, the destination becomes the scene where
  the submarine is docked. Hornet arrives through `door_fastTravelExit`, the
  same gate the submarine uses.
- `StartPreloadingScene`: skipped when the redirected call targets the scene
  you are already in.

The beastling sprites live in a tk2d atlas shared with some of Hornet's frames.
On the islands the mod swaps in a copy of that atlas where only the beastling
frames are redrawn, and puts the original back on the main map.

## Credits

- Team Cherry, Hollow Knight: Silksong. The submarine sprites are based on the
  original beastling animation.
- The code and the submarine sprites were made with the help of generative AI
  tools, as declared on the Nexus Mods page.

## License

Code: MIT, see [LICENSE](LICENSE).

Hollow Knight: Silksong and its art belong to Team Cherry. The submarine
sprite sheet is fan art and is not covered by the MIT license.
