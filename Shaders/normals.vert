#version 330 core

// Normalele afisate ca segmente (tasta V). Fiecare segment are doua varfuri cu aceeasi pozitie
// si aceeasi normala; varful cu u = 1 se muta cu uNormalLength de-a lungul normalei,
// transformata in world space cu matricea normalelor (sectiunea 3).

layout (location = 0) in vec3 aPosition;
layout (location = 1) in vec3 aColor;
layout (location = 2) in vec2 aUV;
layout (location = 3) in vec3 aNormal;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
uniform mat3 uNormalMatrix;
uniform float uNormalLength;

out vec3 vColor;

void main()
{
    vec3 P = vec3(uModel * vec4(aPosition, 1.0));
    vec3 N = normalize(uNormalMatrix * aNormal);
    P += aUV.x * uNormalLength * N;
    vColor = aColor;
    gl_Position = uProjection * uView * vec4(P, 1.0);
}
