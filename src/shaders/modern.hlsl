// Filters that improve a picture instead of ageing it. Most look at a small copy of the whole picture first, to know what surrounds a place.
#include "common.hlsli"

static const float G = 2.2;
float3 Even(float3 light) { return pow(max(light, 0), 1 / G); } // About how the eye sees steps.
float Even(float light) { return pow(max(light, 0), 1 / G); }
float3 Back(float3 v) { return pow(max(v, 0), G); }
float Most(float3 c) { return max(c.r, max(c.g, c.b)); }
#define START float2 uv = Place(v.Pos.xy); if (Outside(uv)) return Out(0, v.Pos.xy); float px = DstRect.w / 1080

/// Nothing gets brighter than the screen can be, or than it was: a colour that would is made darker as a whole, and so keeps its hue.
float3 Fit(float3 light, float3 was) { float top = max(Room, Most(was)); return light * min(1, top / max(Most(light), 1e-5)); }

/// Stronger colours where they are weak. Skin, which looks sunburnt first, and strong colours change less.
float3 Vivid(float3 c, float much)
{
    float y = Luma(c), hi = Most(c), lo = min(c.r, min(c.g, c.b)), sat = (hi - lo) / max(hi, 1e-4);
    float skin = c.r > c.g && c.g > c.b ? saturate(1 - abs((c.g - c.b) / max(c.r - c.b, 1e-4) - 0.45) * 2.5) : 0;
    return max(lerp(y, c, 1 + much * (1 - sat * 0.8) * (1 - 0.65 * skin)), 0);
}

// ---- The small copy ----

float4 Small(V v) : SV_Target { float3 l = Cell(v.Uv, DstSize, G); float y = Even(Luma(l)); return float4(y, y * y, min(y, 1), 1); }

float4 Spread(float2 uv, float2 way)
{
    float4 sum = 0; float all = 0;
    [unroll] for (int i = -6; i <= 6; i++) { float w = exp(-0.5 * (i / 2.6) * (i / 2.6)); sum += A.SampleLevel(Smooth, uv + way * i, 0) * w; all += w; }
    return sum / all;
}
float4 SpreadAcross(V v) : SV_Target { return Spread(v.Uv, float2(P[7].x / DstSize.x, 0)); }
float4 SpreadDown(V v) : SV_Target { return Spread(v.Uv, float2(0, P[7].x / DstSize.y)); }

/// How brightness runs in each neighbourhood, as a line: flat where there is only texture, steep where an edge is. What lies around a place can then be told
/// from the place itself without mixing both sides of an edge, which is what makes halos. (He, Sun and Tang, Guided image filtering.)
float4 Lines(V v) : SV_Target
{
    float4 m = A.SampleLevel(Smooth, v.Uv, 0);
    float a = max(m.y - m.x * m.x, 0); a = a / (a + 0.001);
    return float4(a, m.x * (1 - a), m.z, 1);
}
float Around(float2 uv, float y) { float4 k = A.SampleLevel(Smooth, uv, 0); return k.x * y + k.y; }

// ---- Ultra detail: P0 sharp, depth, clean, colour ----

float4 Detail(V v) : SV_Target
{
    START;
    static const float2 near[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };
    static const float2 far[8] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1), float2(0.7, 0.7), float2(-0.7, 0.7), float2(0.7, -0.7), float2(-0.7, -0.7) };
    float2 d = max(1 / DstRect.zw, 1 / SrcRect.zw);
    float3 light = Light(Read(uv), G), c = Even(light), mean = c;
    float y = Luma(c), lo = y, hi = y, a = 0, b = 0, all = 1, tight = 1 / (2 * pow(0.012 + 0.045 * P[0].z, 2));
    [unroll] for (int i = 0; i < 12; i++)
    {
        float2 o = i < 4 ? near[i % 4] * d : far[(i + 4) % 8] * d * max(2, 2.2 * px);
        float3 s = Even(Light(Read(uv + o), G)), e = s - c;
        float t = Luma(s), w = exp(-dot(e, e) * tight) * P[0].z;
        mean += s * w; all += w; lo = min(lo, t); hi = max(hi, t);
        if (i < 4) a += t / 4; else b += t / 8;
    }
    // Noise and the steps of a compressed film are small differences, which become one tone. Edges are large ones and stay.
    c = mean / all;
    float was = Luma(c), more = (was - a) * 1.3 + (was - b) * 1.1;
    more *= smoothstep(0.003, 0.016 + 0.03 * P[0].z, abs(more));
    float room = 0.05 * (hi - lo);
    float now = clamp(was + more * P[0].x * 1.4, lo - room, hi + room);
    float extra = now - Around(uv, now);
    now += extra * P[0].y * 0.9 * smoothstep(0, 0.12, now);
    c = max(lerp(c + now - was, c * clamp(now / max(was, 1e-3), 0.4, 2), 0.5), 0); // Half as light on top: strong reds are dark, and their grain would be multiplied.
    return Out(Fit(Back(Vivid(c, P[0].w)), light), v.Pos.xy);
}

