using System.IO;
using System.Numerics;

namespace VibeCast.Filters;

/// <summary>Where a screen has the red, green and blue of its pixels. One choice for the computer, as it is about the screen and not about a film or game.</summary>
internal static class ScreenParts
{
    /// <summary>From the middle of a pixel to the middle of its red, green and blue, in pixels.</summary>
    internal static readonly (string Id, string Name, Vector3 At)[] All =
    [
        ("rgb", "Red, green, blue", new(-1 / 3f, 0, 1 / 3f)),
        ("oled", "Red, white, blue, green", new(-3 / 8f, 3 / 8f, 1 / 8f)),
        ("bgr", "Blue, green, red", new(1 / 3f, 0, -1 / 3f)),
    ];

    private static string? _file;
    private static volatile int _chosen;
    internal static int Chosen => _chosen;
    internal static Vector3 Now => All[_chosen].At;

    internal static void Load(string folder)
    {
        _file = Path.Combine(folder, "screen.txt");
        try { if (File.Exists(_file)) _chosen = Math.Max(0, Array.FindIndex(All, a => a.Id == File.ReadAllText(_file).Trim())); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    internal static void Choose(int i)
    {
        _chosen = i;
        if (_file is null) return;
        Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
        File.WriteAllText(_file, All[i].Id);
    }

    private static readonly Dictionary<(int, Vector3), (Vector3, float)> Known = [];

    /// <summary>
    /// The stripes of a triad this many pixels wide, each made of whole pixels. As the colours don't lie in the middle of a pixel, some orders are more even than
    /// others: found by trying them all. Gives the middle of each stripe in triads, and their width.
    /// </summary>
    internal static (Vector3 Centres, float Width) Stripes(int pitch, Vector3 parts)
    {
        lock (Known)
        {
            if (Known.TryGetValue((pitch, parts), out var known)) return known;
            var width = Math.Max(1, (int)MathF.Round(pitch * 0.28f));
            var best = (Cost: double.MaxValue, At: Vector3.Zero);
            for (var r = 0; r <= pitch - width; r++)
                for (var g = 0; g <= pitch - width; g++)
                    for (var b = 0; b <= pitch - width; b++)
                    {
                        // Light should come from evenly spread places, and a pixel shine in one colour if there are enough of them.
                        double[] at = [r + parts.X, g + parts.Y, b + parts.Z];
                        Array.Sort(at);
                        double[] gaps = [at[1] - at[0], at[2] - at[1], at[0] + pitch - at[2]];
                        var shared = new[] { r - g, g - b, b - r }.Sum(d => Math.Max(0, width - Math.Abs(d)));
                        var cost = gaps.Sum(x => (x - pitch / 3.0) * (x - pitch / 3.0)) + shared * 4 + Math.Min(r, Math.Min(g, b)) * 1e-3;
                        if (cost < best.Cost - 1e-6) best = (cost, new(r, g, b));
                    }
            return Known[(pitch, parts)] = ((best.At + new Vector3(width / 2f)) / pitch, (float)width / pitch);
        }
    }
}
