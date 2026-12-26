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
} _167;

uniform highp sampler2D B_at;
uniform highp sampler2D A_at;
uniform highp sampler2D Src_at;
uniform highp sampler2D B1_at;

layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec4 _2600;
    do
    {
        highp vec2 _1431 = (vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy - _167.DstRect.xy) / _167.DstRect.zw;
        if (any(lessThan(_1431, vec2(0.0))) || any(greaterThan(_1431, vec2(1.0))))
        {
            highp vec4 _2599;
            do
            {
                highp float _1456 = float(_167.Number % 64u);
                highp vec3 _1535 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _1456) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _1544 = _1535 + vec3(dot(_1535, _1535.yzx + vec3(33.3300018310546875)));
                highp vec3 _1558 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _1456 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _1567 = _1558 + vec3(dot(_1558, _1558.yzx + vec3(33.3300018310546875)));
                highp float _1530 = fract((_1544.x + _1544.y) * _1544.z) - fract((_1567.x + _1567.y) * _1567.z);
                if (_167.To == 1)
                {
                    _2599 = vec4(vec3(6.7087971729051787406206130981445e-06) + vec3(_1530 * 0.000977517105638980865478515625), 1.0);
                    break;
                }
                if (_167.To == 2)
                {
                    _2599 = vec4(0.0, 0.0, 0.0, 1.0);
                    break;
                }
                highp float _1502 = _1530 * 0.0039215688593685626983642578125;
                _2599 = vec4(_1502, _1502, _1502, 1.0);
                break;
            } while(false);
            _2600 = _2599;
            break;
        }
        highp vec2 _1677 = floor(_1431 * _167.P[1].xy + vec2(-0.5));
        highp vec2 _1682 = _1431 * _167.P[1].xy + (vec2(-0.5) - _1677);
        highp vec2 _1686 = _1682 * 0.5;
        highp vec2 _1692 = _1682 * (_1682 * (vec2(1.0) - _1686) + vec2(-0.5));
        highp vec2 _1695 = _1682 * _1682;
        highp vec2 _1697 = _1682 * 1.5;
        highp vec2 _1711 = _1682 * (vec2(2.0) - _1697) + vec2(0.5);
        highp vec2 _1720 = _1695 * (vec2(-0.5) + _1686);
        highp vec2 _1723 = _1682 * _1711 + (_1695 * (vec2(-2.5) + _1697) + vec2(1.0));
        highp vec2 _1730 = (_1677 + vec2(-0.5)) / _167.P[1].xy;
        highp vec2 _1739 = ((_1677 + vec2(0.5)) + ((_1682 * _1711) / _1723)) / _167.P[1].xy;
        highp vec2 _1746 = (_1677 + vec2(2.5)) / _167.P[1].xy;
        highp float _1753 = _1692.x;
        highp float _1759 = _1739.x;
        highp float _1761 = _1730.y;
        highp float _1765 = _1723.x;
        highp float _1772 = _1746.x;
        highp float _1778 = _1720.x;
        highp float _1788 = _1730.x;
        highp float _1790 = _1739.y;
        highp float _1828 = _1746.y;
        highp vec4 _1859 = (((((textureLod(B_at, _1730, 0.0) * _1753) + (textureLod(B_at, vec2(_1759, _1761), 0.0) * _1765)) + (textureLod(B_at, vec2(_1772, _1761), 0.0) * _1778)) * _1692.y) + ((((textureLod(B_at, vec2(_1788, _1790), 0.0) * _1753) + (textureLod(B_at, _1739, 0.0) * _1765)) + (textureLod(B_at, vec2(_1772, _1790), 0.0) * _1778)) * _1723.y)) + ((((textureLod(B_at, vec2(_1788, _1828), 0.0) * _1753) + (textureLod(B_at, vec2(_1759, _1828), 0.0) * _1765)) + (textureLod(B_at, _1746, 0.0) * _1778)) * _1720.y);
        highp vec3 _1289 = _1859.xyz;
        highp vec3 _2586;
        if (_167.P[0].z > 0.5)
        {
            highp vec2 _1877 = _167.P[1].zw / _167.DstRect.zw;
            highp vec2 _1884 = _1431 * _167.P[1].zw + vec2(-0.5);
            highp vec2 _1887 = _1877 * 2.0;
            ivec2 _1890 = ivec2(ceil(_1884 - _1887));
            ivec2 _1899 = min((ivec2(floor(_1884 + _1887)) - _1890), ivec2(8));
            int _2584;
            highp vec2 _2927;
            _2927 = vec2(0.0);
            _2584 = 0;
            highp vec2 _2928;
            for (; _2584 <= _1899.y; _2927 = _2928, _2584++)
            {
                _2928 = _2927;
                for (int _2597 = 0; _2597 <= _1899.x; )
                {
                    highp vec2 _1919 = vec2(_1890 + ivec2(_2597, _2584));
                    highp vec4 _1970 = abs(vec4((_1919 - _1884) / _1877, 0.0, 0.0));
                    highp vec4 _1982 = (((_1970 * (-0.5)) + vec4(2.5)) * _1970 + vec4(-4.0)) * _1970 + vec4(2.0);
                    bvec4 _1984 = lessThan(_1970, vec4(2.0));
                    highp vec4 _1985 = vec4(_1984.x ? _1982.x : vec4(0.0).x, _1984.y ? _1982.y : vec4(0.0).y, _1984.z ? _1982.z : vec4(0.0).z, _1984.w ? _1982.w : vec4(0.0).w);
                    highp vec4 _1995 = (((_1970 * 1.5) - vec4(2.5)) * _1970) * _1970 + vec4(1.0);
                    bvec4 _1997 = lessThan(_1970, vec4(1.0));
                    highp vec4 _1998 = vec4(_1997.x ? _1995.x : _1985.x, _1997.y ? _1995.y : _1985.y, _1997.z ? _1995.z : _1985.z, _1997.w ? _1995.w : _1985.w);
                    _2928 += ((vec2(textureLod(A_at, (_1919 + vec2(0.5)) / _167.P[1].zw, 0.0).x, 1.0) * _1998.x) * _1998.y);
                    _2597++;
                    continue;
                }
            }
            highp vec2 _2020 = floor(_1884);
            highp vec2 _2025 = _1431 * _167.P[1].zw + (vec2(-0.5) - _2020);
            highp vec2 _2029 = _2025 * 0.5;
            highp vec2 _2035 = _2025 * (_2025 * (vec2(1.0) - _2029) + vec2(-0.5));
            highp vec2 _2038 = _2025 * _2025;
            highp vec2 _2040 = _2025 * 1.5;
            highp vec2 _2054 = _2025 * (vec2(2.0) - _2040) + vec2(0.5);
            highp vec2 _2063 = _2038 * (vec2(-0.5) + _2029);
            highp vec2 _2066 = _2025 * _2054 + (_2038 * (vec2(-2.5) + _2040) + vec2(1.0));
            highp vec2 _2073 = (_2020 + vec2(-0.5)) / _167.P[1].zw;
            highp vec2 _2082 = ((_2020 + vec2(0.5)) + ((_2025 * _2054) / _2066)) / _167.P[1].zw;
            highp vec2 _2089 = (_2020 + vec2(2.5)) / _167.P[1].zw;
            highp float _2096 = _2035.x;
            highp float _2102 = _2082.x;
            highp float _2104 = _2073.y;
            highp float _2108 = _2066.x;
            highp float _2115 = _2089.x;
            highp float _2121 = _2063.x;
            highp float _2131 = _2073.x;
            highp float _2133 = _2082.y;
            highp float _2171 = _2089.y;
            highp float _1311 = (any(greaterThan(_167.P[1].zw, _167.DstRect.zw * 1.0099999904632568359375)) ? (_2927.x / _2927.y) : ((((((textureLod(A_at, _2073, 0.0) * _2096) + (textureLod(A_at, vec2(_2102, _2104), 0.0) * _2108)) + (textureLod(A_at, vec2(_2115, _2104), 0.0) * _2121)) * _2035.y) + ((((textureLod(A_at, vec2(_2131, _2133), 0.0) * _2096) + (textureLod(A_at, _2082, 0.0) * _2108)) + (textureLod(A_at, vec2(_2115, _2133), 0.0) * _2121)) * _2066.y)) + ((((textureLod(A_at, vec2(_2131, _2171), 0.0) * _2096) + (textureLod(A_at, vec2(_2102, _2171), 0.0) * _2108)) + (textureLod(A_at, _2089, 0.0) * _2121)) * _2063.y)).x) - _1859.w;
            _2586 = _1289 + vec3(_1311);
        }
        else
        {
            _2586 = _1289;
        }
        bool _1321 = _167.P[0].y > 0.5;
        highp vec3 _2590;
        if ((_167.P[0].x < 1.0) || _1321)
        {
            highp vec3 _2238 = textureLod(Src_at, clamp(_1431 * _167.SrcRect.zw + _167.SrcRect.xy, _167.SrcRect.xy + vec2(0.5), (_167.SrcRect.xy + _167.SrcRect.zw) - vec2(0.5)) / _167.SrcSize, 0.0).xyz;
            highp vec3 _1331 = mix(_2238, _2586, vec3(_167.P[0].x));
            highp vec3 _2591;
            if (_1321)
            {
                _2591 = mix(_1331, _2238, vec3(smoothstep(0.100000001490116119384765625, 0.20000000298023223876953125, max(max(max(max(max(max(max(max(max(0.0, textureLod(B1_at, _1431 + (vec2(-1.25) / _167.P[1].xy), 0.0).x), textureLod(B1_at, _1431 + (vec2(0.0, -1.25) / _167.P[1].xy), 0.0).x), textureLod(B1_at, _1431 + (vec2(1.25, -1.25) / _167.P[1].xy), 0.0).x), textureLod(B1_at, _1431 + (vec2(-1.25, 0.0) / _167.P[1].xy), 0.0).x), textureLod(B1_at, _1431, 0.0).x), textureLod(B1_at, _1431 + (vec2(1.25, 0.0) / _167.P[1].xy), 0.0).x), textureLod(B1_at, _1431 + (vec2(-1.25, 1.25) / _167.P[1].xy), 0.0).x), textureLod(B1_at, _1431 + (vec2(0.0, 1.25) / _167.P[1].xy), 0.0).x), textureLod(B1_at, _1431 + (vec2(1.25) / _167.P[1].xy), 0.0).x))));
            }
            else
            {
                _2591 = _1331;
            }
            _2590 = _2591;
        }
        else
        {
            _2590 = _2586;
        }
        highp vec3 _1384 = clamp(_2590, vec3(0.0), vec3(1.0));
        if (_167.From != _167.To)
        {
            bool _2247;
            highp vec3 _2592;
            do
            {
                _2247 = _167.From == 1;
                if (_2247)
                {
                    highp vec3 _2283 = pow(clamp(_1384, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                    _2592 = (pow(max(_2283 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_2283 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_167.White);
                    break;
                }
                if (_167.From == 2)
                {
                    _2592 = (_1384 * 80.0) / vec3(_167.White);
                    break;
                }
                _2592 = pow(clamp(_1384, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
                break;
            } while(false);
            highp vec4 _2593;
            do
            {
                highp vec3 _2306 = max(_2592, vec3(0.0));
                highp float _2310 = float(_167.Number % 64u);
                highp vec3 _2389 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _2310) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _2398 = _2389 + vec3(dot(_2389, _2389.yzx + vec3(33.3300018310546875)));
                highp vec3 _2412 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _2310 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _2421 = _2412 + vec3(dot(_2412, _2412.yzx + vec3(33.3300018310546875)));
                highp float _2384 = fract((_2398.x + _2398.y) * _2398.z) - fract((_2421.x + _2421.y) * _2421.z);
                if (_167.To == 1)
                {
                    highp vec3 _2322 = _2306 * mat3(vec3(0.627399981021881103515625, 0.329299986362457275390625, 0.0432999990880489349365234375), vec3(0.069099999964237213134765625, 0.91949999332427978515625, 0.011400000192224979400634765625), vec3(0.01640000008046627044677734375, 0.087999999523162841796875, 0.895600020885467529296875));
                    bvec3 _2323 = bvec3(_2247);
                    highp vec3 _2441 = sqrt(sqrt(clamp((vec3(_2323.x ? _2306.x : _2322.x, _2323.y ? _2306.y : _2322.y, _2323.z ? _2306.z : _2322.z) * _167.White) * vec3(9.9999997473787516355514526367188e-05), vec3(0.0), vec3(1.0))));
                    highp vec3 _2332 = ((_2441 * (_2441 * (_2441 * (vec3(1900.3970947265625) + (_2441 * 1817.8089599609375)) + vec3(5.96346759796142578125)) + vec3(0.00157979479990899562835693359375)) + vec3(6.7087971729051787406206130981445e-06)) / (_2441 * (_2441 * (_2441 * (vec3(2000.373779296875) + (_2441 * 1012.25958251953125)) + vec3(665.256591796875)) + vec3(45.303302764892578125)) + vec3(1.0))) + vec3(_2384 * 0.000977517105638980865478515625);
                    _2593 = vec4(_2332, 1.0);
                    break;
                }
                if (_167.To == 2)
                {
                    _2593 = vec4((_2306 * _167.White) * vec3(0.012500000186264514923095703125), 1.0);
                    break;
                }
                highp vec3 _2483 = sqrt(sqrt(clamp(_2306, vec3(0.0), vec3(1.0))));
                _2593 = vec4(max((_2483 * (_2483 * (vec3(1.8016231060028076171875) + (_2483 * 7.769895076751708984375)) + vec3(0.0088834129273891448974609375)) + vec3(-1.3892610695620533078908920288086e-05)) / (_2483 * (_2483 * (vec3(1.4308640956878662109375) - (_2483 * 0.2574220597743988037109375)) + vec3(7.4068126678466796875)) + vec3(1.0)), vec3(0.0)) + vec3(_2384 * 0.0039215688593685626983642578125), 1.0);
                break;
            } while(false);
            _2600 = _2593;
            break;
        }
        highp float _1402 = float(_167.Number % 64u);
        highp vec3 _2534 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _1402) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
        highp vec3 _2543 = _2534 + vec3(dot(_2534, _2534.yzx + vec3(33.3300018310546875)));
        highp vec3 _2557 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _1402 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
        highp vec3 _2566 = _2557 + vec3(dot(_2557, _2557.yzx + vec3(33.3300018310546875)));
        _2600 = vec4(_1384 + vec3((fract((_2543.x + _2543.y) * _2543.z) - fract((_2566.x + _2566.y) * _2566.z)) / float((_167.To == 1) ? 1023 : 255)), 1.0);
        break;
    } while(false);
    _entryPointOutput = _2600;
}

