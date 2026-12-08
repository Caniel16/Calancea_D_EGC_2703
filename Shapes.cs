using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;

namespace Egc;

/// <summary>
/// Fabrica de forme 3D (completă): fiecare metodă calculează vârfurile și indicii unei forme
/// și construiește un obiect Mesh. Formele sunt descrise în object space, cu centrul în origine.
/// Fiecare vârf are poziție, culoare (implicit albă: culoarea obiectului vine din Tint),
/// coordonatele (u, v) și, NOU în laboratorul 8, NORMALA (secțiunea 2):
///  - Quad, Cube: normala feței, aceeași în cele 4 vârfuri ale ei (muchii "dure");
///  - Sphere: poziția vârfului împărțită la rază (punctul de pe sferă privit din centru);
///  - Cylinder: pe lateral direcția radială (x, 0, z), pe capace ±Y;
///  - Torus: direcția de la cercul central al torului spre punct;
///  - SharedCube, HeightField: calculate din triunghiuri, cu Mesh.ComputeNormals (TODO 8.5).
/// Regula sensului de parcurgere (laboratorul 5): privită din afară, fiecare față are vârfurile
/// în sens trigonometric; atunci produsul vectorial (b − a) × (c − a) arată spre exterior.
/// </summary>
public static class Shapes
{
    /// <summary>
    /// Grila de pe podea (planul y = 0): linii paralele cu axele X și Z, din <paramref name="step"/>
    /// în <paramref name="step"/> unități, între -<paramref name="halfSize"/> și +<paramref name="halfSize"/>.
    /// </summary>
    public static Mesh Grid(int halfSize, float step, Color4 color)
    {
        int lines = (int)(2 * halfSize / step) + 1;
        var vertices = new float[lines * 4 * Mesh.FloatsPerVertex];
        var indices = new uint[lines * 4];
        int v = 0;
        for (int i = 0; i < lines; i++)
        {
            float c = -halfSize + i * step;
            SetVertex(vertices, v++, new Vector3(c, 0, -halfSize), color, 0, 0, Vector3.UnitY);
            SetVertex(vertices, v++, new Vector3(c, 0, halfSize), color, 0, 0, Vector3.UnitY);
            SetVertex(vertices, v++, new Vector3(-halfSize, 0, c), color, 0, 0, Vector3.UnitY);
            SetVertex(vertices, v++, new Vector3(halfSize, 0, c), color, 0, 0, Vector3.UnitY);
        }
        for (int i = 0; i < indices.Length; i++) indices[i] = (uint)i;
        return new Mesh(vertices, indices, PrimitiveType.Lines);
    }

    /// <summary>
    /// Dreptunghiul de lățime <paramref name="width"/> și înălțime <paramref name="height"/>,
    /// în planul XY, cu fața (și normala) spre +Z. Doar 4 vârfuri, oricât de mare ar fi.
    /// </summary>
    public static Mesh Quad(float width = 1.0f, float height = 1.0f)
    {
        float w = width / 2.0f, h = height / 2.0f;
        var vertices = new float[4 * Mesh.FloatsPerVertex];
        var indices = new uint[6];
        AddFace(vertices, indices, 0,
                new Vector3(-w, -h, 0), new Vector3(w, -h, 0), new Vector3(w, h, 0), new Vector3(-w, h, 0),
                Color4.White);
        return new Mesh(vertices, indices);
    }

    /// <summary>
    /// Cubul cu latura 1, centrat în origine: 6 fețe × 4 vârfuri = 24 de vârfuri.
    /// Un colț al cubului apare de 3 ori, câte o dată pentru fiecare față, cu NORMALA FEȚEI:
    /// așa muchiile rămân "dure" (secțiunea 2.4). Fiecare față are UV de la (0, 0) la (1, 1).
    /// </summary>
    public static Mesh Cube()
    {
        const float h = 0.5f;
        var vertices = new float[24 * Mesh.FloatsPerVertex];
        var indices = new uint[36];
        Color4 c = Color4.White;

        AddFace(vertices, indices, 0,   // +Z (față)
                new Vector3(-h, -h, h), new Vector3(h, -h, h), new Vector3(h, h, h), new Vector3(-h, h, h), c);
        AddFace(vertices, indices, 1,   // +X (dreapta)
                new Vector3(h, -h, h), new Vector3(h, -h, -h), new Vector3(h, h, -h), new Vector3(h, h, h), c);
        AddFace(vertices, indices, 2,   // -Z (spate)
                new Vector3(h, -h, -h), new Vector3(-h, -h, -h), new Vector3(-h, h, -h), new Vector3(h, h, -h), c);
        AddFace(vertices, indices, 3,   // -X (stânga)
                new Vector3(-h, -h, -h), new Vector3(-h, -h, h), new Vector3(-h, h, h), new Vector3(-h, h, -h), c);
        AddFace(vertices, indices, 4,   // +Y (sus)
                new Vector3(-h, h, h), new Vector3(h, h, h), new Vector3(h, h, -h), new Vector3(-h, h, -h), c);
        AddFace(vertices, indices, 5,   // -Y (jos)
                new Vector3(-h, -h, -h), new Vector3(h, -h, -h), new Vector3(h, -h, h), new Vector3(-h, -h, h), c);

        return new Mesh(vertices, indices);
    }

