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
    public override IFilterPass Create(nint device) => new Pass(device, new Steps(Id));
    public override WebFilter ForWeb(in FilterFrame frame, IReadOnlyDictionary<string, double> values) => Noted.Of(new Steps(Id), frame, values);

    private static FilterSetting Part(string id, string name, string help, double value) => new(id, name, help, value, 0, 1, 0.05);
    private static FilterPreset Preset(string id, string name, string help, params (string Id, double Value)[] values) => new(id, name, help, values.ToDictionary(v => v.Id, v => v.Value));

    // "crisp" and "evening" were filters of their own before version 1.1. Whoever had chosen one gets what took its place, so these two ids stay.
    public static IReadOnlyList<VideoFilter> All { get; } =
    [
        new Modern("radiance", "Radiance", "Boosts highlights and depth. On an HDR screen, SDR films and games look close to HDR.",
        [
            Part("lights", "Highlights", "How bright highlights get. Reduced automatically in very bright scenes.", 0.5), Part("depth", "Depth", "Deeper shadows and more local contrast.", 0.45),
            Part("colour", "Saturation", "Stronger colours. Skin tones change less.", 0.25), Part("shadows", "Shadow detail", "Shows more detail in dark scenes.", 0.15),
        ],
        [
            Preset("natural", "Natural", "A subtle improvement."), Preset("brilliant", "Brilliant", "Bright highlights and rich colours.", ("lights", 0.85), ("depth", 0.7), ("colour", 0.5)),
            Preset("dark", "Dark scenes", "More detail in dark areas.", ("lights", 0.35), ("depth", 0.3), ("colour", 0.2), ("shadows", 0.9)),
        ]),
        new Modern("crisp", "Ultra detail", "Sharpens fine detail and reduces noise and compression artefacts.",
        [
            Part("sharp", "Sharpness", "How much fine detail is sharpened.", 0.55), Part("depth", "Texture", "Enhances surfaces and shapes.", 0.35),
            Part("clean", "Noise reduction", "Reduces noise, blocking and banding. Edges stay sharp.", 0.2), Part("colour", "Saturation", "Stronger colours. Skin tones change less.", 0.1),
        ],
        [
            Preset("fine", "Fine", "Light sharpening for high-quality films."), Preset("ultra", "Ultra", "Maximum detail.", ("sharp", 0.9), ("depth", 0.65), ("colour", 0.2)),
            Preset("rescue", "Old recordings", "Strong noise reduction and sharpening.", ("sharp", 0.8), ("depth", 0.3), ("clean", 0.8)),
        ]),
        new Modern("evening", "Cinema colour", "Applies the colour grading of modern films while keeping skin tones natural.",
        [
            new("look", "Look", "The colours used for shadows and highlights.", 0, 0, 4, 1) { Names = ["Golden hour", "Blockbuster", "Moonlight", "Silver", "Neon"] }, Part("much", "Strength", "The intensity of the effect.", 0.7),
            Part("colour", "Saturation", "Stronger colours on top of the look.", 0.1), Part("contrast", "Contrast", "Deeper shadows and brighter highlights.", 0),
        ],
        [
            Preset("gold", "Golden hour", "Warm sunset light."), Preset("blockbuster", "Blockbuster", "Teal shadows and warm skin tones.", ("look", 1)), Preset("moon", "Moonlight", "Cool blue tones.", ("look", 2)),
            Preset("silver", "Silver", "High contrast with little colour, as in war films.", ("look", 3), ("colour", 0)), Preset("neon", "Neon night", "Cyan and magenta, for cities and science fiction.", ("look", 4), ("much", 0.85)),
        ]),
        new Modern("lens", "Cinema lens", "Simulates a film camera lens, with soft glow, lens flares and a vignette.",
        [
            Part("glow", "Glow", "Soft glow around bright areas.", 0.4), Part("streaks", "Lens flares", "Horizontal streaks from bright lights, as from an anamorphic lens.", 0.5), Part("fringe", "Chromatic aberration", "Slight colour fringing towards the corners.", 0.3),
            Part("shade", "Vignette", "Darkens the corners of the picture.", 0.3), Part("warm", "Warm glow", "Tints the glow red, as on some film stock.", 0.2),
        ],
        [
            Preset("wide", "Widescreen lens", "Blue lens flares, as in science fiction films."), Preset("dream", "Dream", "Strong, soft glow.", ("glow", 0.95), ("streaks", 0), ("fringe", 0.1), ("warm", 0.1)),
            Preset("night", "Night film", "Red glow around lights.", ("glow", 0.7), ("streaks", 0.1), ("warm", 1), ("fringe", 0.2)),
        ]),
        new Modern("redraw", "Smooth pixels", "Smooths game pixels into clean shapes. Films look like cartoons.",
            [Part("much", "Strength", "How much pixel corners are smoothed.", 1), new("rows", "Resolution for films", "The number of pixel rows used for films. Games use their own resolution.", 400, 120, 480, 20) { Format = "0" }], []),
    ];

    private sealed class Steps(string id) : Recipe
    {
        private Layer? _one, _two, _lines, _wide, _large;

        protected override void Draw(in FilterFrame f, IReadOnlyDictionary<string, double> v)
        {
            float V(string s) => (float)v[s];
            const int h = 270;
            var w = Math.Clamp((int)(h * f.W / f.H), 16, 2048);
            void Spread(ref Layer? to, Layer from, float step, bool full, bool down = true)
            {
                C.P[7].X = step;
                var end = Fit(ref to, w, h, full);
                if (!down) { Step("SpreadAcross", end, null, from); return; }
                var half = Fit(ref _two, w, h, full);
                Step("SpreadAcross", half, null, from);
                Step("SpreadDown", end, null, half);
            }
            switch (id)
            {
                case "crisp" or "radiance":
                    // Full floats: the squares of nearly equal numbers are subtracted.
                    const bool fine = true;
                    C.P[0] = id == "crisp" ? new(V("sharp"), V("depth"), V("clean"), V("colour")) : new(V("lights"), V("depth"), V("colour"), V("shadows"));
                    var small = Fit(ref _one, w, h, fine);
                    Step("Small", small, Source);
                    Spread(ref _wide, small, 1.5f, fine);
                    Step("Lines", small, null, _wide);
                    Spread(ref _lines, small, 1.2f, fine);
                    if (id == "radiance") { Spread(ref _wide, _lines!, 4, fine); Spread(ref _large, _wide!, 9, fine); }
                    Show(id == "crisp" ? "Detail" : "Shine", f, Source, _lines, _large);
                    break;
                case "evening":
                    C.P[0] = new(V("look"), V("much"), V("colour"), V("contrast"));
                    Show("Grade", f, Source);
                    break;
                case "lens":
                    const bool half16 = false;
                    C.P[0] = new(V("glow"), V("streaks"), V("fringe"), V("shade"));
                    C.P[1] = new(V("warm"), 0, 0, 0);
                    var lamps = Fit(ref _one, w, h, half16);
                    Step("Lamps", lamps, Source);
                    Spread(ref _lines, lamps, 1.2f, half16);
                    Spread(ref _wide, _lines!, 3.5f, half16);
                    // Two short blurs to the side make a long even one.
                    Spread(ref _large, lamps, 2, half16, false);
                    Spread(ref _lines, _large!, 7, half16, false);
                    C.P[7].X = 1.6f; // Large lamps would make a bar with hard edges.
                    Step("SpreadDown", _large!, null, _lines);
                    Show("Lens", f, Source, _wide, _large);
                    break;
                default:
                    var (columns, lines) = Look1.Points(f, v);
                    C.Grid = new(columns, lines);
                    C.P[0] = new(V("much"), 0, 0, 0);
                    // Drawn at a whole multiple, where every edge between two pixels falls between two texels, and then brought to size.
                    var by = Math.Clamp((int)MathF.Ceiling(Math.Max(f.W / columns, f.H / lines)), 1, Math.Max(1, Math.Min(8192 / columns, 8192 / lines)));
                    var cells = Fit(ref _one, columns, lines);
                    var large = Fit(ref _large, columns * by, lines * by);
                    Step("Cells", cells, Source);
                    Step("Redraw", large, null, cells);
                    Show("Paste", f, null, large);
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
