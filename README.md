# Lucius III Graphics

A graphics mod for **Lucius III** (Steam, PC). Sharper, more detailed and more real looking, but still cold, grey and bleak like the game is meant to be.

![Jackson's Ledge, the game on the left and the mod on the right](docs/ledge.jpg)

[Download](../../releases/latest) | [Install](#install) | [What it changes](#what-it-changes) | [Settings](#settings)

## What it changes

Most of this was already in the game, just turned down or switched off.

* Full size textures. The game's default quality (High) loads every texture at half size.
* Sharper shadows that reach three times as far (150 m instead of 50), with 4 cascades instead of 2. Outdoor shadows are a bit darker.
* Ambient occlusion, soft shadow in corners and under things. The game ships it but has it off.
* Screen space reflections at full resolution with more steps, so wet roads and windows reflect more and further.
* Smoother volumetric light and light shafts.
* Light haze far away, in the fog color the game already picks for each time of day.
* A bleak color grade on top of the game's own grade: less color, colder shadows, a soft film contrast.
* A small vignette, and less of the game's color fringe at the edges.

![The road by the church at daytime](docs/road.jpg)

![The harbor](docs/harbor.jpg)

![The town from the store roof, evening](docs/town.jpg)

## Install

1. Download **BepInEx 5 win x64** from [its releases page](https://github.com/BepInEx/BepInEx/releases). The file is called `BepInEx_win_x64_5.4.XX.zip`. BepInEx 6 does not work. If you already use another Lucius III mod you have it.
2. Unzip it into the Lucius III folder, next to `Lucius3.exe`. In Steam: right click Lucius III, Manage, Browse local files.
3. Download `Lucius3Graphics.zip` from [Releases](../../releases/latest) and unzip it into the same folder.
4. Start the game. Press **F9** in game for the menu.

You should have `BepInEx/plugins/Lucius3Graphics/Lucius3Graphics.dll`. To remove it, delete that folder. It works together with the [Lucius III Trainer](https://github.com/Serofix-code/Lucius3Trainer).

## Settings

Press **F9** in game. Everything changes right away, and there is a button you can hold to see the game's own look for a quick compare. There are three presets:

* **Bleak realistic** is the default.
* **Game colors, more detail** keeps the game's colors and only adds the detail, shadows, AO and reflections.
* **Lighter on the GPU** for older cards.

The same settings are in `BepInEx/config/serofix.lucius3graphics.cfg` if you want to edit them by hand. Turning the mod off in the menu puts back every setting the game had.

It needs a stronger GPU than the game alone, mostly for the shadows and reflections. If it runs slow, try the third preset or lower the shadow distance.

## Good to know

* It does not touch your saves or the game files.
* The game's own graphics options still work. If you pick another quality level there, the mod takes that as the new base.
* No new models or textures. Faces and animations stay what they are, this is about light, shadow, detail and color.

## Building

You need the .NET SDK and the game with BepInEx installed. Run `dotnet build -c Release`. If the game is somewhere else, add `-p:GameDir="D:\path\to\Lucius III"`. A Release build copies the dll into the game's plugins folder.

`tools/selftest.ps1` runs a hidden copy of the game with its own save folder and takes the same pictures with and without the mod. Build it with `dotnet build -c Debug -p:SelfTest=true` first.

## License

The source code is public. See [LICENSE](LICENSE) for what you can do with it.
