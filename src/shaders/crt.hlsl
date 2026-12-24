// A picture tube, followed from the signal to the glass.
//
//   Signal   the picture as light, one texel for each column and line of the tube
//   Volts    for a cable that mixes neighbours: the same as brightness and colour, as the cable carries them
//   Sweep    the beam moving along each line: spot width, and what an antenna or composite cable does to the colours
//   Glow     light that scatters in the glass, at a low resolution
//   Tube     the lines as beams of light, the phosphors behind the mask, the shape of the glass
//
// Nothing here is a pattern laid over the picture. Beams and phosphors are shapes whose light is integrated over the area of
// each pixel, which is why they neither shimmer nor make moire at any size. And light is conserved: a phosphor covers a part
// of the area, so it is that much brighter. When the screen cannot go so bright, the lit part widens instead, as on a real tube
// where bright areas bloom. Each colour of a pixel is worked out for the place where the screen really has it. The mean brightness therefore stays right with any mask, and an HDR screen shows the whole structure.
#include "common.hlsli"

#define BeamThin    P[0].x
#define BeamWide    P[0].y
#define Spot        P[0].z
#define ChromaBlur  P[0].w
#define MaskKind    P[1].x
#define MaskPitch   P[1].y  // pixels of one red, green and blue
#define MaskAmount  P[1].z
#define Gain        P[1].w
#define Curve       P[2].xy
#define Corner      P[2].z
#define Glass       P[2].w
#define Miss        P[3].x  // columns that red and blue miss green by
#define Vignette    P[3].y
#define Afterglow   P[3].z
#define TubeGamma   P[3].w
#define Aspect      P[4].x
#define LumaBlur    P[4].y
#define Halo        P[4].z
#define SlotPitch   P[5].y  // the height of a slot, or of a row of dots
#define Straight    P[4].w  // the phosphors keep to the pixels of the screen, however the picture is bent
#define MissDown    P[5].z  // lines that red and blue miss green by
#define SlotTop     P[5].w  // where the middle of a slot is, in slots
#define Centres     P[6].xyz // where the middle of each colour's stripe is, in triads, as seen from that colour's own part of a pixel
#define Narrowest   P[6].w  // the least width of a stripe, in triads
#define Parts       P[7].xyz // how far red, green and blue lie from the middle of a pixel of this screen, in pixels
#define Shortest    P[7].w  // the least height of a slot, in slots
#define Bloom       M1.w    // how much the lit part of a phosphor grows with its light, also where the screen could show it all in the narrowest
#define Finer       M0.w    // the picture is of a game that the emulator draws finer than its console did

// ---- Signal ----

/// What the middle has more or less than both of its sides. Nothing at an edge, where one side is like the middle.
float3 Ridge(float3 one, float3 middle, float3 other) { return max(middle - max(one, other), 0) + min(middle - min(one, other), 0); }

/// One pixel of the console, from the many of an emulator that draws finer. Their mean gives slanted edges the smooth steps that the console gave them.
/// But letters were smoothed when they were drawn larger, and the mean smooths them once more, so that a white line of one pixel between black ones
/// comes out grey. What stands out from both of its sides gets back what it lost by that.
float3 Console(float2 uv)
{
    int2 n = clamp((int2)ceil(SrcRect.zw / Grid - 0.01), 1, 4);
    float3 sum = 0, across[3] = { (float3)0, (float3)0, (float3)0 }, down[3] = { (float3)0, (float3)0, (float3)0 };
    [loop] for (int y = 0; y < n.y; y++)
        [loop] for (int x = 0; x < n.x; x++)
        {
            float3 c = Read(uv + ((float2(x, y) + 0.5) / n - 0.5) / Grid);
            sum += c;
            float3 row = float3(y == 0, y > 0 && y < n.y - 1, y == n.y - 1), column = float3(x == 0, x > 0 && x < n.x - 1, x == n.x - 1);
            [unroll] for (int i = 0; i < 3; i++) { across[i] += c * column[i]; down[i] += c * row[i]; }
        }
    float3 mean = sum / (n.x * n.y);
    // A line of one pixel, three or four times as large, is this much brighter in its middle than its mean.
    if (n.x > 2) mean += Ridge(across[0] / n.y, across[1] / (n.y * (n.x - 2)), across[2] / n.y) * (n.x == 3 ? 0.67 : 1);
    if (n.y > 2) mean += Ridge(down[0] / n.x, down[1] / (n.x * (n.y - 2)), down[2] / n.x) * (n.y == 3 ? 0.67 : 1);
    return Light(saturate(mean), TubeGamma);
}

float4 Signal(V v) : SV_Target
{
    float3 c = min(Finer > 0 ? Console(v.Uv) : Cell(v.Uv, Grid, TubeGamma), max(Room, 1)); // What the screen cannot show must not glow either.
    if (Afterglow > 0) c = max(c, A.Load(int3(v.Pos.xy, 0)).rgb * Afterglow * float3(1, 0.86, 0.7)); // Red phosphors are the slowest.
    return float4(c, 1);
}

