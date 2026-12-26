using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using VibeCast;
using VibeCast.Filters;
using VibeCast.Filters.Tests;
using Vortice.Direct3D11;
using Vortice.DXGI;

// What the filters cost, and whether a change to them can be seen, without VibeCast and without a window.
//
//   Cost time [pace=60] [frames=150] [only=vivid,tv]   time of the graphics card and the processor for each picture, step by step. pace=0 is as fast as it goes.
//   Cost keep <folder>                                 the light of many pictures, to compare with
//   Cost films [pace=24] [only=restore,sharp]          the time of the Anime filter for films of many sizes
//   Cost draw <png> <height> <filter> <preset> <name>  one picture through a filter, kept in the folder VIBECAST_SHOTS
//   Cost compare <folder>                              how far the pictures of now are from those
//
// At a pace the card saves power and is slower than when it is busy, as in a game that needs little: that is the number that counts.
internal static class Program
{
    private sealed record Console_(string Name, int W, int H, int Lines, int Columns);
    private static readonly Console_[] Consoles =
    [
        new("SNES", 256, 224, 224, 256), new("PlayStation", 320, 240, 240, 320), new("N64 4x", 1280, 960, 240, 320), new("GameCube 3x", 1920, 1440, 480, 640),
    ];

    private static int Main(string[] args)
    {
        var given = args.Where(a => a.Contains('=')).Select(a => a.Split('=', 2)).ToDictionary(a => a[0], a => a[1]);
        using var bench = new Bench();
        switch (args.FirstOrDefault())
        {
            case "keep": Keep(bench, args[1], false); return 0;
            case "films": Films(bench, given); return 0;
            case "draw": Draw(bench, args); return 0;
            case "compare": Keep(bench, args[1], true); return 0;
            default: Time(bench, given); return 0;
        }
    }

