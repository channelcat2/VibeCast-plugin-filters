using System.Collections.Concurrent;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;

namespace VibeCast.Filters;

/// <summary>Notes the steps of a filter instead of carrying them out, for the page of a website that does it with WebGL. The shaders are the same ones, see tools/Glsl.</summary>
internal sealed class Noted : IStage
{
    private sealed class Texture(int id, int width, int height, bool full, int sheets = 1) : Layer(width, height, full, sheets)
    {
        public int Id => id;
        public override void Dispose() { }
    }

    private static readonly ConcurrentDictionary<string, string> Code = [];
    private static readonly int TimeAt = (int)Marshal.OffsetOf<Constants>(nameof(Constants.Time)), NumberAt = (int)Marshal.OffsetOf<Constants>(nameof(Constants.Number));
    private readonly List<Texture> _layers = [];
    private List<WebStep> _steps = [];

    public static WebFilter Of(Recipe recipe, FilterFrame frame, IReadOnlyDictionary<string, double> values)
    {
        using (recipe)
        {
            var noted = new Noted();
            var source = new Texture(WebStep.Video, 0, 0, false);
            // Afterglow reads what the picture before left behind, in two layers that take turns. After the first pictures it goes on like that for ever.
            var turns = new List<WebStep>[4];
            for (var i = 0; i < turns.Length; i++)
            {
                (frame.Number, frame.Time) = (i, 0);
                noted._steps = [];
                recipe.Draw(noted, source, frame, values);
                turns[i] = noted._steps;
            }
            var same = turns[2].Zip(turns[3]).All(p => p.First.To == p.Second.To && p.First.Source == p.Second.Source && p.First.A == p.Second.A && p.First.B == p.Second.B);
            var names = turns[2].Select(s => s.Shader).Distinct();
            return new(names.ToDictionary(n => n, Text), [.. noted._layers.Select(l => new WebLayer(l.Width, l.Height, l.Full) { Sheets = l.Sheets })], same ? [turns[2]] : [turns[2], turns[3]], TimeAt, NumberAt);
        }
    }

    internal static string Text(string name) => Code.GetOrAdd(name, static n =>
    {
        using var s = new StreamReader(typeof(Noted).Assembly.GetManifestResourceStream(n + ".glsl")!);
        return s.ReadToEnd();
    });

    Layer IStage.Make(int width, int height, bool full, int sheets)
    {
        var layer = new Texture(_layers.Count, width, height, full, sheets);
        _layers.Add(layer);
        return layer;
    }

    void IStage.Step(string shader, in Constants c, Layer? to, int width, int height, Layer? source, Layer? a, Layer? b, (float X, float Y, float W, float H)? part) =>
        _steps.Add(new(shader, Id(to, WebStep.Screen), Id(source, WebStep.Nothing), Id(a, WebStep.Nothing), Id(b, WebStep.Nothing), part is { } p ? [p.X, p.Y, p.W, p.H] : null,
            MemoryMarshal.AsBytes(new ReadOnlySpan<Constants>(in c)).ToArray()));

    private static int Id(Layer? layer, int none) => layer is Texture t ? t.Id : none;
}
