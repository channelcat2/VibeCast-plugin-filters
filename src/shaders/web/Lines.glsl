#version 300 es
precision mediump float;
precision highp int;
uniform highp float Flip;

uniform highp sampler2D A_at;

in highp vec2 v_Uv;
layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec4 _120 = textureLod(A_at, v_Uv, 0.0);
    highp float _124 = _120.x;
    highp float _129 = max((-_124) * _124 + _120.y, 0.0);
    highp float _133 = _129 / (_129 + 0.001000000047497451305389404296875);
    _entryPointOutput = vec4(_133, _124 * (1.0 - _133), _120.z, 1.0);
}

