using System.Numerics;
using Vortice.Direct3D11;

namespace VibeCast.Filters;

/// <summary>A filter of one step, whose settings go to the shader in their order.</summary>
public sealed class Look1 : VideoFilter
{
    private readonly string _shader;
    private readonly Func<FilterFrame, IReadOnlyDictionary<string, double>, (int Columns, int Lines)>? _grid;

    private Look1(string id, string name, string help, string shader, bool moves, FilterSetting[] settings, FilterPreset[]? presets = null, Func<FilterFrame, IReadOnlyDictionary<string, double>, (int, int)>? grid = null) =>
        (Id, Name, Help, _shader, Moves, Settings, Presets, _grid) = (id, name, help, shader, moves, settings, presets ?? [], grid);

    public override string Id { get; }
    public override string Name { get; }
    public override string Help { get; }
    public override bool Moves { get; }
    public override IReadOnlyList<FilterSetting> Settings { get; }
    public override IReadOnlyList<FilterPreset> Presets { get; }
    public override IFilterPass Create(nint device) => new LookPass(device, this);

    private static FilterSetting Part(string id, string name, string help, double value) => new(id, name, help, value, 0, 1, 0.05);
    private static FilterPreset Preset(string id, string name, string help, params (string Id, double Value)[] values) => new(id, name, help, values.ToDictionary(v => v.Id, v => v.Value));

    /// <summary>The pixels of a game are its own. A film is cut into as many lines as chosen.</summary>
    private static (int, int) Blocks(FilterFrame f, IReadOnlyDictionary<string, double> v) =>
        f.Lines > 0 ? (f.Columns, f.Lines) : ((int)MathF.Round((float)v["rows"] * f.W / f.H), (int)v["rows"]);
    /// <summary>The same, but a game that draws finer than the console did keeps all of it, as far as the screen has pixels.</summary>
    internal static (int, int) Points(FilterFrame f, IReadOnlyDictionary<string, double> v)
    {
        if (f.Lines <= 0) return Blocks(f, v);
        int Fine(float source, float room) { var by = 1; while (source / by > room) by++; return (int)(source / by); }
        return (Fine(f.SourceW, f.W), Fine(f.SourceH, f.H));
    }
    private static readonly FilterSetting Rows = new("rows", "Resolution for films", "The number of pixel rows used for films. Games use their own resolution.", 240, 120, 480, 20) { Format = "0" };

    public static IReadOnlyList<VideoFilter> All { get; } =
    [
        new Look1("sharp", "Sharp pixels", "Shows game pixels as sharp, even squares.", "Sharp", false, [Part("soft", "Softness", "Softens the edges between pixels.", 0), Rows], null, Points),
        new Look1("handheld", "Handheld screen", "Simulates the LCD screen of a handheld console.", "Lcd", false,
        [
            Part("cells", "Subpixel strength", "How visible the red, green and blue subpixels are.", 0.6), Part("gaps", "Pixel grid", "How dark the lines between pixel rows are.", 0.8),
            new("bright", "Brightness", "Lower values keep the pixel structure visible in white areas.", 0.9, 0.4, 1.5, 0.05), Rows,
        ], null, Blocks),
        new Look1("vhs", "Video tape", "Simulates a worn VHS tape, with noise, colour bleed and jitter.", "Tape", true,
        [
            Part("wear", "Wear", "Noise, jitter and dropouts.", 0.35), Part("soft", "Softness", "How blurry the picture is.", 0.5), Part("bleed", "Colour bleed", "How far colours spread sideways.", 0.5),
            Part("head", "Head-switching noise", "Distortion at the bottom edge of the picture.", 0.6),
        ],
        [
            Preset("rented", "Rental tape", "A tape that has been played many times."), Preset("new", "New tape", "A clean recording.", ("wear", 0.1), ("soft", 0.35), ("bleed", 0.35), ("head", 0.3)),
            Preset("worn", "Worn out", "A heavily used tape.", ("wear", 0.9), ("soft", 0.8), ("bleed", 0.8), ("head", 1)),
        ]),
        new Look1("grain", "Film grain", "Adds natural film grain, especially useful for films with heavy noise reduction.", "Film", true,
        [
            Part("much", "Strength", "The amount of grain.", 0.4), new("size", "Size", "The size of the grain. Smaller for 35 mm, larger for 16 mm.", 1, 0.6, 3, 0.1), Part("colour", "Colour", "The amount of colour in the grain.", 0.3),
        ],
        [
            Preset("35", "35 mm", "Fine grain, for most films."), Preset("16", "16 mm", "Coarser grain, for documentaries and older series.", ("much", 0.65), ("size", 1.8)), Preset("8", "Super 8", "Very coarse grain, as in home movies.", ("much", 1), ("size", 2.8), ("colour", 0.6)),
        ]),
        new Look1("mono", "Black and white", "Converts any film to black and white.", "Mono", true,
        [
            new("film", "Film stock", "How colours are converted to grey.", 0, 0, 2, 1) { Names = ["Modern", "Red filter", "Early film"] },
            Part("contrast", "Contrast", "Deeper shadows and brighter highlights.", 0.35), Part("grain", "Grain", "The amount of grain.", 0.25), Part("tone", "Sepia", "Adds a warm brown tint.", 0),
        ],
        [
            Preset("classic", "Classic", "Neutral greys."), Preset("noir", "Noir", "Dark skies and high contrast.", ("film", 1), ("contrast", 0.85), ("grain", 0.4)), Preset("silent", "Silent film", "Early film with a sepia tint.", ("film", 2), ("contrast", 0.5), ("grain", 0.8), ("tone", 0.7)),
        ]),
    ];

    private sealed class LookPass(nint device, Look1 look) : Pass(device)
    {
        protected override void Draw(ID3D11DeviceContext context, ID3D11ShaderResourceView source, ID3D11RenderTargetView target, in FilterFrame f, IReadOnlyDictionary<string, double> v)
        {
            var i = 0;
            foreach (var s in look.Settings.Take(4)) C.P[0][i++] = (float)v[s.Id];
            if (look._grid is { } grid && grid(f, v) is var (columns, lines)) C.Grid = new(columns, lines);
            Step(context, look._shader, target, f.TargetWidth, f.TargetHeight, source);
        }
    }
}
