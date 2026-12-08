#version 330 core

// Tema, varianta A: mai multe lumini, Blinn-Phong pe fragment.
//   luna      = lumina directionala (uMoonDir = directia in care merge lumina);
//   felinare  = 4 lumini punctiforme, cu atenuare;
//   lanterna  = lumina spot (con cu margine neteda), din pozitia camerei.

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uViewPos;

uniform vec3 uAmbient;
uniform vec3 uMoonDir;
uniform vec3 uMoonColor;
uniform float uMoonStrength;

#define LAMPS 4
uniform vec3 uLampPos[LAMPS];
uniform float uLampPower[LAMPS];
uniform vec3 uLampColor;

uniform vec3 uSpotPos;
uniform vec3 uSpotDir;
uniform float uSpotPower;
uniform float uSpotAngle;   // grade: jumatatea deschiderii conului

uniform float uKs;
uniform float uShininess;

out vec4 FragColor;

// Contributia unei lumini care vine din directia L (spre lumina), cu culoarea si intensitatea "light".
vec3 shade(vec3 N, vec3 V, vec3 L, vec3 light)
{
    float diffuse = max(dot(N, L), 0.0);
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        vec3 H = normalize(L + V);
        specular = pow(max(dot(N, H), 0.0), 4.0 * uShininess);
    }
    return (diffuse * vBase + uKs * specular) * light;
}

float attenuation(float d)
{
    return 1.0 / (1.0 + 0.22 * d + 0.2 * d * d);
}

void main()
{
    vec3 N = normalize(vNormal);
    vec3 V = normalize(uViewPos - vWorldPos);

    vec3 color = uAmbient * vBase;

    // Luna: aceeasi directie peste tot, fara atenuare.
    color += shade(N, V, normalize(-uMoonDir), uMoonColor * uMoonStrength);

    // Felinarele.
    for (int i = 0; i < LAMPS; i++)
    {
        vec3 toLight = uLampPos[i] - vWorldPos;
        float d = length(toLight);
        color += shade(N, V, toLight / d, uLampColor * uLampPower[i] * 1.3 * attenuation(d));
    }

    // Lanterna: punctiforma, dar doar in interiorul conului; marginea conului e neteda.
    vec3 toSpot = uSpotPos - vWorldPos;
    float ds = length(toSpot);
    vec3 Ls = toSpot / ds;
    float cosTheta = dot(-Ls, normalize(uSpotDir));
    float outer = cos(radians(uSpotAngle));
    float inner = cos(radians(uSpotAngle * 0.75));
    float cone = smoothstep(outer, inner, cosTheta);
    color += shade(N, V, Ls, vec3(1.0, 0.97, 0.9) * uSpotPower * cone * 3.0 / (1.0 + 0.02 * ds * ds));

    FragColor = vec4(color, 1.0);
}
