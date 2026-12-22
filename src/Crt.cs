using System.Numerics;
using Vortice.Direct3D11;

namespace VibeCast.Filters;

/// <summary>A picture tube, see shaders/crt.hlsl for how it is made.</summary>
public sealed class Crt : VideoFilter
{
    public override string Id => "crt";
    public override string Name => "Picture tube";
    public override string Help => "Every line of the beam and every phosphor behind the mask, worked out for the exact pixels of this screen. In HDR they shine as brightly as on a real tube.";

    internal static readonly string[] Masks = ["None", "Aperture grille", "Slot mask", "Shadow mask"], Signals = ["RGB", "S-Video", "Composite", "Antenna"], Colours = ["As they are", "American tube", "Japanese tube", "European tube"];
    internal static readonly int[] LineCounts = [0, 240, 360, 480, 576, 720];

    public override IReadOnlyList<FilterSetting> Settings { get; } =
    [
        new("mask", "Phosphors", "How the colours are arranged behind the glass. Stripes for Trinitron tubes, slots for most televisions, dots for monitors.", 2, 0, 3, 1) { Names = Masks },
        new("size", "Phosphor size", "100% is a large television. Smaller is a finer tube, if the screen has the pixels for it.", 1, 0.5, 3, 0.1),
        new("strength", "Phosphor strength", "How dark it is between the phosphors.", 0.9, 0, 1, 0.05),
        new("bloom", "Phosphors grow with light", "How much more room each phosphor takes the brighter it is. At 0% they only grow when the screen can't show their light otherwise, which in HDR is almost never.", 0, 0, 1, 0.05),
        new("apart", "Keep phosphors apart in white", "White gets no brighter than the screen can show with dark left between the phosphors. The less bright the screen, the darker the picture, most of all without HDR.", 0, 0, 1, 1) { Names = ["No", "Yes"] },
        new("lines", "Gaps between lines", "How thin the beam is, and so how dark it gets between two lines.", 0.6, 0, 1, 0.05),
        new("count", "Lines for films", "How many lines the tube has when the picture brings none of its own, as games do.", 3, 0, 5, 1) { Names = ["As many as fit", "240", "360", "480", "576", "720"] },
        new("signal", "Cable", "How the picture reaches the tube. Many games were drawn for a composite cable, which mixes neighbouring pixels.", 1, 0, 3, 1) { Names = Signals },
        new("sharp", "Focus", "How small the spot of the beam is from left to right.", 0.6, 0, 1, 0.05),
        new("glow", "Glow", "Light that scatters in the glass around bright things.", 0.35, 0, 1, 0.05),
        new("bend", "Curved glass", "0% is a flat tube.", 0.35, 0, 1, 0.05),
        new("warp", "Phosphors bend with the glass", "As on a real tube. The bent rows don't fit the pixels of this screen, which shows as curved lines in bright scenes, most of all near the corners.", 0, 0, 1, 1) { Names = ["No", "Yes"] },
        new("shade", "Darker corners", "A tube is a little darker where the beam travels further.", 0.3, 0, 1, 0.05),
        new("align", "Colour misalignment", "Red and blue miss green a little, as on a tube that was moved around a lot.", 0, 0, 1, 0.05),
        new("after", "Afterglow", "How long phosphors go on shining.", 0, 0, 0.9, 0.05),
        new("colours", "Phosphor colours", "The red, green and blue of old tubes are not those of today.", 0, 0, 3, 1) { Names = Colours },
        new("vivid", "Colour strength", "100% keeps the colours as the picture has them. White and grey stay as they are at any strength.", 1, 0.5, 1.6, 0.05),
        new("gamma", "Contrast", "2.2 keeps dark parts as they are. A real tube is near 2.4.", 2.3, 1.8, 2.8, 0.05) { Format = "0.00" },
        new("bright", "Brightness", "On an HDR screen, 100% keeps all of the phosphors' structure. On others, less light leaves more of it in white areas.", 0.85, 0.4, 2, 0.05),
    ];