// ---- Radiance: P0 lights, depth, colour, shadows ----

float4 Shine(V v) : SV_Target
{
    START;
    float3 light = Light(Read(uv), G), c = Even(light);
    float y = max(Even(Luma(light)), 1e-4), around = Around(uv, y), area = B.SampleLevel(Smooth, uv, 0).z;
    // Large shapes get deeper shadows, and what is in them stands out more.
    float x = saturate(around), curve = x * x * (3 - 2 * x), deep = lerp(around, around <= 1 ? curve : around, P[0].y * 0.35);
    float now = deep + (y - around) * (1 + P[0].y * 0.7);
    now += P[0].w * 0.10 * x * (1 - x) * (1 - x) * 4 * smoothstep(0, 0.05, y);
    c = Vivid(c * clamp(now / y, 0.35, 2), P[0].z);
    float3 to = Back(c);
    if (From != 1)
    {
        // An ordinary film has its lamps, skies and sparks pressed under white. They get their light back, less if most of the picture is white.
        float lamp = smoothstep(0.5, 1, Even(Most(to))); lamp *= lamp;
        float wide = 1 - 0.75 * smoothstep(0.5, 1, area), up = min(Room, 6) - 1;
        float keep = lerp(1, 0.84, P[0].x * saturate(1 - up)); // Without any light above white, the rest makes a little room for it.
        to *= lerp(keep, 1, lamp) + up * 0.75 * P[0].x * lamp * wide;
    }
    return Out(Fit(to, light), v.Pos.xy);
}

// ---- Cinema colour: P0 look, strength, colour, contrast ----

float4 Grade(V v) : SV_Target
{
    START;
    static const float3 low[5] = { float3(0.012, -0.012, 0.03), float3(-0.065, 0.012, 0.055), float3(-0.05, -0.004, 0.085), float3(-0.012, 0, 0.016), float3(0.05, -0.05, 0.10) };
    static const float3 high[5] = { float3(0.075, 0.012, -0.12), float3(0.06, 0.006, -0.075), float3(-0.07, 0.006, 0.055), float3(0.008, 0.002, -0.012), float3(-0.035, 0.006, 0.05) };
    static const float4 how[5] = { float4(0.10, 0.25, 1, 0), float4(0.15, 0.45, 1, 0), float4(-0.45, 0.35, 0.86, 0), float4(-0.6, 0.95, 1, 0), float4(0.45, 0.5, 0.97, 1) }; // Colour, contrast, light, neon.
    int look = (int)P[0].x;
    float much = P[0].y;
    float3 light = Light(Read(uv), G), c = Even(light);
    float y = Luma(c), x = saturate(y);
    float curve = y <= 1 ? y * y * (3 - 2 * y) : y;
    float now = lerp(y, curve, saturate(how[look].y * much * 0.6 + P[0].w * 0.6)) * lerp(1, how[look].z, much);
    c *= now / max(y, 1e-4);
    if (how[look].w > 0)
    {
        // Greens go towards cyan, and reds towards magenta, the two colours of a city at night.
        float green = max(c.g - max(c.r, c.b), 0), red = max(c.r - max(c.g, c.b), 0);
        c += float3(0, -0.15, 0.55) * green * much + float3(0, -0.02, 1.1) * red * red * much;
    }
    float3 tint = low[look] * (1 - x) * (1 - x) * smoothstep(0, 0.18, now) + high[look] * smoothstep(0.15, 0.85, x) * lerp(1, 0.55, smoothstep(0.85, 1, x)); // Black stays black, and white nearly white.
    c += tint * much * 1.5 * max(1, y);
    float s = how[look].x * much;
    c = s < 0 ? lerp(Luma(c), c, 1 + s) : Vivid(c, s);
    return Out(Fit(Back(Vivid(c, P[0].z)), light), v.Pos.xy);
}

// ---- Cinema lens: P0 glow, streaks, fringe, shade; P1 warmth of the glow ----

