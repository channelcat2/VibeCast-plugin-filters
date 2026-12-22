# Video filters for VibeCast

A plugin for [VibeCast](https://github.com/channelcat2/VibeCast) that changes how films and games look. Add it under **Settings > Plugins**. Then choose **Filter** in the menu of a film. Every filter has parts that can be turned, and the picture follows at once.

![One film with five filters](https://channelcat2.github.io/VibeCast/pictures/filters.webp)

**[How to use it](https://channelcat2.github.io/VibeCast/filters.html)** · [Get VibeCast](https://channelcat2.github.io/VibeCast/)

| Filter | What it does |
| --- | --- |
| Picture tube | A CRT, worked out for the exact pixels of the screen: the beam line by line, the phosphors behind a Trinitron, slot or dot mask, glow in the glass, the curve, and the cable before it |
| Sharp pixels | Every pixel of a game as an even square with clean edges |
| Handheld screen | The small screen of a handheld, with its three colours in every pixel |
| Video tape | Soft, noisy colours that run, and lines that tremble |
| Film grain | From fine 35 mm to coarse 8 mm |
| Black and white | Today's film, a red filter, or early film |
| Evening | Warmer and darker, with dark scenes still readable |
| Crisp | A little more detail |

## Good to know

- The picture tube looks best on a 4K screen, where each phosphor gets pixels of its own. In HDR the phosphors can be as bright as on a real tube, so the picture is not darker for having them.
- It takes about 0.5 ms for a 4K picture on an RTX 4090.
- It works for films from Plex and for games. The streaming services can't be filtered, because their players draw the picture themselves.
- Without a filter, nothing touches the picture. HDR and Dolby playback are then exactly as before.

## Working on it

Needs the .NET 10 SDK.

```powershell
dotnet test tests
dotnet build src -c Release
```

`lib` holds the two libraries of VibeCast that it is built against. [How plugins work](https://channelcat2.github.io/VibeCast/make-a-plugin.html) says how to try a build in VibeCast, and how a version is published.

The shaders in `src/shaders` are compiled into `src/shaders/compiled` when the Windows SDK is there. Without it, the compiled ones are used as they are.

## Licence

GNU General Public License, version 2 or any later version. See [LICENSE](LICENSE). Includes Vortice.Windows (MIT).
