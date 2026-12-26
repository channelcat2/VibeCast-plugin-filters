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
    highp vec2 _235 = vec2(_122.P[5].x / _122.P[4].x, 0.0);
    highp vec2 _266 = v_Uv + (_235 * (-6.0));
    highp vec3 _276 = textureLod(A_at, _266, 0.0).xyz * 0.0697580873966217041015625;
    bvec3 _277 = bvec3(any(lessThan(_266, vec2(0.0))) || any(greaterThan(_266, vec2(1.0))));
    highp vec2 _340 = v_Uv + (_235 * (-5.0));
    highp vec3 _351 = textureLod(A_at, _340, 0.0).xyz * 0.15737678110599517822265625;
    bvec3 _352 = bvec3(any(lessThan(_340, vec2(0.0))) || any(greaterThan(_340, vec2(1.0))));
    highp vec2 _374 = v_Uv + (_235 * (-4.0));
    highp vec3 _385 = textureLod(A_at, _374, 0.0).xyz * 0.3062259852886199951171875;
    bvec3 _386 = bvec3(any(lessThan(_374, vec2(0.0))) || any(greaterThan(_374, vec2(1.0))));
    highp vec2 _408 = v_Uv + (_235 * (-3.0));
    highp vec3 _419 = textureLod(A_at, _408, 0.0).xyz * 0.513923704624176025390625;
    bvec3 _420 = bvec3(any(lessThan(_408, vec2(0.0))) || any(greaterThan(_408, vec2(1.0))));
    highp vec2 _442 = v_Uv + (_235 * (-2.0));
    highp vec3 _453 = textureLod(A_at, _442, 0.0).xyz * 0.74389302730560302734375;
    bvec3 _454 = bvec3(any(lessThan(_442, vec2(0.0))) || any(greaterThan(_442, vec2(1.0))));
    highp vec2 _476 = v_Uv + (_235 * (-1.0));
    highp vec3 _487 = textureLod(A_at, _476, 0.0).xyz * 0.928704679012298583984375;
    bvec3 _488 = bvec3(any(lessThan(_476, vec2(0.0))) || any(greaterThan(_476, vec2(1.0))));
    highp vec3 _521 = textureLod(A_at, v_Uv, 0.0).xyz * 1.0;
    bvec3 _522 = bvec3(any(lessThan(v_Uv, vec2(0.0))) || any(greaterThan(v_Uv, vec2(1.0))));
    highp vec2 _544 = v_Uv + (_235 * 1.0);
    highp vec3 _555 = textureLod(A_at, _544, 0.0).xyz * 0.928704679012298583984375;
    bvec3 _556 = bvec3(any(lessThan(_544, vec2(0.0))) || any(greaterThan(_544, vec2(1.0))));
    highp vec2 _578 = v_Uv + (_235 * 2.0);
    highp vec3 _589 = textureLod(A_at, _578, 0.0).xyz * 0.74389302730560302734375;
    bvec3 _590 = bvec3(any(lessThan(_578, vec2(0.0))) || any(greaterThan(_578, vec2(1.0))));
    highp vec2 _612 = v_Uv + (_235 * 3.0);
    highp vec3 _623 = textureLod(A_at, _612, 0.0).xyz * 0.513923704624176025390625;
    bvec3 _624 = bvec3(any(lessThan(_612, vec2(0.0))) || any(greaterThan(_612, vec2(1.0))));
    highp vec2 _646 = v_Uv + (_235 * 4.0);
    highp vec3 _657 = textureLod(A_at, _646, 0.0).xyz * 0.3062259852886199951171875;
    bvec3 _658 = bvec3(any(lessThan(_646, vec2(0.0))) || any(greaterThan(_646, vec2(1.0))));
    highp vec2 _680 = v_Uv + (_235 * 5.0);
    highp vec3 _691 = textureLod(A_at, _680, 0.0).xyz * 0.15737678110599517822265625;
    bvec3 _692 = bvec3(any(lessThan(_680, vec2(0.0))) || any(greaterThan(_680, vec2(1.0))));
    highp vec2 _714 = v_Uv + (_235 * 6.0);
    highp vec3 _725 = textureLod(A_at, _714, 0.0).xyz * 0.0697580873966217041015625;
    bvec3 _726 = bvec3(any(lessThan(_714, vec2(0.0))) || any(greaterThan(_714, vec2(1.0))));
    _entryPointOutput = vec4(((((((((((((vec3(_277.x ? vec3(0.0).x : _276.x, _277.y ? vec3(0.0).y : _276.y, _277.z ? vec3(0.0).z : _276.z) + vec3(_352.x ? vec3(0.0).x : _351.x, _352.y ? vec3(0.0).y : _351.y, _352.z ? vec3(0.0).z : _351.z)) + vec3(_386.x ? vec3(0.0).x : _385.x, _386.y ? vec3(0.0).y : _385.y, _386.z ? vec3(0.0).z : _385.z)) + vec3(_420.x ? vec3(0.0).x : _419.x, _420.y ? vec3(0.0).y : _419.y, _420.z ? vec3(0.0).z : _419.z)) + vec3(_454.x ? vec3(0.0).x : _453.x, _454.y ? vec3(0.0).y : _453.y, _454.z ? vec3(0.0).z : _453.z)) + vec3(_488.x ? vec3(0.0).x : _487.x, _488.y ? vec3(0.0).y : _487.y, _488.z ? vec3(0.0).z : _487.z)) + vec3(_522.x ? vec3(0.0).x : _521.x, _522.y ? vec3(0.0).y : _521.y, _522.z ? vec3(0.0).z : _521.z)) + vec3(_556.x ? vec3(0.0).x : _555.x, _556.y ? vec3(0.0).y : _555.y, _556.z ? vec3(0.0).z : _555.z)) + vec3(_590.x ? vec3(0.0).x : _589.x, _590.y ? vec3(0.0).y : _589.y, _590.z ? vec3(0.0).z : _589.z)) + vec3(_624.x ? vec3(0.0).x : _623.x, _624.y ? vec3(0.0).y : _623.y, _624.z ? vec3(0.0).z : _623.z)) + vec3(_658.x ? vec3(0.0).x : _657.x, _658.y ? vec3(0.0).y : _657.y, _658.z ? vec3(0.0).z : _657.z)) + vec3(_692.x ? vec3(0.0).x : _691.x, _692.y ? vec3(0.0).y : _691.y, _692.z ? vec3(0.0).z : _691.z)) + vec3(_726.x ? vec3(0.0).x : _725.x, _726.y ? vec3(0.0).y : _725.y, _726.z ? vec3(0.0).z : _725.z)) * vec3(0.15528519451618194580078125), 1.0);
}

