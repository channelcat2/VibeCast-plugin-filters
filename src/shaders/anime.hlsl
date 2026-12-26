#include "anime.hlsli"

// The Anime filter around its networks, which are in nets.hlsl. P[0].x is its strength, P[0].y whether the picture comes enlarged already, as from VLC,
// P[1] the size it was made in.

float3 Linear(float2 texel) { return Read((floor(texel) + 0.5) / P[1].xy); }

/// The picture in its own size, and how bright each place is. VLC enlarges with a mean of the nearest pixels, so in the middle of each pixel is still just that one.
/// Beside it, what was not in the film: subtitles are drawn on the enlarged picture, and lines as fine as theirs can't come from it.
Sheets2 Own(V v)
{
    Sheets2 o;
    float2 uv = v.Pos.xy / DstSize;
    float2 ratio = SrcRect.zw / DstSize;
    if (any(ratio > 1.01) && P[0].y < 0.5)
        o.S0.rgb = (Read(uv + float2(-0.25, -0.25) / DstSize) + Read(uv + float2(0.25, -0.25) / DstSize) + Read(uv + float2(-0.25, 0.25) / DstSize) + Read(uv + float2(0.25, 0.25) / DstSize)) / 4;
    else o.S0.rgb = Read(uv);
    o.S0.a = Ink(o.S0.rgb);
    o.S1 = 0;
    if (P[0].y > 0.5 && all(ratio > 1.2))
    {
        float most = 0;
        [loop] for (int y = 0; y < 4; y++)
            [loop] for (int x = 0; x < 4; x++)
            {
                // Between the middles of four pixels, on a pixel of the screen, where nothing was mixed since.
                float2 at = (floor((v.Pos.xy + (float2(x, y) - 1.5) / 4) / DstSize * SrcRect.zw) + 0.5) / SrcRect.zw;
                float2 t = at * DstSize - 0.5, f = frac(t);
                t = floor(t);
                float3 made = lerp(lerp(Linear(t), Linear(t + float2(1, 0)), f.x), lerp(Linear(t + float2(0, 1)), Linear(t + 1), f.x), f.y);
                float3 d = abs(Read(at) - made);
                most = max(most, max(d.r, max(d.g, d.b)));
            }
        o.S1 = most;
    }
    return o;
}

/// Four numbers of a network are four pixels of a picture twice as large.
Sheets1 Double(V v)
{
    Sheets1 o;
    uint2 at = (uint2)v.Pos.xy;
    float4 four = A.SampleLevel(Smooth, (float2(at / 2) + 0.5) * 2 / DstSize, 0);
    uint2 odd = at % 2;
    o.S0 = saturate(odd.y == 0 ? (odd.x == 0 ? four.x : four.y) : (odd.x == 0 ? four.z : four.w));
    return o;
}

float4 Cubic(float4 d) { d = abs(d); return d < 1 ? (1.5 * d - 2.5) * d * d + 1 : d < 2 ? ((-0.5 * d + 2.5) * d - 4) * d + 2 : 0; }

/// Catmull-Rom in nine readings.
#define ENLARGE(name, t, size) float4 name(float2 uv) \
{ \
    float2 p = uv * size, m = floor(p - 0.5) + 0.5, f = p - m; \
    float2 w0 = f * (-0.5 + f * (1 - 0.5 * f)), w1 = 1 + f * f * (-2.5 + 1.5 * f), w2 = f * (0.5 + f * (2 - 1.5 * f)), w3 = f * f * (-0.5 + 0.5 * f), w12 = w1 + w2; \
    float2 a = (m - 1) / size, b = (m + w2 / w12) / size, c = (m + 2) / size; \
    return (t.SampleLevel(Smooth, a, 0) * w0.x + t.SampleLevel(Smooth, float2(b.x, a.y), 0) * w12.x + t.SampleLevel(Smooth, float2(c.x, a.y), 0) * w3.x) * w0.y \
        + (t.SampleLevel(Smooth, float2(a.x, b.y), 0) * w0.x + t.SampleLevel(Smooth, b, 0) * w12.x + t.SampleLevel(Smooth, float2(c.x, b.y), 0) * w3.x) * w12.y \
        + (t.SampleLevel(Smooth, float2(a.x, c.y), 0) * w0.x + t.SampleLevel(Smooth, float2(b.x, c.y), 0) * w12.x + t.SampleLevel(Smooth, c, 0) * w3.x) * w3.y; \
}
ENLARGE(Colours, B, P[1].xy)
ENLARGE(Drawn, A, P[1].zw)

/// The same, made smaller: each pixel is a mean of all that it covers.
float Shrunk(float2 uv)
{
    float2 ratio = P[1].zw / DstRect.zw, p = uv * P[1].zw - 0.5;
    int2 from = (int2)ceil(p - 2 * ratio), n = min((int2)floor(p + 2 * ratio) - from, 8);
    float2 sum = 0;
    [loop] for (int y = 0; y <= n.y; y++)
        [loop] for (int x = 0; x <= n.x; x++)
        {
            float4 w = Cubic(float4((from + int2(x, y) - p) / ratio, 0, 0));
            sum += float2(A.SampleLevel(Smooth, (from + int2(x, y) + 0.5) / P[1].zw, 0).x, 1) * w.x * w.y;
        }
    return sum.x / sum.y;
}

/// Onto the screen: the brightness from the network, the colours from the picture, and subtitles as they came.
float4 Finish(V v) : SV_Target
{
    float2 uv = Place(v.Pos.xy);
    if (Outside(uv)) return Out(0, v.Pos.xy);
    float4 own = Colours(uv);
    float3 c = own.rgb;
    if (P[0].z > 0.5) c += (any(P[1].zw > DstRect.zw * 1.01) ? Shrunk(uv) : Drawn(uv).x) - own.a;
    if (P[0].x < 1 || P[0].y > 0.5)
    {
        float3 before = Read(uv);
        c = lerp(before, c, P[0].x);
        if (P[0].y > 0.5)
        {
            float text = 0;
            [unroll] for (int y = -1; y <= 1; y++)
                [unroll] for (int x = -1; x <= 1; x++) text = max(text, B1.SampleLevel(Smooth, uv + float2(x, y) * 1.25 / P[1].xy, 0).x);
            c = lerp(c, before, smoothstep(0.1, 0.2, text));
        }
    }
    c = saturate(c);
    if (From != To) return Out(Light(c, 2.2), v.Pos.xy);
    return float4(c + Tri(v.Pos.xy, Number % 64) / (To == 1 ? 1023 : 255), 1);
}
