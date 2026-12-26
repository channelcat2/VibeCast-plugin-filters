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
} _84;

uniform highp sampler2D Src_at;
uniform highp sampler2D A_of;

in highp vec2 v_Uv;
layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec2 _770 = _84.SrcRect.zw / _84.Grid;
    ivec2 _775 = clamp(ivec2(ceil(_770 - vec2(0.00999999977648258209228515625))), ivec2(1), ivec2(4));
    int _1280;
    highp vec3 _1281;
    highp vec3 _1394;
    highp vec3 _1395;
    highp vec3 _1396;
    highp vec3 _1398;
    highp vec3 _1400;
    highp vec3 _1402;
    _1402 = vec3(0.0);
    _1400 = vec3(0.0);
    _1398 = vec3(0.0);
    _1396 = vec3(0.0);
    _1395 = vec3(0.0);
    _1394 = vec3(0.0);
    _1281 = vec3(0.0);
    _1280 = 0;
    highp vec3 _1296;
    highp vec3 _1406;
    highp vec3 _1407;
    highp vec3 _1408;
    highp vec3 _1409;
    highp vec3 _1410;
    highp vec3 _1411;
    int _780;
    for (;;)
    {
        _780 = _775.y;
        if (_1280 < _780)
        {
            int _1294;
            _1411 = _1402;
            _1410 = _1396;
            _1409 = _1400;
            _1408 = _1395;
            _1407 = _1398;
            _1406 = _1394;
            _1296 = _1281;
            _1294 = 0;
            int _787;
            for (;;)
            {
                _787 = _775.x;
                if (_1294 < _787)
                {
                    highp vec3 _1013 = textureLod(Src_at, clamp((v_Uv + ((((vec2(float(_1294), float(_1280)) + vec2(0.5)) / vec2(_775)) - vec2(0.5)) / _84.Grid)) * _84.SrcRect.zw + _84.SrcRect.xy, _84.SrcRect.xy + vec2(0.5), (_84.SrcRect.xy + _84.SrcRect.zw) - vec2(0.5)) / _84.SrcSize, 0.0).xyz;
                    int _819 = _780 - 1;
                    int _838 = _787 - 1;
                    _1411 += (_1013 * float(_1280 == _819));
                    _1410 += (_1013 * float(_1294 == _838));
                    _1409 += (_1013 * float((_1280 > 0) && (_1280 < _819)));
                    _1408 += (_1013 * float((_1294 > 0) && (_1294 < _838)));
                    _1407 += (_1013 * float(_1280 == 0));
                    _1406 += (_1013 * float(_1294 == 0));
                    _1296 += _1013;
                    _1294++;
                    continue;
                }
                else
                {
                    break;
                }
            }
            _1402 = _1411;
            _1400 = _1409;
            _1398 = _1407;
            _1396 = _1410;
            _1395 = _1408;
            _1394 = _1406;
            _1281 = _1296;
            _1280++;
            continue;
        }
        else
        {
            break;
        }
    }
    int _888 = _775.x;
    highp vec3 _894 = _1281 / vec3(float(_888 * _780));
    highp vec3 _1282;
    if (_888 > 2)
    {
        highp vec3 _904 = vec3(float(_780));
        highp vec3 _905 = _1394 / _904;
        highp vec3 _916 = _1395 / vec3(float(_780 * (_888 - 2)));
        highp vec3 _923 = _1396 / _904;
        _1282 = _894 + ((max(_916 - max(_905, _923), vec3(0.0)) + min(_916 - min(_905, _923), vec3(0.0))) * ((_888 == 3) ? 0.670000016689300537109375 : 1.0));
    }
    else
    {
        _1282 = _894;
    }
    highp vec3 _1283;
    if (_780 > 2)
    {
        highp vec3 _942 = vec3(float(_888));
        highp vec3 _943 = _1398 / _942;
        highp vec3 _954 = _1400 / vec3(float(_888 * (_780 - 2)));
        highp vec3 _961 = _1402 / _942;
        _1283 = _1282 + ((max(_954 - max(_943, _961), vec3(0.0)) + min(_954 - min(_943, _961), vec3(0.0))) * ((_780 == 3) ? 0.670000016689300537109375 : 1.0));
    }
    else
    {
        _1283 = _1282;
    }
    int _1051;
    bool _1052;
    highp vec3 _974 = clamp(_1283, vec3(0.0), vec3(1.0));
    highp vec3 _1284;
    do
    {
        _1051 = _84.From;
        _1052 = _1051 == 1;
        if (_1052)
        {
            highp vec3 _1088 = pow(clamp(_974, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
            _1284 = (pow(max(_1088 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_1088 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_84.White);
            break;
        }
        if (_1051 == 2)
        {
            _1284 = (_974 * 80.0) / vec3(_84.White);
            break;
        }
        _1284 = pow(clamp(_974, vec3(0.0), vec3(1.0)), vec3(_84.P[3].w));
        break;
    } while(false);
    ivec2 _1121 = clamp(ivec2(ceil((_770 * 0.5) - vec2(0.00999999977648258209228515625))), ivec2(1), ivec2(4));
    bvec2 _1416 = bvec2(all(lessThan(_770, vec2(1.0099999904632568359375))));
    ivec2 _1417 = ivec2(_1416.x ? ivec2(1).x : _1121.x, _1416.y ? ivec2(1).y : _1121.y);
    int _1285;
    highp vec3 _1286;
    _1286 = vec3(0.0);
    _1285 = 0;
    highp vec3 _1292;
    int _1131;
    for (;;)
    {
        _1131 = _1417.y;
        if (_1285 < _1131)
        {
            _1292 = _1286;
            highp vec3 _1161;
            for (int _1288 = 0; _1288 < _1417.x; _1292 = _1161, _1288++)
            {
                highp vec3 _1214 = textureLod(Src_at, clamp((v_Uv + ((((vec2(float(_1288), float(_1285)) + vec2(0.5)) / vec2(_1417)) - vec2(0.5)) / _84.Grid)) * _84.SrcRect.zw + _84.SrcRect.xy, _84.SrcRect.xy + vec2(0.5), (_84.SrcRect.xy + _84.SrcRect.zw) - vec2(0.5)) / _84.SrcSize, 0.0).xyz;
                highp vec3 _1290;
                do
                {
                    if (_1052)
                    {
                        highp vec3 _1259 = pow(clamp(_1214, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                        _1290 = (pow(max(_1259 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_1259 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_84.White);
                        break;
                    }
                    if (_1051 == 2)
                    {
                        _1290 = (_1214 * 80.0) / vec3(_84.White);
                        break;
                    }
                    _1290 = pow(clamp(_1214, vec3(0.0), vec3(1.0)), vec3(_84.P[3].w));
                    break;
                } while(false);
                _1161 = _1292 + _1290;
            }
            _1286 = _1292;
            _1285++;
            continue;
        }
        else
        {
            break;
        }
    }
    highp vec3 _1178 = _1286 / vec3(float(_1417.x * _1131));
    bvec3 _701 = bvec3(_84.M0.w > 0.0);
    highp vec3 _707 = min(vec3(_701.x ? _1284.x : _1178.x, _701.y ? _1284.y : _1178.y, _701.z ? _1284.z : _1178.z), vec3(max(_84.Room, 1.0)));
    highp vec3 _1287;
    if (_84.P[3].z > 0.0)
    {
        _1287 = max(_707, (texelFetch(A_of, ivec3(ivec2(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy), 0).xy, 0).xyz * _84.P[3].z) * vec3(1.0, 0.86000001430511474609375, 0.699999988079071044921875));
    }
    else
    {
        _1287 = _707;
    }
    _entryPointOutput = vec4(_1287, 1.0);
}