// ---- Sweep ----

static const float3x3 ToYiq = { 0.299, 0.587, 0.114, 0.5959, -0.2746, -0.3213, 0.2115, -0.5227, 0.3112 };
static const float3x3 FromYiq = { 1, 0.956, 0.619, 1, -0.272, -0.647, 1, -1.106, 1.703 };

// The cable carries voltages and not light, so its blur happens before the tube turns them into light.
float4 Volts(V v) : SV_Target { return float4(mul(ToYiq, pow(max(A.Load(int3(v.Pos.xy, 0)).rgb, 0), 1 / 2.2)), 1); }

float4 Sweep(V v) : SV_Target
{
    float x = v.Uv.x * Grid.x;
    int y = (int)v.Pos.y, mid = (int)floor(x);
    float s = sqrt(Spot * Spot + LumaBlur * LumaBlur), sc = sqrt(s * s + ChromaBlur * ChromaBlur);
    bool cable = ChromaBlur > 0;
    int r = cable ? min((int)ceil(sc * 2.5), 28) : min((int)ceil(s * 3), 8);
    // The weights of a bell curve, one after the other: from each to the next is a factor, which changes by a factor that stays the same.
    // From the middle outwards, where they only get smaller.
    float d = mid + 0.5 - x;
    float2 k = -0.5 / float2(s * s, sc * sc), more = exp(2 * k), here = exp(k * d * d);
    float2 right = here, left = here, on = exp(k * (1 + 2 * d)), back = exp(k * (1 - 2 * d));
    float3 sum = A.Load(int3(mid, y, 0)).rgb * (cable ? here.xyy : here.xxx);
    float2 all = here;
    [loop] for (int i = 1; i <= r; i++)
    {
        right *= on;
        left *= back;
        on *= more;
        back *= more;
        // Beside the picture there is nothing to load, which is black.
        sum += A.Load(int3(mid + i, y, 0)).rgb * (cable ? right.xyy : right.xxx) + A.Load(int3(mid - i, y, 0)).rgb * (cable ? left.xyy : left.xxx);
        all += right + left;
    }
    if (!cable) return float4(sum / all.x, 1);
    return float4(pow(max(mul(FromYiq, sum / all.xyy), 0), 2.2), 1);
}

// ---- Glow ----

float4 Blur(float2 uv, float2 way)
{
    float3 sum = 0; float all = 0;
    [unroll] for (int i = -6; i <= 6; i++)
    {
        float w = exp(-0.5 * (i / 2.6) * (i / 2.6));
        float2 at = uv + way * i;
        sum += Outside(at) ? 0 : A.SampleLevel(Smooth, at, 0).rgb * w; // Beyond the edge there is no phosphor to scatter from.
        all += w;
    }
    return float4(sum / all, 1);
}
float4 GlowAcross(V v) : SV_Target { return Blur(v.Uv, float2(P[5].x / Aspect, 0)); }
float4 GlowDown(V v) : SV_Target { return Blur(v.Uv, float2(0, P[5].x)); }

// ---- Tube ----

float3 SweepAt(float2 uv)
{
    float3 c = A.SampleLevel(Smooth, uv, 0).rgb;
    if (Miss != 0)
    {
        float2 d = float2(Miss / Grid.x, 0);
        c.r = A.SampleLevel(Smooth, uv - d, 0).r;
        c.b = A.SampleLevel(Smooth, uv + d, 0).b;
    }
    return c;
}

/// The light of the beams that pass near, over the height of one pixel. Bright parts of a line are wider, as more current makes a wider spot.
/// A bell curve seen through a pixel is very nearly a bell curve again, wider by what the pixel adds, so that one takes the place of the two integrals
/// between the edges of the pixel.
float3 Beams(float2 uv, float tall)
{
    float y = uv.y * Grid.y;
    float first = floor(y - 0.5) - 1;
    float3 sum = 0;
    [unroll] for (int i = 0; i < 4; i++)
    {
        float at = first + i;
        if (at < 0 || at >= Grid.y) continue;
        float3 c = SweepAt(float2(uv.x, (at + 0.5) / Grid.y));
        float3 w = lerp(BeamThin, BeamWide, sqrt(saturate(c)));
        float3 d = y - at - 0.5 + float3(MissDown, 0, -MissDown);
        float3 one = rsqrt(w * w + tall * tall / 3);
        d *= one;
        sum += c * one * exp2(d * d * -0.72134752);
    }
    return sum * 0.39894228;
}

/// How much of a pixel lies in stripes of this width, one in each unit. Half is half a pixel in the same unit.
float3 Stripes(float3 t, float3 width, float half_)
{
    float3 a = t + width * 0.5 - half_, b = t + width * 0.5 + half_;
    return (floor(b) * width + min(frac(b), width) - floor(a) * width - min(frac(a), width)) / (2 * half_);
}

