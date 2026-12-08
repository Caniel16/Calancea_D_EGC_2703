using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Scena laboratorului: o lumină punctiformă care se rotește deasupra unui rând de "exponate".
/// De la stânga la dreapta:
///   1. două sfere identice, cu puține fețe: stânga Gouraud (lit.vert), dreapta Phong (phong.frag)
///      – P3, P4; tasta T schimbă numărul de fețe;
///   2. două cuburi: 24 de vârfuri, cu normala fiecărei fețe (corect) și 8 vârfuri comune, cu normale
///      calculate (ComputeNormals: muchiile dispar) – P5;
///   3. o "lentilă": sferă scalată neuniform; normalele ei cer matricea normalelor – P2;
///   4. o suprafață ondulată, cu normalele calculate din triunghiuri – P5; tasta O = netedă / fațetată;
///   5. un tor, pentru reglarea materialului (uKs, uShininess) și Blinn-Phong – P6*.
/// Podeaua este un singur dreptunghi (4 vârfuri): la Gouraud nu poate arăta pata de lumină (P4).
/// Tasta M alege programul: comparație (sfera din dreapta Phong, restul Gouraud), totul Gouraud, totul Phong.
/// </summary>
public sealed class LabScene : Scene
{
    private const string NextShading = "umbrirea: comparație / Gouraud / Phong";
    private const string NextTessellation = "sferele: numărul de fețe";
    private const string ToggleFaceted = "suprafața ondulată: netedă / fațetată";

    private static readonly string[] ShadingNames = { "comparație", "Gouraud", "Phong" };
    private static readonly (int Slices, int Stacks)[] Tessellations = { (8, 4), (16, 8), (32, 16), (64, 32) };

    // Același material (aceleași valori), două programe: Gouraud și Phong.
    private Material _gouraud = null!, _phong = null!;
    private int _shading;

    private int _tessellation = 1;
    private Mesh _sphereMesh = null!;
    private SceneObject _sphereGouraud = null!, _spherePhong = null!;

    private Mesh _waveSmooth = null!, _waveFaceted = null!;
    private SceneObject _wave = null!;
    private bool _faceted;

    private SceneObject _lamp = null!;

    public override string Name => "laborator";

    public override IEnumerable<string> ActionNames => new[] { NextShading, NextTessellation, ToggleFaceted };

