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
    highp vec2 _393 = _83.SrcRect.zw / _83.DstSize;
    ivec2 _400 = clamp(ivec2(ceil((_393 * 0.5) - vec2(0.00999999977648258209228515625))), ivec2(1), ivec2(4));
    bvec2 _598 = bvec2(all(lessThan(_393, vec2(1.0099999904632568359375))));
    ivec2 _599 = ivec2(_598.x ? ivec2(1).x : _400.x, _598.y ? ivec2(1).y : _400.y);
    int _573;
    highp vec3 _574;
    _574 = vec3(0.0);
    _573 = 0;
    highp vec3 _579;
    int _410;
    for (;;)
    {
        _410 = _599.y;
        if (_573 < _410)
        {
            _579 = _574;
            highp vec3 _440;
            for (int _575 = 0; _575 < _599.x; _579 = _440, _575++)
            {
                highp vec3 _493 = textureLod(Src_at, clamp((v_Uv + ((((vec2(float(_575), float(_573)) + vec2(0.5)) / vec2(_599)) - vec2(0.5)) / _83.DstSize)) * _83.SrcRect.zw + _83.SrcRect.xy, _83.SrcRect.xy + vec2(0.5), (_83.SrcRect.xy + _83.SrcRect.zw) - vec2(0.5)) / _83.SrcSize, 0.0).xyz;
                highp vec3 _577;
                do
                {
                    if (_83.From == 1)
                    {
                        highp vec3 _538 = pow(clamp(_493, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                        _577 = (pow(max(_538 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_538 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_83.White);
                        break;
                    }
                    if (_83.From == 2)
                    {
                        _577 = (_493 * 80.0) / vec3(_83.White);
                        break;
                    }
                    _577 = pow(clamp(_493, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
                    break;
                } while(false);
                _440 = _579 + _577;
            }
            _574 = _579;
            _573++;
            continue;
        }
        else
        {
            break;
        }
    }
    highp vec3 _457 = _574 / vec3(float(_599.x * _410));
    highp float _564 = pow(max((_83.From == 1) ? dot(_457, vec3(0.2626999914646148681640625, 0.677999973297119140625, 0.0593000017106533050537109375)) : dot(_457, vec3(0.2125999927520751953125, 0.715200006961822509765625, 0.072200000286102294921875)), 0.0), 0.4545454680919647216796875);
    _entryPointOutput = vec4(_564, _564 * _564, min(_564, 1.0), 1.0);
}

