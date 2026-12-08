using OpenTK.Mathematics;

namespace Egc;

/// <summary>
/// NOU (laboratorul 8): camera orbitală. Privește mereu spre o țintă și se rotește în jurul ei
/// (ca tema laboratorului 5): mouse-ul ținut apăsat (clic stânga) și mișcat = rotirea, rotița = apropierea.
/// Reflexia luminii (componenta speculară) depinde de poziția privitorului, deci merită să ne mișcăm.
/// Poziția camerei ajunge în shadere ca uniforma uViewPos. Clasa este completă.
/// </summary>
public sealed class OrbitCamera
{
    public Vector3 Target = Vector3.Zero;
    public float Yaw;                      // grade, în jurul axei Y (0 = camera pe axa +Z)
    public float Pitch = 20.0f;            // grade, deasupra planului orizontal
    public float Distance = 10.0f;

    public float FieldOfView = 50.0f;      // FOV vertical, în grade (laboratorul 5)
    public float Near = 0.1f;
    public float Far = 200.0f;
    public float AspectRatio { get; private set; } = 16.0f / 10.0f;

    public const float MinPitch = -10.0f, MaxPitch = 85.0f;
    public const float MinDistance = 2.0f, MaxDistance = 40.0f;

    // Poziția inițială (Reset o readuce).
    private Vector3 _homeTarget;
    private float _homeYaw, _homePitch, _homeDistance;

    /// <summary>Poziția camerei, calculată din unghiuri și distanță (coordonate sferice).</summary>
    public Vector3 Position
    {
        get
        {
            float yaw = MathHelper.DegreesToRadians(Yaw), pitch = MathHelper.DegreesToRadians(Pitch);
            var offset = new Vector3(MathF.Cos(pitch) * MathF.Sin(yaw), MathF.Sin(pitch), MathF.Cos(pitch) * MathF.Cos(yaw));
            return Target + Distance * offset;
        }
    }

    public Matrix4 ViewMatrix => Matrix4.LookAt(Position, Target, Vector3.UnitY);

    public Matrix4 ProjectionMatrix =>
        Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(FieldOfView), AspectRatio, Near, Far);

    /// <summary>Așază camera în <paramref name="position"/>, privind spre <paramref name="target"/> (poziția de pornire a scenei).</summary>
    public void LookFrom(Vector3 position, Vector3 target)
    {
        Vector3 d = position - target;
        Target = target;
        Distance = Math.Clamp(d.Length, MinDistance, MaxDistance);
        Pitch = Math.Clamp(MathHelper.RadiansToDegrees(MathF.Asin(d.Y / MathF.Max(d.Length, 1e-4f))), MinPitch, MaxPitch);
        Yaw = MathHelper.RadiansToDegrees(MathF.Atan2(d.X, d.Z));
        (_homeTarget, _homeYaw, _homePitch, _homeDistance) = (Target, Yaw, Pitch, Distance);
    }

    /// <summary>Revine la poziția de pornire a scenei.</summary>
    public void Reset() => (Target, Yaw, Pitch, Distance) = (_homeTarget, _homeYaw, _homePitch, _homeDistance);

    /// <summary>Rotirea cu mouse-ul (deplasarea în pixeli) și apropierea cu rotița.</summary>
    public void Update(Vector2 mouseDelta, bool dragging, float wheel)
    {
        if (dragging)
        {
            Yaw -= mouseDelta.X * 0.3f;
            Pitch = Math.Clamp(Pitch + mouseDelta.Y * 0.3f, MinPitch, MaxPitch);
        }
        if (wheel != 0.0f)
        {
            Distance = Math.Clamp(Distance * MathF.Pow(0.9f, wheel), MinDistance, MaxDistance);
        }
    }

    /// <summary>Apelată din Game.OnResize. La minimizare (0 × 0) păstrăm aspectul vechi.</summary>
    public void Resize(int width, int height)
    {
        if (width > 0 && height > 0)
        {
            AspectRatio = width / (float)height;
        }
    }
}
