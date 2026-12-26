#version 300 es
precision mediump float;
precision highp int;
uniform highp float Flip;

vec4 _1084;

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
} _38;

uniform highp sampler2D Src_at;

layout(location = 0) out highp vec4 _entryPointOutput_S0;
layout(location = 1) out highp vec4 _entryPointOutput_S1;

void main()
{
    highp vec2 _428 = vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy / _38.DstSize;
    highp vec2 _434 = _38.SrcRect.zw / _38.DstSize;
    highp vec4 _1085;
    if (any(greaterThan(_434, vec2(1.0099999904632568359375))) && (_38.P[0].y < 0.5))
    {
        highp vec2 _617 = _38.SrcRect.xy + vec2(0.5);
        highp vec2 _626 = (_38.SrcRect.xy + _38.SrcRect.zw) - vec2(0.5);
        highp vec3 _471 = (((textureLod(Src_at, clamp((_428 + (vec2(-0.25) / _38.DstSize)) * _38.SrcRect.zw + _38.SrcRect.xy, _617, _626) / _38.SrcSize, 0.0).xyz + textureLod(Src_at, clamp((_428 + (vec2(0.25, -0.25) / _38.DstSize)) * _38.SrcRect.zw + _38.SrcRect.xy, _617, _626) / _38.SrcSize, 0.0).xyz) + textureLod(Src_at, clamp((_428 + (vec2(-0.25, 0.25) / _38.DstSize)) * _38.SrcRect.zw + _38.SrcRect.xy, _617, _626) / _38.SrcSize, 0.0).xyz) + textureLod(Src_at, clamp((_428 + (vec2(0.25) / _38.DstSize)) * _38.SrcRect.zw + _38.SrcRect.xy, _617, _626) / _38.SrcSize, 0.0).xyz) * vec3(0.25);
        highp vec4 _1065;
        _1065.x = _471.x;
        _1065.y = _471.y;
        _1065.z = _471.z;
        _1085 = _1065;
    }
    else
    {
        highp vec4 _779 = textureLod(Src_at, clamp(_428 * _38.SrcRect.zw + _38.SrcRect.xy, _38.SrcRect.xy + vec2(0.5), (_38.SrcRect.xy + _38.SrcRect.zw) - vec2(0.5)) / _38.SrcSize, 0.0);
        highp vec4 _1071;
        _1071.x = _779.x;
        _1071.y = _779.y;
        _1071.z = _779.z;
        _1085 = _1071;
    }
    highp vec4 _1077 = _1085;
    _1077.w = (_38.From == 1) ? dot(_1085.xyz, vec3(0.2626999914646148681640625, 0.677999973297119140625, 0.0593000017106533050537109375)) : dot(_1085.xyz, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875));
    highp vec4 _1045;
    if ((_38.P[0].y > 0.5) && all(greaterThan(_434, vec2(1.2000000476837158203125))))
    {
        int _1043;
        highp float _1044;
        _1044 = 0.0;
        _1043 = 0;
        highp float _1048;
        for (; _1043 < 4; _1044 = _1048, _1043++)
        {
            _1048 = _1044;
            for (int _1046 = 0; _1046 < 4; )
            {
                highp vec2 _538 = (floor((((vec2(float(_1046), float(_1043)) - vec2(1.5)) * vec2(0.25) + vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy) / _38.DstSize) * _38.SrcRect.zw) + vec2(0.5)) / _38.SrcRect.zw;
                highp vec2 _544 = _538 * _38.DstSize + vec2(-0.5);
                highp vec2 _546 = fract(_544);
                highp vec2 _548 = floor(_544);
                highp vec2 _819 = _38.SrcRect.xy + vec2(0.5);
                highp vec2 _828 = (_38.SrcRect.xy + _38.SrcRect.zw) - vec2(0.5);
                highp vec3 _556 = vec3(_546.x);
                highp vec3 _577 = abs(textureLod(Src_at, clamp(_538 * _38.SrcRect.zw + _38.SrcRect.xy, _819, _828) / _38.SrcSize, 0.0).xyz - mix(mix(textureLod(Src_at, clamp(((floor(_548) + vec2(0.5)) / _38.P[1].xy) * _38.SrcRect.zw + _38.SrcRect.xy, _819, _828) / _38.SrcSize, 0.0).xyz, textureLod(Src_at, clamp(((floor(_548 + vec2(1.0, 0.0)) + vec2(0.5)) / _38.P[1].xy) * _38.SrcRect.zw + _38.SrcRect.xy, _819, _828) / _38.SrcSize, 0.0).xyz, _556), mix(textureLod(Src_at, clamp(((floor(_548 + vec2(0.0, 1.0)) + vec2(0.5)) / _38.P[1].xy) * _38.SrcRect.zw + _38.SrcRect.xy, _819, _828) / _38.SrcSize, 0.0).xyz, textureLod(Src_at, clamp(((floor(_548 + vec2(1.0)) + vec2(0.5)) / _38.P[1].xy) * _38.SrcRect.zw + _38.SrcRect.xy, _819, _828) / _38.SrcSize, 0.0).xyz, _556), vec3(_546.y)));
                _1048 = max(_1048, max(_577.x, max(_577.y, _577.z)));
                _1046++;
                continue;
            }
        }
        _1045 = vec4(_1044);
    }
    else
    {
        _1045 = vec4(0.0);
    }
    _entryPointOutput_S0 = _1077;
    _entryPointOutput_S1 = _1045;
}

