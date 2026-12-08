using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Egc;

/// <summary>
/// O formă geometrică desenată în stilul OpenGL modern: date în VBO, indici în EBO,
/// descrierea formatului în VAO.
/// NOU (laboratorul 8): fiecare vârf are și o NORMALĂ, direcția perpendiculară pe suprafață
/// în acel punct (secțiunea 2). Formatul unui vârf: 11 float = x, y, z, r, g, b, u, v, nx, ny, nz.
///   location = 0 → aPosition (vec3), location = 1 → aColor (vec3), location = 2 → aUV (vec2),
///   location = 3 → aNormal (vec3).
/// </summary>
public sealed class Mesh : IDisposable
{
    /// <summary>Câți float are un vârf: poziție (3) + culoare (3) + UV (2) + normală (3).</summary>
    public const int FloatsPerVertex = 11;

    // Unde începe fiecare atribut în cadrul unui vârf (în float-uri).
    public const int PositionOffset = 0;
    public const int ColorOffset = 3;
    public const int UVOffset = 6;
    public const int NormalOffset = 8;

    /// <summary>
    /// Datele vârfurilor, în memoria RAM (CPU). Modificarea lor NU schimbă imaginea
    /// până când nu apelăm UpdateVertices() (vezi laboratorul 2).
    /// </summary>
    public float[] Vertices { get; }

    /// <summary>Indicii: ordinea în care sunt luate vârfurile de apelul de desenare.</summary>
    public uint[] Indices { get; }

    /// <summary>Cum sunt interpretați indicii: triunghiuri, linii, puncte etc.</summary>
    public PrimitiveType Primitive { get; set; }

    /// <summary>Numărul de vârfuri.</summary>
    public int VertexCount => Vertices.Length / FloatsPerVertex;

    /// <summary>Numărul de triunghiuri (0 pentru linii sau puncte).</summary>
    public int TriangleCount => Primitive == PrimitiveType.Triangles ? Indices.Length / 3 : 0;

    /// <summary>Crește la fiecare UpdateVertices (după el se refac segmentele normalelor, tasta V).</summary>
    public int Version { get; private set; }

    private readonly int _vao;   // Vertex Array Object   – "cum se citesc datele"
    private readonly int _vbo;   // Vertex Buffer Object  – "datele vârfurilor"
    private readonly int _ebo;   // Element Buffer Object – "indicii"

