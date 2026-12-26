# Picture fix for Natro Macro v1.1.2

An unofficial fix for two problems: the "Unable to detect in-game GUI offset" warning, and Natro resetting over and over at the hive.

Natro finds things on screen by comparing them with small stored pictures. The game's text looks slightly different now, so three of those pictures no longer match. This fix replaces only those three:

| File | Picture | What it is for |
|---|---|---|
| `nm_image_assets/offset/bitmaps.ahk` | `toppollen` | Finding the Pollen label at the top of the game |
| `nm_image_assets/general/bitmaps.ahk` | `colhey` | Knowing you are at your hive after a reset |
| `nm_image_assets/convert/bitmaps.ahk` | `collectpollen` | Confirming you are at your hive |

## Install

**Only use this with Natro Macro v1.1.2.** If a newer version is out, try that first and don't copy these files into it.

1. Close Natro.
2. In your Natro folder, make a copy of the `nm_image_assets` folder, so you can go back.
3. Copy the `nm_image_assets` folder from this fix into your Natro folder and choose to replace the files. Three files are replaced.
4. Turn off Windows Screen tint, color filters and night light.
5. Open Natro and press Start. The first reset should end at your hive.

To undo it, put your copy of `nm_image_assets` back.

## Tested with

Bee Swarm Simulator in the web version of Roblox, in a 1920 x 1080 desktop, on one PC, on 26 December 2026. Other screen sizes and display scaling haven't been tested.

## Credit and license

Natro Macro is made by the [Natro Team](https://github.com/NatroTeam/NatroMacro) and licensed under the GNU GPL v3. The three files here are their files, changed on 26 December 2026 as described above, and stay under the same license. See [LICENSE.md](LICENSE.md). The `toppollen` picture was made with the help of a screenshot in [their issue 1674](https://github.com/NatroTeam/NatroMacro/issues/1674).

This fix is not made or supported by the Natro Team.