    private static FilterPreset Preset(string id, string name, string help, params (string Id, double Value)[] values) => new(id, name, help, values.ToDictionary(v => v.Id, v => v.Value));
    public override IReadOnlyList<FilterPreset> Presets { get; } =
    [
        Preset("tv", "Living room television", "A good television of the nineties."),
        Preset("vivid", "Vivid television", "The living room television with rich, bright colours, and phosphors that swell with their light.", ("vivid", 1.3), ("bright", 1), ("bloom", 0.7), ("shade", 0.15)),
        Preset("trinitron", "Trinitron", "Fine unbroken stripes on almost flat glass.", ("mask", 1), ("size", 0.8), ("lines", 0.7), ("sharp", 0.75), ("bend", 0.1), ("shade", 0.15), ("glow", 0.25)),
        Preset("studio", "Studio monitor", "The sharp lines of a broadcast monitor, straight from the console's RGB output.", ("mask", 1), ("size", 0.6), ("lines", 0.9), ("signal", 0), ("sharp", 0.95), ("bend", 0), ("shade", 0), ("glow", 0.15), ("strength", 0.8)),
        Preset("megatron", "Megatron monitor", "Phosphors at full strength with nothing lit between them, and no glow. Darker without HDR, as the phosphors stay apart in white too. After the Sony Megatron shader of RetroArch.", ("mask", 1), ("size", 0.6), ("strength", 1), ("apart", 1), ("lines", 0.95), ("signal", 0), ("sharp", 0.8), ("glow", 0), ("bend", 0), ("shade", 0), ("colours", 1), ("bright", 1)),
        Preset("arcade", "Arcade cabinet", "Coarse, bright and glowing.", ("mask", 2), ("size", 1.5), ("lines", 0.75), ("signal", 0), ("sharp", 0.6), ("glow", 0.55), ("bend", 0.45)),
        Preset("computer", "Computer monitor", "Dots, and lines so close that they touch.", ("mask", 3), ("size", 0.7), ("lines", 0.3), ("signal", 0), ("sharp", 0.9), ("count", 5), ("bend", 0.3), ("glow", 0.2)),
        Preset("old", "Old portable", "A small worn tube on an antenna.", ("mask", 2), ("size", 1.6), ("lines", 0.45), ("signal", 3), ("sharp", 0.2), ("glow", 0.7), ("bend", 0.9), ("shade", 0.7), ("align", 0.5), ("after", 0.35), ("colours", 1)),
    ];

    public override IFilterPass Create(nint device) => new CrtPass(device);

    /// <summary>What the phosphors' red, green and blue are in the colours of today's screens, with their own white.</summary>
    internal static float[,] Matrix(int colours)
    {
        double[,] today = Primaries((0.64, 0.33), (0.30, 0.60), (0.15, 0.06), (0.3127, 0.3290));
        var tube = colours switch
        {
            1 => Primaries((0.630, 0.340), (0.310, 0.595), (0.155, 0.070), (0.3127, 0.3290)), // SMPTE C.
            2 => Primaries((0.625, 0.340), (0.280, 0.595), (0.155, 0.070), (0.2831, 0.2971)), // P22 phosphors, set to the bluish 9300 K of Japanese sets.
            3 => Primaries((0.640, 0.330), (0.290, 0.600), (0.150, 0.060), (0.3127, 0.3290)), // EBU.
            _ => today,
        };
        var m = Times(Inverse(today), tube);
        var top = Enumerable.Range(0, 3).Max(r => m[r, 0] + m[r, 1] + m[r, 2]); // White stays within the screen.
        var f = new float[3, 3];
        for (var r = 0; r < 3; r++) for (var c = 0; c < 3; c++) f[r, c] = (float)(m[r, c] / top);
        return f;
    }

    /// <summary>From the signal to the red, green and blue of the screen itself: BT.709 for an ordinary one, P3 for one with HDR.</summary>
    internal static float[,] ToScreen(int colours, FrameColour from, FrameColour to, double vivid = 1)
    {
        double[,] today = Primaries((0.64, 0.33), (0.30, 0.60), (0.15, 0.06), (0.3127, 0.3290)), film = Primaries((0.708, 0.292), (0.170, 0.797), (0.131, 0.046), (0.3127, 0.3290)), p3 = Primaries((0.680, 0.320), (0.265, 0.690), (0.150, 0.060), (0.3127, 0.3290));
        var m = new double[3, 3];
        var tube = Matrix(from == FrameColour.Pq ? 0 : colours); // An HDR film has more colours than any tube, and keeps them.
        for (var r = 0; r < 3; r++) for (var c = 0; c < 3; c++) m[r, c] = tube[r, c];
        // Away from grey by the same step for every colour. Before the colours of the screen, as those of an HDR screen have room for what BT.709 has not.
        double[] grey = from == FrameColour.Pq ? [0.2627, 0.6780, 0.0593] : [0.2126, 0.7152, 0.0722];
        var strong = new double[3, 3];
        for (var r = 0; r < 3; r++) for (var c = 0; c < 3; c++) strong[r, c] = (r == c ? vivid : 0) + (1 - vivid) * grey[c];
        m = Times(m, strong);
        if (to != FrameColour.Sdr) m = Times(Times(Inverse(p3), from == FrameColour.Pq ? film : today), m);
        var f = new float[3, 3];
        for (var r = 0; r < 3; r++) for (var c = 0; c < 3; c++) f[r, c] = (float)m[r, c];
        return f;
    }

