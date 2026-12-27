using System.Drawing;
using System.Drawing.Imaging;
using Silk.NET.OpenGL;

namespace Refraction.OpenGL;

/// <summary>
/// Unity Skybox/Cubemap（UnearthlyRed.mat + UnearthlyRed4k.hdr）复刻：
/// 六面 PNG 由 blender/build_skybox.py 从 HDR 全景图转换，按 OpenGL cubemap 朝向与
/// Unity sRGBTexture 导入语义生成；绘制时用相机逆 VP 反投影屏幕像素得到世界方向。
/// </summary>
internal sealed class Skybox
{
    private const float Exposure = 1f; // UnearthlyRed.mat _Exposure

    private static readonly string[] FaceFiles =
    {
        "UnearthlyRed_px.png",
        "UnearthlyRed_nx.png",
        "UnearthlyRed_py.png",
        "UnearthlyRed_ny.png",
        "UnearthlyRed_pz.png",
        "UnearthlyRed_nz.png",
    };

    private readonly GL _gl;
    private readonly uint _program;
    private readonly uint _texture;
    private readonly uint _vao;
    private readonly uint _vbo;
    private readonly int _uInvViewProjection;
    private readonly int _uSkybox;
    private readonly int _uExposure;

    private Skybox(GL gl, uint program, uint texture, uint vao, uint vbo)
    {
        _gl = gl;
        _program = program;
        _texture = texture;
        _vao = vao;
        _vbo = vbo;
        _uInvViewProjection = gl.GetUniformLocation(program, "uInvViewProjection");
        _uSkybox = gl.GetUniformLocation(program, "uSkybox");
        _uExposure = gl.GetUniformLocation(program, "uExposure");
    }

    public static Skybox Load(GL gl, string texturesDir)
    {
        var vert = Program.CompileShader(ShaderType.VertexShader, Program.LoadShaderSource("skybox.vert"));
        var frag = Program.CompileShader(ShaderType.FragmentShader, Program.LoadShaderSource("skybox.frag"));
        var program = gl.CreateProgram();
        gl.AttachShader(program, vert);
        gl.AttachShader(program, frag);
        gl.LinkProgram(program);
        gl.DeleteShader(vert);
        gl.DeleteShader(frag);
        gl.GetProgram(program, ProgramPropertyARB.LinkStatus, out var status);
        if (status == 0)
            throw new InvalidOperationException("Skybox shader link failed: " + gl.GetProgramInfoLog(program));

        var texture = gl.GenTexture();
        gl.BindTexture(TextureTarget.TextureCubeMap, texture);
        for (var i = 0; i < FaceFiles.Length; i++)
        {
            var path = Path.Combine(texturesDir, FaceFiles[i]);
            if (!File.Exists(path))
                throw new FileNotFoundException("Skybox face texture missing", path);
            UploadFace(gl, (TextureTarget)((int)TextureTarget.TextureCubeMapPositiveX + i), path);
        }
        var clamp = (int)TextureWrapMode.ClampToEdge;
        var filterLinear = (int)TextureMinFilter.Linear;
        gl.TexParameterI(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapS, in clamp);
        gl.TexParameterI(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapT, in clamp);
        gl.TexParameterI(TextureTarget.TextureCubeMap, TextureParameterName.TextureMinFilter, in filterLinear);
        gl.TexParameterI(TextureTarget.TextureCubeMap, TextureParameterName.TextureMagFilter, in filterLinear);
        gl.BindTexture(TextureTarget.TextureCubeMap, 0);

        // 全屏 quad（NDC），绕序逆时针与正面剔除一致
        float[] quad = { -1, -1, 1, -1, 1, 1, -1, -1, 1, 1, -1, 1 };
        var vao = gl.GenVertexArray();
        var vbo = gl.GenBuffer();
        gl.BindVertexArray(vao);
        gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);
        gl.BufferData<float>(BufferTargetARB.ArrayBuffer, quad, BufferUsageARB.StaticDraw);
        gl.EnableVertexAttribArray(0);
        gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), 0);
        gl.BindVertexArray(0);

        return new Skybox(gl, program, texture, vao, vbo);
    }

    private static unsafe void UploadFace(GL gl, TextureTarget target, string path)
    {
        using var bitmap = new Bitmap(path);
        var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try
        {
            // GDI+ 首行是图像顶行；OpenGL 纹理数据首行是底行，需逐行翻转。
            var rowBytes = bitmap.Width * 4;
            var pixels = new byte[rowBytes * bitmap.Height];
            for (var y = 0; y < bitmap.Height; y++)
            {
                var src = (byte*)data.Scan0 + (bitmap.Height - 1 - y) * data.Stride;
                var dst = y * rowBytes;
                for (var x = 0; x < rowBytes; x += 4)
                {
                    pixels[dst + x] = src[x + 2];     // R
                    pixels[dst + x + 1] = src[x + 1]; // G
                    pixels[dst + x + 2] = src[x];     // B
                    pixels[dst + x + 3] = 255;
                }
            }
            fixed (byte* p = pixels)
            {
                gl.TexImage2D(target, 0, InternalFormat.Rgba,
                    (uint)bitmap.Width, (uint)bitmap.Height, 0,
                    Silk.NET.OpenGL.PixelFormat.Rgba, PixelType.UnsignedByte, p);
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }

    public unsafe void Draw(float[] invViewProjection)
    {
        var gl = _gl;
        gl.UseProgram(_program);
        gl.Uniform1(_uSkybox, 0);
        gl.Uniform1(_uExposure, Exposure);
        fixed (float* p = invViewProjection)
            gl.UniformMatrix4(_uInvViewProjection, 1, false, p);

        gl.ActiveTexture(TextureUnit.Texture0);
        gl.BindTexture(TextureTarget.TextureCubeMap, _texture);
        gl.DepthMask(false);
        gl.BindVertexArray(_vao);
        gl.DrawArrays(PrimitiveType.Triangles, 0, 6);
        gl.BindVertexArray(0);
        gl.DepthMask(true);
    }
}
