using Vortice.Direct3D11;
using Vortice.DXGI;

namespace VibeCast.Filters;

/// <summary>Filters that improve a picture, see shaders/modern.hlsl.</summary>
public sealed class Modern : VideoFilter
{
    private Modern(string id, string name, string help, FilterSetting[] settings, FilterPreset[] presets) => (Id, Name, Help, Settings, Presets) = (id, name, help, settings, presets);

    public override string Id { get; }
    public override string Name { get; }
    public override string Help { get; }
    public override IReadOnlyList<FilterSetting> Settings { get; }
    public override IReadOnlyList<FilterPreset> Presets { get; }
    public override IFilterPass Create(nint device) => new ModernPass(device, Id);

    private static FilterSetting Part(string id, string name, string help, double value) => new(id, name, help, value, 0, 1, 0.05);
    private static FilterPreset Preset(string id, string name, string help, params (string Id, double Value)[] values) => new(id, name, help, values.ToDictionary(v => v.Id, v => v.Value));

    // "crisp" and "evening" were filters of their own before version 1.1. Whoever had chosen one gets what took its place, so these two ids stay.
    public static IReadOnlyList<VideoFilter> All { get; } =
    [
        new Modern("radiance", "Radiance", "Gives lamps, skies and sparks the light they have in real life, and the picture more depth. On an HDR screen, ordinary films and games get close to HDR.",
        [
            Part("lights", "Bright lights", "How far lights rise above white. They stay modest when most of the picture is white.", 0.5), Part("depth", "Depth", "Deeper shadows, and shapes that stand out.", 0.45),
            Part("colour", "Colour", "Stronger colours. Faces change less.", 0.25), Part("shadows", "Open shadows", "Shows more in dark scenes.", 0.15),
        ],
        [
            Preset("natural", "Natural", "More life, without looking changed."), Preset("brilliant", "Brilliant", "Bright lights and rich colours.", ("lights", 0.85), ("depth", 0.7), ("colour", 0.5)),
            Preset("dark", "Dark scenes", "Shows what is hidden in the dark.", ("lights", 0.35), ("depth", 0.3), ("colour", 0.2), ("shadows", 0.9)),
        ]),
        new Modern("crisp", "Ultra detail", "Brings out fine detail and texture without halos, and smooths away noise and blocky compression.",
        [
            Part("sharp", "Sharpness", "How much fine detail is brought out.", 0.55), Part("depth", "Texture", "Makes surfaces and shapes stand out.", 0.35),
            Part("clean", "Clean up", "Smooths noise, blocks and steps in the sky. Edges stay.", 0.2), Part("colour", "Colour", "Stronger colours. Faces change less.", 0.1),
        ],
        [
            Preset("fine", "Fine", "For good films that could be a little sharper."), Preset("ultra", "Ultra", "All the detail there is.", ("sharp", 0.9), ("depth", 0.65), ("colour", 0.2)),
            Preset("rescue", "Old recordings", "Cleans first, then sharpens.", ("sharp", 0.8), ("depth", 0.3), ("clean", 0.8)),
        ]),
        new Modern("evening", "Cinema colour", "The colours of a modern film, as they are made in the studio. Skin keeps looking like skin.",
        [
            new("look", "Look", "Which colours shadows and lights get.", 0, 0, 4, 1) { Names = ["Golden hour", "Blockbuster", "Moonlight", "Silver", "Neon"] }, Part("much", "Strength", "How much of it.", 0.7),
            Part("colour", "Colour", "Stronger colours on top of the look.", 0.1), Part("contrast", "Contrast", "Deeper dark parts and brighter light ones.", 0),
        ],
        [
            Preset("gold", "Golden hour", "Warm light just before sunset."), Preset("blockbuster", "Blockbuster", "Teal shadows and warm faces.", ("look", 1)), Preset("moon", "Moonlight", "Cool, quiet blue.", ("look", 2)),
            Preset("silver", "Silver", "Hard, with little colour, as in war films.", ("look", 3), ("colour", 0)), Preset("neon", "Neon night", "Cyan and magenta, for cities and science fiction.", ("look", 4), ("much", 0.85)),
        ]),
        new Modern("lens", "Cinema lens", "What the glass of a film camera adds: light that blooms softly, blue streaks from lamps, and darker corners.",
        [
            Part("glow", "Glow", "Soft light around bright things.", 0.4), Part("streaks", "Streaks", "Lines of light to both sides of lamps, as from a widescreen lens.", 0.5), Part("fringe", "Coloured edges", "Red and blue part a little towards the corners.", 0.3),
            Part("shade", "Darker corners", "Leads the eye to the middle.", 0.3), Part("warm", "Warm glow", "Makes the glow red, as on some film stock for night scenes.", 0.2),
        ],
        [
            Preset("wide", "Widescreen lens", "Blue streaks, as in big science fiction films."), Preset("dream", "Dream", "Everything bright glows softly.", ("glow", 0.95), ("streaks", 0), ("fringe", 0.1), ("warm", 0.1)),
            Preset("night", "Night film", "A red glow around every lamp.", ("glow", 0.7), ("streaks", 0.1), ("warm", 1), ("fringe", 0.2)),
        ]),
        new Modern("redraw", "Redrawn pixels", "Draws the pixels of a game anew as smooth shapes with clean edges, as if they had been made for this screen. Films look like cartoons.",
            [Part("much", "Strength", "How far the corners of pixels are cut.", 1), new("rows", "Lines for films", "How many lines of pixels a film is cut into. Games bring their own.", 400, 120, 480, 20) { Format = "0" }], []),
    ];

