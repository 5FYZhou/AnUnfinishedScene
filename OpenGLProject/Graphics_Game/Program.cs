using System.Globalization;
using System.Numerics;
using Silk.NET.Core;
using Silk.NET.Maths;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;

namespace Refraction.OpenGL;

internal static class Program
{
    // Unity Assets/Scenes/SampleScene.unity -> Main Camera
    private static readonly Vector3 CameraPosition = new(-6.79f, 5.13f, -0.71f);
    private static readonly Quaternion CameraRotation = new(0.019683845f, 0.4162193f, -0.011506772f, 0.9089784f);
    private const float CameraFovDegrees = 60f; // Unity Camera.fieldOfView
    private const float CameraNear = 0.3f;
    private const float CameraFar = 1000f;
    private const float CameraBackgroundR = 0.19215687f;
    private const float CameraBackgroundG = 0.3019608f;
    private const float CameraBackgroundB = 0.4745098f;
    private const float CameraBackgroundA = 1f;

    private static IWindow? _window;
    private static GL? _gl;
    private static uint _program;
    private static uint _shadowProgram;
    private static uint _shadowFramebuffer;
    private static uint _shadowDepthTexture;
    private static int _uViewProjection;
    private static int _uModel;
    private static int _uCameraPosition;
    // 主着色器：幕后灯阴影采样
    private static int _uShadowLightVP;
    private static int _uShadowMap;
    private static int _uShadowDepthBias;
    private static int _uShadowNormalBias;
    private static int _uShadowTexelSize;
    // 深度着色器：幕后灯视角渲染
    private static int _uDepthLightVP;
    private static int _uDepthModel;
    private static int _uDepthUseTexture;
    private static int _uDepthTexture;
    private static int _uDepthCutoff;
    private static int _uDiffuse;
    private static int _uAlpha;
    private static int _uUseTexture;
    private static int _uTexture;
    private static int _uCutoff;
    private static int _uDoubleSided;

    private static int _uAmbientColor;
    private static int _uPaperBackEnv;
    private static int _uPaperBackDiffuse;
    private static int _uDirectionalColor;
    private static int _uDirectionalDirection;
    private static int _uFrontPosition;
    private static int _uFrontColor;
    private static int _uFrontRange;
    private static int _uBackPosition;
    private static int _uBackDirection;
    private static int _uBackColor;
    private static int _uBackRange;
    private static int _uBackSpotInvRange;
    private static int _uBackSpotOffset;

    private static readonly int[] DecorPositionLocations = new int[SceneLights.DecorLightCount];
    private static readonly int[] DecorDirectionLocations = new int[SceneLights.DecorLightCount];
    private static readonly int[] DecorColorLocations = new int[SceneLights.DecorLightCount];
    private static readonly int[] DecorRangeLocations = new int[SceneLights.DecorLightCount];
    private static readonly int[] DecorSpotInvRangeLocations = new int[SceneLights.DecorLightCount];
    private static readonly int[] DecorSpotOffsetLocations = new int[SceneLights.DecorLightCount];

    private static ObjMesh? _room;
    private static ObjMesh? _screenCloth;
    private static readonly ObjMesh?[] _paperLevels = new ObjMesh?[3];
    private static int _activeLevel = -1; // -1 = 原 SampleScene；0..2 = 三个纸片关卡

    // 各关卡 screenCamera（正交，正对纸片平面），来自对应 Level 场景
    private static readonly Vector3[] PaperCamPos =
    {
        new(-2.17f, 5.05f, 6.55f),
        new(-2.17f, 5.05f, 6.55f),
        new(-2.17f, 5.05f, 6.55f),
    };
    private static readonly Quaternion[] PaperCamRot =
    {
        new(0f, 1f, 0f, 0f),
        new(0f, 1f, 0f, 0f),
        new(0f, 1f, 0f, 0f),
    };
    private const float PaperCamOrthoSize = 2.12f;

    // 列主序矩阵，直接上传给 GLSL（uniformMatrix4fv, transpose = false）
    private static float[] _viewProjection = new float[16];
    private static float[] _shadowLightViewProjection = new float[16];
    private static readonly float[] IdentityMatrix =
    {
        1, 0, 0, 0,
        0, 1, 0, 0,
        0, 0, 1, 0,
        0, 0, 0, 1,
    };

