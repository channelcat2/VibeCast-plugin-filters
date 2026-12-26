using Vortice.Direct3D11;

namespace VibeCast.Filters;

/// <summary>Asks the graphics card how long it takes for a picture, and tells when that is too long for how often they come.</summary>
internal sealed class Pace(Action<int> tooSlow) : IDisposable
{
    private const int Sets = 6, Many = 24;
    /// <summary>The part of the time between two pictures that a filter may take, and the most in milliseconds, as the film waits for it.</summary>
    internal const double Part = 0.5, Most = 16;
    private sealed record Set(ID3D11Query Clock, ID3D11Query From, ID3D11Query To) { public bool Asked; }
    private Set[]? _sets;
    private int _at, _slow;
    private double _last = double.NaN;
    private readonly List<double> _took = [], _between = [];

    public void Begin(ID3D11Device device, ID3D11DeviceContext context, double seconds)
    {
        ID3D11Query Query(QueryType t) => device.CreateQuery(new QueryDescription(t));
        _sets ??= [.. Enumerable.Range(0, Sets).Select(_ => new Set(Query(QueryType.TimestampDisjoint), Query(QueryType.Timestamp), Query(QueryType.Timestamp)))];
        if (seconds - _last is > 0 and < 0.2 and var gap) _between.Add(gap * 1000);
        _last = seconds;
        var s = _sets[_at];
        if (s.Asked)
        {
            // Some pictures old, so it is there. If not, it is left out: nothing waits for the card.
            if (context.GetData(s.Clock, AsyncGetDataFlags.DoNotFlush, out QueryDataTimestampDisjoint d) && !d.Disjoint
                && context.GetData(s.From, AsyncGetDataFlags.DoNotFlush, out ulong from) && context.GetData(s.To, AsyncGetDataFlags.DoNotFlush, out ulong to)) _took.Add((to - from) * 1000.0 / d.Frequency);
            Judge();
        }
        s.Asked = true;
        context.Begin(s.Clock);
        context.End(s.From);
    }

    public void End(ID3D11DeviceContext context)
    {
        var s = _sets![_at];
        context.End(s.To);
        context.End(s.Clock);
        _at = (_at + 1) % Sets;
    }

    private void Judge()
    {
        if (_took.Count < Many || _between.Count == 0) return;
        if (TooLong(_took, _between)) tooSlow(++_slow);
        _took.Clear();
        _between.Clear();
    }

    /// <summary>The first ones after a change count less than the rest, as the middle is what matters.</summary>
    internal static bool TooLong(IEnumerable<double> took, IEnumerable<double> between)
    {
        static double Middle(IEnumerable<double> v) { var a = v.Order().ToArray(); return a[a.Length / 2]; }
        return Middle(took) > Math.Min(Middle(between) * Part, Most);
    }

    public void Dispose()
    {
        foreach (var s in _sets ?? []) { s.Clock.Dispose(); s.From.Dispose(); s.To.Dispose(); }
    }
}