    /// <summary>
    /// NOU: același cub, dar cu doar 8 vârfuri, COMUNE fețelor vecine (ca în laboratorul 3).
    /// Normalele se calculează cu ComputeNormals: fiecare colț primește media normalelor celor trei
    /// fețe, deci arată în diagonală. Exemplul "greșit" al secțiunii 2.4.
    /// </summary>
    public static Mesh SharedCube()
    {
        const float h = 0.5f;
        Vector3[] corners =
        {
            new(-h, -h, h), new(h, -h, h), new(h, h, h), new(-h, h, h),       // 0..3: fața +Z
            new(-h, -h, -h), new(h, -h, -h), new(h, h, -h), new(-h, h, -h),   // 4..7: fața -Z
        };
        var vertices = new float[8 * Mesh.FloatsPerVertex];
        for (int i = 0; i < 8; i++)
        {
            SetVertex(vertices, i, corners[i], Color4.White, 0, 0, Vector3.Zero);
        }
        uint[] indices =
        {
            0, 1, 2, 2, 3, 0,   // +Z
            1, 5, 6, 6, 2, 1,   // +X
            5, 4, 7, 7, 6, 5,   // -Z
            4, 0, 3, 3, 7, 4,   // -X
            3, 2, 6, 6, 7, 3,   // +Y
            4, 5, 1, 1, 0, 4,   // -Y
        };
        var mesh = new Mesh(vertices, indices);
        mesh.ComputeNormals();
        return mesh;
    }

    /// <summary>
    /// Sfera UV de rază <paramref name="radius"/> (laboratorul 5): o grilă de (stacks + 1) × (slices + 1) vârfuri.
    /// Normala unui punct de pe sferă este direcția din centru spre el: poziția / rază.
    /// </summary>
    public static Mesh Sphere(float radius, int slices, int stacks)
    {
        int columns = slices + 1;   // ultima coloană (u = 1) dublează prima (u = 0): "cusătura"
        int rows = stacks + 1;
        var vertices = new float[rows * columns * Mesh.FloatsPerVertex];
        var indices = new uint[stacks * slices * 6];

        for (int i = 0; i < rows; i++)
        {
            float v = (float)i / stacks;                          // 0 la polul sud, 1 la polul nord
            float latitude = -MathF.PI / 2.0f + v * MathF.PI;
            for (int j = 0; j < columns; j++)
            {
                float u = (float)j / slices;
                float longitude = u * 2.0f * MathF.PI;
                var normal = new Vector3(MathF.Cos(latitude) * MathF.Cos(longitude),
                                         MathF.Sin(latitude),
                                         -MathF.Cos(latitude) * MathF.Sin(longitude));
                SetVertex(vertices, i * columns + j, radius * normal, Color4.White, u, v, normal);
            }
        }

        int k = 0;
        for (int i = 0; i < stacks; i++)
        {
            for (int j = 0; j < slices; j++)
            {
                uint bottomLeft = (uint)(i * columns + j);
                uint bottomRight = bottomLeft + 1;
                uint topLeft = bottomLeft + (uint)columns;
                uint topRight = topLeft + 1;
                indices[k++] = bottomLeft; indices[k++] = bottomRight; indices[k++] = topRight;
                indices[k++] = topRight; indices[k++] = topLeft; indices[k++] = bottomLeft;
            }
        }
        return new Mesh(vertices, indices);
    }

