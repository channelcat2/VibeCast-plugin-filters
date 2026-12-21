// The filters that need one step only.
#include "common.hlsli"

static const float G = 2.2;
float3 Even(float3 light) { return pow(max(light, 0), 1 / G); } // About how the eye sees steps, so that noise is as visible in dark parts as in light ones.
float3 Back(float3 v) { return pow(max(v, 0), G); }
#define START float2 uv = Place(v.Pos.xy); if (Outside(uv)) return Out(0, v.Pos.xy); float px = DstRect.w / 1080

float Soft(float2 at, float seed) // Noise with grains of about one unit, not squares.
{
    float2 i = floor(at), f = at - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(float3(i, seed)), Hash(float3(i + float2(1, 0), seed)), f.x), lerp(Hash(float3(i + float2(0, 1), seed)), Hash(float3(i + 1, seed)), f.x), f.y) - 0.5;
}
float Grain(float2 pixel, float size) { return Soft(pixel / size, Number % 997) + 0.5 * Soft(pixel / size * 2.03 + 17, Number % 991); }

float4 Plain(V v) : SV_Target { START; return Out(Light(Read(uv), G), v.Pos.xy); }

// Every pixel of the game as an even square, whatever the size: only pixels of the screen on an edge mix the two beside it.
float4 Sharp(V v) : SV_Target
{
    START;
    float2 cells = Grid, at = uv * cells, per = DstRect.zw / cells, i = floor(at), f = at - i;
    f = saturate((f - 0.5) * per * lerp(1, 0.35, P[0].x) + 0.5);
    float2 next = i + (at - i < 0.5 ? -1 : 1);
    float2 mixed = i + 0.5 + (f - 0.5);
    // Between texel centres, in light.
    float2 base = floor(mixed - 0.5), t = mixed - 0.5 - base;
    float3 a = Cell((base + 0.5) / cells, cells, G), b = Cell((base + float2(1.5, 0.5)) / cells, cells, G);
    float3 c = Cell((base + float2(0.5, 1.5)) / cells, cells, G), d = Cell((base + 1.5) / cells, cells, G);
    return Out(lerp(lerp(a, b, t.x), lerp(c, d, t.x), t.y), v.Pos.xy);
}

// The screen of a handheld: each pixel has a red, a green and a blue part, and a dark line around it.
float Part(float t, float half_, float width) { float a = t + 0.5 * width - half_, b = t + 0.5 * width + half_; return (floor(b) * width + min(frac(b), width) - floor(a) * width - min(frac(a), width)) / (2 * half_); }
float4 Lcd(V v) : SV_Target
{
    START;
    float2 at = uv * Grid, half_ = 0.5 * Grid / DstRect.zw;
    float3 c = Cell((floor(at) + 0.5) / Grid, Grid, G) * P[0].z;
    float3 need = saturate(c / Room);
    float3 w = max(need, 0.29), t = at.x - float3(1, 3, 5) / 6;
    float3 parts = float3(Part(t.r, half_.x, w.r), Part(t.g, half_.x, w.g), Part(t.b, half_.x, w.b)) / w;
    float tall = 1 - 0.14 * P[0].y;
    float rows = Part(at.y - 0.5, half_.y, tall);
    float3 lit = c * lerp(1, parts, P[0].x) * rows / lerp(1, tall, saturate(Room - 1));
    return Out(lit, v.Pos.xy);
}

