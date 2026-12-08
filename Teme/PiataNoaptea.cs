// Tema 8 - Varianta A: scena de noapte (o piateta cu fantana, felinare, luna si o lanterna)
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

// Piateta noaptea. Luminile:
//  - luna: lumina directionala, slaba si albastruie; se misca incet pe cer (K o opreste / porneste)
//  - 4 felinare: lumini punctiforme cu atenuare. J le stinge / aprinde pe rand (Tween pe uLampPower[i]),
//    C = palpait pornit / oprit (fiecare felinar palpaie in alt ritm)
//  - lanterna: spot legat de camera (din Camera.Position spre Camera.Target), U o porneste / opreste
// E = ferestrele caselor aprinse / stinse (Tween pe uEmission)
// Obiecte scalate neuniform: casele, acoperisurile, stalpii, bancile, fantana.
public sealed class PiataNoaptea : Scene
{
    private const string ToggleLamps = "felinarele: aprinse / stinse (pe rând)";
    private const string ToggleSpot = "lanterna: pornită / oprită";
    private const string ToggleWindows = "ferestrele: aprinse / stinse";
    private const string ToggleFlicker = "felinarele: pâlpâie / lumină constantă";

    private const int LampCount = 4;
    private const float LampDelay = 0.5f;       // secunde intre doua felinare
    private const float LampFade = 0.9f;        // cat dureaza aprinderea / stingerea unui felinar
    private const float SpotIntensity = 1.4f;
    private const float LampHeight = 2.65f;

    private static readonly Vector3 LampColor = new(1.0f, 0.72f, 0.38f);
    private static readonly Vector3 MoonColor = new(0.55f, 0.65f, 1.0f);
    private static readonly Vector3 Ambient = new(0.03f, 0.035f, 0.06f);
    private static readonly Vector3 LampAttenuation = new(1.0f, 0.14f, 0.07f);

    // felinarele
    private readonly Vector3[] _lampPos = new Vector3[LampCount];
    private readonly Tween[] _lampTween = new Tween[LampCount];
    private readonly float[] _lampWait = new float[LampCount];    // cat mai asteapta pana porneste tween-ul
    private readonly float[] _lampPower = new float[LampCount];   // ce se trimite in shader (cu palpait)
    private readonly SceneObject[] _bulbs = new SceneObject[LampCount];
    private bool _lampsOn = true;
    private bool _flicker = true;

    private Tween _spot = null!;
    private bool _spotOn = true;
    private Tween _windows = null!;
    private bool _windowsOn = true;

    private float _time;   // timpul de joc in scena (pentru palpait)

    // toate materialele de mai jos folosesc acelasi program: phong.vert + piata.frag
    private readonly List<Material> _lit = new();
    private Material _night = null!, _wood = null!, _metal = null!, _water = null!, _glass = null!, _darkGlass = null!;

    private Mesh _cube = null!, _cylinder = null!, _sphere = null!, _roof = null!;
    private SceneObject _moon = null!;

