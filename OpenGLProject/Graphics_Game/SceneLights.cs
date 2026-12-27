using System.Numerics;

namespace Refraction.OpenGL;

/// <summary>Unity SampleScene 灯光数据。所有数值集中声明为 const，使用时不写字面量。</summary>
internal static class SceneLights
{
    public enum LightKind { Point, Spot, Directional }

    public readonly record struct LightData(
        LightKind Kind, Vector3 Position, Vector3 Direction, Vector3 Color,
        float Intensity, float Range, float OuterAngleDegrees, float InnerAngleDegrees);

    // Unity RenderSettings 环境光（AmbientMode = Skybox，取 Sky 色 * intensity）
    public const float AmbientSkyR = 0.212f;
    public const float AmbientSkyG = 0.227f;
    public const float AmbientSkyB = 0.259f;
    public const float AmbientIntensity = 0.1f;

    // Unity shadowCast_URP.shader: Cull Off + UniversalFragmentPBR，不按 gl_FrontFacing 翻转
    // 背面法线；背面背对幕后灯，NdotL=0，仅剩 Flat ambient SH 与 dielectric F0=0.04 的
    // 环境探针镜面反射。两者都与位置、灯距无关，所以移动皮影始终是同一淡淡的灰白色。
    // 等效 Unity Level_1 Flat ambient（m_AmbientSkyColor 0.212/0.227/0.259, intensity 1）
    // 在背面法线上的 SH 漫反射辐照度，以及 dielectric F0 环境探针反射。
    public const float PaperBackDiffuseR = 0.35f;
    public const float PaperBackDiffuseG = 0.38f;
    public const float PaperBackDiffuseB = 0.40f;
    public const float PaperBackEnvR = 0.180f;
    public const float PaperBackEnvG = 0.185f;
    public const float PaperBackEnvB = 0.180f;

    // 光照模型固定参数
    public const float DegreesToRadians = 0.017453292519943295f;
    public const float Half = 0.5f;
    public const float One = 1f;
    // URP RealtimeLights.hlsl 用 HALF_MIN 作为距离平方下限，避免 1/d^2 除零。
    public const float LightDistanceEpsilon = 0.0001f;

    // 幕后聚光灯阴影贴图（从灯视角渲染深度，皮影遮挡光线在幕布上产生黑色实影）
    public const int ShadowMapSize = 2048;
    public const float ShadowNearPlane = 2.0f;
    public const float ShadowFarPlane = BackRange; // 与幕后灯射程一致
    public const float ShadowDepthBias = 0.0002f;
    public const float ShadowNormalBias = 0.0006f;
    public const float ShadowPolygonOffsetFactor = 1.0f;
    public const float ShadowPolygonOffsetUnits = 2.0f;
    public const float ShadowPcfTexelStep = 1.0f;

    // URP UniversalRenderPipelineCore.cs GetPunctualLightDistanceAttenuation
    public const float FadeStartRatio = 0.8f;
    public const float MinRangeSquared = 0.0001f;

    // Unity ShaderLibrary/Color.hlsl NeutralTonemap (Hable/Hejl/Frostbite)
    public const float ToneA = 0.2f;
    public const float ToneB = 0.29f;
    public const float ToneC = 0.24f;
    public const float ToneD = 0.272f;
    public const float ToneE = 0.02f;
    public const float ToneF = 0.3f;
    public const float ToneWhiteLevel = 5.3f;
    public const float ToneWhiteClip = 1.0f;

    // sRGB <-> Linear 转换（Unity 项目 m_ActiveColorSpace = 1，即 Linear）
    public const float SrgbLinearThreshold = 0.0031308f;
    public const float SrgbLinearScale = 12.92f;
    public const float SrgbLinearPow = 0.4166666666666667f; // 1 / 2.4
    public const float SrgbOffset = 0.055f;
    public const float SrgbToLinearThreshold = 0.04045f;
    public const float SrgbToLinearScale = 0.07739938080495357f; // 1 / 12.92
    public const float SrgbToLinearPow = 2.4f;