float3 Dots(float2 p, float3 area)
{
    // Each colour has a dot at every point of a lattice of triangles, and the three lattices fill each other's gaps.
    static const float2 shift[3] = { float2(0, 0), float2(0.5, 1 / 3.0), float2(1, 2 / 3.0) };
    float3 cover = 0;
    float3 radius = sqrt(max(area * MaskPitch * SlotPitch * 0.3183099 - 0.0833, 0.01)); // Less what the soft edge adds.
    [unroll] for (int c = 0; c < 3; c++)
    {
        float2 q = float2(p.x + Parts[c], p.y) / float2(MaskPitch, SlotPitch) - shift[c];
        float row = floor(q.y), best = 1e6;
        [unroll] for (int j = 0; j < 2; j++)
        {
            float r = row + j;
            float2 d = float2(q.x - 0.5 * fmod(abs(r), 2), q.y - r);
            d.x -= round(d.x);
            d *= float2(MaskPitch, SlotPitch);
            best = min(best, dot(d, d));
        }
        cover[c] = saturate(radius[c] - sqrt(best) + 0.5);
    }
    return cover;
}

float3 Phosphors(float3 light, float2 p, float room)
{
    if (MaskKind < 0.5) return light;
    float3 need = light / room; // The least part of the area that can give this much light.
    float3 grown = Bloom * sqrt(saturate(light));
    float3 lit;
    float across = 0.5 / MaskPitch;
    float3 t = p.x / MaskPitch - Centres;
    if (MaskKind < 1.5) // Aperture grille: unbroken stripes.
    {
        float3 width = clamp(max(need, lerp(Narrowest, max(Narrowest, 0.75), grown)), Narrowest, 1);
        lit = light / width * Stripes(t, width, across);
    }
    else if (MaskKind < 2.5) // Slot mask: stripes cut into slots, every other column half a slot lower.
    {
        float3 tall = clamp(max(need / Narrowest, lerp(Shortest, 1, grown * 0.5)), Shortest, 1);
        float3 width = clamp(max(need / tall, lerp(Narrowest, max(Narrowest, 0.75), grown)), Narrowest, 1);
        float3 ty = p.y / SlotPitch - SlotTop + 0.5 * fmod(abs(floor(t + 0.5)), 2);
        lit = light / (width * tall) * Stripes(t, width, across) * Stripes(ty, tall, 0.5 / SlotPitch);
    }
    else // Shadow mask: dots.
    {
        float3 area = clamp(max(need, lerp(0.22, 0.5, grown)), 0.22, 1);
        lit = lerp(light / area * Dots(p, area), light, smoothstep(0.55, 0.95, area));
    }
    return lerp(light, lit, MaskAmount);
}

/// From the signal to what the parts of this screen's pixels shine: first the phosphors' own red, green and blue, then those of the screen.
float3 Screen(float3 light) { return max(float3(dot(M0.xyz, light), dot(M1.xyz, light), dot(M2.xyz, light)), 0); }

/// An HDR screen gets P3, which is about what the parts of its pixels shine. A red phosphor in the red of BT.709 would light up its green a little too.
static const float3x3 P3To2020 = { 0.753833, 0.198597, 0.047570, 0.045744, 0.941777, 0.012479, -0.001210, 0.017602, 0.983609 };
static const float3x3 P3To709 = { 1.224940, -0.224940, 0, -0.042057, 1.042057, 0, -0.019638, -0.078636, 1.098274 };

float4 Tube(V v) : SV_Target
{
    float2 uv = Place(v.Pos.xy), c = uv * 2 - 1;
    // The glass: the picture bends towards the corners, and keeps touching the middle of each side.
    float2 bent = c * (1 + Curve * (c.yx * c.yx));
    uv = bent * 0.5 + 0.5;
    // How far inside the rounded edge, in pixels.
    float2 half_ = DstRect.zw * 0.5, q = abs(bent) * half_ - half_ + Corner;
    float edge = saturate(0.5 - (length(max(q, 0)) + min(max(q.x, q.y), 0) - Corner));
    if (edge <= 0) return float4(To == 0 ? 0 : Out(0, 0).rgb, 1);

    float3 light = Beams(uv, 0.5 * Grid.y / DstRect.w) * Gain;
    float3 glow = Glass > 0 ? B.SampleLevel(Smooth, uv, 0).rgb * Gain : 0; // Both kinds of glow come and go together.
    light = lerp(light, glow, Halo);
    // Bent phosphors fall on the pixels a little differently from place to place, and where the light is cut off at what the screen can show, that is seen as curved bands.
    light = Phosphors(Screen(light), Straight > 0 ? v.Pos.xy - round(DstRect.xy) : uv * DstRect.zw, Room);
    if (Glass > 0) light = lerp(light, Screen(glow), Glass);
    light *= 1 - Vignette * dot(c * c, c * c) * 0.5;
    light *= edge;
    if (To == 1) return float4(ToPq(max(mul(P3To2020, light), 0) * White) + Tri(v.Pos.xy, Number % 64) / 1023, 1);
    if (To == 2) return float4(mul(P3To709, light) * White / 80, 1);
    return Out(light, v.Pos.xy);
}