    /// <summary>
    /// Cilindrul cu axa pe Y, de rază <paramref name="radius"/> și înălțime <paramref name="height"/>.
    /// Marginea capacelor are vârfuri DUBLE: o dată cu normala laterală, o dată cu normala capacului.
    /// </summary>
    public static Mesh Cylinder(float radius, float height, int segments)
    {
        int columns = segments + 1;
        int vertexCount = 2 * columns + 2 * (segments + 1);
        var vertices = new float[vertexCount * Mesh.FloatsPerVertex];
        var indices = new uint[segments * 6 + 2 * segments * 3];
        float half = height / 2.0f;

        for (int j = 0; j < columns; j++)
        {
            float u = (float)j / segments;
            float angle = u * 2.0f * MathF.PI;
            var normal = new Vector3(MathF.Cos(angle), 0, -MathF.Sin(angle));
            Vector3 p = radius * normal;
            SetVertex(vertices, j, p - half * Vector3.UnitY, Color4.White, u, 0.0f, normal);
            SetVertex(vertices, columns + j, p + half * Vector3.UnitY, Color4.White, u, 1.0f, normal);
        }

        int k = 0;
        for (int j = 0; j < segments; j++)
        {
            uint bl = (uint)j, br = bl + 1, tl = (uint)(columns + j), tr = tl + 1;
            indices[k++] = bl; indices[k++] = br; indices[k++] = tr;
            indices[k++] = tr; indices[k++] = tl; indices[k++] = bl;
        }

        int top = 2 * columns;
        int bottom = top + segments + 1;
        SetVertex(vertices, top, new Vector3(0, half, 0), Color4.White, 0.5f, 0.5f, Vector3.UnitY);
        SetVertex(vertices, bottom, new Vector3(0, -half, 0), Color4.White, 0.5f, 0.5f, -Vector3.UnitY);
        for (int j = 0; j < segments; j++)
        {
            float angle = 2.0f * MathF.PI * j / segments;
            float c = MathF.Cos(angle), s = MathF.Sin(angle);
            SetVertex(vertices, top + 1 + j, new Vector3(radius * c, half, -radius * s), Color4.White,
                      0.5f + 0.5f * c, 0.5f + 0.5f * s, Vector3.UnitY);
            SetVertex(vertices, bottom + 1 + j, new Vector3(radius * c, -half, -radius * s), Color4.White,
                      0.5f + 0.5f * c, 0.5f + 0.5f * s, -Vector3.UnitY);
        }
        for (int j = 0; j < segments; j++)
        {
            uint a = (uint)(1 + j), b = (uint)(1 + (j + 1) % segments);
            indices[k++] = (uint)top; indices[k++] = (uint)top + a; indices[k++] = (uint)top + b;
            indices[k++] = (uint)bottom; indices[k++] = (uint)bottom + b; indices[k++] = (uint)bottom + a;
        }
        return new Mesh(vertices, indices);
    }

    /// <summary>
    /// NOU: torul ("gogoașa") cu axa pe Y: cercul central are raza <paramref name="major"/>,
    /// tubul are raza <paramref name="minor"/>. Pentru unghiurile u (în jurul axei) și v (în jurul tubului):
    ///   centrul tubului c = major · (cos u, 0, −sin u), normala n = cos v · (cos u, 0, −sin u) + sin v · (0, 1, 0),
    ///   punctul p = c + minor · n.
    /// </summary>
    public static Mesh Torus(float major, float minor, int segments, int sides)
    {
        int columns = segments + 1, rows = sides + 1;
        var vertices = new float[rows * columns * Mesh.FloatsPerVertex];
        var indices = new uint[segments * sides * 6];

        for (int i = 0; i < rows; i++)
        {
            float v = (float)i / sides;
            float b = v * 2.0f * MathF.PI;
            for (int j = 0; j < columns; j++)
            {
                float u = (float)j / segments;
                float a = u * 2.0f * MathF.PI;
                var radial = new Vector3(MathF.Cos(a), 0, -MathF.Sin(a));
                Vector3 normal = MathF.Cos(b) * radial + MathF.Sin(b) * Vector3.UnitY;
                SetVertex(vertices, i * columns + j, major * radial + minor * normal, Color4.White, u, v, normal);
            }
        }

        int k = 0;
        for (int i = 0; i < sides; i++)
        {
            for (int j = 0; j < segments; j++)
            {
                uint p0 = (uint)(i * columns + j), p1 = p0 + 1, p3 = p0 + (uint)columns, p2 = p3 + 1;
                indices[k++] = p0; indices[k++] = p1; indices[k++] = p2;
                indices[k++] = p2; indices[k++] = p3; indices[k++] = p0;
            }
        }
        return new Mesh(vertices, indices);
    }