    public override string Status
    {
        get
        {
            var (slices, stacks) = Tessellations[_tessellation];
            return $"umbrire: {ShadingNames[_shading]} | sfere {slices}×{stacks} | undă {(_faceted ? "fațetată" : "netedă")}";
        }
    }

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 3.6f, 7.6f);
        CameraTarget = new Vector3(0.0f, 1.45f, 0.0f);

        input.Bind(NextShading, Keys.M);
        input.Bind(NextTessellation, Keys.T);
        input.Bind(ToggleFaceted, Keys.O);

        // --- Materialul: aceleași valori pentru ambele programe --------------------------------
        _gouraud = AddMaterial("material", "lit.vert", "gouraud.frag")
            .Param("uKa", 0.0f, 1.0f, 0.15f)
            .Param("uKd", 0.0f, 1.5f, 0.85f)
            .Param("uKs", 0.0f, 1.5f, 0.6f)
            .Param("uShininess", 1.0f, 256.0f, 32.0f);
        _phong = AddMaterial("phong", "phong.vert", "phong.frag");
        CopyMaterialValues();

        // --- Formele ---------------------------------------------------------------------------
        var (slices, stacks) = Tessellations[_tessellation];
        _sphereMesh = AddMesh(Shapes.Sphere(0.6f, slices, stacks));
        Mesh cube = AddMesh(Shapes.Cube());
        Mesh sharedCube = AddMesh(Shapes.SharedCube());
        Mesh lens = AddMesh(Shapes.Sphere(0.6f, 48, 24));
        Mesh torus = AddMesh(Shapes.Torus(0.55f, 0.22f, 48, 24));
        _waveSmooth = AddMesh(Shapes.HeightField(2.0f, 16, Wave));
        _waveFaceted = AddMesh(Shapes.Faceted(_waveSmooth));
        Mesh floor = AddMesh(Shapes.Quad(30.0f, 20.0f));
        Mesh lamp = AddMesh(Shapes.Sphere(0.12f, 16, 8));

        // --- Obiectele -------------------------------------------------------------------------
        const float y = 1.0f;

        SceneObject ground = AddObject("podea", floor, _gouraud);
        ground.Transform.Rotation = new Vector3(-90, 0, 0);   // din planul XY în planul XZ, cu fața în sus
        ground.Tint = new Color4(0.55f, 0.57f, 0.6f, 1.0f);
        ground.ShowNormals = false;

        var orange = new Color4(0.95f, 0.5f, 0.2f, 1.0f);
        _sphereGouraud = AddObject("sferă Gouraud", _sphereMesh, _gouraud);
        _sphereGouraud.Transform.Position = new Vector3(-5.0f, y, 0);
        _sphereGouraud.Tint = orange;
        _spherePhong = AddObject("sferă Phong", _sphereMesh, _phong);
        _spherePhong.Transform.Position = new Vector3(-3.65f, y, 0);
        _spherePhong.Tint = orange;

        var blue = new Color4(0.3f, 0.5f, 0.95f, 1.0f);
        SceneObject box = AddObject("cub (24 de vârfuri)", cube, _gouraud);
        box.Transform.Position = new Vector3(-1.95f, y, 0);
        box.Transform.Scale = new Vector3(0.9f);
        box.Transform.Rotation = new Vector3(25, 35, 0);
        box.Spin = new Vector3(0, 15, 0);
        box.Tint = blue;
        SceneObject sharedBox = AddObject("cub (8 vârfuri)", sharedCube, _gouraud);
        sharedBox.Transform.Position = new Vector3(-0.55f, y, 0);
        sharedBox.Transform.Scale = new Vector3(0.9f);
        sharedBox.Transform.Rotation = new Vector3(25, 35, 0);
        sharedBox.Spin = new Vector3(0, 15, 0);
        sharedBox.Tint = blue;

        SceneObject lentil = AddObject("lentilă", lens, _gouraud);
        lentil.Transform.Position = new Vector3(1.2f, y, 0);
        lentil.Transform.Scale = new Vector3(1.5f, 0.4f, 1.5f);   // scalare NEUNIFORMĂ (P2)
        lentil.Transform.Rotation = new Vector3(20, 0, 0);
        lentil.Tint = new Color4(0.45f, 0.8f, 0.4f, 1.0f);

        _wave = AddObject("suprafață ondulată", _waveSmooth, _gouraud);
        _wave.Transform.Position = new Vector3(3.15f, y, 0);
        _wave.Transform.Rotation = new Vector3(30, 0, 0);
        _wave.Tint = new Color4(0.25f, 0.75f, 0.8f, 1.0f);

        SceneObject ring = AddObject("tor", torus, _gouraud);
        ring.Transform.Position = new Vector3(5.0f, y, 0);
        ring.Transform.Rotation = new Vector3(60, 0, 0);
        ring.Spin = new Vector3(0, 25, 0);
        ring.Tint = new Color4(0.85f, 0.25f, 0.4f, 1.0f);

        // Lumina se vede ca o sferă mică, desenată fără iluminare, în culoarea luminii.
        _lamp = AddObject("lumina", lamp);
        _lamp.ShowNormals = false;

        ApplyShading();
    }

    /// <summary>Suprafața ondulată: înălțimea y în funcție de (x, z).</summary>
    private static float Wave(float x, float z) =>
        0.18f * MathF.Sin(3.0f * x) * MathF.Cos(2.5f * z) + 0.08f * MathF.Sin(4.0f * z + 1.0f);

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        if (input.WasPressed(NextShading))
        {
            _shading = (_shading + 1) % ShadingNames.Length;
            ApplyShading();
            ConsolePanel.PrintMessage($"umbrire: {ShadingNames[_shading]}");
        }

        if (input.WasPressed(NextTessellation))
        {
            _tessellation = (_tessellation + 1) % Tessellations.Length;
            var (slices, stacks) = Tessellations[_tessellation];
            _sphereMesh = ReplaceMesh(_sphereMesh, Shapes.Sphere(0.6f, slices, stacks));
            ConsolePanel.PrintMessage($"sferele: {slices} × {stacks} ({_sphereMesh.VertexCount} vârfuri, {_sphereMesh.TriangleCount} triunghiuri)");
        }

        if (input.WasPressed(ToggleFaceted))
        {
            _faceted = !_faceted;
            _wave.Mesh = _faceted ? _waveFaceted : _waveSmooth;
            ConsolePanel.PrintMessage($"suprafața ondulată: {(_faceted ? $"fațetată ({_waveFaceted.VertexCount} vârfuri)" : $"netedă ({_waveSmooth.VertexCount} vârfuri)")}");
        }

        _lamp.Transform.Position = Light.Position;
        _lamp.Tint = new Color4(Light.Color.X, Light.Color.Y, Light.Color.Z, 1.0f);
        CopyMaterialValues();
    }

    /// <summary>Parametrii se reglează pe materialul Gouraud; programul Phong primește aceleași valori.</summary>
    private void CopyMaterialValues()
    {
        foreach (string name in new[] { "uKa", "uKd", "uKs", "uShininess" })
        {
            _phong.Uniforms.Set(name, _gouraud.Uniforms.Get<float>(name));
        }
    }

    /// <summary>Tasta M: alege programul fiecărui obiect luminat.</summary>
    private void ApplyShading()
    {
        foreach (SceneObject obj in Objects)
        {
            if (obj.Material != _gouraud && obj.Material != _phong) continue;
            bool phong = _shading switch
            {
                0 => obj == _spherePhong,   // comparație: doar sfera din dreapta
                1 => false,
                _ => true,
            };
            obj.Material = phong ? _phong : _gouraud;
        }
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        var (slices, stacks) = Tessellations[_tessellation];
        yield return $"Umbrire        : {ShadingNames[_shading]}";
        yield return $"Sferele        : {slices} × {stacks}, {_sphereMesh.VertexCount} vârfuri";
        yield return $"Suprafața      : {(_faceted ? "fațetată" : "netedă")}, {(_faceted ? _waveFaceted : _waveSmooth).VertexCount} vârfuri";
    }
}