    // ===== 方向光 Directional Light =====
    public const float DirectionalPositionX = 0.0f;
    public const float DirectionalPositionY = 3.0f;
    public const float DirectionalPositionZ = 0.0f;
    public const float DirectionalDirectionX = -0.32139377f;
    public const float DirectionalDirectionY = -0.7660444f;
    public const float DirectionalDirectionZ = 0.55667046f;
    public const float DirectionalColorX = 1.0f;
    public const float DirectionalColorY = 1.0f;
    public const float DirectionalColorZ = 1.0f;
    public const float DirectionalIntensity = 0f;

    // ===== 幕前灯 Point Light (4) =====
    public const float FrontPositionX = -1.2200003f;
    public const float FrontPositionY = 5.93f;
    public const float FrontPositionZ = 8.1800003f;
    public const float FrontColorX = 0.59119487f;
    public const float FrontColorY = 0.42892274f;
    public const float FrontColorZ = 0.37367973f;
    public const float FrontIntensity = 60.0f;
    public const float FrontRange = 47.706524f;

    // ===== 幕后灯 Point Light（SampleScene 根节点下）=====
    public const float BackPositionX = -1.9899998f;
    public const float BackPositionY = 5.0789995f;
    public const float BackPositionZ = -3.581f;
    public const float BackDirectionX = 0.0f;
    public const float BackDirectionY = 0.0f;
    public const float BackDirectionZ = 1.0f;
    public const float BackColorX = 0.93710685f;
    public const float BackColorY = 0.9096195f;
    public const float BackColorZ = 0.8339661f;
    public const float BackIntensity = 650.0f;
    public const float BackRange = 10.911592f;
    public const float BackOuterAngleDegrees = 65.78165f;
    public const float BackInnerAngleDegrees = 21.80208f;

    // ===== 装饰灯列表：room 下除 Point Light (4) 外的全部灯 =====
    public const int DecorLightCount = 11;
    // Point Light (1)
    public const float Decor01PositionX = -2.79f;
    public const float Decor01PositionY = 16.790001f;
    public const float Decor01PositionZ = 6.83f;
    public const float Decor01DirectionX = 0.0f;
    public const float Decor01DirectionY = -0.99827074f;
    public const float Decor01DirectionZ = 0.05878399f;
    public const float Decor01ColorX = 0.91823894f;
    public const float Decor01ColorY = 0.8477883f;
    public const float Decor01ColorZ = 0.7536489f;
    public const float Decor01Intensity = 151.3304f;
    public const float Decor01Range = 24.455544f;
    public const float Decor01OuterAngleDegrees = 136.32343f;
    public const float Decor01InnerAngleDegrees = 21.80208f;

    // Point Light (5)
    public const float Decor02PositionX = -11.9900007f;
    public const float Decor02PositionY = 9.08f;
    public const float Decor02PositionZ = 5.1599998f;
    public const float Decor02DirectionX = 0.10494198f;
    public const float Decor02DirectionY = -0.99447833f;
    public const float Decor02DirectionZ = 0.00000002f;
    public const float Decor02ColorX = 0.8867924f;
    public const float Decor02ColorY = 0.7264673f;
    public const float Decor02ColorZ = 0.42666417f;
    public const float Decor02Intensity = 275.2772f;
    public const float Decor02Range = 10.150232f;
    public const float Decor02OuterAngleDegrees = 27.483421f;
    public const float Decor02InnerAngleDegrees = 21.80208f;

