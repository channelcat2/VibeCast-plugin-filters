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
} _78;

uniform highp sampler2D Src_at;

in highp vec2 v_Uv;
layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec2 _355 = _78.SrcRect.zw / _78.Grid;
    ivec2 _362 = clamp(ivec2(ceil((_355 * 0.5) - vec2(0.00999999977648258209228515625))), ivec2(1), ivec2(4));
    bvec2 _550 = bvec2(all(lessThan(_355, vec2(1.0099999904632568359375))));
    ivec2 _551 = ivec2(_550.x ? ivec2(1).x : _362.x, _550.y ? ivec2(1).y : _362.y);
    int _525;
    highp vec3 _526;
    _526 = vec3(0.0);
    _525 = 0;
    highp vec3 _531;
    int _372;
    for (;;)
    {
        _372 = _551.y;
        if (_525 < _372)
        {
            _531 = _526;
            highp vec3 _402;
            for (int _527 = 0; _527 < _551.x; _531 = _402, _527++)
            {
                highp vec3 _455 = textureLod(Src_at, clamp((v_Uv + ((((vec2(float(_527), float(_525)) + vec2(0.5)) / vec2(_551)) - vec2(0.5)) / _78.Grid)) * _78.SrcRect.zw + _78.SrcRect.xy, _78.SrcRect.xy + vec2(0.5), (_78.SrcRect.xy + _78.SrcRect.zw) - vec2(0.5)) / _78.SrcSize, 0.0).xyz;
                highp vec3 _529;
                do
                {
                    if (_78.From == 1)
                    {
                        highp vec3 _500 = pow(clamp(_455, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                        _529 = (pow(max(_500 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_500 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_78.White);
                        break;
                    }
                    if (_78.From == 2)
                    {
                        _529 = (_455 * 80.0) / vec3(_78.White);
                        break;
                    }
                    _529 = pow(clamp(_455, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
                    break;
                } while(false);
                _402 = _531 + _529;
            }
            _526 = _531;
            _525++;
            continue;
        }
        else
        {
            break;
        }
    }
    _entryPointOutput = vec4(pow(max(_526 / vec3(float(_551.x * _372)), vec3(0.0)), vec3(0.4545454680919647216796875)), 1.0);
}

