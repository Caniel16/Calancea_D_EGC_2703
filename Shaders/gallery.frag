#version 330 core

// Tema, varianta C: un singur program pentru mai multe materiale.
//   uMode = 0: Phong (plastic, metal, cauciuc: difera doar parametrii);
//   uMode = 1: toon  (difuza in uBands trepte, reflexie "taiata");
//   uMode = 2: rim   (Phong + marginea luminata, 1 - dot(N, V)).

in vec3 vWorldPos;
in vec3 vNormal;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform vec3 uAttenuation;
uniform bool uBlinn;

uniform int uMode;
uniform vec3 uColor;
uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;
uniform float uMetal;      // 0 = reflexie alba (plastic), 1 = reflexie in culoarea materialului (metal)
uniform int uBands;
uniform float uRimPower;
uniform vec3 uRimColor;

out vec4 FragColor;

void main()
{
    vec3 N = normalize(vNormal);
    vec3 L = normalize(uLightPos - vWorldPos);
    vec3 V = normalize(uViewPos - vWorldPos);

    float diffuse = max(dot(N, L), 0.0);
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        specular = uBlinn ? pow(max(dot(N, normalize(L + V)), 0.0), 4.0 * uShininess)
                          : pow(max(dot(reflect(-L, N), V), 0.0), uShininess);
    }
    float d = length(uLightPos - vWorldPos);
    float attenuation = 1.0 / (uAttenuation.x + uAttenuation.y * d + uAttenuation.z * d * d);

    if (uMode == 1)
    {
        float bands = float(max(uBands, 2));
        diffuse = floor(diffuse * bands + 0.5) / bands;   // trepte
        specular = step(0.5, specular);                   // pata de lumina cu margine dura
    }

    vec3 specColor = mix(vec3(1.0), uColor, uMetal);
    vec3 color = uKa * uColor
               + attenuation * (uKd * diffuse * uColor + uKs * specular * specColor) * uLightColor;

    if (uMode == 2)
    {
        float rim = pow(1.0 - max(dot(N, V), 0.0), uRimPower);
        color += rim * uRimColor;
    }
    FragColor = vec4(color, 1.0);
}
