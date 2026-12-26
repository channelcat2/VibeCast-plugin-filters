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
} _151;

uniform highp sampler2D Src_at;

layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec4 _1117;
    do
    {
        highp vec2 _574 = (vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy - _151.DstRect.xy) / _151.DstRect.zw;
        if (any(lessThan(_574, vec2(0.0))) || any(greaterThan(_574, vec2(1.0))))
        {
            highp vec4 _1116;
            do
            {
                highp float _599 = float(_151.Number % 64u);
                highp vec3 _678 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _599) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _687 = _678 + vec3(dot(_678, _678.yzx + vec3(33.3300018310546875)));
                highp vec3 _701 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _599 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _710 = _701 + vec3(dot(_701, _701.yzx + vec3(33.3300018310546875)));
                highp float _673 = fract((_687.x + _687.y) * _687.z) - fract((_710.x + _710.y) * _710.z);
                if (_151.To == 1)
                {
                    _1116 = vec4(vec3(6.7087971729051787406206130981445e-06) + vec3(_673 * 0.000977517105638980865478515625), 1.0);
                    break;
                }
                if (_151.To == 2)
                {
                    _1116 = vec4(0.0, 0.0, 0.0, 1.0);
                    break;
                }
                highp float _645 = _673 * 0.0039215688593685626983642578125;
                _1116 = vec4(_645, _645, _645, 1.0);
                break;
            } while(false);
            _1117 = _1116;
            break;
        }
        bool _843;
        highp vec3 _834 = textureLod(Src_at, clamp(_574 * _151.SrcRect.zw + _151.SrcRect.xy, _151.SrcRect.xy + vec2(0.5), (_151.SrcRect.xy + _151.SrcRect.zw) - vec2(0.5)) / _151.SrcSize, 0.0).xyz;
        highp vec3 _1114;
        do
        {
            _843 = _151.From == 1;
            if (_843)
            {
                highp vec3 _879 = pow(clamp(_834, vec3(0.0), vec3(1.0)), vec3(0.0126833133399486541748046875));
                _1114 = (pow(max(_879 - vec3(0.8359375), vec3(0.0)) / (vec3(18.8515625) - (_879 * 18.6875)), vec3(6.277394771575927734375)) * 10000.0) / vec3(_151.White);
                break;
            }
            if (_151.From == 2)
            {
                _1114 = (_834 * 80.0) / vec3(_151.White);
                break;
            }
            _1114 = pow(clamp(_834, vec3(0.0), vec3(1.0)), vec3(2.2000000476837158203125));
            break;
        } while(false);
        highp vec4 _1115;
        do
        {
            highp vec3 _902 = max(_1114, vec3(0.0));
            highp float _906 = float(_151.Number % 64u);
            highp vec3 _985 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _906) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
            highp vec3 _994 = _985 + vec3(dot(_985, _985.yzx + vec3(33.3300018310546875)));
            highp vec3 _1008 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _906 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
            highp vec3 _1017 = _1008 + vec3(dot(_1008, _1008.yzx + vec3(33.3300018310546875)));
            highp float _980 = fract((_994.x + _994.y) * _994.z) - fract((_1017.x + _1017.y) * _1017.z);
            if (_151.To == 1)
            {
                highp vec3 _918 = _902 * mat3(vec3(0.627399981021881103515625, 0.329299986362457275390625, 0.0432999990880489349365234375), vec3(0.069099999964237213134765625, 0.91949999332427978515625, 0.011400000192224979400634765625), vec3(0.01640000008046627044677734375, 0.087999999523162841796875, 0.895600020885467529296875));
                bvec3 _919 = bvec3(_843);
                highp vec3 _1037 = sqrt(sqrt(clamp((vec3(_919.x ? _902.x : _918.x, _919.y ? _902.y : _918.y, _919.z ? _902.z : _918.z) * _151.White) * vec3(9.9999997473787516355514526367188e-05), vec3(0.0), vec3(1.0))));
                highp vec3 _928 = ((_1037 * (_1037 * (_1037 * (vec3(1900.3970947265625) + (_1037 * 1817.8089599609375)) + vec3(5.96346759796142578125)) + vec3(0.00157979479990899562835693359375)) + vec3(6.7087971729051787406206130981445e-06)) / (_1037 * (_1037 * (_1037 * (vec3(2000.373779296875) + (_1037 * 1012.25958251953125)) + vec3(665.256591796875)) + vec3(45.303302764892578125)) + vec3(1.0))) + vec3(_980 * 0.000977517105638980865478515625);
                _1115 = vec4(_928, 1.0);
                break;
            }
            if (_151.To == 2)
            {
                _1115 = vec4((_902 * _151.White) * vec3(0.012500000186264514923095703125), 1.0);
                break;
            }
            highp vec3 _1079 = sqrt(sqrt(clamp(_902, vec3(0.0), vec3(1.0))));
            _1115 = vec4(max((_1079 * (_1079 * (vec3(1.8016231060028076171875) + (_1079 * 7.769895076751708984375)) + vec3(0.0088834129273891448974609375)) + vec3(-1.3892610695620533078908920288086e-05)) / (_1079 * (_1079 * (vec3(1.4308640956878662109375) - (_1079 * 0.2574220597743988037109375)) + vec3(7.4068126678466796875)) + vec3(1.0)), vec3(0.0)) + vec3(_980 * 0.0039215688593685626983642578125), 1.0);
            break;
        } while(false);
        _1117 = _1115;
        break;
    } while(false);
    _entryPointOutput = _1117;
}

