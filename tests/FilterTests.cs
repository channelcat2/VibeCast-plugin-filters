using System.IO;
using Xunit;
using Xunit.Abstractions;

namespace VibeCast.Filters.Tests;

public sealed class FilterTests(ITestOutputHelper output) : IDisposable
{
    private static readonly VideoFilter[] All = FiltersPlugin.Every;
    private readonly Bench _bench = new();
    public void Dispose() => _bench.Dispose();

    private static (int, int, byte[]) Flat(int width, int height, byte r, byte g, byte b) => (width, height, Enumerable.Range(0, width * height).SelectMany(_ => new[] { b, g, r, (byte)255 }).ToArray());
    private static FilterChoice Of(string filter, string? preset = null, params (string Id, double Value)[] values) => new() { Filter = filter, Preset = preset, Values = values.ToDictionary(v => v.Id, v => v.Value) };

    private static float Mean(float[] light, int channel, int width, int x0, int x1, int y0, int y1)
    {
        double sum = 0;
        for (var y = y0; y < y1; y++) for (var x = x0; x < x1; x++) sum += light[(y * width + x) * 3 + channel];
        return (float)(sum / ((x1 - x0) * (y1 - y0)));
    }

    /// <summary>What an eye far away sees at a place: the light around it, with no hard border that would cut a line in two.</summary>
    private static float Seen(float[] light, int width, int x, int y, double sigma)
    {
        var r = (int)(sigma * 3.5);
        double sum = 0, all = 0;
        for (var j = -r; j <= r; j++)
            for (var i = -r; i <= r; i++)
            {
                var w = Math.Exp(-0.5 * (i * i + j * j) / (sigma * sigma));
                sum += w * light[((y + j) * width + x + i) * 3 + 1];
                all += w;
            }
        return (float)(sum / all);
    }