    // Point Light (6)
    public const float Decor03PositionX = -10.2299997f;
    public const float Decor03PositionY = 8.92f;
    public const float Decor03PositionZ = 9.66f;
    public const float Decor03DirectionX = 0.10494198f;
    public const float Decor03DirectionY = -0.99447833f;
    public const float Decor03DirectionZ = 0.00000002f;
    public const float Decor03ColorX = 0.8867924f;
    public const float Decor03ColorY = 0.7264673f;
    public const float Decor03ColorZ = 0.42666417f;
    public const float Decor03Intensity = 200.3326f;
    public const float Decor03Range = 10.150232f;
    public const float Decor03OuterAngleDegrees = 27.483421f;
    public const float Decor03InnerAngleDegrees = 21.80208f;

    // Point Light (7)
    public const float Decor04PositionX = 7.5999999f;
    public const float Decor04PositionY = 9.210001f;
    public const float Decor04PositionZ = 14.2299995f;
    public const float Decor04DirectionX = 0.10494198f;
    public const float Decor04DirectionY = -0.99447833f;
    public const float Decor04DirectionZ = 0.00000002f;
    public const float Decor04ColorX = 0.8867924f;
    public const float Decor04ColorY = 0.7264673f;
    public const float Decor04ColorZ = 0.42666417f;
    public const float Decor04Intensity = 200.3326f;
    public const float Decor04Range = 10.150232f;
    public const float Decor04OuterAngleDegrees = 68.95901f;
    public const float Decor04InnerAngleDegrees = 21.80208f;

    // Point Light (8)
    public const float Decor05PositionX = -11.6400007f;
    public const float Decor05PositionY = 9.08f;
    public const float Decor05PositionZ = 13.47f;
    public const float Decor05DirectionX = 0.10494198f;
    public const float Decor05DirectionY = -0.99447833f;
    public const float Decor05DirectionZ = 0.00000002f;
    public const float Decor05ColorX = 0.8867924f;
    public const float Decor05ColorY = 0.7264673f;
    public const float Decor05ColorZ = 0.42666417f;
    public const float Decor05Intensity = 275.2772f;
    public const float Decor05Range = 10.150232f;
    public const float Decor05OuterAngleDegrees = 27.483421f;
    public const float Decor05InnerAngleDegrees = 21.80208f;

    // Point Light (9)
    public const float Decor06PositionX = 8.1700001f;
    public const float Decor06PositionY = 9.08f;
    public const float Decor06PositionZ = 7.1799998f;
    public const float Decor06DirectionX = 0.10494198f;
    public const float Decor06DirectionY = -0.99447833f;
    public const float Decor06DirectionZ = 0.00000002f;
    public const float Decor06ColorX = 0.8867924f;
    public const float Decor06ColorY = 0.7264673f;
    public const float Decor06ColorZ = 0.42666417f;
    public const float Decor06Intensity = 275.2772f;
    public const float Decor06Range = 10.150232f;
    public const float Decor06OuterAngleDegrees = 68.95901f;
    public const float Decor06InnerAngleDegrees = 21.80208f;

    // Point Light (10)
    public const float Decor07PositionX = 8.1700001f;
    public const float Decor07PositionY = 9.08f;
    public const float Decor07PositionZ = 3.18f;
    public const float Decor07DirectionX = 0.10494198f;
    public const float Decor07DirectionY = -0.99447833f;
    public const float Decor07DirectionZ = 0.00000002f;
    public const float Decor07ColorX = 0.8867924f;
    public const float Decor07ColorY = 0.7264673f;
    public const float Decor07ColorZ = 0.42666417f;
    public const float Decor07Intensity = 275.2772f;
    public const float Decor07Range = 10.150232f;
    public const float Decor07OuterAngleDegrees = 68.95901f;
    public const float Decor07InnerAngleDegrees = 21.80208f;

    // Point Light (11)
    public const float Decor08PositionX = 6.3000002f;
    public const float Decor08PositionY = 8.92f;
    public const float Decor08PositionZ = 10.84f;
    public const float Decor08DirectionX = 0.10494198f;
    public const float Decor08DirectionY = -0.99447833f;
    public const float Decor08DirectionZ = 0.00000002f;
    public const float Decor08ColorX = 0.8867924f;
    public const float Decor08ColorY = 0.7264673f;
    public const float Decor08ColorZ = 0.42666417f;
    public const float Decor08Intensity = 200.3326f;
    public const float Decor08Range = 10.150232f;
    public const float Decor08OuterAngleDegrees = 68.95901f;
    public const float Decor08InnerAngleDegrees = 21.80208f;

