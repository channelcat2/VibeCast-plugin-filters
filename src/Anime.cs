namespace VibeCast.Filters;

/// <summary>
/// Redraws old, small anime for a large screen with two small neural networks: one mends the lines, the other makes a picture twice as large out of it,
/// once or twice. They see the picture in the size it was made in. See tools/Nets for where they come from.
/// </summary>
public sealed class Anime : VideoFilter
{
    public override string Id => "anime";
    public override string Name => "Anime";
    public override string Help => "Redraws low-resolution anime with sharp, clean lines and less compression noise. Best for videos up to 1080p. Not for live-action films.";
    public override bool VideosOnly => true;

    internal const int Sharp = 0, Soft = 1;
    public override IReadOnlyList<FilterSetting> Settings { get; } =
    [
        new("restore", "Restore lines", "Redraws blurry and damaged lines. Best for DVDs and older videos. Turn it off to stay closer to the original.", 1, 0, 1, 1) { Names = ["Off", "On"] },
        new("style", "Style", "Sharp makes edges crisp. Soft is smoother, with fewer artifacts.", Soft, 0, 1, 1) { Names = ["Sharp", "Soft"] },
        new("strength", "Strength", "How much of the filter is mixed into the original picture.", 1, 0, 1, 0.05),
    ];

    public override IReadOnlyList<FilterPreset> Presets { get; } =
    [
        new("restore", "Restore", "For old, blurry or heavily compressed anime.", new Dictionary<string, double>()),
        new("sharp", "Sharp", "For anime in good quality. Close to the original, with sharper lines.", new Dictionary<string, double> { ["restore"] = 0, ["style"] = Sharp }),
        new("soft", "Soft", "For noisy anime. Smooth, without added sharpness.", new Dictionary<string, double> { ["restore"] = 0 }),
    ];

    public override IFilterPass Create(nint device)
    {
        var steps = new Steps();
        return new Pass(device, steps) { Pace = new(slow => steps.TooSlow = slow) };
    }
    public override WebFilter ForWeb(in FilterFrame frame, IReadOnlyDictionary<string, double> values) => Noted.Of(new Steps(), frame, values);

    /// <summary>For tools/Cost.</summary>
    internal Recipe Make() => new Steps();

    /// <summary>More lines than this are sharp already, and would take the graphics card too long.</summary>
    internal const int MostLines = 1200;
    /// <summary>How often a picture is made twice as large, so that no more than this is left to do.</summary>
    private const float Rest = 1.6f;

    private sealed class Steps : Recipe
    {
        private readonly Layer?[] _nets = new Layer?[8], _mend = new Layer?[2], _made = new Layer?[2];
        private Layer? _own, _mended;
        public int TooSlow;

        protected override void Draw(in FilterFrame f, IReadOnlyDictionary<string, double> v)
        {
            var enlarged = f.MadeWidth > 0 && f.MadeHeight > 0;
            // Never larger than it is seen: a small window needs less.
            var w = Math.Max(2, (int)MathF.Round(Math.Min(enlarged ? f.MadeWidth : f.SourceW, f.W)));
            var h = Math.Max(2, (int)MathF.Round(Math.Min(enlarged ? f.MadeHeight : f.SourceH, f.H)));
            var slow = Math.Max(f.TooSlow, TooSlow);
            var most = h > MostLines || slow > 2 ? 0 : slow > 0 ? 1 : 2;
            if (most == 0) { Show("Plain", f, Source); return; }

            C.P[0] = new((float)v["strength"], enlarged ? 1 : 0, 1, 0);
            C.P[1] = new(w, h, w, h);
            Step("Own", Fit(ref _own, w, h, false, 2), Source);
            var picture = _own!;
            if (v["restore"] > 0.5 && slow < 2)
            {
                // Two layers take turns, as each is only read by the next step.
                Step("Mend0", Fit(ref _mend[0], w, h, false, 3), null, picture);
                for (var i = 1; i < 8; i++) Step($"Mend{i}", Fit(ref _mend[i % 2], w, h, false, 3), null, _mend[(i + 1) % 2]);
                Step("Mend8", Fit(ref _mended, w, h, false, 2), null, _mend[1], picture);
                picture = _mended!;
            }
            var (net, large) = (v["style"] > 0.5 ? "Gentle" : "Crisp", picture);
            for (var i = 0; i < most && (i == 0 || Math.Min(f.W / w, f.H / h) > Rest); i++)
            {
                // The second time all is four times as large, so its layers are others.
                var (first, a, b, four) = i == 0 ? (0, 1, 2, 3) : (4, 5, 6, 7);
                Step(net + "0", Of(first, 4), null, large);
                Step(net + "1", Of(a, 4), null, _nets[first]);
                Step(net + "2", Of(b, 4), null, _nets[a]);
                Step(net + "3", Of(a, 4), null, _nets[b]);
                Step(net + "4", Of(b, 4), null, _nets[a]);
                Step(net + "5", Of(a, 4), null, _nets[b], _nets[first]);
                Step(net + "6", Of(four, 1), null, _nets[a]);
                (w, h) = (w * 2, h * 2);
                Step("Double", large = Fit(ref _made[i], w, h), null, _nets[four]);
            }
            (C.P[1].Z, C.P[1].W) = (w, h);
            Show("Finish", f, Source, large, picture, true);

            Layer Of(int at, int sheets) => Fit(ref _nets[at], w, h, false, sheets);
        }

        public override void Dispose()
        {
            foreach (var l in (Layer?[])[_own, _mended, .. _mend, .. _made, .. _nets]) l?.Dispose();
        }
    }
}