    public Mesh(float[] vertices, uint[] indices, PrimitiveType primitive = PrimitiveType.Triangles)
    {
        if (vertices.Length % FloatsPerVertex != 0)
        {
            throw new ArgumentException($"Lungimea tabloului de vârfuri trebuie să fie multiplu de {FloatsPerVertex}.");
        }

        Vertices = vertices;
        Indices = indices;
        Primitive = primitive;

        _vao = GL.GenVertexArray();
        _vbo = GL.GenBuffer();
        _ebo = GL.GenBuffer();

        GL.BindVertexArray(_vao);

        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferData(BufferTarget.ArrayBuffer, Vertices.Length * sizeof(float),
                      Vertices, BufferUsageHint.DynamicDraw);

        GL.BindBuffer(BufferTarget.ElementArrayBuffer, _ebo);
        GL.BufferData(BufferTarget.ElementArrayBuffer, Indices.Length * sizeof(uint),
                      Indices, BufferUsageHint.StaticDraw);

        int stride = FloatsPerVertex * sizeof(float);   // 44 de octeți
        // location 0: poziția (3 float, de la octetul 0)
        GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, PositionOffset * sizeof(float));
        GL.EnableVertexAttribArray(0);
        // location 1: culoarea (3 float, de la octetul 12)
        GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, ColorOffset * sizeof(float));
        GL.EnableVertexAttribArray(1);
        // location 2: coordonatele UV (2 float, de la octetul 24)
        GL.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, stride, UVOffset * sizeof(float));
        GL.EnableVertexAttribArray(2);
        // NOU – location 3: normala (3 float, de la octetul 32)
        GL.VertexAttribPointer(3, 3, VertexAttribPointerType.Float, false, stride, NormalOffset * sizeof(float));
        GL.EnableVertexAttribArray(3);

        GL.BindVertexArray(0);
        GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
    }

    // --- Citirea și scrierea datelor unui vârf (în RAM; apoi UpdateVertices) -----------------

    public Vector3 GetPosition(int vertex)
    {
        int i = vertex * FloatsPerVertex + PositionOffset;
        return new Vector3(Vertices[i], Vertices[i + 1], Vertices[i + 2]);
    }

    public Vector3 GetNormal(int vertex)
    {
        int i = vertex * FloatsPerVertex + NormalOffset;
        return new Vector3(Vertices[i], Vertices[i + 1], Vertices[i + 2]);
    }

    public void SetNormal(int vertex, Vector3 normal)
    {
        int i = vertex * FloatsPerVertex + NormalOffset;
        Vertices[i] = normal.X;
        Vertices[i + 1] = normal.Y;
        Vertices[i + 2] = normal.Z;
    }

    /// <summary>Setează culoarea unui vârf în tabloul din RAM (apoi apelați UpdateVertices()).</summary>
    public void SetColor(int vertex, float r, float g, float b)
    {
        int i = vertex * FloatsPerVertex + ColorOffset;
        Vertices[i] = r;
        Vertices[i + 1] = g;
        Vertices[i + 2] = b;
    }

    /// <summary>
    /// NOU: calculează normalele vârfurilor din triunghiuri (secțiunea 2.3), pentru formele la care
    /// nu avem o formulă (de exemplu o suprafață oarecare). Pentru fiecare triunghi (a, b, c):
    ///   - normala feței = produsul vectorial (b − a) × (c − a); NU o normalizăm: lungimea ei este
    ///     dublul ariei triunghiului, deci triunghiurile mari contează mai mult în medie;
    ///   - o adunăm la normalele celor trei vârfuri.
    /// La sfârșit, fiecare normală se normalizează (lungime 1).
    /// Un vârf folosit de mai multe triunghiuri primește MEDIA normalelor lor: suprafața pare netedă.
    /// Un vârf folosit de un singur triunghi primește normala feței: suprafața pare fațetată.
    /// </summary>
    public void ComputeNormals()
    {
        if (Primitive != PrimitiveType.Triangles) return;

        // TODO 8.5: calculul normalelor din triunghiuri
        //   1. un tablou normals cu VertexCount vectori, inițial (0, 0, 0);
        //   2. pentru fiecare triunghi (indicii Indices[t], Indices[t + 1], Indices[t + 2], cu t din 3 în 3):
        //      pozițiile pa, pb, pc (GetPosition), normala feței Vector3.Cross(pb - pa, pc - pa),
        //      adunată la normals[a], normals[b] și normals[c];
        //   3. pentru fiecare vârf: SetNormal(v, normals[v] / lungimea lui) (atenție la lungimea 0).
        var normals = new Vector3[VertexCount];

        for (int t = 0; t + 2 < Indices.Length; t += 3)
        {
            int a = (int)Indices[t];
            int b = (int)Indices[t + 1];
            int c = (int)Indices[t + 2];

            Vector3 pa = GetPosition(a), pb = GetPosition(b), pc = GetPosition(c);
            Vector3 n = Vector3.Cross(pb - pa, pc - pa);   // nenormalizata (lungimea = 2 * aria)

            normals[a] += n;
            normals[b] += n;
            normals[c] += n;
        }

        for (int v = 0; v < VertexCount; v++)
        {
            float len = normals[v].Length;
            // varf care nu apare in niciun triunghi (sau doar in triunghiuri degenerate)
            SetNormal(v, len > 1e-6f ? normals[v] / len : Vector3.UnitY);
        }

        UpdateVertices();
    }

    /// <summary>Copiază din nou tabloul Vertices (RAM) în VBO (memoria GPU).</summary>
    public void UpdateVertices()
    {
        GL.BindBuffer(BufferTarget.ArrayBuffer, _vbo);
        GL.BufferSubData(BufferTarget.ArrayBuffer, IntPtr.Zero,
                         Vertices.Length * sizeof(float), Vertices);
        Version++;
    }

    /// <summary>Desenează forma (programul shader trebuie activat înainte).</summary>
    public void Draw()
    {
        GL.BindVertexArray(_vao);
        GL.DrawElements(Primitive, Indices.Length, DrawElementsType.UnsignedInt, 0);
    }

    public void Dispose()
    {
        GL.DeleteBuffer(_vbo);
        GL.DeleteBuffer(_ebo);
        GL.DeleteVertexArray(_vao);
    }
}
