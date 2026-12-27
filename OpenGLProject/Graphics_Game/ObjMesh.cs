using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Numerics;
using Silk.NET.OpenGL;

namespace Refraction.OpenGL;

/// <summary>一个 OBJ 模型：按材质拆分成若干可绘制子网格。</summary>
internal sealed class ObjMesh
{
    public readonly string Name;
    public readonly List<Primitive> Primitives = new();

    private ObjMesh(string name) => Name = name;

    public sealed class Primitive : IDisposable
    {
        public uint Vao;
        public uint Vbo;
        public uint Ebo;
        public uint IndexCount;
        public Vector3 Diffuse = Vector3.One;
        public float Alpha = 1f;
        public float Cutoff = -1f; // >=0 时按贴图 alpha 裁剪，<0 表示不裁剪
        public Texture? Texture;

        public void Dispose()
        {
            Texture?.Dispose();
            Texture = null;
        }
    }

    private sealed class Material
    {
        public Vector3 Diffuse = Vector3.One;
        public float Alpha = 1f;
        public float Cutoff = -1f;
        public string? TexturePath;
    }

    public static ObjMesh Load(GL gl, string objPath)
    {
        var mesh = new ObjMesh(Path.GetFileNameWithoutExtension(objPath));
        var dir = Path.GetDirectoryName(objPath)!;
        var materials = LoadMaterials(objPath, dir);
        var textures = new Dictionary<string, Texture>(StringComparer.OrdinalIgnoreCase);

        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var texCoords = new List<Vector2>();
        string currentMaterial = string.Empty;
        string objectName = "";

        // 每个子网格独立维护顶点去重表 (位置, 法线, UV)
        Dictionary<(int, int, int), uint>? vertexMap = null;
        List<float>? vertices = null;
        List<uint>? indices = null;
        string primitiveMaterial = string.Empty;
        string primitiveName = string.Empty;

        Texture? GetTexture(string path)
        {
            if (!textures.TryGetValue(path, out var tex))
            {
                tex = Texture.Load(gl, path);
                textures[path] = tex;
            }
            return tex;
        }

        void Flush()
        {
            if (vertices is null || indices is null || indices.Count == 0)
                return;

            Material? mat = null;
            materials.TryGetValue(primitiveMaterial, out mat);
            var prim = new Primitive
            {
                IndexCount = (uint)indices.Count,
                Diffuse = mat?.Diffuse ?? Vector3.One,
                Alpha = mat?.Alpha ?? 1f,
                Cutoff = mat?.Cutoff ?? -1f,
            };
            if (mat?.TexturePath is not null)
                prim.Texture = GetTexture(mat.TexturePath);

            prim.Vao = gl.GenVertexArray();
            prim.Vbo = gl.GenBuffer();
            prim.Ebo = gl.GenBuffer();

            gl.BindVertexArray(prim.Vao);

            gl.BindBuffer(BufferTargetARB.ArrayBuffer, prim.Vbo);
            gl.BufferData<float>(BufferTargetARB.ArrayBuffer, vertices.ToArray(), BufferUsageARB.StaticDraw);
            // 顶点布局：position(3) + normal(3) + uv(2) = 8 float
            const int stride = 8 * sizeof(float);
            gl.EnableVertexAttribArray(0);
            gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, stride, 0);
            gl.EnableVertexAttribArray(1);
            gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, stride, 3 * sizeof(float));
            gl.EnableVertexAttribArray(2);
            gl.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, stride, 6 * sizeof(float));

            gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, prim.Ebo);
            gl.BufferData<uint>(BufferTargetARB.ElementArrayBuffer, indices.ToArray(), BufferUsageARB.StaticDraw);

            gl.BindVertexArray(0);
            mesh.Primitives.Add(prim);
        }

        void ResetPrimitive(string material, string name)
        {
            Flush();
            vertices = new List<float>();
            indices = new List<uint>();
            vertexMap = new Dictionary<(int, int, int), uint>();
            primitiveMaterial = material;
            primitiveName = name;
        }

        foreach (var raw in File.ReadLines(objPath))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#')
                continue;

            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            switch (parts[0])
            {
                case "o":
                case "g":
                    objectName = parts.Length > 1 ? parts[1] : "";
                    ResetPrimitive(currentMaterial, objectName);
                    break;

                case "usemtl":
                    currentMaterial = parts.Length > 1 ? parts[1] : "";
                    if (currentMaterial != primitiveMaterial)
                        ResetPrimitive(currentMaterial, objectName);
                    break;

                case "v":
                    positions.Add(new Vector3(F(parts[1]), F(parts[2]), F(parts[3])));
                    break;

                case "vn":
                    normals.Add(new Vector3(F(parts[1]), F(parts[2]), F(parts[3])));
                    break;

                case "vt":
                    texCoords.Add(new Vector2(F(parts[1]), F(parts.Length > 2 ? parts[2] : "0")));
                    break;

                case "f":
                    if (vertices is null || indices is null || vertexMap is null)
                        break;

                    var faceIndices = new uint[parts.Length - 1];
                    for (var i = 1; i < parts.Length; i++)
                    {
                        var comps = parts[i].Split('/');
                        var vi = comps[0].Length > 0 ? int.Parse(comps[0], CultureInfo.InvariantCulture) - 1 : -1;
                        var ti = comps.Length > 1 && comps[1].Length > 0 ? int.Parse(comps[1], CultureInfo.InvariantCulture) - 1 : -1;
                        var ni = comps.Length > 2 && comps[2].Length > 0 ? int.Parse(comps[2], CultureInfo.InvariantCulture) - 1 : -1;
                        var key = (vi, ti, ni);
                        if (vertexMap.TryGetValue(key, out var idx))
                        {
                            faceIndices[i - 1] = idx;
                            continue;
                        }

                        idx = (uint)(vertices.Count / 8);
                        var p = vi >= 0 && vi < positions.Count ? positions[vi] : Vector3.Zero;
                        var n = ni >= 0 && ni < normals.Count ? normals[ni] : Vector3.UnitY;
                        var uv = ti >= 0 && ti < texCoords.Count ? texCoords[ti] : Vector2.Zero;
                        vertices.Add(p.X); vertices.Add(p.Y); vertices.Add(p.Z);
                        vertices.Add(n.X); vertices.Add(n.Y); vertices.Add(n.Z);
                        vertices.Add(uv.X); vertices.Add(uv.Y);
                        faceIndices[i - 1] = idx;
                        vertexMap[key] = idx;
                    }

                    for (var i = 2; i < faceIndices.Length; i++)
                    {
                        indices.Add(faceIndices[0]);
                        indices.Add(faceIndices[i - 1]);
                        indices.Add(faceIndices[i]);
                    }
                    break;
            }
        }

        Flush();
        return mesh;
    }

    private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    private static Dictionary<string, Material> LoadMaterials(string objPath, string dir)
    {
        var result = new Dictionary<string, Material>(StringComparer.Ordinal);
        var mtlName = "mtllib";
        foreach (var line in File.ReadLines(objPath))
        {
            if (line.StartsWith("mtllib ", StringComparison.Ordinal))
            {
                mtlName = line[7..].Trim();
                break;
            }
        }

        // OBJ 里的 mtllib 名字与本地文件可能不同（如 SampleScene_Room.mtl -> Room.mtl），
        // 直接取同目录下的 .mtl 文件即可。
        var candidates = Directory.GetFiles(dir, "*.mtl");
        if (candidates.Length == 0)
            return result;

        var mtlPath = candidates.FirstOrDefault(p =>
                          string.Equals(Path.GetFileName(p), mtlName, StringComparison.OrdinalIgnoreCase))
                      ?? candidates[0];

        Material? current = null;
        foreach (var raw in File.ReadLines(mtlPath))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line[0] == '#')
                continue;
            // map_Kd 后可能跟 -s/-o 等选项，取最后一个非选项 token 作为路径
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            switch (parts[0])
            {
                case "newmtl":
                    current = new Material();
                    result[parts[1]] = current;
                    break;
                case "Kd" when current is not null && parts.Length >= 4:
                    current.Diffuse = new Vector3(F(parts[1]), F(parts[2]), F(parts[3]));
                    break;
                case "d" when current is not null && parts.Length >= 2:
                    current.Alpha = F(parts[1]);
                    break;
                case "Tr" when current is not null && parts.Length >= 2:
                    current.Alpha = 1f - F(parts[1]);
                    break;
                case "cutoff" when current is not null && parts.Length >= 2:
                    current.Cutoff = F(parts[1]);
                    break;
                case "map_Kd" when current is not null && parts.Length >= 2:
                    var rel = parts[^1];
                    var full = Path.GetFullPath(Path.Combine(dir, rel));
                    if (File.Exists(full))
                        current.TexturePath = full;
                    else
                        Console.WriteLine($"Warning: texture not found: {full}");
                    break;
            }
        }
        return result;
    }

    public unsafe void Draw(GL gl)
    {
        foreach (var prim in Primitives)
        {
            gl.BindVertexArray(prim.Vao);
            gl.DrawElements(PrimitiveType.Triangles, prim.IndexCount, DrawElementsType.UnsignedInt, (void*)0);
        }
    }

    public void Dispose(GL gl)
    {
        foreach (var prim in Primitives)
        {
            gl.DeleteBuffer(prim.Ebo);
            gl.DeleteBuffer(prim.Vbo);
            gl.DeleteVertexArray(prim.Vao);
            prim.Dispose();
        }
        Primitives.Clear();
    }
}

/// <summary>一个从图片文件加载的 2D 纹理。</summary>
internal sealed class Texture : IDisposable
{
    public readonly uint Handle;

    private Texture(uint handle) => Handle = handle;

    public static unsafe Texture Load(GL gl, string path)
    {
        using var bitmap = new Bitmap(path);
        var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try
        {
            var handle = gl.GenTexture();
            gl.BindTexture(TextureTarget.Texture2D, handle);
            gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba,
                (uint)bitmap.Width, (uint)bitmap.Height, 0, Silk.NET.OpenGL.PixelFormat.Bgra, PixelType.UnsignedByte, data.Scan0.ToPointer());
            var wrapRepeat = (int)TextureWrapMode.Repeat;
            var filterLinear = (int)TextureMinFilter.Linear;
            gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, in wrapRepeat);
            gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, in wrapRepeat);
            gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, in filterLinear);
            gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, in filterLinear);
            gl.BindTexture(TextureTarget.Texture2D, 0);
            return new Texture(handle);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }

    public void Dispose()
    {
        // GPU 资源由进程退出时统一回收
    }
}