    // Point Light (12)
    public const float Decor09PositionX = -11.1599997f;
    public const float Decor09PositionY = 9.08f;
    public const float Decor09PositionZ = -0.07f;
    public const float Decor09DirectionX = 0.10494198f;
    public const float Decor09DirectionY = -0.99447833f;
    public const float Decor09DirectionZ = 0.00000002f;
    public const float Decor09ColorX = 0.8867924f;
    public const float Decor09ColorY = 0.7264673f;
    public const float Decor09ColorZ = 0.42666417f;
    public const float Decor09Intensity = 275.2772f;
    public const float Decor09Range = 10.150232f;
    public const float Decor09OuterAngleDegrees = 27.483421f;
    public const float Decor09InnerAngleDegrees = 21.80208f;

    // Point Light (13)
    public const float Decor10PositionX = -1.8899997f;
    public const float Decor10PositionY = 10.416999f;
    public const float Decor10PositionZ = -0.07f;
    public const float Decor10DirectionX = 0.10494198f;
    public const float Decor10DirectionY = -0.99447833f;
    public const float Decor10DirectionZ = 0.00000002f;
    public const float Decor10ColorX = 0.8867924f;
    public const float Decor10ColorY = 0.7264673f;
    public const float Decor10ColorZ = 0.42666417f;
    public const float Decor10Intensity = 275.2772f;
    public const float Decor10Range = 13.646958f;
    public const float Decor10OuterAngleDegrees = 80.34138f;
    public const float Decor10InnerAngleDegrees = 21.80208f;

    // Point Light (14)
    public const float Decor11PositionX = 8.2002083f;
    public const float Decor11PositionY = 8.808593f;
    public const float Decor11PositionZ = -1.368637f;
    public const float Decor11DirectionX = 0.10494198f;
    public const float Decor11DirectionY = -0.99447833f;
    public const float Decor11DirectionZ = 0.00000002f;
    public const float Decor11ColorX = 0.8867924f;
    public const float Decor11ColorY = 0.7264673f;
    public const float Decor11ColorZ = 0.42666417f;
    public const float Decor11Intensity = 275.2772f;
    public const float Decor11Range = 10.150232f;
    public const float Decor11OuterAngleDegrees = 68.95901f;
    public const float Decor11InnerAngleDegrees = 21.80208f;

    public static readonly LightData Directional = new(
        LightKind.Directional,
        new Vector3(DirectionalPositionX, DirectionalPositionY, DirectionalPositionZ),
        new Vector3(DirectionalDirectionX, DirectionalDirectionY, DirectionalDirectionZ),
        new Vector3(DirectionalColorX, DirectionalColorY, DirectionalColorZ),
        DirectionalIntensity, 0f, 0f, 0f);

    public static readonly LightData Front = new(
        LightKind.Point,
        new Vector3(FrontPositionX, FrontPositionY, FrontPositionZ),
        Vector3.Zero,
        new Vector3(FrontColorX, FrontColorY, FrontColorZ),
        FrontIntensity, FrontRange, 0f, 0f);

    public static readonly LightData Back = new(
        LightKind.Spot,
        new Vector3(BackPositionX, BackPositionY, BackPositionZ),
        new Vector3(BackDirectionX, BackDirectionY, BackDirectionZ),
        new Vector3(BackColorX, BackColorY, BackColorZ),
        BackIntensity, BackRange, BackOuterAngleDegrees, BackInnerAngleDegrees);

