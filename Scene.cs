using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Egc;

/// <summary>
/// Clasa de bază a scenelor (laboratoarele 6-7): obiecte, materiale, cameră. NOU în laboratorul 8:
///   - scena are o LUMINĂ (Light), trimisă shaderelor ca uniforme ale cadrului (SetFrameUniforms);
///   - la fiecare obiect se trimite și MATRICEA NORMALELOR, uNormalMatrix (TODO 8.2, secțiunea 3);
///   - cu tasta V se desenează și normalele vârfurilor, ca segmente (normals.vert).
/// </summary>
public abstract class Scene : IDisposable
{
    private readonly List<Mesh> _meshes = new();
    private readonly Dictionary<Mesh, (int Version, Mesh Lines)> _normalLines = new();
    private Shader _normalsShader = null!;

    /// <summary>Obiectele scenei, în ordinea desenării.</summary>
    public List<SceneObject> Objects { get; } = new();

    /// <summary>Materialele scenei (parametrii lor se reglează cu săgețile).</summary>
    public List<Material> Materials { get; } = new();

    /// <summary>NOU: lumina scenei (punctiformă).</summary>
    public Light Light { get; } = new();

    /// <summary>NOU: se desenează și normalele (tasta V); lungimea segmentelor, în unități de lume.</summary>
    public bool ShowNormals { get; set; }
    public float NormalLength { get; set; } = 0.2f;

    /// <summary>NOU: camera (pentru scenele care au nevoie de poziția sau direcția privitorului, de exemplu o lanternă).</summary>
    protected OrbitCamera Camera { get; private set; } = null!;

    /// <summary>Toate programele shader ale aplicației (shaderele se cer de aici, cu Shaders.Get).</summary>
    protected ShaderLibrary Shaders { get; private set; } = null!;

    /// <summary>Materialul obiectelor fără material propriu: basic.vert + basic.frag (culoare × Tint, fără lumină).</summary>
    protected Material Basic { get; private set; } = null!;

    public abstract string Name { get; }

    public Vector3 CameraPosition { get; protected set; } = new(0.0f, 6.0f, 12.0f);
    public Vector3 CameraTarget { get; protected set; } = Vector3.Zero;

    /// <summary>Un text scurt adăugat în titlul ferestrei. Implicit gol.</summary>
    public virtual string Status => "";

    /// <summary>Acțiunile proprii scenei, afișate în meniul H.</summary>
    public virtual IEnumerable<string> ActionNames => Array.Empty<string>();

    /// <summary>Parametrii reglabili ai tuturor materialelor scenei.</summary>
    public IEnumerable<UniformParam> Params => Materials.SelectMany(m => m.Params);

    /// <summary>Apelată de Game o singură dată, după crearea contextului OpenGL.</summary>
    public void Init(Input input, ShaderLibrary shaders, OrbitCamera camera)
    {
        Shaders = shaders;
        Camera = camera;
        Basic = new Material("bază", shaders.Get("basic.vert", "basic.frag"));
        _normalsShader = shaders.Get("normals.vert", "normals.frag");
        Load(input);
    }

    /// <summary>Construiește scena: forme, materiale, obiecte, taste.</summary>
    protected abstract void Load(Input input);

    /// <summary>Apelată la fiecare cadru, cu timpul de JOC. Implicit mișcă lumina și rotește obiectele care au Spin.</summary>
    public virtual void Update(float dt, Input input)
    {
        Light.Update(dt);
        foreach (SceneObject obj in Objects)
        {
            obj.Update(dt);
        }
    }

    /// <summary>
    /// NOU: uniformele luminii, adăugate la uniformele cadrului (Game le trimite fiecărui program).
    /// O scenă cu mai multe lumini (tema, varianta A) suprascrie metoda.
    /// </summary>
    public virtual void SetFrameUniforms(UniformSet frame)
    {
        frame.Set("uLightPos", Light.Position);
        frame.Set("uLightColor", Light.Color);
        frame.Set("uAttenuation", Light.Attenuation);
    }

    /// <summary>Rândurile afișate la tasta I.</summary>
    public virtual IEnumerable<string> Describe()
    {
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Lumina         : poziția ({Light.Position.X:0.0}, {Light.Position.Y:0.0}, {Light.Position.Z:0.0}), " +
                     $"rotire {(Light.Orbiting ? "pornită" : "oprită")}";
    }

