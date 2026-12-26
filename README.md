# Video filters for VibeCast

A plugin for [VibeCast](https://github.com/channelcat2/VibeCast) that changes how films, online videos and games look. Add it under **Settings > Plugins**. Then choose **Filter** in the menu of a film, or of a video in YouTube, Twitch or Instagram. Every filter has parts that can be turned, and the picture follows at once.

![One film with five filters](https://channelcat2.github.io/VibeCast/pictures/filters.webp)

**[How to use it](https://channelcat2.github.io/VibeCast/filters.html)** · [Get VibeCast](https://channelcat2.github.io/VibeCast/)

| Filter | What it does |
| --- | --- |
| Picture tube | A CRT, worked out for the exact pixels of the screen: the beam line by line, the phosphors behind a Trinitron, slot or dot mask, glow in the glass, the curve, and the cable before it |
| Radiance | Lamps, skies and sparks get their light back, and the picture more depth. On an HDR screen, ordinary films and games get close to HDR |
| Ultra detail | Fine detail and texture without halos. Smooths away noise and blocky compression |
| Cinema colour | The colours of a modern film: golden hour, blockbuster, moonlight, silver or neon |
| Cinema lens | Light that blooms, blue streaks from lamps, and darker corners, as from a film camera |
| Anime | Redraws low-resolution anime with sharp, clean lines and less compression noise. Only for films and online videos |
| Smooth pixels | Smooths game pixels into clean shapes |
| Sharp pixels | Every pixel of a game as an even square with clean edges |
| Handheld screen | The small screen of a handheld, with its three colours in every pixel |
| Video tape | Soft, noisy colours that run, and lines that tremble |
| Film grain | From fine 35 mm to coarse 8 mm |
| Black and white | Today's film, a red filter, or early film |

## Good to know

- The picture tube looks best on a 4K screen, where each phosphor gets pixels of its own. In HDR the phosphors can be as bright as on a real tube, so the picture is not darker for having them.
- **Vivid television** is a brighter living room television. Its phosphors swell the brighter they are, also in HDR. **Saturation** and **Phosphor bloom** do the same for any other preset.
- **Megatron monitor** is for bright HDR screens: phosphors at full strength and nothing lit between them. On a screen without HDR it is darker, so that white does not fill the gaps.
- An LG OLED television has its colours in another order than most screens. Choose it under **Settings > Plugins > Video filters > Subpixel layout**, and the phosphors fall on the right ones.
- It takes about 0.5 ms for a 4K picture on an RTX 4090, and Anime 1 to 4 ms. When a graphics card is too slow for a video, Anime does less by itself.
- It works for films from Plex, for games, and for videos of YouTube, Twitch and Instagram. Other streaming services protect their videos, so those stay as they are.
- An HDR video of YouTube plays in SDR while it has a filter.
- Without a filter, nothing touches the picture. HDR and Dolby playback are then exactly as before.

## Working on it

Needs the .NET 10 SDK.

```powershell
dotnet test tests
dotnet build src -c Release
```

`lib` holds the two libraries of VibeCast that it is built against. [How plugins work](https://channelcat2.github.io/VibeCast/make-a-plugin.html) says how to try a build in VibeCast, and how a version is published.

`tools/Cost` measures how long each step of a filter takes on the graphics card, and how far its picture is from an earlier one.

The shaders in `src/shaders` are compiled into `src/shaders/compiled` when the Windows SDK is there. Without it, the compiled ones are used as they are. After a change of a shader, run `tools/Glsl` too: it makes `src/shaders/web`, which draws the same filter on a website.

`tools/Nets` makes `src/shaders/nets.hlsl`, the networks of the Anime filter, from the shaders of ArtCNN and Anime4K.

## Licence

GNU General Public License, version 2 or any later version. See [LICENSE](LICENSE). Includes Vortice.Windows (MIT), and the networks of [ArtCNN](https://github.com/Artoriuz/ArtCNN) and [Anime4K](https://github.com/bloc97/Anime4K) (both MIT). Their notices are in [NOTICES.md](NOTICES.md).

Ideas, but no code, come from three others: the order of the phosphors for each kind of screen from the [Sony Megatron Colour Video Monitor](https://forums.libretro.com/t/sony-megatron-colour-video-monitor/36109) by MajorPainInTheCactus, the rules for smooth pixels from xBR by Hyllian, and the way to avoid halos from Guided Image Filtering by He, Sun and Tang.
