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
} _28;

uniform highp sampler2D A_of;

in highp vec2 v_Uv;
layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec4 _620;
    do
    {
        int _407 = int(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).y);
        int _410 = int(floor(v_Uv.x * _28.Grid.x));
        highp float _422 = sqrt(_28.P[0].z * _28.P[0].z + (_28.P[4].y * _28.P[4].y));
        highp float _432 = sqrt(_422 * _422 + (_28.P[0].w * _28.P[0].w));
        bool _435 = _28.P[0].w > 0.0;
        int _447 = _435 ? min(int(ceil(_432 * 2.5)), 28) : min(int(ceil(_422 * 3.0)), 8);
        highp float _452 = (-v_Uv.x) * _28.Grid.x + (float(_410) + 0.5);
        highp vec2 _461 = vec2(-0.5) / vec2(_422 * _422, _432 * _432);
        highp vec2 _464 = exp(_461 * 2.0);
        highp vec2 _470 = exp((_461 * _452) * _452);
        highp vec3 _498 = _470.xyy;
        highp vec3 _500 = _470.xxx;
        bvec3 _501 = bvec3(_435);
        highp vec3 _619;
        highp vec2 _621;
        highp vec2 _622;
        highp vec2 _623;
        highp vec2 _624;
        highp vec2 _633;
        _633 = _470;
        _624 = _470;
        _623 = exp(_461 * ((-2.0) * _452 + 1.0));
        _622 = _470;
        _621 = exp(_461 * (2.0 * _452 + 1.0));
        _619 = texelFetch(A_of, ivec3(_410, _407, 0).xy, 0).xyz * vec3(_501.x ? _498.x : _500.x, _501.y ? _498.y : _500.y, _501.z ? _498.z : _500.z);
        for (int _618 = 1; _618 <= _447; )
        {
            highp vec2 _513 = _622 * _621;
            highp vec2 _516 = _624 * _623;
            highp vec3 _540 = _513.xyy;
            highp vec3 _542 = _513.xxx;
            highp vec3 _563 = _516.xyy;
            highp vec3 _565 = _516.xxx;
            _633 += (_622 * _621 + _516);
            _624 = _516;
            _623 *= _464;
            _622 = _513;
            _621 *= _464;
            _619 += (texelFetch(A_of, ivec3(_410 + _618, _407, 0).xy, 0).xyz * vec3(_501.x ? _540.x : _542.x, _501.y ? _540.y : _542.y, _501.z ? _540.z : _542.z) + (texelFetch(A_of, ivec3(_410 - _618, _407, 0).xy, 0).xyz * vec3(_501.x ? _563.x : _565.x, _501.y ? _563.y : _565.y, _501.z ? _563.z : _565.z)));
            _618++;
            continue;
        }
        if (!_435)
        {
            _620 = vec4(_619 / vec3(_633.x), 1.0);
            break;
        }
        _620 = vec4(pow(max((_619 / _633.xyy) * mat3(vec3(1.0, 0.95599997043609619140625, 0.619000017642974853515625), vec3(1.0, -0.272000014781951904296875, -0.647000014781951904296875), vec3(1.0, -1.10599994659423828125, 1.70299994945526123046875)), vec3(0.0)), vec3(2.2000000476837158203125)), 1.0);
        break;
    } while(false);
    _entryPointOutput = _620;
}

