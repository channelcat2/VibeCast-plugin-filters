using System.IO;
using Xunit;
using Xunit.Abstractions;

namespace VibeCast.Filters.Tests;

public sealed class FilterTests(ITestOutputHelper output) : IDisposable
{
    private static readonly VideoFilter[] All = [new Crt(), .. Look1.All];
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
        foreach (var size in new[] { 0.7, 1, 1.7 })
        {
            var choice = Of("crt", null, ("mask", mask), ("strength", 1), ("size", size), ("glow", 0), ("shade", 0), ("bend", 0), ("gamma", 2.2), ("bright", 1), ("signal", 0));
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

    [Theory]
    [InlineData(1920, 1080)] [InlineData(2560, 1440)] [InlineData(3840, 2160)] [InlineData(1366, 768)]
    public void ShowsNoMoire(int width, int height)
    {
        // A plain grey stays plain when looked at from far, on curved glass too, where every line and phosphor has its own size.
        List<string> bad = [];
        foreach (var (mask, grey, lines, columns) in from m in new[] { 1.0, 2, 3 } from g in new byte[] { 60, 90, 115, 130, 140, 150, 165, 190, 230 } from l in new[] { (224, 256), (0, 0) } select (m, g, l.Item1, l.Item2))
        {
            var light = _bench.Draw(new Crt(), Of("crt", null, ("mask", mask), ("strength", 1), ("glow", 0), ("shade", 0), ("bend", 0.5)), Flat(256, 224, grey, grey, grey), width, height, lines, columns).Light;
            var blocks = (from ty in Enumerable.Range(16, 32) from tx in Enumerable.Range(16, 32) select Seen(light, width, tx * width / 64, ty * height / 64, height * 0.008)).ToList();
            if (blocks.Max() / blocks.Min() > 1.04) bad.Add($"mask {mask}, grey {grey}, {lines} lines: from {blocks.Min():0.000} to {blocks.Max():0.000}");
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
        var same = Crt.Matrix(0);
        for (var r = 0; r < 3; r++) for (var c = 0; c < 3; c++) Assert.Equal(r == c ? 1 : 0, same[r, c], 4);
    }

    [Fact]
    public void TimeForEachPictureIn4K()
    {
        foreach (var f in All)
            foreach (var (what, lines, columns, picture) in new[] { ("game", 224, 256, Picture(256, 224)), ("film", 0, 0, Picture(3840, 2160)) })
                output.WriteLine($"{f.Id} {what}: {_bench.Draw(f, Of(f.Id, f.Presets.FirstOrDefault()?.Id), picture, 3840, 2160, lines, columns, FrameColour.Pq, times: 100).Milliseconds:0.00} ms");
    }

    [Fact]
    public void KeepsPicturesToLookAt()
    {
        if (Bench.Shots is null) return;
        var picture = Picture(256, 224);
        var film = Environment.GetEnvironmentVariable("VIBECAST_FILM") is { } file ? Bench.Open(file) : Picture(1920, 1080);
        foreach (var f in All)
            foreach (var p in f.Presets.Select(p => p.Id).DefaultIfEmpty(null))
            {
                _bench.Draw(f, Of(f.Id, p), picture, 2880, 2160, 224, 256, shot: $"game-{f.Id}-{p}", times: 3);
                _bench.Draw(f, Of(f.Id, p), film, 3840, 2160, shot: $"film-{f.Id}-{p}", times: 3);
            }
        _bench.Draw(new Crt(), Of("crt", "tv"), picture, 2880, 2160, 224, 256, FrameColour.Pq, shot: "game-hdr", times: 3);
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
}
