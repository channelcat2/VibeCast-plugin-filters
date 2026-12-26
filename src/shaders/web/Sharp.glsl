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
} _157;

uniform highp sampler2D Src_at;

layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec4 _2013;
    do
    {
        highp vec2 _847 = (vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy - _157.DstRect.xy) / _157.DstRect.zw;
        if (any(lessThan(_847, vec2(0.0))) || any(greaterThan(_847, vec2(1.0))))
        {
            highp vec4 _2012;
            do
            {
                highp float _872 = float(_157.Number % 64u);
                highp vec3 _951 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _872) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _960 = _951 + vec3(dot(_951, _951.yzx + vec3(33.3300018310546875)));
                highp vec3 _974 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _872 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _983 = _974 + vec3(dot(_974, _974.yzx + vec3(33.3300018310546875)));
                highp float _946 = fract((_960.x + _960.y) * _960.z) - fract((_983.x + _983.y) * _983.z);
                if (_157.To == 1)
                {
                    _2012 = vec4(vec3(6.7087971729051787406206130981445e-06) + vec3(_946 * 0.000977517105638980865478515625), 1.0);
                    break;
                }
                if (_157.To == 2)
                {
                    _2012 = vec4(0.0, 0.0, 0.0, 1.0);
                    break;
                }
                highp float _918 = _946 * 0.0039215688593685626983642578125;
                _2012 = vec4(_918, _918, _918, 1.0);
                break;
            } while(false);
            _2013 = _2012;
            break;
        }
        highp vec2 _765 = _847 * _157.Grid + vec2(-0.5);
        highp vec2 _772 = floor(_765);
        highp vec2 _788 = clamp(((((_765 - _772) - vec2(0.5)) * (_157.DstRect.zw / _157.Grid)) * mix(1.0, 0.3499999940395355224609375, _157.P[0].x)) + vec2(0.5), vec2(0.0), vec2(1.0));
        highp vec2 _793 = (_772 + vec2(0.5)) / _157.Grid;
        highp vec2 _1086 = _157.SrcRect.zw / _157.Grid;
        ivec2 _1093 = clamp(ivec2(ceil((_1086 * 0.5) - vec2(0.00999999977648258209228515625))), ivec2(1), ivec2(4));
        bvec2 _2098 = bvec2(all(lessThan(_1086, vec2(1.0099999904632568359375))));
        ivec2 _2099 = ivec2(_2098.x ? ivec2(1).x : _1093.x, _2098.y ? ivec2(1).y : _1093.y);
        int _1979;
        highp vec3 _1980;
        _1980 = vec3(0.0);
        _1979 = 0;
        highp vec3 _2010;
        int _1103;
        for (;;)
        {
            _1103 = _2099.y;
            if (_1979 < _1103)
            {
                _2010 = _1980;
                highp vec3 _1133;
                for (int _2006 = 0; _2006 < _2099.x; _2010 = _1133, _2006++)
                {
                    highp vec3 _1186 = textureLod(Src_at, clamp((_793 + ((((vec2(float(_2006), float(_1979)) + vec2(0.5)) / vec2(_2099)) - vec2(0.5)) / _157.Grid)) * _157.SrcRect.zw + _157.SrcRect.xy, _157.SrcRect.xy + vec2(0.5), (_157.SrcRect.xy + _157.SrcRect.zw) - vec2(0.5)) / _157.SrcSize, 0.0).xyz;
                    highp vec3 _2008;
                    do
                    {
                        if (_157.From == 1)
                        {
                            highp vec3 _1231 = pow(clamp(_1186, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                            _2008 = (pow(max(_1231 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_1231 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_157.White);
                            break;
                        }
                        if (_157.From == 2)
                        {
                            _2008 = (_1186 * 80.0) / vec3(_157.White);
                            break;
                        }
                        _2008 = pow(clamp(_1186, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
                        break;
                    } while(false);
                    _1133 = _2010 + _2008;
                }
                _1980 = _2010;
                _1979++;
                continue;
            }
            else
            {
                break;
            }
        }
        int _1144 = _2099.x;
        highp vec3 _1149 = vec3(float(_1144 * _1103));
        highp vec2 _799 = (_772 + vec2(1.5, 0.5)) / _157.Grid;
        highp vec3 _1982;
        _1982 = vec3(0.0);
        highp vec3 _2004;
        for (int _1981 = 0; _1981 < _1103; _1982 = _2004, _1981++)
        {
            _2004 = _1982;
            highp vec3 _1304;
            for (int _2000 = 0; _2000 < _1144; _2004 = _1304, _2000++)
            {
                highp vec3 _1357 = textureLod(Src_at, clamp((_799 + ((((vec2(float(_2000), float(_1981)) + vec2(0.5)) / vec2(_2099)) - vec2(0.5)) / _157.Grid)) * _157.SrcRect.zw + _157.SrcRect.xy, _157.SrcRect.xy + vec2(0.5), (_157.SrcRect.xy + _157.SrcRect.zw) - vec2(0.5)) / _157.SrcSize, 0.0).xyz;
                highp vec3 _2002;
                do
                {
                    if (_157.From == 1)
                    {
                        highp vec3 _1402 = pow(clamp(_1357, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                        _2002 = (pow(max(_1402 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_1402 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_157.White);
                        break;
                    }
                    if (_157.From == 2)
                    {
                        _2002 = (_1357 * 80.0) / vec3(_157.White);
                        break;
                    }
                    _2002 = pow(clamp(_1357, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
                    break;
                } while(false);
                _1304 = _2004 + _2002;
            }
        }
        highp vec2 _805 = (_772 + vec2(0.5, 1.5)) / _157.Grid;
        highp vec3 _1984;
        _1984 = vec3(0.0);
        highp vec3 _1998;
        for (int _1983 = 0; _1983 < _1103; _1984 = _1998, _1983++)
        {
            _1998 = _1984;
            highp vec3 _1475;
            for (int _1994 = 0; _1994 < _1144; _1998 = _1475, _1994++)
            {
                highp vec3 _1528 = textureLod(Src_at, clamp((_805 + ((((vec2(float(_1994), float(_1983)) + vec2(0.5)) / vec2(_2099)) - vec2(0.5)) / _157.Grid)) * _157.SrcRect.zw + _157.SrcRect.xy, _157.SrcRect.xy + vec2(0.5), (_157.SrcRect.xy + _157.SrcRect.zw) - vec2(0.5)) / _157.SrcSize, 0.0).xyz;
                highp vec3 _1996;
                do
                {
                    if (_157.From == 1)
                    {
                        highp vec3 _1573 = pow(clamp(_1528, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                        _1996 = (pow(max(_1573 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_1573 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_157.White);
                        break;
                    }
                    if (_157.From == 2)
                    {
                        _1996 = (_1528 * 80.0) / vec3(_157.White);
                        break;
                    }
                    _1996 = pow(clamp(_1528, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
                    break;
                } while(false);
                _1475 = _1998 + _1996;
            }
        }
        highp vec2 _812 = (_772 + vec2(1.5)) / _157.Grid;
        highp vec3 _1986;
        _1986 = vec3(0.0);
        highp vec3 _1992;
        for (int _1985 = 0; _1985 < _1103; _1986 = _1992, _1985++)
        {
            _1992 = _1986;
            highp vec3 _1646;
            for (int _1988 = 0; _1988 < _1144; _1992 = _1646, _1988++)
            {
                highp vec3 _1699 = textureLod(Src_at, clamp((_812 + ((((vec2(float(_1988), float(_1985)) + vec2(0.5)) / vec2(_2099)) - vec2(0.5)) / _157.Grid)) * _157.SrcRect.zw + _157.SrcRect.xy, _157.SrcRect.xy + vec2(0.5), (_157.SrcRect.xy + _157.SrcRect.zw) - vec2(0.5)) / _157.SrcSize, 0.0).xyz;
                highp vec3 _1990;
                do
                {
                    if (_157.From == 1)
                    {
                        highp vec3 _1744 = pow(clamp(_1699, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                        _1990 = (pow(max(_1744 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_1744 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_157.White);
                        break;
                    }
                    if (_157.From == 2)
                    {
                        _1990 = (_1699 * 80.0) / vec3(_157.White);
                        break;
                    }
                    _1990 = pow(clamp(_1699, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
                    break;
                } while(false);
                _1646 = _1992 + _1990;
            }
        }
        highp vec3 _819 = vec3(_788.x);
        highp vec4 _1987;
        do
        {
            highp vec3 _1767 = max(mix(mix(_1980 / _1149, _1982 / _1149, _819), mix(_1984 / _1149, _1986 / _1149, _819), vec3(_788.y)), vec3(0.0));
            highp float _1771 = float(_157.Number % 64u);
            highp vec3 _1850 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _1771) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
            highp vec3 _1859 = _1850 + vec3(dot(_1850, _1850.yzx + vec3(33.3300018310546875)));
            highp vec3 _1873 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _1771 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
            highp vec3 _1882 = _1873 + vec3(dot(_1873, _1873.yzx + vec3(33.3300018310546875)));
            highp float _1845 = fract((_1859.x + _1859.y) * _1859.z) - fract((_1882.x + _1882.y) * _1882.z);
            if (_157.To == 1)
            {
                highp vec3 _1783 = _1767 * mat3(vec3(0.627399981021881103515625, 0.329299986362457275390625, 0.0432999990880489349365234375), vec3(0.069099999964237213134765625, 0.91949999332427978515625, 0.011400000192224979400634765625), vec3(0.01640000008046627044677734375, 0.087999999523162841796875, 0.895600020885467529296875));
                bvec3 _1784 = bvec3(_157.From == 1);
                highp vec3 _1902 = sqrt(sqrt(clamp((vec3(_1784.x ? _1767.x : _1783.x, _1784.y ? _1767.y : _1783.y, _1784.z ? _1767.z : _1783.z) * _157.White) * vec3(9.9999997473787516355514526367188e-05), vec3(0.0), vec3(1.0))));
                _1987 = vec4(((_1902 * (_1902 * (_1902 * (vec3(1900.3970947265625) + (_1902 * 1817.8089599609375)) + vec3(5.96346759796142578125)) + vec3(0.00157979479990899562835693359375)) + vec3(6.7087971729051787406206130981445e-06)) / (_1902 * (_1902 * (_1902 * (vec3(2000.373779296875) + (_1902 * 1012.25958251953125)) + vec3(665.256591796875)) + vec3(45.303302764892578125)) + vec3(1.0))) + vec3(_1845 * 0.000977517105638980865478515625), 1.0);
                break;
            }
            if (_157.To == 2)
            {
                _1987 = vec4((_1767 * _157.White) * vec3(0.012500000186264514923095703125), 1.0);
                break;
            }
            highp vec3 _1944 = sqrt(sqrt(clamp(_1767, vec3(0.0), vec3(1.0))));
            _1987 = vec4(max((_1944 * (_1944 * (vec3(1.8016231060028076171875) + (_1944 * 7.769895076751708984375)) + vec3(0.0088834129273891448974609375)) + vec3(-1.3892610695620533078908920288086e-05)) / (_1944 * (_1944 * (vec3(1.4308640956878662109375) - (_1944 * 0.2574220597743988037109375)) + vec3(7.4068126678466796875)) + vec3(1.0)), vec3(0.0)) + vec3(_1845 * 0.0039215688593685626983642578125), 1.0);
            break;
        } while(false);
        _2013 = _1987;
        break;
    } while(false);
    _entryPointOutput = _2013;
}

