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
} _91;

uniform highp sampler2D A_at;

in highp vec2 v_Uv;
layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec2 _158 = vec2(0.0, _91.P[7].x / _91.DstSize.y);
    _entryPointOutput = (((((((((((((textureLod(A_at, v_Uv + (_158 * (-6.0)), 0.0) * 0.0697580873966217041015625) + (textureLod(A_at, v_Uv + (_158 * (-5.0)), 0.0) * 0.15737678110599517822265625)) + (textureLod(A_at, v_Uv + (_158 * (-4.0)), 0.0) * 0.3062259852886199951171875)) + (textureLod(A_at, v_Uv + (_158 * (-3.0)), 0.0) * 0.513923704624176025390625)) + (textureLod(A_at, v_Uv + (_158 * (-2.0)), 0.0) * 0.74389302730560302734375)) + (textureLod(A_at, v_Uv + (_158 * (-1.0)), 0.0) * 0.928704679012298583984375)) + (textureLod(A_at, v_Uv, 0.0) * 1.0)) + (textureLod(A_at, v_Uv + (_158 * 1.0), 0.0) * 0.928704679012298583984375)) + (textureLod(A_at, v_Uv + (_158 * 2.0), 0.0) * 0.74389302730560302734375)) + (textureLod(A_at, v_Uv + (_158 * 3.0), 0.0) * 0.513923704624176025390625)) + (textureLod(A_at, v_Uv + (_158 * 4.0), 0.0) * 0.3062259852886199951171875)) + (textureLod(A_at, v_Uv + (_158 * 5.0), 0.0) * 0.15737678110599517822265625)) + (textureLod(A_at, v_Uv + (_158 * 6.0), 0.0) * 0.0697580873966217041015625)) * vec4(0.15528519451618194580078125);
}

