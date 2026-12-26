#version 300 es
precision mediump float;
precision highp int;
uniform highp float Flip;

layout(std140) uniform Frame
{
    highp vec2 SrcSize;
    highp vec2 DstSize;
    highp vec4 SrcRect;
    highp vec4 DstRect;
    highp vec2 Grid;
    int From;
    int To;
    highp float White;
    highp float Room;
    highp float Time;
    uint Number;
    highp vec4 P[8];
    highp vec4 M0;
    highp vec4 M1;
    highp vec4 M2;
} _53;

uniform highp sampler2D A_at;

layout(location = 0) out highp vec4 _entryPointOutput_S0;

void main()
{
    uvec2 _154 = uvec2(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy);
    highp vec4 _168 = textureLod(A_at, ((vec2(_154 / uvec2(2u)) + vec2(0.5)) * 2.0) / _53.DstSize, 0.0);
    uvec2 _171 = _154 % uvec2(2u);
    bool _177 = _171.x == 0u;
    _entryPointOutput_S0 = vec4(clamp((_171.y == 0u) ? (_177 ? _168.x : _168.y) : (_177 ? _168.z : _168.w), 0.0, 1.0));
}