    private static double[,] Primaries((double X, double Y) r, (double X, double Y) g, (double X, double Y) b, (double X, double Y) w)
    {
        double[,] p = { { r.X / r.Y, g.X / g.Y, b.X / b.Y }, { 1, 1, 1 }, { (1 - r.X - r.Y) / r.Y, (1 - g.X - g.Y) / g.Y, (1 - b.X - b.Y) / b.Y } };
        var i = Inverse(p);
        double[] white = [w.X / w.Y, 1, (1 - w.X - w.Y) / w.Y];
        for (var c = 0; c < 3; c++)
        {
            var s = i[c, 0] * white[0] + i[c, 1] * white[1] + i[c, 2] * white[2];
            for (var row = 0; row < 3; row++) p[row, c] *= s;
        }
        return p;
    }

    private static double[,] Times(double[,] a, double[,] b)
    {
        var m = new double[3, 3];
        for (var r = 0; r < 3; r++) for (var c = 0; c < 3; c++) for (var k = 0; k < 3; k++) m[r, c] += a[r, k] * b[k, c];
        return m;
    }

    private static double[,] Inverse(double[,] m)
    {
        double C(int r, int c) => m[(r + 1) % 3, (c + 1) % 3] * m[(r + 2) % 3, (c + 2) % 3] - m[(r + 1) % 3, (c + 2) % 3] * m[(r + 2) % 3, (c + 1) % 3];
        var d = m[0, 0] * C(0, 0) + m[0, 1] * C(0, 1) + m[0, 2] * C(0, 2);
        var i = new double[3, 3];
        for (var r = 0; r < 3; r++) for (var c = 0; c < 3; c++) i[c, r] = C(r, c) / d;
        return i;
    }

    private sealed class CrtPass(nint device) : Pass(device)
    {
        private Layer? _signal, _before, _sweep, _small, _glow, _wide;
        private long _last = -1;
        private (int, FrameColour, FrameColour, double)? _kind;
        private float[,] _matrix = Matrix(0);