    /// <summary>Something like a game: ground, sky, small letters, bright things on dark, strong colours and noise.</summary>
    private static (int, int, byte[]) Picture(int w, int h, int columns, int lines)
    {
        var b = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                int cx = x * columns / w, cy = y * lines / h; // The pixel of the console.
                double u = (x + 0.5) / w, v = (y + 0.5) / h;
                var n = (uint)(cx * 73856093 ^ cy * 19349663);
                n = (n ^ n >> 13) * 1274126177;
                var noise = (n >> 24) / 255.0;
                (double R, double G, double B) c = v < 0.45 ? (0.25 + 0.4 * v, 0.45 + 0.5 * v, 0.95) : (0.2 + 0.25 * noise, 0.45 + 0.3 * noise, 0.12);
                if (v is > 0.45 and < 0.62 && cx / 16 % 3 == 0) c = (0.85, 0.35 + 0.1 * noise, 0.1);
                if (v is > 0.62 and < 0.74 && cx / 12 % 2 == 0) c = (cx / 24 % 3) switch { 0 => (1, 0, 0), 1 => (0, 1, 0.1), _ => (0.1, 0.1, 1) };
                if (v is > 0.74 and < 0.84) c = (u, u, u);
                if (v is > 0.84 and < 0.98) c = (cx % 2 == 0 && cy % 4 < 3 && noise > 0.35) ? (1, 1, 1) : (0.02, 0.02, 0.05);
                if (v < 0.09) c = (cx * 7 + cy * 3) % 5 < 2 ? (1, 1, 0.9) : (0, 0, 0);
                if (Math.Pow((u - 0.7) * 1.33, 2) + Math.Pow(v - 0.25, 2) < 0.012) c = (1, 0.95, 0.6);
                var i = (y * w + x) * 4;
                (b[i], b[i + 1], b[i + 2], b[i + 3]) = ((byte)(c.B * 255), (byte)(c.G * 255), (byte)(c.R * 255), 255);
            }
        return (w, h, b);
    }

    private static FilterChoice Of(string preset) => preset == "sharp" ? new() { Filter = "sharp" } : new() { Filter = "crt", Preset = preset };
    private static VideoFilter Filter(string preset) => preset == "sharp" ? FiltersPlugin.Every.First(f => f.Id == "sharp") : new Crt();

    // ---- Time ----

    [DllImport("winmm")] private static extern uint timeBeginPeriod(uint ms);

    private static void Time(Bench bench, Dictionary<string, string> given)
    {
        timeBeginPeriod(1);
        var pace = double.Parse(given.GetValueOrDefault("pace", "60"));
        var frames = int.Parse(given.GetValueOrDefault("frames", "150"));
        var only = given.GetValueOrDefault("only", "sharp,vivid,tv,megatron,old").Split(',');
        var steps = new Dictionary<string, List<double>>();
        // One and the same set of clocks is asked again and again, some pictures later, so that nothing waits.
        const int Sets = 8, Most = 12;
        var disjoint = Enumerable.Range(0, Sets).Select(_ => bench.Device.CreateQuery(new QueryDescription(QueryType.TimestampDisjoint))).ToArray();
        var stamps = Enumerable.Range(0, Sets * Most).Select(_ => bench.Device.CreateQuery(new QueryDescription(QueryType.Timestamp))).ToArray();
        var names = Enumerable.Range(0, Sets).Select(_ => new List<string>()).ToArray();
        var set = 0;
        Pass.Mark = name => { bench.Context.End(stamps[set * Most + names[set].Count + 1]); names[set].Add(name); };

        foreach (var (screen, w, h, to) in new[] { ("4K HDR", 3840, 2160, FrameColour.Pq), ("4K SDR", 3840, 2160, FrameColour.Sdr), ("7680x2160 HDR", 7680, 2160, FrameColour.Pq) })
            foreach (var console in to == FrameColour.Pq && w == 3840 ? Consoles : Consoles[..1])
                foreach (var preset in only)
                {
                    var filter = Filter(preset);
                    var values = filter.Values(Of(preset));
                    var (pw, ph, bytes) = Picture(console.W, console.H, console.Columns, console.Lines);
                    using var source = bench.Load(pw, ph, bytes);
                    using var texture = bench.Device.CreateTexture2D(new Texture2DDescription(to == FrameColour.Pq ? Format.R10G10B10A2_UNorm : Format.B8G8R8A8_UNorm, (uint)w, (uint)h, 1, 1, BindFlags.RenderTarget));
                    using var target = bench.Device.CreateRenderTargetView(texture);
                    using var pass = filter.Create(bench.Device.NativePointer);
                    steps.Clear();
                    var (all, cpu) = (new List<double>(), new List<double>());
                    foreach (var n in names) n.Clear();
                    var clock = Stopwatch.StartNew();
                    for (var i = 0; i < frames + Sets; i++)
                    {
                        set = i % Sets;
                        if (i >= Sets) Collect(i > frames / 4);
                        names[set].Clear();
                        bench.Context.Begin(disjoint[set]);
                        bench.Context.End(stamps[set * Most]);
                        var began = Stopwatch.GetTimestamp();
                        var pw2 = h * 4f / 3;
                        pass.Draw(new FilterFrame
                        {
                            Context = bench.Context.NativePointer, Source = source.NativePointer, SourceWidth = pw, SourceHeight = ph, SourceW = pw, SourceH = ph, Target = target.NativePointer, TargetWidth = w, TargetHeight = h,
                            X = (w - pw2) / 2, W = pw2, H = h, From = FrameColour.Sdr, To = to, WhiteNits = 250, PeakNits = 1000, Lines = console.Lines, Columns = console.Columns, Time = i / 60.0, Number = i,
                        }, values);
                        var took = Stopwatch.GetElapsedTime(began).TotalMilliseconds;
                        bench.Context.End(disjoint[set]);
                        bench.Context.Flush();
                        if (i > frames / 4) cpu.Add(took);
                        if (pace > 0) while (clock.Elapsed.TotalSeconds < (i + 1) / pace) Thread.Sleep(1);
                    }
                    Console.WriteLine($"{screen,-14} {console.Name,-12} {preset,-9} card {Mid(all):0.000} ms, slowest {all.Max():0.000}, processor {Mid(cpu):0.000} | " + string.Join(", ", steps.Select(s => $"{s.Key} {Mid(s.Value):0.000}")));

                    void Collect(bool count)
                    {
                        QueryDataTimestampDisjoint d;
                        while (!bench.Context.GetData(disjoint[set], out d)) Thread.SpinWait(50);
                        ulong first = 0, last = 0;
                        for (var k = 0; k <= names[set].Count; k++)
                        {
                            ulong t;
                            while (!bench.Context.GetData(stamps[set * Most + k], out t)) Thread.SpinWait(50);
                            if (k == 0) first = last = t;
                            else if (!d.Disjoint && count)
                            {
                                var name = names[set][k - 1];
                                if (!steps.TryGetValue(name, out var list)) steps[name] = list = [];
                                list.Add((t - last) * 1000.0 / d.Frequency);
                            }
                            last = t;
                        }
                        if (!d.Disjoint && count) all.Add((last - first) * 1000.0 / d.Frequency);
                    }
                }
        Pass.Mark = null;
    }

    private static double Mid(List<double> v) { var s = v.Order().ToArray(); return s.Length == 0 ? 0 : s[s.Length / 2]; }

    /// <summary>What the Anime filter takes for a film of each size on a 4K screen, by the clock of the card.</summary>
    private static void Films(Bench bench, Dictionary<string, string> given)
    {
        timeBeginPeriod(1);
        var pace = double.Parse(given.GetValueOrDefault("pace", "24"));
        var filter = new Anime();
        using var disjoint = bench.Device.CreateQuery(new QueryDescription(QueryType.TimestampDisjoint));
        using var from = bench.Device.CreateQuery(new QueryDescription(QueryType.Timestamp));
        using var till = bench.Device.CreateQuery(new QueryDescription(QueryType.Timestamp));
        foreach (var preset in given.GetValueOrDefault("only", "restore,sharp").Split(','))
            foreach (var (w, h) in new[] { (640, 360), (720, 480), (1280, 720), (1920, 1080) })
            {
                var (pw, ph, bytes) = Picture(w, h, w, h);
                using var source = bench.Load(pw, ph, bytes);
                using var texture = bench.Device.CreateTexture2D(new Texture2DDescription(Format.R10G10B10A2_UNorm, 3840, 2160, 1, 1, BindFlags.RenderTarget));
                using var target = bench.Device.CreateRenderTargetView(texture);
                using var pass = new Pass(bench.Device.NativePointer, filter.Make()); // Without what makes it lighter by itself.
                var values = filter.Values(new() { Filter = "anime", Preset = preset });
                var (all, clock) = (new List<double>(), Stopwatch.StartNew());
                for (var i = 0; i < 40; i++)
                {
                    bench.Context.Begin(disjoint);
                    bench.Context.End(from);
                    pass.Draw(new FilterFrame { Context = bench.Context.NativePointer, Source = source.NativePointer, SourceWidth = pw, SourceHeight = ph, SourceW = pw, SourceH = ph, Target = target.NativePointer, TargetWidth = 3840, TargetHeight = 2160, W = 3840, H = 2160, WhiteNits = 203, Time = i / 24.0, Number = i }, values);
                    bench.Context.End(till);
                    bench.Context.End(disjoint);
                    QueryDataTimestampDisjoint d;
                    while (!bench.Context.GetData(disjoint, out d)) Thread.Sleep(0);
                    bench.Context.GetData(from, out ulong a);
                    bench.Context.GetData(till, out ulong b);
                    if (!d.Disjoint && i > 9) all.Add((b - a) * 1000.0 / d.Frequency);
                    if (pace > 0) while (clock.Elapsed.TotalSeconds < (i + 1) / pace) Thread.Sleep(1);
                }
                Console.WriteLine($"{preset,-8} {w}x{h}: {Mid(all):0.00} ms, slowest {all.Max():0.00}");
            }
    }

    private static void Draw(Bench bench, string[] args)
    {
        var picture = Bench.Open(args[1]);
        var h = int.Parse(args[2]);
        bench.Draw(FiltersPlugin.Every.First(f => f.Id == args[3]), new() { Filter = args[3], Preset = args[4] }, picture, h * 16 / 9, h, shot: args[5]);
    }

    // ---- The look ----

    private static void Keep(Bench bench, string folder, bool compare)
    {
        Directory.CreateDirectory(folder);
        var worst = 0.0;
        foreach (var console in Consoles)
        {
            var picture = Picture(console.W, console.H, console.Columns, console.Lines);
            foreach (var (to, peak) in new[] { (FrameColour.Pq, 1000f), (FrameColour.Pq, 600f), (FrameColour.Sdr, 0f) })
                foreach (var h in new[] { 2160, 1080 })
                    foreach (var preset in new Crt().Presets.Select(p => p.Id))
                    {
                        if (h == 1080 && (console.W > 640 || peak == 600) || peak == 600 && preset is not ("vivid" or "tv" or "megatron")) continue;
                        var name = $"{console.Name} {to}{peak} {h} {preset}";
                        var file = Path.Combine(folder, name + ".raw");
                        var light = bench.Draw(new Crt(), Of(preset), picture, h * 4 / 3, h, console.Lines, console.Columns, to, 250, peak).Light;
                        if (!compare) { File.WriteAllBytes(file, MemoryMarshal.AsBytes<float>(light).ToArray()); continue; }
                        var old = MemoryMarshal.Cast<byte, float>(File.ReadAllBytes(file)).ToArray();
                        // As steps of the curve the eye sees by, of 1023 in HDR and of 255 without.
                        double sum = 0, near = 0, most = 0, far = 0, a = 0, b = 0;
                        var bad = 0;
                        var both = new Lock();
                        Parallel.For(0, 32, part =>
                        {
                            var (sum1, most1, far1, bad1, a1, b1) = (0.0, 0.0, 0.0, 0, 0.0, 0.0);
                            for (var i = (int)((long)light.Length * part / 32); i < (int)((long)light.Length * (part + 1) / 32); i++)
                            {
                                a1 += light[i];
                                b1 += old[i];
                                if (light[i] == old[i]) continue;
                                var d = Math.Abs(Seen(light[i], to) - Seen(old[i], to));
                                sum1 += d * d;
                                most1 = Math.Max(most1, d);
                                far1 = Math.Max(far1, Math.Abs(light[i] - old[i]));
                                if (d > 3) bad1++;
                            }
                            lock (both) { sum += sum1; most = Math.Max(most, most1); far = Math.Max(far, far1); bad += bad1; a += a1; b += b1; }
                        });
                        near = Math.Sqrt(sum / light.Length);
                        worst = Math.Max(worst, near);
                        Console.WriteLine($"{name,-38} difference {near:0.00} steps, most {most:0.0} and {far:0.000}{(to == FrameColour.Pq ? " nits" : " of white")}, over 3 steps {100.0 * bad / light.Length:0.000}%, brightness {a / b:0.0000}");
                    }
        }
        if (compare) Console.WriteLine($"worst {worst:0.00} steps");
    }

    private static double Seen(double light, FrameColour to)
    {
        if (to == FrameColour.Sdr) return 255 * Math.Pow(Math.Max(light, 0), 1 / 2.2);
        var y = Math.Pow(Math.Clamp(light / 10000, 0, 1), 0.1593017578125);
        return 1023 * Math.Pow((0.8359375 + 18.8515625 * y) / (1 + 18.6875 * y), 78.84375);
    }
}