    private sealed class ModernPass(nint device, string id) : Pass(device)
    {
        private Layer? _one, _two, _lines, _wide, _large;

        protected override void Draw(ID3D11DeviceContext context, ID3D11ShaderResourceView source, ID3D11RenderTargetView target, in FilterFrame f, IReadOnlyDictionary<string, double> v)
        {
            float V(string s) => (float)v[s];
            const int h = 270;
            var w = Math.Clamp((int)(h * f.W / f.H), 16, 2048);
            void Spread(ref Layer? to, ID3D11ShaderResourceView from, float step, Format format, bool down = true)
            {
                C.P[7].X = step;
                var end = Fit(ref to, w, h, format);
                if (!down) { Step(context, "SpreadAcross", end.Target, w, h, null, from); return; }
                var half = Fit(ref _two, w, h, format);
                Step(context, "SpreadAcross", half.Target, w, h, null, from);
                Step(context, "SpreadDown", end.Target, w, h, null, half.View);
            }
            switch (id)
            {
                case "crisp" or "radiance":
                    // Full floats: the squares of nearly equal numbers are subtracted.
                    const Format fine = Format.R32G32B32A32_Float;
                    C.P[0] = id == "crisp" ? new(V("sharp"), V("depth"), V("clean"), V("colour")) : new(V("lights"), V("depth"), V("colour"), V("shadows"));
                    var small = Fit(ref _one, w, h, fine);
                    Step(context, "Small", small.Target, w, h, source);
                    Spread(ref _wide, small.View, 1.5f, fine);
                    Step(context, "Lines", small.Target, w, h, null, _wide!.View);
                    Spread(ref _lines, small.View, 1.2f, fine);
                    if (id == "radiance") { Spread(ref _wide, _lines!.View, 4, fine); Spread(ref _large, _wide!.View, 9, fine); }
                    Step(context, id == "crisp" ? "Detail" : "Shine", target, f.TargetWidth, f.TargetHeight, source, _lines!.View, _large?.View);
                    break;
                case "evening":
                    C.P[0] = new(V("look"), V("much"), V("colour"), V("contrast"));
                    Step(context, "Grade", target, f.TargetWidth, f.TargetHeight, source);
                    break;
                case "lens":
                    const Format half16 = Format.R16G16B16A16_Float;
                    C.P[0] = new(V("glow"), V("streaks"), V("fringe"), V("shade"));
                    C.P[1] = new(V("warm"), 0, 0, 0);
                    var lamps = Fit(ref _one, w, h, half16);
                    Step(context, "Lamps", lamps.Target, w, h, source);
                    Spread(ref _lines, lamps.View, 1.2f, half16);
                    Spread(ref _wide, _lines!.View, 3.5f, half16);
                    // Two short blurs to the side make a long even one.
                    Spread(ref _large, lamps.View, 2, half16, false);
                    Spread(ref _lines, _large!.View, 7, half16, false);
                    C.P[7].X = 1.6f; // Large lamps would make a bar with hard edges.
                    Step(context, "SpreadDown", _large.Target, w, h, null, _lines!.View);
                    Step(context, "Lens", target, f.TargetWidth, f.TargetHeight, source, _wide!.View, _large.View);
                    break;
                default:
                    var (columns, lines) = Look1.Points(f, v);
                    C.Grid = new(columns, lines);
                    C.P[0] = new(V("much"), 0, 0, 0);
                    // Drawn at a whole multiple, where every edge between two pixels falls between two texels, and then brought to size.
                    var by = Math.Clamp((int)MathF.Ceiling(Math.Max(f.W / columns, f.H / lines)), 1, Math.Max(1, Math.Min(8192 / columns, 8192 / lines)));
                    var cells = Fit(ref _one, columns, lines, Format.R16G16B16A16_Float);
                    var large = Fit(ref _large, columns * by, lines * by, Format.R16G16B16A16_Float);
                    Step(context, "Cells", cells.Target, columns, lines, source);
                    Step(context, "Redraw", large.Target, columns * by, lines * by, null, cells.View);
                    Step(context, "Paste", target, f.TargetWidth, f.TargetHeight, null, large.View);
                    break;
            }
        }

        public override void Dispose()
        {
            foreach (var l in new[] { _one, _two, _lines, _wide, _large }) l?.Dispose();
            base.Dispose();
        }
    }
}
