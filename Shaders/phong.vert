#version 330 core

// Iluminarea PHONG (sectiunea 5.2): vertex shaderul NU calculeaza lumina. Trimite mai departe
// pozitia si normala in world space; rasterizarea le interpoleaza, iar lumina se calculeaza
// in fragment shader (phong.frag), pentru fiecare pixel.

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aColor;
layout (location = 2) in vec2 aUV;
layout (location = 3) in vec3 aNormal;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
uniform mat3 uNormalMatrix;
uniform vec4 uTint;

out vec3 vWorldPos;   // pozitia in world space
out vec3 vNormal;     // normala in world space (dupa interpolare NU mai are lungimea 1!)
out vec3 vBase;       // culoarea proprie a suprafetei
out vec2 vUV;

void main()
{
    vec4 world = uModel * vec4(aPosition, 1.0);
    vWorldPos = world.xyz;
    vNormal = uNormalMatrix * aNormal;
    vBase = aColor * uTint.rgb;
    vUV = aUV;
    gl_Position = uProjection * uView * world;
}