        protected override void Draw(ID3D11DeviceContext context, ID3D11ShaderResourceView source, ID3D11RenderTargetView target, in FilterFrame f, IReadOnlyDictionary<string, double> v)
        {
            float V(string id) => (float)v[id];
            var film = f.Lines <= 0;
            var aspect = f.W / f.H;
            int lines = f.Lines, columns = f.Columns;
            if (film)
            {
                // Never so many that a line gets less than three pixels: it could not be drawn as one.
                lines = LineCounts[(int)V("count")] is > 0 and var n ? n : (int)f.H;
                lines = Math.Max(120, Math.Min(lines, (int)(f.H / 3)));
                columns = Math.Min((int)(lines * aspect * 1.6f), (int)f.W);
            }
            else if (columns <= 0) columns = (int)f.SourceW;
            C.Grid = new(columns, lines);

            // One phosphor triad in pixels. A whole number when nothing bends it, so that all are drawn alike. Two are enough for a very fine tube: red and blue share one.
            var wanted = f.H / 360 * V("size");
            var pitch = V("mask") == 3 ? Math.Max(4.5f, wanted) : wanted < 2 ? 2 : Math.Max(3, wanted); // Dots need more pixels than stripes to be round.
            if (V("mask") == 3)
            {
                // Rows of dots that lie almost as far apart as the lines would beat with them, in wide dark bands.
                var line = f.H / lines;
                var near = pitch * 0.866f / line;
                if (near is > 0.75f and < 1.35f) pitch = line / 0.866f * (0.75f * line / 0.866f >= 4 ? 0.75f : 1.35f);
            }
            var straight = V("bend") == 0 || V("warp") == 0;
            if (straight && V("mask") != 3) pitch = MathF.Round(pitch); // Dots keep the distance that was chosen for their rows.
            // Slots stand in every other column half a slot lower, so that there are two rows in the height of one, which must not beat with the lines either.
            var slot = pitch * 1.3f;
            if (slot / 2 * lines / f.H is > 0.7f and < 1.45f) slot = 1.4f * f.H / lines >= pitch ? 1.4f * f.H / lines : 2.9f * f.H / lines;
            if (V("mask") == 3)
            {
                // Rows of whole pixels, or a soft band would come back wherever a row falls between two.
                slot = straight ? MathF.Round(pitch * 0.866f) : pitch * 0.866f;
                if (straight) pitch = MathF.Round(pitch * 2) / 2;
            }
            // Stripes and slots start and end with a pixel, or a dark gap would be spread over two half lit ones.
            var parts = ScreenParts.Now;
            float shortest = 0.82f, top = 0;
            Vector3 centres = new Vector3(1, 3, 5) / 6 - parts / pitch;
            var narrowest = 0.25f;
            if (straight && V("mask") != 3)
            {
                (centres, narrowest) = ScreenParts.Stripes((int)pitch, parts);
                slot = 2 * MathF.Round(Math.Max(slot, 4) / 2);
                var gap = Math.Max(1, MathF.Round(slot * 0.14f));
                (shortest, top) = ((slot - gap) / slot, (slot - gap) / 2 / slot);
            }
            C.P[5] = new(0, slot, V("align") * 0.22f, top);
            C.P[6] = new(centres, narrowest);
            C.P[7] = new(V("mask") == 3 && pitch < 6 ? Vector3.Zero : parts, shortest); // The smallest dots would come out uneven: they are hardly larger than a pixel.
            var signal = (int)V("signal");
            var wide = columns / 320f; // What a cable blurs is a part of the picture, not a number of columns.
            var focus = V("sharp");
            var thin = V("lines");
            // The lines of a fine monitor stay apart in white too. That needs a screen that can go well above white, or it would only be darker.
            var apart = Math.Clamp((thin - 0.7f) / 0.3f, 0, 1) * Math.Clamp((C.Room - 1) / 3, 0, 1);
            C.P[0] = new(0.42f - 0.27f * thin, 0.52f - 0.14f * thin - 0.14f * apart, 0.62f - 0.34f * focus, signal switch { 0 => 0, 1 => 0.9f * wide, 2 => 2.1f * wide, _ => 3.4f * wide });
            var gain = V("bright");
            if (V("apart") > 0 && V("mask") > 0)
            {
                // The middle of a line is brighter than its mean. A screen with little room above white may fill a little more of a triad, or it would be very dark.
                var peak = Math.Max(1, 1 / (C.P[0].Y * 2.5066f));
                var filled = 0.55f - 0.15f * Math.Clamp((C.Room - 1) / 1.4f, 0, 1);
                gain = Math.Min(gain, C.Room * filled / peak);
            }
            C.P[1] = new(V("mask"), pitch, V("strength"), gain);
            var bend = V("bend");
            C.P[2] = new(0.045f * bend, 0.075f * bend, f.H * (0.004f + 0.05f * bend), 0.16f * V("glow"));
            C.P[3] = new(V("align") * wide * 1.1f, V("shade"), V("after"), V("gamma"));
            C.P[4] = new(aspect, signal switch { 0 or 1 => 0, 2 => 0.45f * wide, _ => 0.8f * wide }, 0.10f * V("glow"), straight ? 1 : 0);
            var kind = ((int)V("colours"), f.From, f.To, v["vivid"]);
            if (_kind != kind) (_kind, _matrix) = (kind, ToScreen(kind.Item1, f.From, f.To, kind.Item4));
            (C.M0, C.M1, C.M2) = (Row(0), Row(1), Row(2));
            C.M1.W = V("bloom");
            C.M0.W = !film && f.From == FrameColour.Sdr && (f.SourceW > columns * 1.4f || f.SourceH > lines * 1.4f) ? 1 : 0; // One axis may be finer alone.

            var keep = V("after") > 0;
            if (keep && _signal is not null) (_signal, _before) = (_before, _signal);
            var before = keep && _before is { } b && b.Width == columns && b.Height == lines && _last >= 0 && f.Number >= _last && f.Number - _last < 8 ? _before : null;
            if (before is null) C.P[3].Z = 0;
            if (f.Number == _last) C.P[3].Z = 0; // The same picture drawn again does not fade.
            _last = f.Number;
            var at = Fit(ref _signal, columns, lines);
            Step(context, "Signal", at.Target, columns, lines, source, before?.View);

            var width = (int)Math.Min(MathF.Ceiling(f.W), 4096);
            var sweep = Fit(ref _sweep, width, lines);
            Step(context, "Sweep", sweep.Target, width, lines, null, at.View);

            Layer? glow = null;
            if (V("glow") > 0)
            {
                // Two sizes of glow: a tight one, and from that a wide one.
                int gh = 180, gw = Math.Max(16, (int)(gh * aspect));
                C.P[5].X = 0.0034f;
                var small = Fit(ref _small, gw, gh);
                glow = Fit(ref _glow, gw, gh);
                Step(context, "GlowAcross", small.Target, gw, gh, null, at.View);
                Step(context, "GlowDown", glow.Target, gw, gh, null, small.View);
                C.P[5].X = 0.011f;
                var far = Fit(ref _wide, gw, gh);
                Step(context, "GlowAcross", small.Target, gw, gh, null, glow.View);
                Step(context, "GlowDown", far.Target, gw, gh, null, small.View);
                glow = far;
            }
            Step(context, "Tube", target, f.TargetWidth, f.TargetHeight, null, sweep.View, glow?.View ?? at.View);
        }

        private Vector4 Row(int r) => new(_matrix[r, 0], _matrix[r, 1], _matrix[r, 2], 0);

        public override void Dispose()
        {
            foreach (var l in new[] { _signal, _before, _sweep, _small, _glow, _wide }) l?.Dispose();
            base.Dispose();
        }
    }
}
