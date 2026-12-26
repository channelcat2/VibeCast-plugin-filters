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
} _211;

uniform highp sampler2D A_at;

layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec4 _912;
    do
    {
        highp vec2 _462 = (vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy - _211.DstRect.xy) / _211.DstRect.zw;
        if (any(lessThan(_462, vec2(0.0))) || any(greaterThan(_462, vec2(1.0))))
        {
            highp vec4 _911;
            do
            {
                highp float _487 = float(_211.Number % 64u);
                highp vec3 _566 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _487) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _575 = _566 + vec3(dot(_566, _566.yzx + vec3(33.3300018310546875)));
                highp vec3 _589 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _487 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
                highp vec3 _598 = _589 + vec3(dot(_589, _589.yzx + vec3(33.3300018310546875)));
                highp float _561 = fract((_575.x + _575.y) * _575.z) - fract((_598.x + _598.y) * _598.z);
                if (_211.To == 1)
                {
                    _911 = vec4(vec3(6.7087971729051787406206130981445e-06) + vec3(_561 * 0.000977517105638980865478515625), 1.0);
                    break;
                }
                if (_211.To == 2)
                {
                    _911 = vec4(0.0, 0.0, 0.0, 1.0);
                    break;
                }
                highp float _533 = _561 * 0.0039215688593685626983642578125;
                _911 = vec4(_533, _533, _533, 1.0);
                break;
            } while(false);
            _912 = _911;
            break;
        }
        highp vec4 _910;
        do
        {
            highp vec3 _698 = max(textureLod(A_at, _462, 0.0).xyz, vec3(0.0));
            highp float _702 = float(_211.Number % 64u);
            highp vec3 _781 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy, _702) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
            highp vec3 _790 = _781 + vec3(dot(_781, _781.yzx + vec3(33.3300018310546875)));
            highp vec3 _804 = fract(vec3(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy + vec2(71.6999969482421875), _702 + 3.0) * vec3(0.103100001811981201171875, 0.10300000011920928955078125, 0.097300000488758087158203125));
            highp vec3 _813 = _804 + vec3(dot(_804, _804.yzx + vec3(33.3300018310546875)));
            highp float _776 = fract((_790.x + _790.y) * _790.z) - fract((_813.x + _813.y) * _813.z);
            if (_211.To == 1)
            {
                highp vec3 _714 = _698 * mat3(vec3(0.627399981021881103515625, 0.329299986362457275390625, 0.0432999990880489349365234375), vec3(0.069099999964237213134765625, 0.91949999332427978515625, 0.011400000192224979400634765625), vec3(0.01640000008046627044677734375, 0.087999999523162841796875, 0.895600020885467529296875));
                bvec3 _715 = bvec3(_211.From == 1);
                highp vec3 _833 = sqrt(sqrt(clamp((vec3(_715.x ? _698.x : _714.x, _715.y ? _698.y : _714.y, _715.z ? _698.z : _714.z) * _211.White) * vec3(9.9999997473787516355514526367188e-05), vec3(0.0), vec3(1.0))));
                highp vec3 _724 = ((_833 * (_833 * (_833 * (vec3(1900.3970947265625) + (_833 * 1817.8089599609375)) + vec3(5.96346759796142578125)) + vec3(0.00157979479990899562835693359375)) + vec3(6.7087971729051787406206130981445e-06)) / (_833 * (_833 * (_833 * (vec3(2000.373779296875) + (_833 * 1012.25958251953125)) + vec3(665.256591796875)) + vec3(45.303302764892578125)) + vec3(1.0))) + vec3(_776 * 0.000977517105638980865478515625);
                _910 = vec4(_724, 1.0);
                break;
            }
            if (_211.To == 2)
            {
                _910 = vec4((_698 * _211.White) * vec3(0.012500000186264514923095703125), 1.0);
                break;
            }
            highp vec3 _875 = sqrt(sqrt(clamp(_698, vec3(0.0), vec3(1.0))));
            highp vec3 _750 = max((_875 * (_875 * (vec3(1.8016231060028076171875) + (_875 * 7.769895076751708984375)) + vec3(0.0088834129273891448974609375)) + vec3(-1.3892610695620533078908920288086e-05)) / (_875 * (_875 * (vec3(1.4308640956878662109375) - (_875 * 0.2574220597743988037109375)) + vec3(7.4068126678466796875)) + vec3(1.0)), vec3(0.0)) + vec3(_776 * 0.0039215688593685626983642578125);
            _910 = vec4(_750, 1.0);
            break;
        } while(false);
        _912 = _910;
        break;
    } while(false);
    _entryPointOutput = _912;
}

