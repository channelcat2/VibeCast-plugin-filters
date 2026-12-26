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
} _163;

uniform highp sampler2D Src_at;

layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec4 _1723;
    do
    {
        highp vec2 _942 = (vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy - _163.DstRect.xy) / _163.DstRect.zw;
        if (any(lessThan(_942, vec2(0.0))) || any(greaterThan(_942, vec2(1.0))))
        {
            highp vec4 _1722;
            do
            {
                highp float _967 = float(_163.Number % 64u);
                highp vec3 _1046 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _967) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _1055 = _1046 + vec3(dot(_1046, _1046.yzx + vec3(33.3300018310546875)));
                highp vec3 _1069 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _967 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _1078 = _1069 + vec3(dot(_1069, _1069.yzx + vec3(33.3300018310546875)));
                highp float _1041 = fract((_1055.x + _1055.y) * _1055.z) - fract((_1078.x + _1078.y) * _1078.z);
                if (_163.To == 1)
                {
                    _1722 = vec4(vec3(6.7087971729051787406206130981445e-06) + vec3(_1041 * 0.000977517105638980865478515625), 1.0);
                    break;
                }
                if (_163.To == 2)
                {
                    _1722 = vec4(0.0, 0.0, 0.0, 1.0);
                    break;
                }
                highp float _1013 = _1041 * 0.0039215688593685626983642578125;
                _1722 = vec4(_1013, _1013, _1013, 1.0);
                break;
            } while(false);
            _1723 = _1722;
            break;
        }
        highp vec2 _838 = _942 * _163.Grid;
        highp vec2 _845 = (_163.Grid * 0.5) / _163.DstRect.zw;
        highp vec2 _852 = (floor(_838) + vec2(0.5)) / _163.Grid;
        highp vec2 _1181 = _163.SrcRect.zw / _163.Grid;
        ivec2 _1188 = clamp(ivec2(ceil((_1181 * 0.5) - vec2(0.00999999977648258209228515625))), ivec2(1), ivec2(4));
        bvec2 _1791 = bvec2(all(lessThan(_1181, vec2(1.0099999904632568359375))));
        ivec2 _1792 = ivec2(_1791.x ? ivec2(1).x : _1188.x, _1791.y ? ivec2(1).y : _1188.y);
        int _1713;
        highp vec3 _1714;
        _1714 = vec3(0.0);
        _1713 = 0;
        highp vec3 _1720;
        int _1198;
        for (;;)
        {
            _1198 = _1792.y;
            if (_1713 < _1198)
            {
                _1720 = _1714;
                highp vec3 _1228;
                for (int _1716 = 0; _1716 < _1792.x; _1720 = _1228, _1716++)
                {
                    highp vec3 _1281 = textureLod(Src_at, clamp((_852 + ((((vec2(float(_1716), float(_1713)) + vec2(0.5)) / vec2(_1792)) - vec2(0.5)) / _163.Grid)) * _163.SrcRect.zw + _163.SrcRect.xy, _163.SrcRect.xy + vec2(0.5), (_163.SrcRect.xy + _163.SrcRect.zw) - vec2(0.5)) / _163.SrcSize, 0.0).xyz;
                    highp vec3 _1718;
                    do
                    {
                        if (_163.From == 1)
                        {
                            highp vec3 _1326 = pow(clamp(_1281, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                            _1718 = (pow(max(_1326 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_1326 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_163.White);
                            break;
                        }
                        if (_163.From == 2)
                        {
                            _1718 = (_1281 * 80.0) / vec3(_163.White);
                            break;
                        }
                        _1718 = pow(clamp(_1281, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
                        break;
                    } while(false);
                    _1228 = _1720 + _1718;
                }
                _1714 = _1720;
                _1713++;
                continue;
            }
            else
            {
                break;
            }
        }
        highp vec3 _858 = (_1714 / vec3(float(_1792.x * _1198))) * _163.P[0].z;
        highp vec3 _868 = max(clamp(_858 / vec3(_163.Room), vec3(0.0), vec3(1.0)), vec3(0.2899999916553497314453125));
        highp vec3 _872 = vec3(_838.x) - vec3(0.16666667163372039794921875, 0.5, 0.833333313465118408203125);
        highp float _876 = _845.x;
        highp float _878 = _868.x;
        highp float _1345 = 0.5 * _878 + _872.x;
        highp float _1347 = _1345 - _876;
        highp float _1353 = _1345 + _876;
        highp float _1374 = 2.0 * _876;
        highp float _885 = _868.y;
        highp float _1383 = 0.5 * _885 + _872.y;
        highp float _1385 = _1383 - _876;
        highp float _1391 = _1383 + _876;
        highp float _892 = _868.z;
        highp float _1421 = 0.5 * _892 + _872.z;
        highp float _1423 = _1421 - _876;
        highp float _1429 = _1421 + _876;
        highp float _900 = (-0.14000000059604644775390625) * _163.P[0].y + 1.0;
        highp float _905 = _845.y;
        highp float _1459 = 0.5 * _900 + (_838.y - 0.5);
        highp float _1461 = _1459 - _905;
        highp float _1467 = _1459 + _905;
        highp vec3 _924 = ((_858 * mix(vec3(1.0), vec3((((-floor(_1347)) * _878 + (floor(_1353) * _878 + min(fract(_1353), _878))) - min(fract(_1347), _878)) / _1374, (((-floor(_1385)) * _885 + (floor(_1391) * _885 + min(fract(_1391), _885))) - min(fract(_1385), _885)) / _1374, (((-floor(_1423)) * _892 + (floor(_1429) * _892 + min(fract(_1429), _892))) - min(fract(_1423), _892)) / _1374) / _868, vec3(_163.P[0].x))) * ((((-floor(_1461)) * _900 + (floor(_1467) * _900 + min(fract(_1467), _900))) - min(fract(_1461), _900)) / (2.0 * _905))) / vec3(mix(1.0, _900, clamp(_163.Room - 1.0, 0.0, 1.0)));
        highp vec4 _1715;
        do
        {
            highp vec3 _1501 = max(_924, vec3(0.0));
            highp float _1505 = float(_163.Number % 64u);
            highp vec3 _1584 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _1505) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
            highp vec3 _1593 = _1584 + vec3(dot(_1584, _1584.yzx + vec3(33.3300018310546875)));
            highp vec3 _1607 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _1505 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
            highp vec3 _1616 = _1607 + vec3(dot(_1607, _1607.yzx + vec3(33.3300018310546875)));
            highp float _1579 = fract((_1593.x + _1593.y) * _1593.z) - fract((_1616.x + _1616.y) * _1616.z);
            if (_163.To == 1)
            {
                highp vec3 _1517 = _1501 * mat3(vec3(0.627399981021881103515625, 0.329299986362457275390625, 0.0432999990880489349365234375), vec3(0.069099999964237213134765625, 0.91949999332427978515625, 0.011400000192224979400634765625), vec3(0.01640000008046627044677734375, 0.087999999523162841796875, 0.895600020885467529296875));
                bvec3 _1518 = bvec3(_163.From == 1);
                highp vec3 _1636 = sqrt(sqrt(clamp((vec3(_1518.x ? _1501.x : _1517.x, _1518.y ? _1501.y : _1517.y, _1518.z ? _1501.z : _1517.z) * _163.White) * vec3(9.9999997473787516355514526367188e-05), vec3(0.0), vec3(1.0))));
                highp vec3 _1527 = ((_1636 * (_1636 * (_1636 * (vec3(1900.3970947265625) + (_1636 * 1817.8089599609375)) + vec3(5.96346759796142578125)) + vec3(0.00157979479990899562835693359375)) + vec3(6.7087971729051787406206130981445e-06)) / (_1636 * (_1636 * (_1636 * (vec3(2000.373779296875) + (_1636 * 1012.25958251953125)) + vec3(665.256591796875)) + vec3(45.303302764892578125)) + vec3(1.0))) + vec3(_1579 * 0.000977517105638980865478515625);
                _1715 = vec4(_1527, 1.0);
                break;
            }
            if (_163.To == 2)
            {
                _1715 = vec4((_1501 * _163.White) * vec3(0.012500000186264514923095703125), 1.0);
                break;
            }
            highp vec3 _1678 = sqrt(sqrt(clamp(_1501, vec3(0.0), vec3(1.0))));
            _1715 = vec4(max((_1678 * (_1678 * (vec3(1.8016231060028076171875) + (_1678 * 7.769895076751708984375)) + vec3(0.0088834129273891448974609375)) + vec3(-1.3892610695620533078908920288086e-05)) / (_1678 * (_1678 * (vec3(1.4308640956878662109375) - (_1678 * 0.2574220597743988037109375)) + vec3(7.4068126678466796875)) + vec3(1.0)), vec3(0.0)) + vec3(_1579 * 0.0039215688593685626983642578125), 1.0);
            break;
        } while(false);
        _1723 = _1715;
        break;
    } while(false);
    _entryPointOutput = _1723;
}

