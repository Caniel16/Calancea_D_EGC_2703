#version 330 core

// Tema 8 (varianta A) - piateta noaptea, iluminare pe fragment (Phong / Blinn-Phong, tasta B)
// Surse de lumina:
//   - luna:     directionala (aceeasi directie peste tot, fara atenuare)
//   - felinare: 4 lumini punctiforme, cu atenuare
//   - lanterna: spot din pozitia camerei, doar in interiorul unui con

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uViewPos;
uniform bool uBlinn;

uniform vec3 uAmbient;

// luna
uniform vec3 uMoonDir;        // directia in care MERGE lumina (de la luna spre scena)
uniform vec3 uMoonColor;
uniform float uMoonStrength;

// felinarele
#define NR_LAMPS 4
uniform vec3 uLampPos[NR_LAMPS];
uniform float uLampPower[NR_LAMPS];
uniform vec3 uLampColor;
uniform vec3 uLampAtt;        // (kc, kl, kq)

// lanterna
uniform vec3 uSpotPos;
uniform vec3 uSpotDir;
uniform float uSpotPower;
uniform float uSpotAngle;     // unghiul exterior al conului, in grade

// materialul
uniform float uKd;
uniform float uKs;
uniform float uShininess;
uniform float uEmission;      // >0 doar la ferestrele aprinse

out vec4 FragColor;

// difuza + speculara pentru o singura sursa
// L = directia spre lumina (normalizata), light = culoarea * intensitatea care ajunge in punct
vec3 shade(vec3 N, vec3 V, vec3 L, vec3 light)
{
    float diffuse = max(dot(N, L), 0.0);
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        if (uBlinn)
            specular = pow(max(dot(N, normalize(L + V)), 0.0), 4.0 * uShininess);
        else
            specular = pow(max(dot(reflect(-L, N), V), 0.0), uShininess);
    }
    return (uKd * diffuse * vBase + uKs * specular) * light;
}

void main()
{
    vec3 N = normalize(vNormal);
    vec3 V = normalize(uViewPos - vWorldPos);

    vec3 color = uAmbient * vBase;

    // luna
    vec3 Lm = normalize(-uMoonDir);
    color += shade(N, V, Lm, uMoonColor * uMoonStrength);

    // felinarele
    for (int i = 0; i < NR_LAMPS; i++)
    {
        vec3 toLamp = uLampPos[i] - vWorldPos;
        float d = length(toLamp);
        float att = 1.0 / (uLampAtt.x + uLampAtt.y * d + uLampAtt.z * d * d);
        color += shade(N, V, toLamp / d, uLampColor * uLampPower[i] * att);
    }

    // lanterna
    vec3 toSpot = uSpotPos - vWorldPos;
    float ds = length(toSpot);
    vec3 Ls = toSpot / ds;
    float cosOuter = cos(radians(uSpotAngle));
    float cosInner = cos(radians(uSpotAngle * 0.75));
    float cone = smoothstep(cosOuter, cosInner, dot(-Ls, normalize(uSpotDir)));
    float spotAtt = 1.0 / (1.0 + 0.012 * ds * ds);
    color += shade(N, V, Ls, vec3(1.0, 0.96, 0.88) * uSpotPower * cone * spotAtt);

    // ferestrele "lumineaza" singure
    color += uEmission * vBase;

    FragColor = vec4(color, 1.0);
}
