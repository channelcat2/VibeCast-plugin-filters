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
    private static (int, int) Points(FilterFrame f, IReadOnlyDictionary<string, double> v)
    {
        if (f.Lines <= 0) return Blocks(f, v);
        int Fine(float source, float room) { var by = 1; while (source / by > room) by++; return (int)(source / by); }
        return (Fine(f.SourceW, f.W), Fine(f.SourceH, f.H));
    }
    private static readonly FilterSetting Rows = new("rows", "Lines for films", "How many lines of pixels a film is cut into. Games bring their own.", 240, 120, 480, 20) { Format = "0" };

    public static IReadOnlyList<VideoFilter> All { get; } =
    [
        new Look1("sharp", "Sharp pixels", "Every pixel of a game as an even square with clean edges.", "Sharp", false, [Part("soft", "Softness", "How gently one pixel passes into the next.", 0), Rows], null, Points),
        new Look1("handheld", "Handheld screen", "The small screen of a handheld, with the red, green and blue of every pixel.", "Lcd", false,
        [
            Part("cells", "Colour stripes", "How clearly the three parts of a pixel show.", 0.6), Part("gaps", "Gaps between lines", "The dark line between two rows.", 0.8),
            new("bright", "Brightness", "Less light leaves more of the structure in white areas.", 0.9, 0.4, 1.5, 0.05), Rows,
        ], null, Blocks),
        new Look1("vhs", "Video tape", "A tape that was played many times: soft, noisy, with colours that run and lines that tremble.", "Tape", true,
        [
            Part("wear", "Wear", "Noise, trembling and lost lines.", 0.35), Part("soft", "Softness", "How much detail the tape lost.", 0.5), Part("bleed", "Running colours", "How far colours spread to the side.", 0.5),
            Part("head", "Torn lower edge", "Where the video heads take turns, at the bottom of the picture.", 0.6),
        ],
        [
            Preset("rented", "From the rental shop", "A tape with some evenings behind it."), Preset("new", "New tape", "A good recording.", ("wear", 0.1), ("soft", 0.35), ("bleed", 0.35), ("head", 0.3)),
            Preset("worn", "Worn out", "Recorded over again and again.", ("wear", 0.9), ("soft", 0.8), ("bleed", 0.8), ("head", 1)),
        ]),
        new Look1("grain", "Film grain", "The living grain of film. Makes pictures that were cleaned too much look natural again.", "Film", true,
        [
            Part("much", "Strength", "How strong the grain is.", 0.4), new("size", "Size", "Smaller for 35 mm, larger for 16 mm.", 1, 0.6, 3, 0.1), Part("colour", "Colour", "Grain in colour, or only light and dark.", 0.3),
        ],
        [
            Preset("35", "35 mm", "Fine, for most films."), Preset("16", "16 mm", "Coarser, for documentaries and old series.", ("much", 0.65), ("size", 1.8)), Preset("8", "Super 8", "Home films.", ("much", 1), ("size", 2.8), ("colour", 0.6)),
        ]),
        new Look1("mono", "Black and white", "Any film as if it had been made in black and white.", "Mono", true,
        [
            new("film", "Film stock", "Which colours turn light, and which turn dark.", 0, 0, 2, 1) { Names = ["Today's", "Red filter", "Early film"] },
            Part("contrast", "Contrast", "Deeper dark parts and brighter light ones.", 0.35), Part("grain", "Grain", "How strong the grain is.", 0.25), Part("tone", "Sepia", "A warm brown tone.", 0),
        ],
        [
            Preset("classic", "Classic", "Clean silver greys."), Preset("noir", "Noir", "Dark skies and hard light.", ("film", 1), ("contrast", 0.85), ("grain", 0.4)), Preset("silent", "Silent film", "Early film in brown.", ("film", 2), ("contrast", 0.5), ("grain", 0.8), ("tone", 0.7)),
        ]),
        new Look1("evening", "Evening", "Warmer and dimmer, with dark scenes still readable. For late hours.", "Evening", false,
        [
            Part("warm", "Warmth", "Takes away blue.", 0.4), new("bright", "Brightness", "How bright the whole picture is.", 0.75, 0.2, 1, 0.05), Part("lift", "Lighter dark parts", "Keeps dark scenes readable.", 0.3),
        ]),
        new Look1("crisp", "Crisp", "Brings out detail without halos, for soft pictures and old recordings.", "Crisp", false, [Part("sharp", "Sharpness", "How much detail is brought out.", 0.6), Part("colour", "Colour", "Stronger colours.", 0.1)]),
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