    public static readonly LightData[] DecorLights =
    [
        new(LightKind.Spot,
            new Vector3(Decor01PositionX, Decor01PositionY, Decor01PositionZ),
            new Vector3(Decor01DirectionX, Decor01DirectionY, Decor01DirectionZ),
            new Vector3(Decor01ColorX, Decor01ColorY, Decor01ColorZ),
            Decor01Intensity, Decor01Range, Decor01OuterAngleDegrees, Decor01InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor02PositionX, Decor02PositionY, Decor02PositionZ),
            new Vector3(Decor02DirectionX, Decor02DirectionY, Decor02DirectionZ),
            new Vector3(Decor02ColorX, Decor02ColorY, Decor02ColorZ),
            Decor02Intensity, Decor02Range, Decor02OuterAngleDegrees, Decor02InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor03PositionX, Decor03PositionY, Decor03PositionZ),
            new Vector3(Decor03DirectionX, Decor03DirectionY, Decor03DirectionZ),
            new Vector3(Decor03ColorX, Decor03ColorY, Decor03ColorZ),
            Decor03Intensity, Decor03Range, Decor03OuterAngleDegrees, Decor03InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor04PositionX, Decor04PositionY, Decor04PositionZ),
            new Vector3(Decor04DirectionX, Decor04DirectionY, Decor04DirectionZ),
            new Vector3(Decor04ColorX, Decor04ColorY, Decor04ColorZ),
            Decor04Intensity, Decor04Range, Decor04OuterAngleDegrees, Decor04InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor05PositionX, Decor05PositionY, Decor05PositionZ),
            new Vector3(Decor05DirectionX, Decor05DirectionY, Decor05DirectionZ),
            new Vector3(Decor05ColorX, Decor05ColorY, Decor05ColorZ),
            Decor05Intensity, Decor05Range, Decor05OuterAngleDegrees, Decor05InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor06PositionX, Decor06PositionY, Decor06PositionZ),
            new Vector3(Decor06DirectionX, Decor06DirectionY, Decor06DirectionZ),
            new Vector3(Decor06ColorX, Decor06ColorY, Decor06ColorZ),
            Decor06Intensity, Decor06Range, Decor06OuterAngleDegrees, Decor06InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor07PositionX, Decor07PositionY, Decor07PositionZ),
            new Vector3(Decor07DirectionX, Decor07DirectionY, Decor07DirectionZ),
            new Vector3(Decor07ColorX, Decor07ColorY, Decor07ColorZ),
            Decor07Intensity, Decor07Range, Decor07OuterAngleDegrees, Decor07InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor08PositionX, Decor08PositionY, Decor08PositionZ),
            new Vector3(Decor08DirectionX, Decor08DirectionY, Decor08DirectionZ),
            new Vector3(Decor08ColorX, Decor08ColorY, Decor08ColorZ),
            Decor08Intensity, Decor08Range, Decor08OuterAngleDegrees, Decor08InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor09PositionX, Decor09PositionY, Decor09PositionZ),
            new Vector3(Decor09DirectionX, Decor09DirectionY, Decor09DirectionZ),
            new Vector3(Decor09ColorX, Decor09ColorY, Decor09ColorZ),
            Decor09Intensity, Decor09Range, Decor09OuterAngleDegrees, Decor09InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor10PositionX, Decor10PositionY, Decor10PositionZ),
            new Vector3(Decor10DirectionX, Decor10DirectionY, Decor10DirectionZ),
            new Vector3(Decor10ColorX, Decor10ColorY, Decor10ColorZ),
            Decor10Intensity, Decor10Range, Decor10OuterAngleDegrees, Decor10InnerAngleDegrees),
        new(LightKind.Spot,
            new Vector3(Decor11PositionX, Decor11PositionY, Decor11PositionZ),
            new Vector3(Decor11DirectionX, Decor11DirectionY, Decor11DirectionZ),
            new Vector3(Decor11ColorX, Decor11ColorY, Decor11ColorZ),
            Decor11Intensity, Decor11Range, Decor11OuterAngleDegrees, Decor11InnerAngleDegrees),
    ];
}
