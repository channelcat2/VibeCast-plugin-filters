#version 300 es
precision mediump float;
precision highp int;
uniform highp float Flip;

uniform highp sampler2D A_of;

layout(location = 0) out highp vec4 _entryPointOutput;

void main()
{
    _entryPointOutput = vec4(pow(max(texelFetch(A_of, ivec3(ivec2(vec4(gl_FragCoord.x, Flip > 0.0 ? Flip - gl_FragCoord.y : gl_FragCoord.y, gl_FragCoord.zw).xy), 0).xy, 0).xyz, vec3(0.0)), vec3(0.4545454680919647216796875)) * mat3(vec3(0.2989999949932098388671875, 0.58700001239776611328125, 0.114000000059604644775390625), vec3(0.595899999141693115234375, -0.2745999991893768310546875, -0.3212999999523162841796875), vec3(0.21150000393390655517578125, -0.522700011730194091796875, 0.3111999928951263427734375)), 1.0);
}