    public override string Name => "tema A: piațetă noaptea";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleSpot, ToggleWindows, ToggleFlicker };

    public override string Status =>
        $"felinare aprinse: {LampsOnCount()}/{LampCount} | lanternă: {(_spotOn ? "da" : "nu")} | " +
        $"ferestre: {(_windowsOn ? "aprinse" : "stinse")} | luna {(Light.Orbiting ? "se mișcă" : "oprită")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 6.5f, 13.5f);
        CameraTarget = new Vector3(0.0f, 1.2f, -1.5f);

        input.Bind(ToggleLamps, Keys.J);
        input.Bind(ToggleSpot, Keys.U);
        input.Bind(ToggleWindows, Keys.E);
        input.Bind(ToggleFlicker, Keys.C);

        // luna = lumina din clasa de baza (K o opreste), pe un cerc sus, deasupra pietei
        Light.OrbitCenter = new Vector3(0.0f, 15.0f, 0.0f);
        Light.OrbitRadius = 12.0f;
        Light.OrbitSpeed = 3.0f;
        Light.Angle = 250.0f;
        Light.Color = MoonColor;

        // --- materiale ---
        _night = Lit("noapte", 1.0f, 0.15f, 12.0f)
            .Param("uMoonStrength", 0.0f, 1.0f, 0.35f)
            .Param("uSpotAngle", 5.0f, 40.0f, 16.0f);
        _metal = Lit("metal", 0.6f, 0.9f, 48.0f)
            .Param("uShininess", 4.0f, 128.0f, 48.0f);
        _wood = Lit("lemn", 0.9f, 0.08f, 6.0f);
        _water = Lit("apă", 0.5f, 1.0f, 96.0f);
        _glass = Lit("ferestre", 0.6f, 0.6f, 64.0f, 1.0f);
        _darkGlass = Lit("ferestre stinse", 0.6f, 0.6f, 64.0f);

        // --- forme ---
        _cube = AddMesh(Shapes.Cube());
        _cylinder = AddMesh(Shapes.Cylinder(1.0f, 1.0f, 40));
        _sphere = AddMesh(Shapes.Sphere(1.0f, 32, 16));
        _roof = AddMesh(Roof());
        Mesh ground = AddMesh(Shapes.Quad(26.0f, 26.0f));
        Mesh rim = AddMesh(Shapes.Torus(2.0f, 0.13f, 64, 16));

        SceneObject floor = AddObject("pavaj", ground, _night);
        floor.Transform.Rotation = new Vector3(-90, 0, 0);
        floor.Tint = new Color4(0.32f, 0.31f, 0.3f, 1.0f);
        floor.ShowNormals = false;

        // --- casele ---
        var brick = new Color4(0.62f, 0.5f, 0.42f, 1.0f);
        var plaster = new Color4(0.55f, 0.57f, 0.6f, 1.0f);
        var cream = new Color4(0.7f, 0.65f, 0.52f, 1.0f);
        var tiles = new Color4(0.45f, 0.17f, 0.12f, 1.0f);
        var slate = new Color4(0.22f, 0.24f, 0.3f, 1.0f);
        AddHouse(0, new Vector3(-4.5f, 0, -10.0f), 0.0f, new Vector3(6.0f, 3.4f, 3.5f), brick, tiles);
        AddHouse(1, new Vector3(3.5f, 0, -10.0f), 0.0f, new Vector3(5.0f, 4.4f, 3.5f), plaster, slate);
        AddHouse(2, new Vector3(-10.0f, 0, -1.0f), 90.0f, new Vector3(7.0f, 3.6f, 3.5f), cream, tiles);
        AddHouse(3, new Vector3(10.0f, 0, -1.0f), -90.0f, new Vector3(6.0f, 3.0f, 3.5f), brick, slate);

        // --- fantana din mijloc ---
        var stone = new Color4(0.55f, 0.53f, 0.5f, 1.0f);
        SceneObject basin = AddObject("fântână", _cylinder, _night);
        basin.Transform.Position = new Vector3(0, 0.25f, 0);
        basin.Transform.Scale = new Vector3(2.0f, 0.5f, 2.0f);
        basin.Tint = stone;

        SceneObject border = AddObject("marginea fântânii", rim, _night);
        border.Transform.Position = new Vector3(0, 0.5f, 0);
        border.Tint = stone;

        SceneObject water = AddObject("apa", _cylinder, _water);
        water.Transform.Position = new Vector3(0, 0.48f, 0);
        water.Transform.Scale = new Vector3(1.92f, 0.04f, 1.92f);
        water.Tint = new Color4(0.1f, 0.2f, 0.33f, 1.0f);

        SceneObject pillar = AddObject("coloana", _cylinder, _night);
        pillar.Transform.Position = new Vector3(0, 1.2f, 0);
        pillar.Transform.Scale = new Vector3(0.22f, 1.4f, 0.22f);
        pillar.Tint = stone;

        SceneObject bowl = AddObject("cupa", _sphere, _metal);   // sfera turtita
        bowl.Transform.Position = new Vector3(0, 1.95f, 0);
        bowl.Transform.Scale = new Vector3(0.7f, 0.22f, 0.7f);
        bowl.Tint = new Color4(0.7f, 0.55f, 0.3f, 1.0f);

        // --- felinarele, in colturile unui patrat in jurul fantanii ---
        Vector2[] corners = { new(-4.5f, 4.5f), new(4.5f, 4.5f), new(4.5f, -4.5f), new(-4.5f, -4.5f) };
        for (int i = 0; i < LampCount; i++)
        {
            AddLamp(i, corners[i].X, corners[i].Y);
        }

        // --- doua banci ---
        AddBench(new Vector3(0.0f, 0, 5.2f), 0.0f);
        AddBench(new Vector3(-5.6f, 0, 0.0f), -90.0f);

        // --- luna (fara lumina, doar ca sa se vada unde e) ---
        _moon = AddObject("luna", _sphere);
        _moon.Transform.Scale = new Vector3(0.9f);
        _moon.Tint = new Color4(0.85f, 0.9f, 1.0f, 1.0f);
        _moon.ShowNormals = false;

        _spot = Tween.Float(1.0f, 1.0f, 0.01f, Easing.EaseOut);
        _windows = Tween.Float(1.0f, 1.0f, 0.01f, Easing.EaseInOut);

        UpdateLights();
    }

    // un material luminat de scena; toate uniformele materialului se seteaza aici,
    // altfel ar ramane in program valorile de la materialul desenat inainte
    private Material Lit(string name, float kd, float ks, float shininess, float emission = 0.0f)
    {
        Material m = AddMaterial(name, "phong.vert", "piata.frag");
        m.Uniforms.Set("uKd", kd);
        m.Uniforms.Set("uKs", ks);
        m.Uniforms.Set("uShininess", shininess);
        m.Uniforms.Set("uEmission", emission);
        _lit.Add(m);
        return m;
    }

    private SceneObject Part(string name, Mesh mesh, Material? material, SceneObject parent,
                             Vector3 position, Vector3 scale, Color4 tint)
    {
        SceneObject obj = AddObject(name, mesh, parent);
        obj.Material = material;
        obj.Transform.Position = position;
        obj.Transform.Scale = scale;
        obj.Tint = tint;
        return obj;
    }

    // casa: un "pivot" fara forma (pozitie + rotatie), iar corpul, acoperisul si ferestrele sunt copiii lui.
    // Fata casei este spre +Z (in coordonatele pivotului).
    private void AddHouse(int index, Vector3 position, float rotationY, Vector3 size, Color4 wall, Color4 roof)
    {
        SceneObject house = AddObject($"casa {index + 1}", null);
        house.Transform.Position = position;
        house.Transform.Rotation = new Vector3(0, rotationY, 0);

        Part($"casa {index + 1}: ziduri", _cube, _night, house, new Vector3(0, size.Y / 2, 0), size, wall);
        Part($"casa {index + 1}: acoperiș", _roof, _night, house, new Vector3(0, size.Y, 0),
             new Vector3(size.X + 0.4f, 1.6f, size.Z + 0.4f), roof);

        float front = size.Z / 2 + 0.03f;
        Part($"casa {index + 1}: ușă", _cube, _wood, house, new Vector3(0, 0.75f, front),
             new Vector3(0.9f, 1.5f, 0.06f), new Color4(0.35f, 0.22f, 0.13f, 1.0f));

        var warm = new Color4(1.0f, 0.78f, 0.42f, 1.0f);
        var dark = new Color4(0.15f, 0.18f, 0.25f, 1.0f);
        int columns = (int)(size.X / 1.4f);
        float[] floors = size.Y > 4.0f ? new[] { 1.1f, 2.4f, 3.6f } : new[] { 1.1f, 2.4f };
        for (int f = 0; f < floors.Length; f++)
        {
            for (int k = 0; k < columns; k++)
            {
                float x = -size.X / 2 + (k + 0.5f) * size.X / columns;
                if (f == 0 && MathF.Abs(x) < 0.9f) continue;   // acolo e usa

                bool on = (k + 2 * f + index) % 3 != 0;   // nu sunt aprinse toate ferestrele
                Part($"casa {index + 1}: fereastră", _cube, on ? _glass : _darkGlass, house,
                     new Vector3(x, floors[f], front), new Vector3(0.55f, 0.75f, 0.06f), on ? warm : dark);
            }
        }
    }

    private void AddLamp(int i, float x, float z)
    {
        SceneObject lamp = AddObject($"felinar {i + 1}", null);
        lamp.Transform.Position = new Vector3(x, 0, z);

        var iron = new Color4(0.14f, 0.14f, 0.16f, 1.0f);
        Part($"felinar {i + 1}: soclu", _cube, _metal, lamp, new Vector3(0, 0.15f, 0), new Vector3(0.3f, 0.3f, 0.3f), iron);
        Part($"felinar {i + 1}: stâlp", _cylinder, _metal, lamp, new Vector3(0, 1.4f, 0), new Vector3(0.06f, 2.8f, 0.06f), iron);
        Part($"felinar {i + 1}: capac", _cube, _metal, lamp, new Vector3(0, 2.88f, 0), new Vector3(0.36f, 0.07f, 0.36f), iron);

        // becul: sfera mica, desenata fara lumina (materialul de baza)
        _bulbs[i] = Part($"felinar {i + 1}: bec", _sphere, null, lamp, new Vector3(0, LampHeight, 0),
                         new Vector3(0.14f), Color4.White);
        _bulbs[i].ShowNormals = false;

        _lampPos[i] = new Vector3(x, LampHeight, z);
        _lampTween[i] = Tween.Float(1.0f, 1.0f, 0.01f, Easing.EaseInOut);
        _lampPower[i] = 1.0f;
    }

    private void AddBench(Vector3 position, float rotationY)
    {
        SceneObject bench = AddObject("bancă", null);
        bench.Transform.Position = position;
        bench.Transform.Rotation = new Vector3(0, rotationY, 0);

        var plank = new Color4(0.5f, 0.33f, 0.2f, 1.0f);
        var iron = new Color4(0.14f, 0.14f, 0.16f, 1.0f);
        Part("bancă: șezut", _cube, _wood, bench, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.08f, 0.5f), plank);
        Part("bancă: spătar", _cube, _wood, bench, new Vector3(0, 0.8f, 0.22f), new Vector3(1.8f, 0.35f, 0.06f), plank);
        Part("bancă: picior", _cube, _metal, bench, new Vector3(-0.75f, 0.21f, 0), new Vector3(0.08f, 0.42f, 0.45f), iron);
        Part("bancă: picior", _cube, _metal, bench, new Vector3(0.75f, 0.21f, 0), new Vector3(0.08f, 0.42f, 0.45f), iron);
    }

    // Acoperisul: o prisma triunghiulara, cu baza 1 x 1 (y = 0) si coama la y = 1, paralela cu axa X.
    // Fiecare triunghi are varfurile lui, deci ComputeNormals da normala fetei (muchii dure).
    // Triunghiurile sunt in sens trigonometric privite din afara.
    private static Mesh Roof()
    {
        var fl = new Vector3(-0.5f, 0, 0.5f);
        var fr = new Vector3(0.5f, 0, 0.5f);
        var bl = new Vector3(-0.5f, 0, -0.5f);
        var br = new Vector3(0.5f, 0, -0.5f);
        var tl = new Vector3(-0.5f, 1, 0);
        var tr = new Vector3(0.5f, 1, 0);

        Vector3[] points =
        {
            fl, fr, tr,   tr, tl, fl,   // panta din fata
            br, bl, tl,   tl, tr, br,   // panta din spate
            bl, fl, tl,                 // fronton stanga
            fr, br, tr,                 // fronton dreapta
            fl, bl, br,   br, fr, fl,   // dedesubt
        };

        var vertices = new float[points.Length * Mesh.FloatsPerVertex];
        var indices = new uint[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            int k = i * Mesh.FloatsPerVertex;
            vertices[k] = points[i].X;
            vertices[k + 1] = points[i].Y;
            vertices[k + 2] = points[i].Z;
            vertices[k + 3] = 1.0f;   // culoare alba, culoarea vine din Tint
            vertices[k + 4] = 1.0f;
            vertices[k + 5] = 1.0f;
            indices[i] = (uint)i;
        }

        var mesh = new Mesh(vertices, indices);
        mesh.ComputeNormals();
        return mesh;
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);   // luna (Light) se misca aici
        _time += dt;

        if (input.WasPressed(ToggleLamps))
        {
            _lampsOn = !_lampsOn;
            for (int i = 0; i < LampCount; i++)
            {
                // la stingere ordinea e inversa
                int order = _lampsOn ? i : LampCount - 1 - i;
                _lampWait[i] = 0.001f + order * LampDelay;
            }
            ConsolePanel.PrintMessage($"felinarele se {(_lampsOn ? "aprind" : "sting")} pe rând");
        }
        if (input.WasPressed(ToggleSpot))
        {
            _spotOn = !_spotOn;
            _spot.GoTo(_spotOn ? 1.0f : 0.0f, 0.35f);
            ConsolePanel.PrintMessage($"lanterna: {(_spotOn ? "pornită" : "oprită")}");
        }
        if (input.WasPressed(ToggleWindows))
        {
            _windowsOn = !_windowsOn;
            _windows.GoTo(_windowsOn ? 1.0f : 0.0f, 1.2f);
            ConsolePanel.PrintMessage($"ferestrele: {(_windowsOn ? "aprinse" : "stinse")}");
        }
        if (input.WasPressed(ToggleFlicker))
        {
            _flicker = !_flicker;
            ConsolePanel.PrintMessage($"pâlpâire: {(_flicker ? "pornită" : "oprită")}");
        }

        for (int i = 0; i < LampCount; i++)
        {
            if (_lampWait[i] > 0.0f)
            {
                _lampWait[i] -= dt;
                if (_lampWait[i] <= 0.0f)
                {
                    _lampTween[i].GoTo(_lampsOn ? 1.0f : 0.0f, LampFade);
                }
            }
            _lampTween[i].Update(dt);

            float power = _lampTween[i].Scalar;
            if (_flicker) power *= Flicker(i);
            _lampPower[i] = power;

            // becul e mai luminos cand felinarul e aprins
            float glow = 0.15f + 0.85f * power;
            _bulbs[i].Tint = new Color4(glow, 0.85f * glow, 0.55f * glow, 1.0f);
        }

        _spot.Update(dt);
        _windows.Update(dt);
        _glass.Uniforms.Set("uEmission", _windows.Scalar);

        _moon.Transform.Position = Light.Position;
        UpdateLights();
    }

    // doua sinusoide cu frecvente diferite pentru fiecare felinar, ca sa nu palpaie la fel
    private float Flicker(int i)
    {
        float t = _time * (4.0f + 1.7f * i) + 2.1f * i;
        return 1.0f + 0.06f * MathF.Sin(t) + 0.04f * MathF.Sin(2.7f * t + 1.3f);
    }

    // uniformele luminilor sunt aceleasi pentru toate materialele scenei
    private void UpdateLights()
    {
        float moonStrength = _night.Uniforms.Get<float>("uMoonStrength");
        float spotAngle = _night.Uniforms.Get<float>("uSpotAngle");
        Vector3 moonDir = (-Light.Position).Normalized();   // luna "priveste" spre centrul pietei
        Vector3 spotDir = (Camera.Target - Camera.Position).Normalized();

        foreach (Material m in _lit)
        {
            UniformSet u = m.Uniforms;
            u.Set("uAmbient", Ambient);
            u.Set("uMoonDir", moonDir);
            u.Set("uMoonColor", MoonColor);
            u.Set("uMoonStrength", moonStrength);

            for (int i = 0; i < LampCount; i++)
            {
                u.Set($"uLampPos[{i}]", _lampPos[i]);
                u.Set($"uLampPower[{i}]", _lampPower[i]);
            }
            u.Set("uLampColor", LampColor);
            u.Set("uLampAtt", LampAttenuation);

            u.Set("uSpotPos", Camera.Position);
            u.Set("uSpotDir", spotDir);
            u.Set("uSpotPower", _spot.Scalar * SpotIntensity);
            u.Set("uSpotAngle", spotAngle);
        }
    }

    private int LampsOnCount()
    {
        int n = 0;
        foreach (Tween t in _lampTween)
        {
            if (t.Scalar > 0.5f) n++;
        }
        return n;
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;

        Vector3 dir = (-Light.Position).Normalized();
        yield return $"Luna           : direcția ({dir.X:0.00}, {dir.Y:0.00}, {dir.Z:0.00}), " +
                     $"intensitate {_night.Uniforms.Get<float>("uMoonStrength"):0.00}";
        yield return "Felinare       : " + string.Join("   ", _lampPower.Select((p, i) => $"#{i + 1} = {p:0.00}")) +
                     $"   (pâlpâire {(_flicker ? "pornită" : "oprită")})";
        yield return $"Lanterna       : {(_spotOn ? "pornită" : "oprită")}, putere {_spot.Scalar * SpotIntensity:0.00}, " +
                     $"unghi {_night.Uniforms.Get<float>("uSpotAngle"):0.0}°";
        yield return $"Ferestre       : emisie {_windows.Scalar:0.00}";
    }
}
