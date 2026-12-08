using OpenTK.Mathematics;

namespace Egc;

/// <summary>
/// NOU (laboratorul 8): o sursă de lumină PUNCTIFORMĂ (secțiunea 4): luminează din Position în toate
/// direcțiile, cu culoarea Color. Poate să se rotească în jurul punctului OrbitCenter (tasta K oprește
/// sau pornește rotirea), cu timpul de joc: pauza o oprește și ea.
/// Valorile ajung în shadere ca uniformele CADRULUI: uLightPos, uLightColor, uAttenuation (Game.OnRenderFrame).
/// Clasa este completă.
/// </summary>
public sealed class Light
{
    public Vector3 Position = new(0.0f, 4.0f, 3.0f);
    public Vector3 Color = new(1.0f, 0.97f, 0.9f);   // ușor caldă; (1, 1, 1) = albă

    /// <summary>
    /// Atenuarea cu distanța d (P6*): intensitatea se împarte la kc + kl · d + kq · d².
    /// (1, 0, 0) = fără atenuare.
    /// </summary>
    public Vector3 Attenuation = new(1.0f, 0.045f, 0.0075f);

    // Rotirea în jurul centrului (cerc orizontal).
    public bool Orbiting = true;
    public Vector3 OrbitCenter = new(0.0f, 3.0f, 0.0f);
    public float OrbitRadius = 4.5f;
    public float OrbitSpeed = 30.0f;    // grade pe secundă
    public float Angle = 60.0f;         // grade; 90 = în fața scenei (spre +Z)

    /// <summary>Apelată la fiecare cadru, cu timpul de JOC.</summary>
    public void Update(float dt)
    {
        if (Orbiting) Angle += OrbitSpeed * dt;
        float a = MathHelper.DegreesToRadians(Angle);
        Position = OrbitCenter + OrbitRadius * new Vector3(MathF.Cos(a), 0.0f, MathF.Sin(a));
    }
}