float4 Lamps(V v) : SV_Target
{
    float3 l = Cell(v.Uv, DstSize, G);
    float m = Most(l);
    return float4(l * min(1, 3 / max(m, 1e-4)) * smoothstep(0.82, 1, Even(m)), 1);
}
float4 Lens(V v) : SV_Target
{
    START;
    float2 c = uv * 2 - 1;
    float r = dot(c, c) * 0.5;
    float2 bend = c * r * 0.0022 * P[0].z;
    float3 light = Light(Read(uv), G), l = light;
    if (P[0].z > 0) { l.r = Light(Read(uv + bend), G).r; l.b = Light(Read(uv - bend), G).b; }
    float3 glow = A.SampleLevel(Smooth, uv, 0).rgb, streak = B.SampleLevel(Smooth, uv, 0).rgb;
    glow = lerp(glow, Luma(glow) * float3(1.7, 0.62, 0.32), P[1].x); // On film the light comes back through the red layer first.
    float3 add = glow * P[0].x * 0.75 + (0.35 * streak + 0.65 * Luma(streak) * float3(0.25, 0.7, 1.7)) * P[0].y * 1.6;
    l += add * (1 - saturate(Even(Most(l)) * 0.85)); // Seen beside the lamps, not on them.
    l *= 1 - P[0].w * 0.55 * smoothstep(0.15, 1.1, r);
    return Out(Fit(l, light), v.Pos.xy);
}

// ---- Redrawn pixels: P0 how much ----

float4 Cells(V v) : SV_Target { return float4(Even(Cell(v.Uv, Grid, G)), 1); }

float Far(float3 a, float3 b) { float3 d = a - b; return abs(dot(d, float3(0.299, 0.587, 0.114))) * 3 + abs(dot(d, float3(-0.169, -0.331, 0.5))) + abs(dot(d, float3(0.5, -0.419, -0.081))); }
bool Same(float3 a, float3 b) { return Far(a, b) < 0.08; }

/// Follows the edges that a pixel artist meant, and cuts the corners of the squares along them. The rules are those of Hyllian's xBR.
float4 Redraw(V v) : SV_Target
{
    float2 at = v.Uv * Grid, base = floor(at), f = at - base;
    float per = DstSize.x / Grid.x, most = 0;
    int2 cell = (int2)base, end = (int2)Grid - 1;
    float3 n[25];
    [unroll] for (int i = 0; i < 25; i++) n[i] = A.Load(int3(clamp(cell + int2(i % 5, i / 5) - 2, 0, end), 0)).rgb;
    float3 e = n[12], to = e;
    [unroll] for (int k = 0; k < 4; k++)
    {
        int sx = k & 1 ? -1 : 1, sy = k & 2 ? -5 : 5;
        #define N(x, y) n[12 + (x) * sx + (y) * sy]
        float2 q = float2(k & 1 ? 1 - f.x : f.x, k & 2 ? 1 - f.y : f.y); // The corner of this turn is at 1, 1.
        float3 b = N(0, -1), c = N(1, -1), d = N(-1, 0), g = N(-1, 1), r = N(1, 0), h = N(0, 1), j = N(1, 1), r2 = N(2, 0), j2 = N(2, 1), h2 = N(0, 2), j3 = N(1, 2);
        float along = Far(e, c) + Far(e, g) + Far(j, h2) + Far(j, r2) + 4 * Far(h, r), across = Far(h, d) + Far(h, j3) + Far(r, j2) + Far(r, b) + 4 * Far(e, j);
        bool corner = (!Same(r, b) && !Same(r, c)) || (!Same(h, d) && !Same(h, g)) || (Same(e, j) && ((!Same(r, r2) && !Same(r, j2)) || (!Same(h, h2) && !Same(h, j3)))) || Same(e, g) || Same(e, c);
        if (along < across && !Same(e, r) && !Same(e, h) && corner)
        {
            float flat_ = Far(r, g), steep = Far(h, c);
            float cut = (q.x + q.y - 1.5) * 0.7071;
            if (2 * flat_ <= steep && !Same(e, g) && !Same(d, g)) cut = max(cut, (q.x * 0.5 + q.y - 1) * 0.8944);
            if (flat_ >= 2 * steep && !Same(e, c) && !Same(b, c)) cut = max(cut, (q.x + q.y * 0.5 - 1) * 0.8944);
            float cover = saturate(cut * per + 0.5);
            if (cover > most) { most = cover; to = Far(e, r) <= Far(e, h) ? r : h; }
        }
    }
    return float4(lerp(Back(e), Back(to), most * P[0].x), 1);
}
float4 Paste(V v) : SV_Target { START; return Out(A.SampleLevel(Smooth, uv, 0).rgb, v.Pos.xy); }
