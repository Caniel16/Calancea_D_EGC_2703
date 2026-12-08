#version 330 core

// Iluminarea PHONG: aceeasi formula ca in lit.vert, calculata pentru fiecare FRAGMENT,
// cu normala interpolata (sectiunea 5.2).

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform vec3 uAttenuation;   // P6*: (kc, kl, kq); (1, 0, 0) = fara atenuare (tasta G)
uniform bool uBlinn;         // P6*: Blinn-Phong in loc de Phong (tasta B)

uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;

out vec4 FragColor;

void main()
{
    // TODO 8.4: modelul Phong pe fragment (ambientala + difuza + speculara)
    //   La fel ca in lit.vert (TODO 8.1 si 8.3), cu trei diferente:
    //   - pozitia este vWorldPos, culoarea proprie vBase;
    //   - normala vine interpolata: N = normalize(vNormal) (de ce? sectiunea 5.2);
    //   - rezultatul merge direct in FragColor.
    vec3 N = normalize(vNormal);
    vec3 L = normalize(uLightPos - vWorldPos);
    vec3 V = normalize(uViewPos - vWorldPos);

    float diffuse = max(dot(N, L), 0.0);

    // TODO 8.6* (facultativ): (a) cu uBlinn = true, specular = pow(max(dot(N, H), 0.0), 4.0 * uShininess),
    //   unde H = normalize(L + V); (b) atenuarea 1 / (kc + kl * d + kq * d * d), cu (kc, kl, kq) = uAttenuation,
    //   aplicata componentelor difuza si speculara (sectiunea 6).
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        if (uBlinn)
        {
            vec3 H = normalize(L + V);
            specular = pow(max(dot(N, H), 0.0), 4.0 * uShininess);
        }
        else
        {
            vec3 R = reflect(-L, N);
            specular = pow(max(dot(R, V), 0.0), uShininess);
        }
    }

    float d = length(uLightPos - vWorldPos);
    float att = 1.0 / (uAttenuation.x + uAttenuation.y * d + uAttenuation.z * d * d);

    vec3 color = uKa * vBase + att * (uKd * diffuse * vBase + uKs * specular) * uLightColor;

    FragColor = vec4(color, 1.0);
}
