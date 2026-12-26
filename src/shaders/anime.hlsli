#include "common.hlsli"

// A layer of a network is more than one texture can hold, so it is up to four.
Texture2D<float4> A1 : register(t3);
Texture2D<float4> A2 : register(t4);
Texture2D<float4> A3 : register(t5);
Texture2D<float4> B1 : register(t6);
Texture2D<float4> B2 : register(t7);
Texture2D<float4> B3 : register(t8);

struct Sheets1 { float4 S0 : SV_Target0; };
struct Sheets2 { float4 S0 : SV_Target0, S1 : SV_Target1; };
struct Sheets3 { float4 S0 : SV_Target0, S1 : SV_Target1, S2 : SV_Target2; };
struct Sheets4 { float4 S0 : SV_Target0, S1 : SV_Target1, S2 : SV_Target2, S3 : SV_Target3; };

/// How bright a colour is, as it is stored and not as light. The networks learned from that.
float Ink(float3 c) { return From == 1 ? dot(c, float3(0.2627, 0.6780, 0.0593)) : dot(c, float3(0.2126, 0.7152, 0.0722)); }

/// A texel beside this one, of a texture as large as the target. The edge goes on beyond itself.
#define At(t, v, x, y) t.SampleLevel(Smooth, (v.Pos.xy + float2(x, y)) / DstSize, 0)