    /// <summary>A test picture. A real one can be given with VIBECAST_PICTURE.</summary>
    private static (int, int, byte[]) Picture(int width, int height)
    {
        if (Environment.GetEnvironmentVariable("VIBECAST_PICTURE") is { } file) return Bench.Open(file);
        var b = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var i = (y * width + x) * 4;
                (b[i], b[i + 1], b[i + 2], b[i + 3]) = ((byte)(x * 255 / width), (byte)(y * 255 / height), (byte)((x / 16 + y / 16) % 2 * 200), 255);
            }
        return (width, height, b);
    }

    [Theory]
    [InlineData(1, 0.3)] [InlineData(2, 0.3)] [InlineData(3, 0.3)] [InlineData(1, 0.7)] [InlineData(2, 0.7)] [InlineData(3, 0.7)] [InlineData(1, 1)] [InlineData(2, 1)] [InlineData(3, 1)]
    public void PhosphorsAndLinesKeepTheBrightness(int mask, double grey)
    {
        var level = (byte)Math.Round(255 * Math.Pow(grey, 1 / 2.2));
        foreach (var (size, bloom) in from z in new[] { 0.7, 1, 1.7 } from b in new[] { 0.0, 1 } select (z, b))
        {
            var choice = Of("crt", null, ("mask", mask), ("strength", 1), ("size", size), ("glow", 0), ("shade", 0), ("bend", 0), ("gamma", 2.2), ("bright", 1), ("signal", 0), ("bloom", bloom));
            var hdr = _bench.Draw(new Crt(), choice, Flat(256, 224, level, level, level), 2880, 2160, 224, 256, FrameColour.Pq, 200, 1600).Light;
            for (var c = 0; c < 3; c++) Assert.InRange(Mean(hdr, c, 2880, 1000, 1900, 700, 1500) / 200, grey * 0.96, grey * 1.04);
            var sdr = _bench.Draw(new Crt(), choice, Flat(256, 224, level, level, level), 2880, 2160, 224, 256).Light;
            for (var c = 0; c < 3; c++) Assert.InRange(Mean(sdr, c, 2880, 1000, 1900, 700, 1500), grey * 0.90, grey * 1.04); // Without room above white, a little is lost at the very top.
        }
    }

    [Fact]
    public void EachPhosphorShinesInItsOwnColour()
    {
        // Six pixels for a triad: red, green and blue peak one after the other, and are dark in between.
        var light = _bench.Draw(new Crt(), Of("crt", null, ("mask", 1), ("strength", 1), ("size", 1), ("glow", 0), ("shade", 0), ("bend", 0), ("bright", 1), ("signal", 0), ("lines", 0)), Flat(256, 224, 90, 90, 90), 2880, 2160, 224, 256).Light;
        for (var triad = 0; triad < 20; triad++)
        {
            int Peak(int c) => Enumerable.Range(1200 + triad * 6, 6).MaxBy(x => light[(1080 * 2880 + x) * 3 + c]) % 6;
            Assert.Equal(3, new[] { Peak(0) / 2, Peak(1) / 2, Peak(2) / 2 }.Distinct().Count());
            for (var c = 0; c < 3; c++) Assert.InRange(Enumerable.Range(1200 + triad * 6, 6).Min(x => light[(1080 * 2880 + x) * 3 + c]), 0, 0.002);
        }
    }

    /// <summary>In HDR a pixel between two others shines in one colour of the screen only, at full strength, and is black where no phosphor is.</summary>
    [Fact]
    public void PhosphorsArePureInHdr()
    {
        var light = _bench.Draw(new Crt(), Of("crt", "megatron", ("colours", 0)), Flat(256, 224, 255, 255, 255), 2880, 2160, 224, 256, FrameColour.Pq, 200, 4000).Light;
        double[,] toP3 = { { 1.343578, -0.282180, -0.061399 }, { -0.065297, 1.075788, -0.010490 }, { 0.002822, -0.019598, 1.016777 } };
        // The middle of a line, over one triad of four pixels.
        var row = Enumerable.Range(1070, 20).MaxBy(y => light[(y * 2880 + 1200) * 3]);
        for (var x = 0; x < 4; x++)
        {
            var i = (row * 2880 + 1200 + x) * 3;
            var p3 = Enumerable.Range(0, 3).Select(r => toP3[r, 0] * light[i] + toP3[r, 1] * light[i + 1] + toP3[r, 2] * light[i + 2]).ToArray();
            output.WriteLine(string.Join(" ", p3.Select(v => v.ToString("0.0"))));
            for (var c = 0; c < 3; c++) if (c == x) Assert.InRange(p3[c], 800, 4000); else Assert.InRange(p3[c], -8, 8);
        }
    }

    [Fact]
    public void StripesFitThePixelsOfEveryScreen()
    {
        foreach (var (id, _, parts) in ScreenParts.All)
            for (var pitch = 2; pitch <= 18; pitch++)
            {
                var (centres, width) = ScreenParts.Stripes(pitch, parts);
                float[] at = [centres.X * pitch + parts.X, centres.Y * pitch + parts.Y, centres.Z * pitch + parts.Z];
                output.WriteLine($"{id} {pitch}: width {width * pitch}, at {string.Join(" ", at.Select(a => a.ToString("0.00")))}");
                foreach (var c in new[] { centres.X, centres.Y, centres.Z }) Assert.Equal(0, Math.Abs((c * pitch - width * pitch / 2) - MathF.Round(c * pitch - width * pitch / 2)), 3);
                Array.Sort(at);
                Assert.InRange(new[] { at[1] - at[0], at[2] - at[1], at[0] + pitch - at[2] }.Max(), 0, pitch / 3f + 0.76f);
            }
        // A triad of four pixels is the even one: a dark pixel, and the same way between all colours.
        var four = ScreenParts.Stripes(4, ScreenParts.All[0].At).Centres * 4;
        Assert.Equal(new(0.5f, 1.5f, 2.5f), four);
        var oled = ScreenParts.Stripes(4, ScreenParts.All[1].At).Centres * 4;
        Assert.Equal(new(0.5f, 2.5f, 1.5f), oled);
    }

    [Theory]
    [InlineData(1920, 1080)] [InlineData(2560, 1440)] [InlineData(3840, 2160)] [InlineData(1366, 768)]
    public void ShowsNoMoire(int width, int height)
    {
        // A plain grey stays plain when looked at from far, on curved glass too, where every line and phosphor has its own size.
        List<string> bad = [];
        foreach (var (mask, grey, lines, columns, bloom) in from b in new[] { 0.0, 1 } from m in new[] { 1.0, 2, 3 } from g in new byte[] { 60, 90, 115, 130, 140, 150, 165, 190, 230 } from l in new[] { (224, 256), (0, 0) } select (m, g, l.Item1, l.Item2, b))
        {
            var light = _bench.Draw(new Crt(), Of("crt", null, ("mask", mask), ("strength", 1), ("glow", 0), ("shade", 0), ("bend", 0.5), ("bloom", bloom)), Flat(256, 224, grey, grey, grey), width, height, lines, columns).Light;
            var blocks = (from ty in Enumerable.Range(16, 32) from tx in Enumerable.Range(16, 32) select Seen(light, width, tx * width / 64, ty * height / 64, height * 0.008)).ToList();
            if (blocks.Max() / blocks.Min() > 1.04) bad.Add($"bloom {bloom}, mask {mask}, grey {grey}, {lines} lines: from {blocks.Min():0.000} to {blocks.Max():0.000}");
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    /// <summary>White areas show no curved bands on curved glass, also near the corners, and in every colour.</summary>
    [Theory]
    [InlineData(1920, 1080)] [InlineData(3840, 2160)]
    public void BrightScenesShowNoBands(int width, int height)
    {
        List<string> bad = [];
        foreach (var preset in new Crt().Presets)
            foreach (var (to, peak) in new[] { (FrameColour.Sdr, 0f), (FrameColour.Pq, 1000f), (FrameColour.Pq, 600f) })
                foreach (var grey in new byte[] { 200, 255 })
                {
                    var light = _bench.Draw(new Crt(), Of("crt", preset.Id, ("glow", 0), ("shade", 0), ("after", 0)), Flat(256, 224, grey, grey, grey), width, height, 0, 0, to, 200, peak).Light;
                    // What is brighter than the screen can be is cut off by the screen.
                    if (to == FrameColour.Pq) for (var i = 0; i < light.Length; i++) light[i] = Math.Min(light[i], 600);
                    for (var c = 0; c < 3; c++)
                    {
                        var channel = Enumerable.Range(0, width * height).SelectMany(i => new[] { 0, light[i * 3 + c], 0 }).ToArray();
                        var blocks = (from ty in Enumerable.Range(5, 55) from tx in Enumerable.Range(4, 57) where ty % 3 == 0 || tx % 3 == 0 select Seen(channel, width, tx * width / 64, ty * height / 64, height * 0.006)).ToList();
                        if (blocks.Max() / blocks.Min() > 1.03) bad.Add($"{preset.Id}, {to} {peak}, grey {grey}, colour {c}: from {blocks.Min():0.000} to {blocks.Max():0.000}");
                    }
                }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    [Fact]
    public void EveryFilterDrawsAndLeavesBlackBarsBlack()
    {
        foreach (var f in All)
            foreach (var to in new[] { FrameColour.Sdr, FrameColour.Pq })
            {
                var preset = f.Presets.FirstOrDefault()?.Id;
                foreach (var (lines, columns, picture) in new[] { (224, 256, Picture(256, 224)), (0, 0, Picture(1280, 720)) })
                {
                    var light = _bench.Draw(f, Of(f.Id, preset), picture, 1920, 1080, lines, columns, to, times: 1, boxed: true).Light;
                    Assert.InRange(Mean(light, 0, 1920, 0, 230, 0, 1080), 0, to == FrameColour.Pq ? 0.05 : 0.0005);
                    var middle = Mean(light, 1, 1920, 700, 1200, 300, 800) / (to == FrameColour.Pq ? 200 : 1);
                    Assert.True(middle is > 0.02f and < 0.8f, $"{f.Id} {to}: {middle}");
                    Assert.DoesNotContain(light, float.IsNaN);
                }
            }
    }

    /// <summary>The modern filters keep black black, never exceed the screen, and leave a white picture even and about as bright as it was.</summary>
    [Fact]
    public void ModernFiltersAreSafe()
    {
        const int w = 1280, h = 720;
        // Half black and half white with a sharp edge between them, which shows halos, and a whole picture of one tone.
        var edge = (w, h, Enumerable.Range(0, w * h).SelectMany(i => { var v = (byte)(i % w < w / 2 ? 70 : 170); return new[] { v, v, v, (byte)255 }; }).ToArray());
        foreach (var f in Modern.All)
            foreach (var p in f.Presets.Select(p => p.Id).DefaultIfEmpty(null))
                foreach (var to in new[] { FrameColour.Sdr, FrameColour.Pq })
                {
                    var one = to == FrameColour.Pq ? 200f : 1;
                    var name = $"{f.Id} {p} {to}";
                    var black = _bench.Draw(f, Of(f.Id, p), Flat(w, h, 0, 0, 0), w, h, to: to, peak: 1000).Light;
                    Assert.True(black.Max() < 0.004 * one, $"{name}: black is {black.Max()}");
                    var white = _bench.Draw(f, Of(f.Id, p), Flat(w, h, 255, 255, 255), w, h, to: to, peak: 1000).Light;
                    var middle = Mean(white, 1, w, 600, 680, 330, 390) / one;
                    Assert.True(middle is > 0.65f and < 1.9f && white.Max() <= 1010, $"{name}: white is {middle}, at most {white.Max()}");
                    var both = _bench.Draw(f, Of(f.Id, p), edge, w, h, to: to, peak: 1000).Light;
                    // Away from the lens, which is meant to glow, no place beside the edge may differ much from one further off.
                    if (f.Id == "lens") continue;
                    foreach (var (near, far) in new[] { (w / 2 - 14, w / 2 - 250), (w / 2 + 14, w / 2 + 250) })
                    {
                        float a = Mean(both, 1, w, near - 6, near + 6, 340, 380), b = Mean(both, 1, w, far - 6, far + 6, 340, 380);
                        output.WriteLine($"{name}: {a / one:0.000} beside the edge, {b / one:0.000} away");
                        Assert.InRange(a / b, 0.94, 1.06);
                    }
                }
    }

    [Fact]
    public void SettingsAndPresetsFitTogether()
    {
        foreach (var f in All)
        {
            Assert.Equal(f.Settings.Count, f.Settings.Select(s => s.Id).Distinct().Count());
            foreach (var s in f.Settings) { Assert.InRange(s.Default, s.Least, s.Most); if (s.Names is { } n) Assert.Equal(n.Length - 1, s.Most); }
            foreach (var p in f.Presets) foreach (var (id, v) in p.Values) { var s = Assert.Single(f.Settings, s => s.Id == id); Assert.InRange(v, s.Least, s.Most); }
        }
    }

    [Fact]
    public void JapaneseTubesAreBluer()
    {
        var m = Crt.Matrix(2);
        Assert.True(m[2, 0] + m[2, 1] + m[2, 2] > 1.15 * (m[0, 0] + m[0, 1] + m[0, 2]));
        var white = Crt.ToScreen(0, FrameColour.Pq, FrameColour.Pq);
        for (var r = 0; r < 3; r++) Assert.Equal(1, white[r, 0] + white[r, 1] + white[r, 2], 3);
        var same = Crt.Matrix(0);
        for (var r = 0; r < 3; r++) for (var c = 0; c < 3; c++) Assert.Equal(r == c ? 1 : 0, same[r, c], 4);
    }

    [Fact]
    public void TimeForEachPictureIn4K()
    {
        foreach (var f in All)
            foreach (var (what, lines, columns, picture) in new[] { ("game", 224, 256, Picture(256, 224)), ("film", 0, 0, Picture(3840, 2160)) })
                output.WriteLine($"{f.Id} {what}: {_bench.Draw(f, Of(f.Id, f.Presets.FirstOrDefault()?.Id), picture, 3840, 2160, lines, columns, FrameColour.Pq, times: Environment.GetEnvironmentVariable("VIBECAST_SOFTWARE") == "1" ? 3 : 100).Milliseconds:0.00} ms");
    }

    /// <summary>The curves of the screen are worked out in a quicker way than by their formulas, which must not be seen. The noise on them is one step at most.</summary>
    [Fact]
    public void TheCurvesOfTheScreenAreRight()
    {
        for (var g = 0; g < 256; g += 5)
        {
            var light = Math.Pow(g / 255.0, 2.2);
            var hdr = _bench.Draw(Look1.All.First(f => f.Id == "sharp"), Of("sharp"), Flat(16, 16, (byte)g, (byte)g, (byte)g), 64, 64, 16, 16, FrameColour.Pq, 1000).Light;
            Assert.InRange(Steps(Mean(hdr, 1, 64, 0, 64, 0, 64)) - Steps(light * 1000), -0.35, 0.35);
            var sdr = _bench.Draw(Look1.All.First(f => f.Id == "sharp"), Of("sharp"), Flat(16, 16, (byte)g, (byte)g, (byte)g), 64, 64, 16, 16).Light;
            Assert.InRange(255 * Math.Pow(Mean(sdr, 1, 64, 0, 64, 0, 64), 1 / 2.2) - g, -0.35, 0.35);
        }

        static double Steps(double nits) { var y = Math.Pow(nits / 10000, 0.1593017578125); return 1023 * Math.Pow((0.8359375 + 18.8515625 * y) / (1 + 18.6875 * y), 78.84375); }
    }

    /// <summary>A wide cable and a narrow spot together, at the most columns: the sum along a line must neither end nor run away.</summary>
    [Fact]
    public void EveryCableKeepsTheBrightness()
    {
        foreach (var (columns, lines) in new[] { (160, 144), (256, 224), (640, 480), (1024, 768) })
            for (var signal = 0; signal < 4; signal++)
                foreach (var sharp in new[] { 0.0, 0.6, 1 })
                {
                    var light = _bench.Draw(new Crt(), Of("crt", null, ("mask", 0), ("glow", 0), ("shade", 0), ("bend", 0), ("gamma", 2.2), ("bright", 1), ("lines", 0), ("signal", signal), ("sharp", sharp)), Flat(columns, lines, 180, 120, 60), 1440, 1080, lines, columns).Light;
                    foreach (var (c, v) in new[] { (0, 180), (1, 120), (2, 60) }) Assert.InRange(Mean(light, c, 1440, 500, 900, 400, 700) / Math.Pow(v / 255.0, 2.2), 0.95, 1.05);
                }
    }

    [Fact]
    public void KeepsPicturesToLookAt()
    {
        if (Bench.Shots is null) return;
        var picture = Picture(256, 224);
        var film = Environment.GetEnvironmentVariable("VIBECAST_FILM") is { } file ? Bench.Open(file) : Picture(1920, 1080);
        foreach (var f in All.Where(f => Environment.GetEnvironmentVariable("VIBECAST_ONLY") is not { } only || only.Split(',').Contains(f.Id)))
            foreach (var p in f.Presets.Select(p => p.Id).DefaultIfEmpty(null))
            {
                _bench.Draw(f, Of(f.Id, p), picture, 2880, 2160, 224, 256, shot: $"game-{f.Id}-{p}", times: 3);
                _bench.Draw(f, Of(f.Id, p), film, 3840, 2160, shot: $"film-{f.Id}-{p}", times: 3);
            }
        _bench.Draw(new Crt(), Of("crt", "tv"), picture, 2880, 2160, 224, 256, FrameColour.Pq, shot: "game-hdr", times: 3);
    }

    /// <summary>Raw light for comparing with other filters: VIBECAST_RAW is a folder.</summary>
    [Fact]
    public void KeepsLightToCompare()
    {
        if (Environment.GetEnvironmentVariable("VIBECAST_RAW") is not { } folder) return;
        foreach (var (name, picture) in new[] { ("picture", Picture(256, 224)), ("white", Flat(256, 224, 255, 255, 255)) })
            foreach (var preset in new[] { "studio", "megatron", "trinitron", "tv" })
                foreach (var to in new[] { FrameColour.Sdr, FrameColour.Pq })
                {
                    var light = _bench.Draw(new Crt(), Of("crt", preset), picture, 2880, 2160, 224, 256, to, 200, 1000).Light;
                    File.WriteAllBytes(Path.Combine(folder, $"{name}-{preset}-{to}.raw"), System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(light).ToArray());
                }
    }

    /// <summary>An emulator that draws finer than its console smooths letters and textures. On the tube they must be as clear as the console's own.</summary>
    [Theory, InlineData(3), InlineData(4), InlineData(6)]
    public void FinerPicturesStayClear(int finer)
    {
        const int W = 320, H = 240;
        static byte Shade(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? (byte)20 : x < W / 2 ? (byte)(x % 3 == 0 ? 230 : 20) : (byte)(y % 3 == 0 ? 230 : 20); // Lines of one pixel.
        byte[] Drawn(int n)
        {
            var bytes = new byte[W * n * H * n * 4];
            for (var y = 0; y < H * n; y++)
                for (var x = 0; x < W * n; x++)
                {
                    double u = (x + 0.5) / n - 0.5, v = (y + 0.5) / n - 0.5;
                    int i = (int)Math.Floor(u), j = (int)Math.Floor(v);
                    double a = u - i, b = v - j;
                    var c = (byte)Math.Round((Shade(i, j) * (1 - a) + Shade(i + 1, j) * a) * (1 - b) + (Shade(i, j + 1) * (1 - a) + Shade(i + 1, j + 1) * a) * b);
                    var at = (y * W * n + x) * 4;
                    (bytes[at], bytes[at + 1], bytes[at + 2], bytes[at + 3]) = (c, c, c, 255);
                }
            return bytes;
        }
        var own = _bench.Draw(new Crt(), Of("crt", "studio"), (W, H, Drawn(1)), 1440, 1080, H, W).Light;
        var fine = _bench.Draw(new Crt(), Of("crt", "studio"), (W * finer, H * finer, Drawn(finer)), 1440, 1080, H, W).Light;
        double Apart(float[] l) // How much the lines stand out from what is between them.
        {
            double sum = 0, square = 0, n = 0;
            for (var i = 0; i < l.Length; i++) { sum += l[i]; square += (double)l[i] * l[i]; n++; }
            return Math.Sqrt(square / n - sum / n * (sum / n));
        }
        output.WriteLine($"{finer} times: {Apart(fine):0.0000}, the console's own {Apart(own):0.0000}");
        Assert.InRange(Apart(fine) / Apart(own), 0.92, 1.05);
        Assert.InRange(fine.Average() / own.Average(), 0.93, 1.07);
    }

    /// <summary>A pixel of a game keeps its own colour up to its edge, and edges are one pixel of the screen at most. Also at sizes that don't divide evenly.</summary>
    [Theory]
    [InlineData(1280, 1120, 256, 224)]
    [InlineData(1411, 1080, 256, 224)]
    [InlineData(2880, 2160, 1024, 896)] // Finer tilted ground.
    public void SharpPixelsKeepTheirColours(int width, int height, int w, int h)
    {
        var random = new Random(5);
        var bytes = Enumerable.Range(0, w * h).SelectMany(_ => new[] { (byte)(random.Next(2) * 255), (byte)(random.Next(2) * 255), (byte)(random.Next(2) * 255), (byte)255 }).ToArray();
        var (light, _) = _bench.Draw(Look1.All.First(f => f.Id == "sharp"), Of("sharp"), (w, h, bytes), width, height, 224, 256, shot: $"sharp{width}");
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                double u = (x + 0.5) * w / width, v = (y + 0.5) * h / height;
                double nearX = Math.Abs(u - Math.Round(u)) * width / w, nearY = Math.Abs(v - Math.Round(v)) * height / h; // Pixels of the screen to the next edge.
                if (nearX < 0.51 || nearY < 0.51) continue;
                for (var c = 0; c < 3; c++) Assert.InRange(light[(y * width + x) * 3 + c] - bytes[((int)v * w + (int)u) * 4 + 2 - c] / 255f, -0.03f, 0.03f);
            }
    }

    /// <summary>In HDR too, the phosphors of the vivid television take more room the brighter they are. Those of the living room keep their size there.</summary>
    [Fact]
    public void PhosphorsGrowWithLight()
    {
        byte[] greys = [40, 90, 140, 190, 255];
        double[] Sizes(string preset) => [.. greys.Select(g =>
        {
            var light = _bench.Draw(new Crt(), Of("crt", preset, ("glow", 0), ("shade", 0), ("bend", 0)), Flat(256, 224, g, g, g), 2880, 2160, 224, 256, FrameColour.Pq, 250, 1000, shot: $"phosphors-{preset}-{g}").Light;
            // Along the middle of a line, how much of the width shines, counting a half lit pixel as half.
            var row = Enumerable.Range(1070, 20).MaxBy(y => Enumerable.Range(1200, 60).Sum(x => light[(y * 2880 + x) * 3 + 1]));
            var green = Enumerable.Range(1200, 60).Select(x => light[(row * 2880 + x) * 3 + 1]).ToArray();
            var dark = green.Min();
            return green.Sum(v => (v - dark) / (green.Max() - dark)) / 60;
        })];
        double[] living = Sizes("tv"), vivid = Sizes("vivid");
        output.WriteLine($"living room {string.Join(" ", living.Select(v => v.ToString("0.00")))}, vivid {string.Join(" ", vivid.Select(v => v.ToString("0.00")))}");
        Assert.InRange(living.Max() / living.Min(), 1, 1.05);
        for (var i = 1; i < vivid.Length; i++) Assert.True(vivid[i] > vivid[i - 1] * 1.02);
        Assert.True(vivid[^1] > vivid[0] * 1.35);
    }

    [Fact]
    public void StrongerColoursLeaveGreyGrey()
    {
        foreach (var to in new[] { FrameColour.Sdr, FrameColour.Pq })
        {
            float[] Of3(double vivid, byte r, byte g, byte b) { var l = _bench.Draw(new Crt(), Of("crt", "vivid", ("vivid", vivid)), Flat(256, 224, r, g, b), 1440, 1080, 224, 256, to, 250, 1000).Light; return [.. Enumerable.Range(0, 3).Select(c => Mean(l, c, 1440, 500, 950, 350, 750))]; }
            static double Strength(float[] c) => (c.Max() - c.Min()) / c.Max();
            foreach (var (r, g, b) in new (byte, byte, byte)[] { (120, 160, 80), (90, 150, 220), (200, 150, 120) }) Assert.True(Strength(Of3(1.3, r, g, b)) > Strength(Of3(1, r, g, b)) * 1.02);
            Assert.InRange(Strength(Of3(1.3, 150, 150, 150)), 0, 0.02);
        }
    }

    /// <summary>The Megatron monitor keeps every step between dark and white, and its phosphors stay apart in white, with HDR and without.</summary>
    [Fact]
    public void MegatronIsNotBlownOut()
    {
        foreach (var (to, peak) in new[] { (FrameColour.Sdr, 0f), (FrameColour.Pq, 600f), (FrameColour.Pq, 1000f) })
        {
            var white = 0f;
            foreach (var g in new byte[] { 255, 60, 140, 200 })
            {
                var one = to == FrameColour.Pq ? 250 : 1;
                var light = _bench.Draw(new Crt(), Of("crt", "megatron"), Flat(256, 224, g, g, g), 2880, 2160, 224, 256, to, 250, peak, shot: $"mega2-{to}{peak}-{g}").Light;
                var part = Enumerable.Range(1000, 97).SelectMany(y => Enumerable.Range(1200, 240).Select(x => light[(y * 2880 + x) * 3 + 1] / one)).Order().ToArray();
                float mean = part.Average(), dark = part[part.Length / 20], bright = part[part.Length * 19 / 20];
                output.WriteLine($"{to}{peak} grey {g}: mean {mean:0.000}, dark {dark:0.000}, bright {bright:0.000}, contrast {(bright - dark) / mean:0.00}");
                if (g == 255) white = mean;
                Assert.InRange(mean / white / Math.Pow(g / 255.0, 2.3), 0.94, 1.06); // White that is cut off would be too dark for the greys.
                Assert.True((bright - dark) / mean > 1.4);
            }
        }
    }

    private static string Shaders([System.Runtime.CompilerServices.CallerFilePath] string file = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "src", "shaders"));

    [Fact]
    public void TheShadersOfTheWebAreUpToDate()
    {
        var text = string.Concat(new[] { "common.hlsli", "crt.hlsl", "looks.hlsl", "modern.hlsl", "anime.hlsli", "anime.hlsl", "nets.hlsl" }.Select(f => File.ReadAllText(Path.Combine(Shaders(), f)).Replace("\r", "")));
        var stamp = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text)));
        Assert.True(stamp == File.ReadAllText(Path.Combine(Shaders(), "web", "from.txt")).Trim(), "A shader was changed. Run tools/Glsl, so that websites get the same filters.");
    }

    /// <summary>Each filter with each preset gives a website steps that fit together, for a film between black bars and for a small window.</summary>
    [Fact]
    public void EveryFilterWorksForWebsites()
    {
        foreach (var filter in All)
            foreach (var preset in filter.Presets.Select(p => p.Id).DefaultIfEmpty(null))
                foreach (var (w, h, ph) in new[] { (3840, 2160, 1600), (1280, 720, 720), (640, 360, 360) })
                {
                    var frame = new FilterFrame
                    {
                        SourceWidth = 1920, SourceHeight = 1080, SourceW = 1920, SourceH = 1080, TargetWidth = w, TargetHeight = h, Y = (h - ph) / 2, W = w, H = ph,
                        From = FrameColour.Sdr, To = FrameColour.Sdr, WhiteNits = 203, PeakNits = 203,
                    };
                    var web = filter.ForWeb(frame, filter.Values(Of(filter.Id, preset)));
                    var name = $"{filter.Id} {preset} {w}x{h}";
                    Assert.True(web is { Turns.Count: > 0 }, name);
                    Assert.All(web!.Layers, l => Assert.True(l is { Width: > 0, Height: > 0 }, name));
                    foreach (var turn in web.Turns)
                    {
                        Assert.True(turn[^1].To == WebStep.Screen, name);
                        foreach (var s in turn)
                        {
                            Assert.Contains("#version 300 es", web.Shaders[s.Shader]);
                            Assert.All(new[] { s.To, s.A, s.B }, l => Assert.True(l < web.Layers.Count, name));
                            Assert.True(s.To == WebStep.Screen || s.To != s.A && s.To != s.B, name);
                            Assert.True(s.Constants.Length % 16 == 0 && web.TimeAt + 4 <= s.Constants.Length && web.NumberAt + 4 <= s.Constants.Length, name);
                        }
                    }
                }
    }

    // ---- Anime ----

    /// <summary>A drawing as large as asked for: flat colours with dark lines around them.</summary>
    private static (int, int, byte[]) Drawing(int w, int h)
    {
        var b = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                double u = (x + 0.5) / w * 16 / 9, v = (y + 0.5) / h, r = Math.Sqrt((u - 0.85) * (u - 0.85) + (v - 0.45) * (v - 0.45)), line = Math.Min(Math.Abs(r - 0.3), Math.Abs(v - 0.8 + 0.2 * u));
                var ink = Math.Clamp(line * 480 - 0.8, 0, 1); // About as wide as a pixel and a half of 480 lines.
                var (cr, cg, cb) = r < 0.3 ? (235, 190, 160) : v > 0.8 - 0.2 * u ? (60, 90, 150) : (170, 200, 220);
                var i = (y * w + x) * 4;
                (b[i], b[i + 1], b[i + 2], b[i + 3]) = ((byte)(20 + (cb - 20) * ink), (byte)(20 + (cg - 20) * ink), (byte)(20 + (cr - 20) * ink), 255);
            }
        return (w, h, b);
    }

    private static (int, int, byte[]) Halve((int W, int H, byte[] Bgra) p)
    {
        var (w, h) = (p.W / 2, p.H / 2);
        var b = new byte[w * h * 4];
        for (var i = 0; i < b.Length; i++)
        {
            var at = (i / 4 / w * 2 * p.W + i / 4 % w * 2) * 4 + i % 4;
            b[i] = (byte)((p.Bgra[at] + p.Bgra[at + 4] + p.Bgra[at + p.W * 4] + p.Bgra[at + p.W * 4 + 4] + 2) / 4);
        }
        return (w, h, b);
    }

    /// <summary>As VLC does it, with a mean of the four nearest pixels.</summary>
    private static (int, int, byte[]) Enlarge((int W, int H, byte[] Bgra) p, int w, int h)
    {
        var b = new byte[w * h * 4];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                double fx = (x + 0.5) * p.W / w - 0.5, fy = (y + 0.5) * p.H / h - 0.5;
                int ix = (int)Math.Floor(fx), iy = (int)Math.Floor(fy);
                (fx, fy) = (fx - ix, fy - iy);
                double At(int dx, int dy, int c) => p.Bgra[(Math.Clamp(iy + dy, 0, p.H - 1) * p.W + Math.Clamp(ix + dx, 0, p.W - 1)) * 4 + c];
                for (var c = 0; c < 4; c++) b[(y * w + x) * 4 + c] = (byte)Math.Round((At(0, 0, c) * (1 - fx) + At(1, 0, c) * fx) * (1 - fy) + (At(0, 1, c) * (1 - fx) + At(1, 1, c) * fx) * fy);
            }
        return (w, h, b);
    }

    private static double Apart(float[] a, float[] b, Func<int, bool>? where = null) =>
        Enumerable.Range(0, a.Length).Where(i => where?.Invoke(i / 3) ?? true).Average(i => Math.Abs(Math.Pow(a[i], 1 / 2.2) - Math.Pow(b[i], 1 / 2.2)) * 255);

    /// <summary>The networks are nearer to a large drawing than just enlarging the small one is, also when VLC has enlarged it before the filter gets it.</summary>
    [Theory, InlineData("sharp"), InlineData("soft")]
    public void AnimeFindsTheDrawingAgain(string preset)
    {
        const int W = 1280, H = 720;
        var small = Halve(Drawing(W, H));
        var large = _bench.Draw(FiltersPlugin.Every.First(f => f.Id == "anime"), new() { Filter = "anime", Values = new() { ["strength"] = 0 } }, Drawing(W, H), W, H).Light;
        var blurry = _bench.Draw(new Anime(), new() { Filter = "anime", Values = new() { ["strength"] = 0 } }, Enlarge(small, W, H), W, H).Light;
        var direct = _bench.Draw(new Anime(), Of("anime", preset), small, W, H, shot: $"anime {preset}").Light;
        var film = _bench.Draw(new Anime(), Of("anime", preset), Enlarge(small, W, H), W, H, made: (W / 2, H / 2)).Light;
        // Most of it is flat, so only the lines count: where enlarging alone makes a difference.
        bool Line(int i) => Enumerable.Range(i * 3, 3).Any(k => Math.Abs(Math.Pow(blurry[k], 1 / 2.2) - Math.Pow(large[k], 1 / 2.2)) * 255 > 4);
        var (was, now, both) = (Apart(blurry, large, Line), Apart(direct, large, Line), Apart(direct, film));
        output.WriteLine($"{preset}: {now:0.00} steps from the drawing at its lines, {was:0.00} without, {both:0.00} between a video and a film");
        Assert.True(now < was * 0.85, $"{now:0.00} steps from the drawing, and {was:0.00} without");
        Assert.True(both < 1, $"{both:0.00} steps between a video and the same film from VLC");
    }

    /// <summary>VLC draws subtitles on the enlarged film. In the size of the film they would be coarse, so they stay as they are.</summary>
    [Fact]
    public void AnimeLeavesSubtitlesAlone()
    {
        const int W = 1920, H = 1080;
        var (_, _, b) = Enlarge(Drawing(W / 3, H / 3), W, H);
        bool Letter(int x, int y) => y is > 900 and < 960 && x is > 600 and < 1300 && x % 23 < 5;
        bool Edge(int x, int y) => y is > 897 and < 963 && x is > 597 and < 1303 && (x + 3) % 23 < 11;
        for (var y = 890; y < 970; y++)
            for (var x = 590; x < 1310; x++)
                if (Edge(x, y)) (b[(y * W + x) * 4], b[(y * W + x) * 4 + 1], b[(y * W + x) * 4 + 2]) = Letter(x, y) ? ((byte)255, (byte)255, (byte)255) : ((byte)0, (byte)0, (byte)0);
        var before = _bench.Draw(new Anime(), new() { Filter = "anime", Values = new() { ["strength"] = 0 } }, (W, H, b), W, H, made: (W / 3, H / 3)).Light;
        var after = _bench.Draw(new Anime(), Of("anime", "restore"), (W, H, b), W, H, made: (W / 3, H / 3), shot: "anime subtitles").Light;
        var apart = Apart(before, after, i => Edge(i % W, i / W));
        Assert.True(apart < 1.5, $"subtitles changed by {apart:0.00} steps");
        Assert.True(Apart(before, after, i => i / W < 800) > 0.3, "the rest was left alone too");
    }

    /// <summary>A graphics card that is too slow gets less to do, step by step, and in the end nothing.</summary>
    [Fact]
    public void AnimeGetsLighterWhenItIsTooSlow()
    {
        int Steps(int slow, int lines = 480) => new Anime().ForWeb(new FilterFrame
        {
            SourceWidth = lines * 16 / 9, SourceHeight = lines, SourceW = lines * 16 / 9, SourceH = lines, TargetWidth = 3840, TargetHeight = 2160, W = 3840, H = 2160, WhiteNits = 203, PeakNits = 203, TooSlow = slow,
        }, new Anime().Values(new() { Filter = "anime", Preset = "restore" })).Turns[0].Count;
        Assert.Equal([27, 19, 10, 1, 1], Enumerable.Range(0, 5).Select(s => Steps(s)));
        Assert.Equal(1, Steps(0, 2160)); // Has all its lines already.
        Assert.True(Pace.TooLong([22, 21, 23], [41.7]));
        Assert.False(Pace.TooLong([12, 13, 90], [41.7]));
        Assert.True(Pace.TooLong([9, 9, 9], [16.7]));
        Assert.True(new Anime().VideosOnly);
        Assert.All(All.Where(f => f.Id != "anime"), f => Assert.False(f.VideosOnly));
    }
}
