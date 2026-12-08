#version 330 core

// Gouraud: fragment shaderul doar afiseaza culoarea INTERPOLATA, calculata in varfuri (lit.vert).
in vec3 vColor;

out vec4 FragColor;

void main()
{
    FragColor = vec4(vColor, 1.0);
}
