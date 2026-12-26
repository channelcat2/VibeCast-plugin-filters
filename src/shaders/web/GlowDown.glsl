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
} _122;

uniform highp sampler2D A_at;

in highp vec2 v_Uv;
layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    highp vec2 _228 = vec2(0.0, _122.P[5].x);
    highp vec2 _259 = v_Uv + (_228 * (-6.0));
    highp vec3 _269 = textureLod(A_at, _259, 0.0).xyz * 0.0697580873966217041015625;
    bvec3 _270 = bvec3(any(lessThan(_259, vec2(0.0))) || any(greaterThan(_259, vec2(1.0))));
    highp vec2 _333 = v_Uv + (_228 * (-5.0));
    highp vec3 _344 = textureLod(A_at, _333, 0.0).xyz * 0.15737678110599517822265625;
    bvec3 _345 = bvec3(any(lessThan(_333, vec2(0.0))) || any(greaterThan(_333, vec2(1.0))));
    highp vec2 _367 = v_Uv + (_228 * (-4.0));
    highp vec3 _378 = textureLod(A_at, _367, 0.0).xyz * 0.3062259852886199951171875;
    bvec3 _379 = bvec3(any(lessThan(_367, vec2(0.0))) || any(greaterThan(_367, vec2(1.0))));
    highp vec2 _401 = v_Uv + (_228 * (-3.0));
    highp vec3 _412 = textureLod(A_at, _401, 0.0).xyz * 0.513923704624176025390625;
    bvec3 _413 = bvec3(any(lessThan(_401, vec2(0.0))) || any(greaterThan(_401, vec2(1.0))));
    highp vec2 _435 = v_Uv + (_228 * (-2.0));
    highp vec3 _446 = textureLod(A_at, _435, 0.0).xyz * 0.74389302730560302734375;
    bvec3 _447 = bvec3(any(lessThan(_435, vec2(0.0))) || any(greaterThan(_435, vec2(1.0))));
    highp vec2 _469 = v_Uv + (_228 * (-1.0));
    highp vec3 _480 = textureLod(A_at, _469, 0.0).xyz * 0.928704679012298583984375;
    bvec3 _481 = bvec3(any(lessThan(_469, vec2(0.0))) || any(greaterThan(_469, vec2(1.0))));
    highp vec3 _514 = textureLod(A_at, v_Uv, 0.0).xyz * 1.0;
    bvec3 _515 = bvec3(any(lessThan(v_Uv, vec2(0.0))) || any(greaterThan(v_Uv, vec2(1.0))));
    highp vec2 _537 = v_Uv + (_228 * 1.0);
    highp vec3 _548 = textureLod(A_at, _537, 0.0).xyz * 0.928704679012298583984375;
    bvec3 _549 = bvec3(any(lessThan(_537, vec2(0.0))) || any(greaterThan(_537, vec2(1.0))));
    highp vec2 _571 = v_Uv + (_228 * 2.0);
    highp vec3 _582 = textureLod(A_at, _571, 0.0).xyz * 0.74389302730560302734375;
    bvec3 _583 = bvec3(any(lessThan(_571, vec2(0.0))) || any(greaterThan(_571, vec2(1.0))));
    highp vec2 _605 = v_Uv + (_228 * 3.0);
    highp vec3 _616 = textureLod(A_at, _605, 0.0).xyz * 0.513923704624176025390625;
    bvec3 _617 = bvec3(any(lessThan(_605, vec2(0.0))) || any(greaterThan(_605, vec2(1.0))));
    highp vec2 _639 = v_Uv + (_228 * 4.0);
    highp vec3 _650 = textureLod(A_at, _639, 0.0).xyz * 0.3062259852886199951171875;
    bvec3 _651 = bvec3(any(lessThan(_639, vec2(0.0))) || any(greaterThan(_639, vec2(1.0))));
    highp vec2 _673 = v_Uv + (_228 * 5.0);
    highp vec3 _684 = textureLod(A_at, _673, 0.0).xyz * 0.15737678110599517822265625;
    bvec3 _685 = bvec3(any(lessThan(_673, vec2(0.0))) || any(greaterThan(_673, vec2(1.0))));
    highp vec2 _707 = v_Uv + (_228 * 6.0);
    highp vec3 _718 = textureLod(A_at, _707, 0.0).xyz * 0.0697580873966217041015625;
    bvec3 _719 = bvec3(any(lessThan(_707, vec2(0.0))) || any(greaterThan(_707, vec2(1.0))));
    _entryPointOutput = vec4(((((((((((((vec3(_270.x ? vec3(0.0).x : _269.x, _270.y ? vec3(0.0).y : _269.y, _270.z ? vec3(0.0).z : _269.z) + vec3(_345.x ? vec3(0.0).x : _344.x, _345.y ? vec3(0.0).y : _344.y, _345.z ? vec3(0.0).z : _344.z)) + vec3(_379.x ? vec3(0.0).x : _378.x, _379.y ? vec3(0.0).y : _378.y, _379.z ? vec3(0.0).z : _378.z)) + vec3(_413.x ? vec3(0.0).x : _412.x, _413.y ? vec3(0.0).y : _412.y, _413.z ? vec3(0.0).z : _412.z)) + vec3(_447.x ? vec3(0.0).x : _446.x, _447.y ? vec3(0.0).y : _446.y, _447.z ? vec3(0.0).z : _446.z)) + vec3(_481.x ? vec3(0.0).x : _480.x, _481.y ? vec3(0.0).y : _480.y, _481.z ? vec3(0.0).z : _480.z)) + vec3(_515.x ? vec3(0.0).x : _514.x, _515.y ? vec3(0.0).y : _514.y, _515.z ? vec3(0.0).z : _514.z)) + vec3(_549.x ? vec3(0.0).x : _548.x, _549.y ? vec3(0.0).y : _548.y, _549.z ? vec3(0.0).z : _548.z)) + vec3(_583.x ? vec3(0.0).x : _582.x, _583.y ? vec3(0.0).y : _582.y, _583.z ? vec3(0.0).z : _582.z)) + vec3(_617.x ? vec3(0.0).x : _616.x, _617.y ? vec3(0.0).y : _616.y, _617.z ? vec3(0.0).z : _616.z)) + vec3(_651.x ? vec3(0.0).x : _650.x, _651.y ? vec3(0.0).y : _650.y, _651.z ? vec3(0.0).z : _650.z)) + vec3(_685.x ? vec3(0.0).x : _684.x, _685.y ? vec3(0.0).y : _684.y, _685.z ? vec3(0.0).z : _684.z)) + vec3(_719.x ? vec3(0.0).x : _718.x, _719.y ? vec3(0.0).y : _718.y, _719.z ? vec3(0.0).z : _718.z)) * vec3(0.15528519451618194580078125), 1.0);
}