    /// <summary>
    /// NOU: o suprafață de înălțime y = height(x, z), pe pătratul [−size/2, size/2]², cu
    /// <paramref name="cells"/> × <paramref name="cells"/> celule. Vârfurile sunt COMUNE celulelor vecine,
    /// iar normalele se calculează din triunghiuri (ComputeNormals, TODO 8.5): suprafața pare netedă.
    /// </summary>
    public static Mesh HeightField(float size, int cells, Func<float, float, float> height)
    {
        int n = cells + 1;
        var vertices = new float[n * n * Mesh.FloatsPerVertex];
        var indices = new uint[cells * cells * 6];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                float u = (float)j / cells, v = (float)i / cells;
                float x = (u - 0.5f) * size, z = (0.5f - v) * size;   // v crește spre −Z (spre "nord")
                SetVertex(vertices, i * n + j, new Vector3(x, height(x, z), z), Color4.White, u, v, Vector3.UnitY);
            }
        }
        int k = 0;
        for (int i = 0; i < cells; i++)
        {
            for (int j = 0; j < cells; j++)
            {
                uint p0 = (uint)(i * n + j), p1 = p0 + 1, p3 = p0 + (uint)n, p2 = p3 + 1;
                indices[k++] = p0; indices[k++] = p1; indices[k++] = p2;
                indices[k++] = p2; indices[k++] = p3; indices[k++] = p0;
            }
        }
        var mesh = new Mesh(vertices, indices);
        mesh.ComputeNormals();
        return mesh;
    }

    /// <summary>
    /// NOU: aceeași formă, cu vârfurile DESPĂRȚITE: fiecare triunghi primește trei vârfuri proprii
    /// (copii), apoi normalele se calculează din nou. Fiecare vârf aparține unui singur triunghi, deci
    /// primește normala feței: forma apare FAȚETATĂ ("flat shading"), secțiunea 2.4.
    /// </summary>
    public static Mesh Faceted(Mesh source)
    {
        int count = source.Indices.Length;
        var vertices = new float[count * Mesh.FloatsPerVertex];
        var indices = new uint[count];
        for (int i = 0; i < count; i++)
        {
            Array.Copy(source.Vertices, (int)source.Indices[i] * Mesh.FloatsPerVertex,
                       vertices, i * Mesh.FloatsPerVertex, Mesh.FloatsPerVertex);
            indices[i] = (uint)i;
        }
        var mesh = new Mesh(vertices, indices);
        mesh.ComputeNormals();
        return mesh;
    }

    /// <summary>
    /// NOU: segmentele care arată normalele formei <paramref name="source"/> (tasta V): câte o linie
    /// pentru fiecare vârf, din punctul lui. Ambele capete au poziția și normala vârfului; u = 0 la
    /// început și u = 1 la vârf. Shaderul normals.vert mută capătul cu u = 1 de-a lungul normalei,
    /// transformată cu matricea normalelor (secțiunea 3).
    /// </summary>
    public static Mesh NormalLines(Mesh source)
    {
        int count = source.VertexCount;
        var vertices = new float[2 * count * Mesh.FloatsPerVertex];
        var indices = new uint[2 * count];
        for (int v = 0; v < count; v++)
        {
            Vector3 p = source.GetPosition(v), n = source.GetNormal(v);
            SetVertex(vertices, 2 * v, p, new Color4(1.0f, 0.85f, 0.2f, 1.0f), 0, 0, n);
            SetVertex(vertices, 2 * v + 1, p, new Color4(1.0f, 1.0f, 0.7f, 1.0f), 1, 0, n);
            indices[2 * v] = (uint)(2 * v);
            indices[2 * v + 1] = (uint)(2 * v + 1);
        }
        return new Mesh(vertices, indices, PrimitiveType.Lines);
    }

    // =====================================================================================
    // Funcții ajutătoare
    // =====================================================================================

    /// <summary>
    /// Scrie fața <paramref name="face"/> a unei forme compuse din patrulatere. Colțurile a, b, c, d
    /// (în sens trigonometric, privind fața din afară) primesc UV (0,0), (1,0), (1,1), (0,1)
    /// și toate patru aceeași normală: normala feței, (b − a) × (c − a) normalizată.
    /// </summary>
    private static void AddFace(float[] vertices, uint[] indices, int face,
                                Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color4 color)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a).Normalized();
        int first = 4 * face;
        SetVertex(vertices, first, a, color, 0, 0, normal);
        SetVertex(vertices, first + 1, b, color, 1, 0, normal);
        SetVertex(vertices, first + 2, c, color, 1, 1, normal);
        SetVertex(vertices, first + 3, d, color, 0, 1, normal);

        uint f = (uint)first;
        int k = 6 * face;
        indices[k] = f;         indices[k + 1] = f + 1; indices[k + 2] = f + 2;
        indices[k + 3] = f + 2; indices[k + 4] = f + 3; indices[k + 5] = f;
    }

    /// <summary>Scrie un vârf (poziție, culoare, UV, normală) în tabloul <paramref name="vertices"/>.</summary>
    private static void SetVertex(float[] vertices, int index, Vector3 p, Color4 color, float u, float v, Vector3 n)
    {
        int i = index * Mesh.FloatsPerVertex;
        vertices[i] = p.X;
        vertices[i + 1] = p.Y;
        vertices[i + 2] = p.Z;
        vertices[i + 3] = color.R;
        vertices[i + 4] = color.G;
        vertices[i + 5] = color.B;
        vertices[i + 6] = u;
        vertices[i + 7] = v;
        vertices[i + 8] = n.X;
        vertices[i + 9] = n.Y;
        vertices[i + 10] = n.Z;
    }
}