    /// <summary>
    /// Desenează obiectele vizibile. <paramref name="frame"/> = uniformele comune ale cadrului
    /// (uView, uProjection, uTime, uViewPos, uLightPos...), trimise fiecărui program folosit.
    /// Obiectele transparente se desenează după cele opace.
    /// </summary>
    public void Draw(UniformSet frame)
    {
        Shader? active = null;
        foreach (bool transparentPass in new[] { false, true })
        {
            if (transparentPass)
            {
                // Transparența: culoarea nouă se amestecă cu cea din spate (alfa), iar obiectele
                // transparente nu ascund ce se desenează după ele (nu scriu în bufferul de adâncime).
                GL.Enable(EnableCap.Blend);
                GL.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
                GL.DepthMask(false);
            }

            foreach (SceneObject obj in Objects)
            {
                if (obj.Mesh == null || !obj.Visible) continue;
                Material material = obj.Material ?? Basic;
                if (material.Transparent != transparentPass) continue;

                if (material.Shader != active)
                {
                    active = material.Shader;
                    active.Use();
                    frame.Apply(active);   // fiecare program are uniformele LUI: le trimitem din nou
                }
                material.Uniforms.Apply(active);
                Matrix4 model = obj.WorldMatrix;
                active.SetMatrix4("uModel", model);
                active.SetMatrix3("uNormalMatrix", NormalMatrix(model));
                active.SetColor("uTint", obj.Tint);
                obj.Mesh.Draw();
            }
        }
        GL.DepthMask(true);
        GL.Disable(EnableCap.Blend);

        if (ShowNormals) DrawNormals(frame);
    }

    /// <summary>
    /// NOU: matricea care transformă NORMALELE din object space în world space (secțiunea 3).
    /// Pozițiile se transformă cu matricea model, dar normalele NU: la o scalare neuniformă,
    /// normala transformată cu matricea model nu mai este perpendiculară pe suprafață.
    /// </summary>
    public static Matrix3 NormalMatrix(Matrix4 model)
    {
        // TODO 8.2: matricea normalelor = transpusa inversei părții 3 × 3 a matricei model
        //   (Matrix3.Invert, Matrix3.Transpose). Până atunci folosim partea 3 × 3 a matricei model:
        //   corect pentru rotații și scalări uniforme, GREȘIT pentru scalări neuniforme.
        Matrix3 m = new Matrix3(model);
        return Matrix3.Transpose(Matrix3.Invert(m));
    }

    /// <summary>Desenează normalele obiectelor luminate, ca segmente galbene (tasta V).</summary>
    private void DrawNormals(UniformSet frame)
    {
        _normalsShader.Use();
        frame.Apply(_normalsShader);
        _normalsShader.SetFloat("uNormalLength", NormalLength);
        foreach (SceneObject obj in Objects)
        {
            if (obj.Mesh == null || !obj.Visible || !obj.ShowNormals || obj.Mesh.Primitive != PrimitiveType.Triangles) continue;

            // Segmentele se refac doar când s-au schimbat datele formei (de exemplu după ComputeNormals).
            if (!_normalLines.TryGetValue(obj.Mesh, out var entry) || entry.Version != obj.Mesh.Version)
            {
                entry.Lines?.Dispose();
                entry = (obj.Mesh.Version, Shapes.NormalLines(obj.Mesh));
                _normalLines[obj.Mesh] = entry;
            }
            Matrix4 model = obj.WorldMatrix;
            _normalsShader.SetMatrix4("uModel", model);
            _normalsShader.SetMatrix3("uNormalMatrix", NormalMatrix(model));
            entry.Lines.Draw();
        }
    }

    // --- Funcții ajutătoare pentru clasele derivate ------------------------------------------

    protected Mesh AddMesh(Mesh mesh)
    {
        _meshes.Add(mesh);
        return mesh;
    }

    /// <summary>NOU: înlocuiește forma <paramref name="old"/> cu <paramref name="mesh"/> și o eliberează pe cea veche.</summary>
    protected Mesh ReplaceMesh(Mesh old, Mesh mesh)
    {
        foreach (SceneObject obj in Objects)
        {
            if (obj.Mesh == old) obj.Mesh = mesh;
        }
        if (_normalLines.Remove(old, out var entry)) entry.Lines.Dispose();
        _meshes.Remove(old);
        old.Dispose();
        return AddMesh(mesh);
    }

    /// <summary>Creează un material cu programul (vertexFile, fragmentFile) și îl adaugă în scenă.</summary>
    protected Material AddMaterial(string name, string vertexFile, string fragmentFile)
    {
        var material = new Material(name, Shaders.Get(vertexFile, fragmentFile));
        Materials.Add(material);
        return material;
    }

    protected SceneObject AddObject(string name, Mesh? mesh, SceneObject? parent = null)
    {
        var obj = new SceneObject(name, mesh, parent);
        Objects.Add(obj);
        return obj;
    }

    /// <summary>Creează un obiect desenat cu materialul <paramref name="material"/>.</summary>
    protected SceneObject AddObject(string name, Mesh mesh, Material material)
    {
        SceneObject obj = AddObject(name, mesh);
        obj.Material = material;
        return obj;
    }

    public void Dispose()
    {
        foreach (Mesh mesh in _meshes)
        {
            mesh.Dispose();
        }
        foreach (var entry in _normalLines.Values)
        {
            entry.Lines.Dispose();
        }
        _meshes.Clear();
        _normalLines.Clear();
        Objects.Clear();
    }
}
