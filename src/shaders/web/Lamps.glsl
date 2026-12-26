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
} _83;

uniform highp sampler2D Src_at;

in highp vec2 v_Uv;
layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec2 _401 = _83.SrcRect.zw / _83.DstSize;
    ivec2 _408 = clamp(ivec2(ceil((_401 * 0.5) - vec2(0.00999999977648258209228515625))), ivec2(1), ivec2(4));
    bvec2 _609 = bvec2(all(lessThan(_401, vec2(1.0099999904632568359375))));
    ivec2 _610 = ivec2(_609.x ? ivec2(1).x : _408.x, _609.y ? ivec2(1).y : _408.y);
    int _581;
    highp vec3 _582;
    _582 = vec3(0.0);
    _581 = 0;
    highp vec3 _587;
    int _418;
    for (;;)
    {
        _418 = _610.y;
        if (_581 < _418)
        {
            _587 = _582;
            highp vec3 _448;
            for (int _583 = 0; _583 < _610.x; _587 = _448, _583++)
            {
                highp vec3 _501 = textureLod(Src_at, clamp((v_Uv + ((((vec2(float(_583), float(_581)) + vec2(0.5)) / vec2(_610)) - vec2(0.5)) / _83.DstSize)) * _83.SrcRect.zw + _83.SrcRect.xy, _83.SrcRect.xy + vec2(0.5), (_83.SrcRect.xy + _83.SrcRect.zw) - vec2(0.5)) / _83.SrcSize, 0.0).xyz;
                highp vec3 _585;
                do
                {
                    if (_83.From == 1)
                    {
                        highp vec3 _546 = pow(clamp(_501, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                        _585 = (pow(max(_546 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_546 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_83.White);
                        break;
                    }
                    if (_83.From == 2)
                    {
                        _585 = (_501 * 80.0) / vec3(_83.White);
                        break;
                    }
                    _585 = pow(clamp(_501, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
                    break;
                } while(false);
                _448 = _587 + _585;
            }
            _582 = _587;
            _581++;
            continue;
        }
        else
        {
            break;
        }
    }
    highp vec3 _465 = _582 / vec3(float(_610.x * _418));
    highp float _567 = max(_465.x, max(_465.y, _465.z));
    _entryPointOutput = vec4((_465 * min(1.0, 3.0 / max(_567, 9.9999997473787516355514526367188e-05))) * smoothstep(0.819999992847442626953125, 1.0, pow(max(_567, 0.0), 0.4545454680919647216796875)), 1.0);
}