    private static string? _capturePath;
    private static bool _captured;
    private static Skybox? _skybox;
    private static bool _useSkybox = true;

    private static void Main(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--capture") _capturePath = args[i + 1];
            if (args[i] == "--level" && int.TryParse(args[i + 1], out var lv) && lv >= 1 && lv <= 3)
                _activeLevel = lv - 1;
        }
        if (args.Contains("--no-skybox")) _useSkybox = false;

        var options = WindowOptions.Default;
        options.Size = new Vector2D<int>(1280, 720);
        options.Title = _activeLevel < 0 ? "Graphics_Game - SampleScene" : $"Graphics_Game - Paper Level {_activeLevel + 1}";
        options.API = new GraphicsAPI(ContextAPI.OpenGL, ContextProfile.Core, ContextFlags.Default, new APIVersion(3, 3));

        _window = Window.Create(options);
        _window.Load += OnLoad;
        _window.Resize += OnResize;
        _window.Render += OnRender;

        _window.Run();

        // 窗口关闭后 GL 上下文可能已失效，GPU 资源交给进程退出时回收。
        _window.Dispose();
    }

    private static void OnLoad()
    {
        _gl = _window!.CreateOpenGL();
        Console.WriteLine($"OpenGL {_gl.GetStringS(GLEnum.Version)}");

        // Unity Main Camera 的 Clear Flags / Background
        _gl.ClearColor(CameraBackgroundR, CameraBackgroundG, CameraBackgroundB, CameraBackgroundA);
        _gl.Enable(EnableCap.DepthTest);
        // Room 的法线已在 blender/SampleScene_Room.blend 中翻转为朝内，
        // 从房间内部观看时墙面为正面，因此保留背面剔除。
        _gl.Enable(EnableCap.CullFace);
        _gl.CullFace(GLEnum.Back);
        _gl.FrontFace(GLEnum.Ccw);
        _gl.Enable(EnableCap.Blend);
        _gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

        CreateShaders();
        CreateShadowMap();
        SetupCamera();
        SetupShadowLightViewProjection();
        SetupLights();

        var modelDir = FindModelDirectory();
        if (_useSkybox)
        {
            try
            {
                _skybox = Skybox.Load(_gl, Path.Combine(modelDir, "textures", "skybox"));
            }
            catch (Exception ex)
            {
                Console.WriteLine("Skybox unavailable, keep solid background: " + ex.Message);
                _useSkybox = false;
            }
        }
        _room = ObjMesh.Load(_gl, Path.Combine(modelDir, "Room.obj"));
        _screenCloth = ObjMesh.Load(_gl, Path.Combine(modelDir, "screenCloth.obj"));
        Console.WriteLine($"Loaded Room ({_room.Primitives.Count} parts) and screenCloth ({_screenCloth.Primitives.Count} parts)");

        var levelNames = new[] { "Level_1", "Level_2", "Level_3" };
        for (var i = 0; i < levelNames.Length; i++)
        {
            var path = Path.Combine(modelDir, levelNames[i] + ".obj");
            if (File.Exists(path))
            {
                _paperLevels[i] = ObjMesh.Load(_gl, path);
                Console.WriteLine($"Loaded {levelNames[i]} ({_paperLevels[i]!.Primitives.Count} parts)");
            }
        }
    }

    private static void CreateShaders()
    {
        var vertexSource = LoadShaderSource("main.vert");

        // __XXX__ 占位符由 SceneLights 常量替换，避免写死灯数/渲染参数。
        var fragmentSource = LoadShaderSource("main.frag")
            .Replace("__DECOR_COUNT__", SceneLights.DecorLightCount.ToString(CultureInfo.InvariantCulture))
            .Replace("__DEG2RAD__", ShaderFloat(SceneLights.DegreesToRadians))
            .Replace("__HALF__", ShaderFloat(SceneLights.Half))
            .Replace("__LIGHT_EPS__", ShaderFloat(SceneLights.LightDistanceEpsilon))
            .Replace("__SRGB_LIN_THRESHOLD__", ShaderFloat(SceneLights.SrgbLinearThreshold))
            .Replace("__SRGB_LIN_SCALE__", ShaderFloat(SceneLights.SrgbLinearScale))
            .Replace("__SRGB_LIN_POW__", ShaderFloat(SceneLights.SrgbLinearPow))
            .Replace("__SRGB_OFFSET__", ShaderFloat(SceneLights.SrgbOffset))
            .Replace("__SRGB_TO_LIN_THRESHOLD__", ShaderFloat(SceneLights.SrgbToLinearThreshold))
            .Replace("__SRGB_TO_LIN_SCALE__", ShaderFloat(SceneLights.SrgbToLinearScale))
            .Replace("__SRGB_TO_LIN_POW__", ShaderFloat(SceneLights.SrgbToLinearPow))
            .Replace("__TONE_A__", ShaderFloat(SceneLights.ToneA))
            .Replace("__TONE_B__", ShaderFloat(SceneLights.ToneB))
            .Replace("__TONE_C__", ShaderFloat(SceneLights.ToneC))
            .Replace("__TONE_D__", ShaderFloat(SceneLights.ToneD))
            .Replace("__TONE_E__", ShaderFloat(SceneLights.ToneE))
            .Replace("__TONE_F__", ShaderFloat(SceneLights.ToneF))
            .Replace("__TONE_WHITE_LEVEL__", ShaderFloat(SceneLights.ToneWhiteLevel))
            .Replace("__TONE_WHITE_CLIP__", ShaderFloat(SceneLights.ToneWhiteClip));

        var vertex = CompileShader(ShaderType.VertexShader, vertexSource);
        var fragment = CompileShader(ShaderType.FragmentShader, fragmentSource);
        _program = _gl!.CreateProgram();
        _gl.AttachShader(_program, vertex);
        _gl.AttachShader(_program, fragment);
        _gl.LinkProgram(_program);
        _gl.DeleteShader(vertex);
        _gl.DeleteShader(fragment);

        _gl.GetProgram(_program, ProgramPropertyARB.LinkStatus, out var status);
        if (status == 0)
            throw new InvalidOperationException("Shader link failed: " + _gl.GetProgramInfoLog(_program));

        _gl.UseProgram(_program);
        _uViewProjection = _gl.GetUniformLocation(_program, "uViewProjection");
        _uModel = _gl.GetUniformLocation(_program, "uModel");
        _uCameraPosition = _gl.GetUniformLocation(_program, "uCameraPosition");
        _uDiffuse = _gl.GetUniformLocation(_program, "uDiffuse");
        _uAlpha = _gl.GetUniformLocation(_program, "uAlpha");
        _uUseTexture = _gl.GetUniformLocation(_program, "uUseTexture");
        _uTexture = _gl.GetUniformLocation(_program, "uTexture");
        _uCutoff = _gl.GetUniformLocation(_program, "uCutoff");
        _uDoubleSided = _gl.GetUniformLocation(_program, "uDoubleSided");

        _uAmbientColor = _gl.GetUniformLocation(_program, "uAmbientColor");
        _uPaperBackEnv = _gl.GetUniformLocation(_program, "uPaperBackEnv");
        _uPaperBackDiffuse = _gl.GetUniformLocation(_program, "uPaperBackDiffuse");
        _uDirectionalColor = _gl.GetUniformLocation(_program, "uDirectionalColor");
        _uDirectionalDirection = _gl.GetUniformLocation(_program, "uDirectionalDirection");
        _uFrontPosition = _gl.GetUniformLocation(_program, "uFrontPosition");
        _uFrontColor = _gl.GetUniformLocation(_program, "uFrontColor");
        _uFrontRange = _gl.GetUniformLocation(_program, "uFrontRange");
        _uBackPosition = _gl.GetUniformLocation(_program, "uBackPosition");
        _uBackDirection = _gl.GetUniformLocation(_program, "uBackDirection");
        _uBackColor = _gl.GetUniformLocation(_program, "uBackColor");
        _uBackRange = _gl.GetUniformLocation(_program, "uBackRange");
        _uBackSpotInvRange = _gl.GetUniformLocation(_program, "uBackSpotInvRange");
        _uBackSpotOffset = _gl.GetUniformLocation(_program, "uBackSpotOffset");

        for (var i = 0; i < SceneLights.DecorLightCount; i++)
        {
            DecorPositionLocations[i] = _gl.GetUniformLocation(_program, $"uDecorPosition[{i}]");
            DecorDirectionLocations[i] = _gl.GetUniformLocation(_program, $"uDecorDirection[{i}]");
            DecorColorLocations[i] = _gl.GetUniformLocation(_program, $"uDecorColor[{i}]");
            DecorRangeLocations[i] = _gl.GetUniformLocation(_program, $"uDecorRange[{i}]");
            DecorSpotInvRangeLocations[i] = _gl.GetUniformLocation(_program, $"uDecorSpotInvRange[{i}]");
            DecorSpotOffsetLocations[i] = _gl.GetUniformLocation(_program, $"uDecorSpotOffset[{i}]");
        }

        _uShadowLightVP = _gl.GetUniformLocation(_program, "uShadowLightVP");
        _uShadowMap = _gl.GetUniformLocation(_program, "uShadowMap");
        _uShadowDepthBias = _gl.GetUniformLocation(_program, "uShadowDepthBias");
        _uShadowNormalBias = _gl.GetUniformLocation(_program, "uShadowNormalBias");
        _uShadowTexelSize = _gl.GetUniformLocation(_program, "uShadowTexelSize");

        _gl.Uniform1(_uTexture, 0); // 材质贴图：纹理单元 0
        _gl.Uniform1(_uShadowMap, 1); // 幕后灯深度图：纹理单元 1
        _gl.Uniform1(_uShadowDepthBias, SceneLights.ShadowDepthBias);
        _gl.Uniform1(_uShadowNormalBias, SceneLights.ShadowNormalBias);
        _gl.Uniform1(_uShadowTexelSize, SceneLights.ShadowPcfTexelStep / SceneLights.ShadowMapSize);
    }

    // 深度 pass：从幕后聚光灯视角写深度；alpha 裁剪纸片必须与主 pass 用同一 cutoff。
    private static unsafe void CreateShadowMap()
    {
        var depthVertexSource = LoadShaderSource("shadow.vert");

        var depthFragmentSource = LoadShaderSource("shadow.frag");

        var vertex = CompileShader(ShaderType.VertexShader, depthVertexSource);
        var fragment = CompileShader(ShaderType.FragmentShader, depthFragmentSource);
        _shadowProgram = _gl!.CreateProgram();
        _gl.AttachShader(_shadowProgram, vertex);
        _gl.AttachShader(_shadowProgram, fragment);
        _gl.LinkProgram(_shadowProgram);
        _gl.DeleteShader(vertex);
        _gl.DeleteShader(fragment);
        _gl.GetProgram(_shadowProgram, ProgramPropertyARB.LinkStatus, out var status);
        if (status == 0)
            throw new InvalidOperationException("Shadow shader link failed: " + _gl.GetProgramInfoLog(_shadowProgram));

        _uDepthLightVP = _gl.GetUniformLocation(_shadowProgram, "uDepthLightVP");
        _uDepthModel = _gl.GetUniformLocation(_shadowProgram, "uModel");
        _uDepthUseTexture = _gl.GetUniformLocation(_shadowProgram, "uDepthUseTexture");
        _uDepthTexture = _gl.GetUniformLocation(_shadowProgram, "uDepthTexture");
        _uDepthCutoff = _gl.GetUniformLocation(_shadowProgram, "uDepthCutoff");

        _gl.UseProgram(_shadowProgram);
        _gl.Uniform1(_uDepthTexture, 0);

        var size = SceneLights.ShadowMapSize;
        _shadowDepthTexture = _gl.GenTexture();
        _gl.BindTexture(TextureTarget.Texture2D, _shadowDepthTexture);
        _gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.DepthComponent24,
            (uint)size, (uint)size, 0, Silk.NET.OpenGL.PixelFormat.DepthComponent,
            PixelType.UnsignedInt, null);
        var clamp = (int)TextureWrapMode.ClampToEdge;
        var nearest = (int)TextureMinFilter.Nearest;
        _gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, in clamp);
        _gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, in clamp);
        _gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, in nearest);
        _gl.TexParameterI(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, in nearest);

        _shadowFramebuffer = _gl.GenFramebuffer();
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, _shadowFramebuffer);
        _gl.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment,
            TextureTarget.Texture2D, _shadowDepthTexture, 0);
        _gl.DrawBuffer(GLEnum.None);
        _gl.ReadBuffer(GLEnum.None);
        var fbStatus = _gl.CheckFramebufferStatus(FramebufferTarget.Framebuffer);
        if (fbStatus != GLEnum.FramebufferComplete)
            throw new InvalidOperationException("Shadow framebuffer incomplete: " + fbStatus);
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        _gl.BindTexture(TextureTarget.Texture2D, 0);
    }

    // 幕后聚光灯的阴影相机：位于灯处，沿灯照射方向，视锥覆盖整个聚光外角。
    private static void SetupShadowLightViewProjection()
    {
        var back = SceneLights.Back;
        _shadowLightViewProjection = BuildLookAtProjection(
            back.Position, back.Direction, back.OuterAngleDegrees,
            SceneLights.ShadowNearPlane, SceneLights.ShadowFarPlane);
    }

    private static float[] BuildLookAtProjection(Vector3 position, Vector3 forward, float fovDegrees,
        float near, float far)
    {
        var fwd = Vector3.Normalize(forward);
        var up = Vector3.UnitY;
        var right = Vector3.Normalize(Vector3.Cross(up, fwd));
        var camUp = Vector3.Cross(fwd, right);
        var back = -fwd;

        var view = new float[16];
        view[0] = right.X; view[1] = camUp.X; view[2] = back.X;
        view[4] = right.Y; view[5] = camUp.Y; view[6] = back.Y;
        view[8] = right.Z; view[9] = camUp.Z; view[10] = back.Z;
        view[12] = -Vector3.Dot(right, position);
        view[13] = -Vector3.Dot(camUp, position);
        view[14] = -Vector3.Dot(back, position);
        view[15] = 1f;

        // 正方形深度图，aspect = 1
        var f = 1f / MathF.Tan(fovDegrees * MathF.PI / 360f);
        var projection = new float[16];
        projection[0] = f;
        projection[5] = f;
        projection[10] = (far + near) / (near - far);
        projection[11] = -1f;
        projection[14] = 2f * far * near / (near - far);

        var vp = new float[16];
        for (var c = 0; c < 4; c++)
        for (var r = 0; r < 4; r++)
        {
            var sum = 0f;
            for (var k = 0; k < 4; k++)
                sum += projection[k * 4 + r] * view[c * 4 + k];
            vp[c * 4 + r] = sum;
        }
        return vp;
    }

    // 从嵌入资源读取独立 GLSL 文件（见 Graphics_Game.csproj 的 EmbeddedResource）。
    internal static string LoadShaderSource(string fileName)
    {
        var resourceName = "shader." + fileName;
        using var stream = typeof(Program).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Missing embedded shader resource: {resourceName}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().TrimStart('\uFEFF');
    }

    private static string ShaderFloat(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static void SetupLights()
    {
        var gl = _gl!;
        gl.UseProgram(_program);

        var ambient = new Vector3(
            SceneLights.AmbientSkyR, SceneLights.AmbientSkyG, SceneLights.AmbientSkyB)
            * SceneLights.AmbientIntensity;
        gl.Uniform3(_uAmbientColor, ambient);
        gl.Uniform3(_uPaperBackEnv, new Vector3(
            SceneLights.PaperBackEnvR, SceneLights.PaperBackEnvG, SceneLights.PaperBackEnvB));
        gl.Uniform3(_uPaperBackDiffuse, new Vector3(
            SceneLights.PaperBackDiffuseR, SceneLights.PaperBackDiffuseG, SceneLights.PaperBackDiffuseB));

        // m_LightUnit = 1 (Candela)：强度已是最终辐射强度，不再除以 4π 或施加额外增益。
        var directional = SceneLights.Directional;
        gl.Uniform3(_uDirectionalColor, directional.Color * directional.Intensity);
        gl.Uniform3(_uDirectionalDirection, directional.Direction);

        var front = SceneLights.Front;
        gl.Uniform3(_uFrontPosition, front.Position);
        gl.Uniform3(_uFrontColor, front.Color * front.Intensity);
        gl.Uniform1(_uFrontRange, front.Range);

        var back = SceneLights.Back;
        var (backInvRange, backOffset) = SpotAngles(back);
        gl.Uniform3(_uBackPosition, back.Position);
        gl.Uniform3(_uBackDirection, back.Direction);
        gl.Uniform3(_uBackColor, back.Color * back.Intensity);
        gl.Uniform1(_uBackRange, back.Range);
        gl.Uniform1(_uBackSpotInvRange, backInvRange);
        gl.Uniform1(_uBackSpotOffset, backOffset);

        for (var i = 0; i < SceneLights.DecorLights.Length; i++)
        {
            var light = SceneLights.DecorLights[i];
            var (invRange, offset) = SpotAngles(light);
            gl.Uniform3(DecorPositionLocations[i], light.Position);
            gl.Uniform3(DecorDirectionLocations[i], light.Direction);
            gl.Uniform3(DecorColorLocations[i], light.Color * light.Intensity);
            gl.Uniform1(DecorRangeLocations[i], light.Range);
            gl.Uniform1(DecorSpotInvRangeLocations[i], invRange);
            gl.Uniform1(DecorSpotOffsetLocations[i], offset);
        }
    }

    // URP AngleAttenuation: saturate(dot * invRange + offset)^2
    private static (float InvRange, float Offset) SpotAngles(SceneLights.LightData light)
    {
        var cosOuter = MathF.Cos(light.OuterAngleDegrees * SceneLights.DegreesToRadians * SceneLights.Half);
        var cosInner = MathF.Cos(light.InnerAngleDegrees * SceneLights.DegreesToRadians * SceneLights.Half);
        var invRange = SceneLights.One / (cosInner - cosOuter);
        var offset = -cosOuter * invRange;
        return (invRange, offset);
    }

    internal static uint CompileShader(ShaderType type, string source)
    {
        var gl = _gl!;
        var shader = gl.CreateShader(type);
        gl.ShaderSource(shader, source);
        gl.CompileShader(shader);
        gl.GetShader(shader, ShaderParameterName.CompileStatus, out var status);
        if (status == 0)
            throw new InvalidOperationException($"Shader compile failed ({type}): " + gl.GetShaderInfoLog(shader));
        return shader;
    }

    private static void SetupCamera()
    {
        if (_activeLevel < 0)
        {
            _viewProjection = BuildViewProjection(CameraPosition, CameraRotation, CameraFovDegrees,
                CameraNear, CameraFar, 0f);
        }
        else
        {
            _viewProjection = BuildViewProjection(PaperCamPos[_activeLevel], PaperCamRot[_activeLevel],
                60f, 0.3f, 1000f, PaperCamOrthoSize);
        }
    }

    private static float[] BuildViewProjection(Vector3 position, Quaternion rotation, float fovDegrees,
        float near, float far, float orthoSize)
    {
        var forward = Vector3.Transform(new Vector3(0f, 0f, 1f), rotation);
        var up = Vector3.Transform(Vector3.UnitY, rotation);
        // Unity 相机 local +X 就是屏幕右方向，直接由旋转变换得到，
        // 避免用 cross 在相机朝 -Z 时（如 screenCamera）把左右翻转。
        var right = Vector3.Transform(Vector3.UnitX, rotation);
        var back = -forward;

        var view = new float[16];
        view[0] = right.X; view[1] = up.X; view[2] = back.X;
        view[4] = right.Y; view[5] = up.Y; view[6] = back.Y;
        view[8] = right.Z; view[9] = up.Z; view[10] = back.Z;
        view[12] = -Vector3.Dot(right, position);
        view[13] = -Vector3.Dot(up, position);
        view[14] = -Vector3.Dot(back, position);
        view[15] = 1f;

        var aspect = (float)_window!.Size.X / _window.Size.Y;
        var projection = new float[16];
        if (orthoSize > 0f)
        {
            // 正交投影：screenCamera 用 orthographicSize 作为半高。
            var halfH = orthoSize;
            var halfW = orthoSize * aspect;
            projection[0] = 1f / halfW;
            projection[5] = 1f / halfH;
            projection[10] = -2f / (far - near);
            projection[11] = 0f;
            projection[14] = -(far + near) / (far - near);
            projection[15] = 1f;
        }
        else
        {
            var f = 1f / MathF.Tan(fovDegrees * MathF.PI / 360f);
            projection[0] = f / aspect;
            projection[5] = f;
            projection[10] = (far + near) / (near - far);
            projection[11] = -1f;
            projection[14] = 2f * far * near / (near - far);
        }

        var vp = new float[16];
        for (var c = 0; c < 4; c++)
        for (var r = 0; r < 4; r++)
        {
            var sum = 0f;
            for (var k = 0; k < 4; k++)
                sum += projection[k * 4 + r] * view[c * 4 + k];
            vp[c * 4 + r] = sum;
        }
        return vp;
    }

    private static void OnResize(Vector2D<int> size) => SetupCamera();

    private static void OnRender(double deltaTime)
    {
        var gl = _gl!;
        RenderShadowMap(gl);

        gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        gl.Viewport(0, 0, (uint)_window!.Size.X, (uint)_window.Size.Y);
        gl.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        // Unity Level_1/2/3 的 mainCam 使用 UnearthlyRed 天空盒；正交 screenCamera 为纯色背景。
        if (_activeLevel < 0 && _skybox is not null)
            _skybox.Draw(InvertMatrix4(_viewProjection));
        gl.UseProgram(_program);
        SetMatrix(_uViewProjection, _viewProjection);
        SetMatrix(_uModel, IdentityMatrix);
        gl.Uniform3(_uCameraPosition, _activeLevel < 0 ? CameraPosition : PaperCamPos[_activeLevel]);
        SetMatrix(_uShadowLightVP, _shadowLightViewProjection);
        gl.ActiveTexture(TextureUnit.Texture1);
        gl.BindTexture(TextureTarget.Texture2D, _shadowDepthTexture);
        gl.ActiveTexture(TextureUnit.Texture0);

        // 所有 OBJ 的顶点都已经烘焙了 Unity 场景中的世界坐标，模型矩阵都是单位矩阵。
        if (_activeLevel < 0)
        {
            DrawMesh(gl, _room, false);
            DrawMesh(gl, _screenCloth, false);
            // 第一关皮影摆进 SampleScene 舞台（幕后灯与幕布之间，与 Unity Level_1 一致）。
            DrawMesh(gl, _paperLevels[0], true);
        }
        else
        {
            var level = _paperLevels[_activeLevel];
            if (level is not null)
                DrawMesh(gl, level, true);
        }

        if (_capturePath is not null && !_captured)
        {
            _captured = true;
            Capture(gl, _capturePath);
            _window!.Close();
        }
    }

    // 幕后聚光灯深度 pass：纸片与房间遮挡光线，幕布自身不参与以免自阴影。
    private static unsafe void RenderShadowMap(GL gl)
    {
        var size = (uint)SceneLights.ShadowMapSize;
        gl.BindFramebuffer(FramebufferTarget.Framebuffer, _shadowFramebuffer);
        gl.Viewport(0, 0, size, size);
        gl.Clear(ClearBufferMask.DepthBufferBit);
        gl.UseProgram(_shadowProgram);
        SetMatrix(_uDepthLightVP, _shadowLightViewProjection);
        SetMatrix(_uDepthModel, IdentityMatrix);
        gl.ActiveTexture(TextureUnit.Texture0);

        gl.Disable(EnableCap.CullFace);
        gl.Enable(EnableCap.PolygonOffsetFill);
        gl.PolygonOffset(SceneLights.ShadowPolygonOffsetFactor, SceneLights.ShadowPolygonOffsetUnits);

        DrawMeshDepth(gl, _room);
        DrawMeshDepth(gl, _activeLevel < 0 ? _paperLevels[0] : _paperLevels[_activeLevel]);

        gl.Disable(EnableCap.PolygonOffsetFill);
        gl.Enable(EnableCap.CullFace);
    }

    private static unsafe void DrawMeshDepth(GL gl, ObjMesh? mesh)
    {
        if (mesh is null) return;
        foreach (var prim in mesh.Primitives)
        {
            gl.Uniform1(_uDepthUseTexture, prim.Texture is not null ? 1 : 0);
            gl.Uniform1(_uDepthCutoff, prim.Cutoff);
            if (prim.Texture is not null)
                gl.BindTexture(TextureTarget.Texture2D, prim.Texture.Handle);

            gl.BindVertexArray(prim.Vao);
            gl.DrawElements(PrimitiveType.Triangles, prim.IndexCount, DrawElementsType.UnsignedInt, (void*)0);
        }
    }

    private static unsafe void DrawMesh(GL gl, ObjMesh? mesh, bool doubleSided)
    {
        if (mesh is null) return;
        gl.ActiveTexture(TextureUnit.Texture0);
        gl.Uniform1(_uDoubleSided, doubleSided ? 1 : 0);
        foreach (var prim in mesh.Primitives)
        {
            gl.Uniform3(_uDiffuse, prim.Diffuse);
            gl.Uniform1(_uAlpha, prim.Alpha);
            gl.Uniform1(_uUseTexture, prim.Texture is not null ? 1 : 0);
            gl.Uniform1(_uCutoff, prim.Cutoff);
            if (prim.Texture is not null)
                gl.BindTexture(TextureTarget.Texture2D, prim.Texture.Handle);

            gl.BindVertexArray(prim.Vao);
            gl.DrawElements(PrimitiveType.Triangles, prim.IndexCount, DrawElementsType.UnsignedInt, (void*)0);
        }
    }

    // 列主序 4x4 逆矩阵，供天空盒按屏幕像素反投影世界方向。
    private static float[] InvertMatrix4(float[] m)
    {
        var a00 = m[0]; var a01 = m[1]; var a02 = m[2]; var a03 = m[3];
        var a10 = m[4]; var a11 = m[5]; var a12 = m[6]; var a13 = m[7];
        var a20 = m[8]; var a21 = m[9]; var a22 = m[10]; var a23 = m[11];
        var a30 = m[12]; var a31 = m[13]; var a32 = m[14]; var a33 = m[15];

        var b00 = a00 * a11 - a01 * a10;
        var b01 = a00 * a12 - a02 * a10;
        var b02 = a00 * a13 - a03 * a10;
        var b03 = a01 * a12 - a02 * a11;
        var b04 = a01 * a13 - a03 * a11;
        var b05 = a02 * a13 - a03 * a12;
        var b06 = a20 * a31 - a21 * a30;
        var b07 = a20 * a32 - a22 * a30;
        var b08 = a20 * a33 - a23 * a30;
        var b09 = a21 * a32 - a22 * a31;
        var b10 = a21 * a33 - a23 * a31;
        var b11 = a22 * a33 - a23 * a32;

        var det = b00 * b11 - b01 * b10 + b02 * b09 + b03 * b08 - b04 * b07 + b05 * b06;
        if (MathF.Abs(det) < 1e-8f) return IdentityMatrix;
        var invDet = 1f / det;

        return new float[]
        {
            (a11 * b11 - a12 * b10 + a13 * b09) * invDet,
            (a02 * b10 - a01 * b11 - a03 * b09) * invDet,
            (a31 * b05 - a32 * b04 + a33 * b03) * invDet,
            (a22 * b04 - a21 * b05 - a23 * b03) * invDet,
            (a12 * b08 - a10 * b11 - a13 * b07) * invDet,
            (a00 * b11 - a02 * b08 + a03 * b07) * invDet,
            (a32 * b02 - a30 * b05 - a33 * b01) * invDet,
            (a20 * b05 - a22 * b02 + a23 * b01) * invDet,
            (a10 * b10 - a11 * b08 + a13 * b06) * invDet,
            (a01 * b08 - a00 * b10 - a03 * b06) * invDet,
            (a30 * b04 - a31 * b02 + a33 * b00) * invDet,
            (a21 * b02 - a20 * b04 - a23 * b00) * invDet,
            (a11 * b07 - a10 * b09 - a12 * b06) * invDet,
            (a00 * b09 - a01 * b07 + a02 * b06) * invDet,
            (a31 * b01 - a30 * b03 - a32 * b00) * invDet,
            (a20 * b03 - a21 * b01 + a22 * b00) * invDet,
        };
    }

    private static unsafe void SetMatrix(int location, float[] matrix)
    {
        fixed (float* ptr = matrix)
            _gl!.UniformMatrix4(location, 1, false, ptr);
    }

    private static string FindModelDirectory()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var modelDir = Path.Combine(dir.FullName, "model");
            if (File.Exists(Path.Combine(modelDir, "Room.obj")) &&
                File.Exists(Path.Combine(modelDir, "screenCloth.obj")))
                return modelDir;
        }
        throw new DirectoryNotFoundException("Cannot locate the model directory containing Room.obj and screenCloth.obj");
    }

    private static unsafe void Capture(GL gl, string path)
    {
        var width = (uint)_window!.Size.X;
        var height = (uint)_window.Size.Y;
        var pixels = new byte[width * height * 3];
        fixed (byte* ptr = pixels)
            gl.ReadPixels(0, 0, width, height, PixelFormat.Rgb, PixelType.UnsignedByte, ptr);
        PngWriter.Write(path, (int)width, (int)height, pixels);
        Console.WriteLine("Screenshot saved to " + path);
    }
}
