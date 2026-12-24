// Shared by every filter. Light is counted so that 1.0 is the white of the picture; HDR goes above that.

cbuffer Frame : register(b0)
{
    float2 SrcSize;   // texels of the source
    float2 DstSize;   // pixels of the target of this pass
    float4 SrcRect;   // the picture in the source: x, y, width, height
    float4 DstRect;   // the picture on the target
    float2 Grid;      // columns and lines of the picture tube
    int From, To;     // 0 SDR, 1 PQ, 2 straight light
    float White;      // nits of 1.0 on an HDR target
    float Room;       // how many times brighter than white the screen can be; 1 on SDR
    float Time;
    uint Number;
    float4 P[8];      // the settings of the filter
    float4 M0, M1, M2; // from the colours of the tube to those of the source
};

Texture2D<float4> Src : register(t0);
Texture2D<float4> A : register(t1);
Texture2D<float4> B : register(t2);
SamplerState Smooth : register(s0);
SamplerState Point : register(s1);

struct V { float4 Pos : SV_Position; float2 Uv : TEXCOORD0; };

V Whole(uint id : SV_VertexID)
{
    V v;
    v.Uv = float2((id << 1) & 2, id & 2);
    v.Pos = float4(v.Uv * float2(2, -2) + float2(-1, 1), 0, 1);
    return v;
}

static const float PqM1 = 0.1593017578125, PqM2 = 78.84375, PqC1 = 0.8359375, PqC2 = 18.8515625, PqC3 = 18.6875;
float3 FromPq(float3 v) { float3 p = pow(saturate(v), 1 / PqM2); return 10000 * pow(max(p - PqC1, 0) / (PqC2 - PqC3 * p), 1 / PqM1); }
/// The curve itself needs two powers for each colour, which was a good part of the time of a filter. This is within a hundredth of a step of a 10-bit screen.
float3 ToPq(float3 nits)
{
    float3 t = sqrt(sqrt(saturate(nits / 10000)));
    return (6.70879701e-6 + t * (1.57979479e-3 + t * (5.96346741 + t * (1900.39706 + t * 1817.80892)))) / (1 + t * (45.3033016 + t * (665.256592 + t * (2000.37384 + t * 1012.25956))));
}

static const float3x3 To2020 = { 0.6274, 0.3293, 0.0433, 0.0691, 0.9195, 0.0114, 0.0164, 0.0880, 0.8956 };

/// A colour of the source as light.
float3 Light(float3 c, float gamma)
{
    if (From == 1) return FromPq(c) / White;
    if (From == 2) return c * 80 / White;
    return pow(saturate(c), gamma);
}

float Luma(float3 light) { return From == 1 ? dot(light, float3(0.2627, 0.6780, 0.0593)) : dot(light, float3(0.2126, 0.7152, 0.0722)); }

/// Triangular noise as wide as two steps of the screen, so that slow gradients show no bands.
float Hash(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
float Tri(float2 at, float seed) { return Hash(float3(at, seed)) - Hash(float3(at + 71.7, seed + 3)); }

/// Light from 0 to 1 as an ordinary screen takes it: the power of 1 / 2.2, within a two hundredth of a step of an 8-bit screen.
float3 ToSdr(float3 light)
{
    float3 t = sqrt(sqrt(saturate(light)));
    return max((-1.38926105e-5 + t * (8.88341308e-3 + t * (1.8016231 + t * 7.76989499))) / (1 + t * (7.40681258 + t * (1.43086406 - t * 0.25742207))), 0);
}

/// Light as the target wants it.
float4 Out(float3 light, float2 at)
{
    light = max(light, 0);
    float n = Tri(at, Number % 64);
    if (To == 1) return float4(ToPq((From == 1 ? light : mul(To2020, light)) * White) + n / 1023, 1);
    if (To == 2) return float4(light * White / 80, 1);
    return float4(ToSdr(light) + n / 255, 1);
}

/// Where a pixel of the target is in the picture, from 0 to 1.
float2 Place(float2 pixel) { return (pixel - DstRect.xy) / DstRect.zw; }
bool Outside(float2 uv) { return any(uv < 0) || any(uv > 1); }
/// The source at a place in the picture. Never reads the black bars beside it.
float3 Read(float2 uv)
{
    float2 p = clamp(SrcRect.xy + uv * SrcRect.zw, SrcRect.xy + 0.5, SrcRect.xy + SrcRect.zw - 0.5);
    return Src.SampleLevel(Smooth, p / SrcSize, 0).rgb;
}
/// The mean of a cell of the source as light, so that shrinking neither flickers nor darkens.
float3 Cell(float2 uv, float2 cells, float gamma)
{
    float2 ratio = SrcRect.zw / cells;
    int2 n = clamp((int2)ceil(ratio * 0.5 - 0.01), 1, 4);
    if (all(ratio < 1.01)) n = 1;
    float3 sum = 0;
    [loop] for (int y = 0; y < n.y; y++)
        [loop] for (int x = 0; x < n.x; x++)
            sum += Light(Read(uv + ((float2(x, y) + 0.5) / n - 0.5) / cells), gamma);
    return sum / (n.x * n.y);
}