float4 Tape(V v) : SV_Target
{
    START;
    float wear = P[0].x, lines = 480, row = floor(uv.y * lines), t = floor(Time * 30);
    // The tape never runs quite evenly, and the head changes at the very bottom.
    float wave = (Soft(float2(row / 22, t * 0.31), 1) * 0.0018 + Soft(float2(row / 2, t), 2) * 0.0011) * (0.4 + wear * 2);
    float head = saturate((uv.y - 0.982) / 0.018);
    wave += head * (0.03 + 0.05 * Soft(float2(row, t), 3)) * P[0].w;
    float crease = saturate(1 - abs(frac(uv.y - Time * 0.043) - 0.5) * 40) * step(0.55, Hash(float3(floor(Time / 5), 1, 4))) * wear;
    wave += crease * 0.02 * Soft(float2(row, t), 5);
    float2 at = float2(uv.x + wave, uv.y);
    float y = 0, all = 0; float2 iq = 0; float allC = 0;
    float dx = 1.0 / 333;
    [unroll] for (int i = -8; i <= 8; i++)
    {
        float3 c = Even(Light(Read(at + float2(i * dx * 0.5, 0)), G));
        float w = exp(-0.5 * i * i / (0.35 + 2.2 * P[0].y)), wc = exp(-0.5 * i * i / (1 + 22 * P[0].z));
        y += dot(c, float3(0.299, 0.587, 0.114)) * w; all += w;
        float3 d = Even(Light(Read(at + float2((i * 0.9 - 2.4 * P[0].z) * dx, 1 / lines)), G)); // The colours lag to the right and a line lower.
        iq += float2(dot(d, float3(0.5959, -0.2746, -0.3213)), dot(d, float3(0.2115, -0.5227, 0.3112))) * wc; allC += wc;
    }
    y /= all; iq /= allC;
    float across = uv.x * 420;
    y += Soft(float2(across * 0.6, row), t % 499) * (0.05 + 0.1 * wear);
    iq += float2(Soft(float2(across * 0.12, row * 0.6), t % 487), Soft(float2(across * 0.12, row * 0.6), t % 491 + 9)) * (0.05 + 0.13 * wear);
    // Where the coating is gone, short white dashes.
    float drop = step(1 - 0.0006 * wear * (1 + 60 * crease + 90 * head * P[0].w), Hash(float3(floor(uv.x * 26 + Hash(float3(row, t, 1)) * 9), row, t % 977)));
    y = lerp(y, 0.95, drop * 0.8);
    float3 c = float3(y + 0.956 * iq.x + 0.619 * iq.y, y - 0.272 * iq.x - 0.647 * iq.y, y - 1.106 * iq.x + 1.703 * iq.y);
    return Out(Back(c * 0.97 + 0.015), v.Pos.xy);
}

float4 Film(V v) : SV_Target
{
    START;
    float3 c = Even(Light(Read(uv), G));
    float size = max(1, P[0].y * px * 1.6), y = dot(c, 0.3333);
    // Strongest in the middle tones, as on film, where black and white hold no grain.
    float much = P[0].x * 0.22 * (0.25 + 3 * saturate(y) * (1 - saturate(y)));
    float g = Grain(v.Pos.xy, size);
    float3 colour = float3(g, Grain(v.Pos.xy + 311, size), Grain(v.Pos.xy + 709, size));
    return Out(Back(c + lerp(g, colour, P[0].z) * much), v.Pos.xy);
}

float4 Mono(V v) : SV_Target
{
    START;
    float3 l = Light(Read(uv), G);
    float y = pow(max(P[0].x < 0.5 ? Luma(l) : P[0].x < 1.5 ? dot(l, float3(0.7, 0.27, 0.03)) : dot(l, float3(0.02, 0.38, 0.6)), 0), 1 / G); // What a red filter does to skies, and early film to faces.
    y = lerp(y, y <= 1 ? y * y * (3 - 2 * y) : y, P[0].y);
    y += Grain(v.Pos.xy, max(1, 1.6 * px)) * P[0].z * 0.22 * (0.25 + 3 * saturate(y) * (1 - saturate(y)));
    float3 tone = lerp(1, float3(1.08, 0.98, 0.78), P[0].w);
    return Out(pow(max(y, 0), G) * tone, v.Pos.xy);
}

float4 Evening(V v) : SV_Target
{
    START;
    float3 l = Light(Read(uv), G);
    float w = P[0].x;
    l *= lerp(1, float3(1, 0.66, 0.28), w);
    float y = Luma(l), low = P[0].z;
    l *= (y < 1 ? pow(max(y, 1e-5), -low * 0.25) : 1) * P[0].y; // Dark scenes stay readable although everything is dimmer.
    return Out(l, v.Pos.xy);
}

// Sharpens by how much room each place has, so that edges get no halo.
float4 Crisp(V v) : SV_Target
{
    START;
    float2 d = max(1 / DstRect.zw, 1 / SrcRect.zw);
    float3 c = Even(Light(Read(uv), G)), a = Even(Light(Read(uv - float2(0, d.y)), G)), b = Even(Light(Read(uv + float2(0, d.y)), G)), e = Even(Light(Read(uv - float2(d.x, 0)), G)), f = Even(Light(Read(uv + float2(d.x, 0)), G));
    float3 lo = min(c, min(min(a, b), min(e, f))), hi = max(c, max(max(a, b), max(e, f))), top = max(1, hi);
    float3 w = -sqrt(saturate(min(lo, top - hi) / max(hi, 1e-4))) * lerp(0.0, 0.2, P[0].x);
    float3 s = (c + (a + b + e + f) * w) / (1 + 4 * w);
    float y = dot(s, 0.3333);
    return Out(Back(lerp(y, s, 1 + P[0].y)), v.Pos.xy);
}
