#version 330 core
// __XXX__ 占位符在运行时由 SceneLights 常量替换，避免写死灯数和渲染参数。
const int DECOR_COUNT = __DECOR_COUNT__;
const float DEG2RAD = __DEG2RAD__;
const float HALF = __HALF__;
const float LIGHT_EPS = __LIGHT_EPS__;
const float SRGB_LIN_THRESHOLD = __SRGB_LIN_THRESHOLD__;
const float SRGB_LIN_SCALE = __SRGB_LIN_SCALE__;
const float SRGB_LIN_POW = __SRGB_LIN_POW__;
const float SRGB_OFFSET = __SRGB_OFFSET__;
const float SRGB_TO_LIN_THRESHOLD = __SRGB_TO_LIN_THRESHOLD__;
const float SRGB_TO_LIN_SCALE = __SRGB_TO_LIN_SCALE__;
const float SRGB_TO_LIN_POW = __SRGB_TO_LIN_POW__;
const float TONE_A = __TONE_A__;
const float TONE_B = __TONE_B__;
const float TONE_C = __TONE_C__;
const float TONE_D = __TONE_D__;
const float TONE_E = __TONE_E__;
const float TONE_F = __TONE_F__;
const float TONE_WHITE_LEVEL = __TONE_WHITE_LEVEL__;
const float TONE_WHITE_CLIP = __TONE_WHITE_CLIP__;

uniform vec3 uCameraPosition;
uniform vec3 uDiffuse;
uniform float uAlpha;
uniform bool uUseTexture;
uniform sampler2D uTexture;
uniform float uCutoff; // >=0 时按贴图 alpha 裁剪
uniform bool uDoubleSided; // 纸片：复刻 Unity shadowCast_URP.shader 的双面光照

uniform vec3 uAmbientColor;
uniform vec3 uPaperBackEnv;
uniform vec3 uPaperBackDiffuse;
uniform vec3 uDirectionalColor;
uniform vec3 uDirectionalDirection;
uniform vec3 uFrontPosition;
uniform vec3 uFrontColor;
uniform float uFrontRange;
uniform vec3 uBackPosition;
uniform vec3 uBackDirection;
uniform vec3 uBackColor;
uniform float uBackRange;
uniform float uBackSpotInvRange;
uniform float uBackSpotOffset;

uniform mat4 uShadowLightVP;
uniform sampler2D uShadowMap;
uniform float uShadowDepthBias;
uniform float uShadowNormalBias;
uniform float uShadowTexelSize;

uniform vec3 uDecorPosition[DECOR_COUNT];
uniform vec3 uDecorDirection[DECOR_COUNT];
uniform vec3 uDecorColor[DECOR_COUNT];
uniform float uDecorRange[DECOR_COUNT];
uniform float uDecorSpotInvRange[DECOR_COUNT];
uniform float uDecorSpotOffset[DECOR_COUNT];

in vec3 vWorldPosition;
in vec3 vWorldNormal;
in vec2 vUv;
out vec4 outColor;

// 图片纹理以 sRGB 存储；Linear 空间渲染前需解码为线性值。
vec3 srgbToLinear(vec3 c)
{
    return mix(c * SRGB_TO_LIN_SCALE,
               pow((c + SRGB_OFFSET) / (1.0 + SRGB_OFFSET), vec3(SRGB_TO_LIN_POW)),
               step(vec3(SRGB_TO_LIN_THRESHOLD), c));
}

// 输出编码：线性值 -> sRGB。
vec3 linearToSrgb(vec3 c)
{
    return mix(c * SRGB_LIN_SCALE,
               (1.0 + SRGB_OFFSET) * pow(c, vec3(SRGB_LIN_POW)) - SRGB_OFFSET,
               step(vec3(SRGB_LIN_THRESHOLD), c));
}

// Unity ShaderLibrary/Color.hlsl NeutralTonemap (Hable/Hejl/Frostbite)
vec3 NeutralCurve(vec3 x)
{
    return ((x * (TONE_A * x + TONE_C * TONE_B) + TONE_D * TONE_E) /
            (x * (TONE_A * x + TONE_B) + TONE_D * TONE_F)) - TONE_E / TONE_F;
}

vec3 NeutralTonemap(vec3 x)
{
    x = max(vec3(0.0), x);
    float whiteScale = 1.0 / NeutralCurve(vec3(TONE_WHITE_LEVEL)).r;
    x = NeutralCurve(x * whiteScale) * whiteScale;
    return x / TONE_WHITE_CLIP;
}

// URP RealtimeLights.hlsl + UniversalRenderPipelineCore.cs:
// attenuation = 1/d² * saturate(1 - (d²/range²)²)²
float DistanceAttenuation(float distanceSqr, float rangeSqr)
{
    float factor = distanceSqr / rangeSqr;
    float smoothFactor = clamp(1.0 - factor * factor, 0.0, 1.0);
    smoothFactor = smoothFactor * smoothFactor;
    return smoothFactor / max(distanceSqr, LIGHT_EPS);
}

vec3 PointContribution(vec3 normal, vec3 position, vec3 lightPosition,
                       vec3 lightColor, float range)
{
    vec3 delta = lightPosition - position;
    float distanceSqr = max(dot(delta, delta), LIGHT_EPS);
    vec3 L = delta * inversesqrt(distanceSqr);
    float ndl = max(dot(normal, L), 0.0);
    float rangeSqr = range * range;
    return lightColor * ndl * DistanceAttenuation(distanceSqr, rangeSqr);
}

vec3 SpotContribution(vec3 normal, vec3 position, vec3 lightPosition,
                      vec3 lightDirection, vec3 lightColor, float range,
                      float invConeRange, float coneOffset)
{
    vec3 delta = lightPosition - position;
    float distanceSqr = max(dot(delta, delta), LIGHT_EPS);
    vec3 L = delta * inversesqrt(distanceSqr);
    float ndl = max(dot(normal, L), 0.0);
    float cone = dot(-L, normalize(lightDirection));
    float spot = clamp(cone * invConeRange + coneOffset, 0.0, 1.0);
    spot = spot * spot;
    float rangeSqr = range * range;
    return lightColor * ndl * spot * DistanceAttenuation(distanceSqr, rangeSqr);
}

// 幕后聚光灯的 shadow map 可见性：5x5 PCF + slope-scaled bias
float ShadowVisibility(vec3 normal, vec3 position, vec3 toLight)
{
    vec4 clip = uShadowLightVP * vec4(position, 1.0);
    if (clip.w <= 0.0) return 1.0;
    vec3 proj = clip.xyz / clip.w * 0.5 + 0.5;
    if (proj.x < 0.0 || proj.x > 1.0 ||
        proj.y < 0.0 || proj.y > 1.0 || proj.z > 1.0)
        return 1.0;

    float bias = uShadowDepthBias + uShadowNormalBias * (1.0 - max(dot(normal, toLight), 0.0));
    float visible = 0.0;
    for (int x = -2; x <= 2; x++)
    for (int y = -2; y <= 2; y++)
    {
        float depth = texture(uShadowMap,
            proj.xy + vec2(float(x), float(y)) * uShadowTexelSize).r;
        visible += (proj.z - bias <= depth) ? 1.0 : 0.0;
    }
    return visible / 25.0;
}

void main()
{
    // MTL 的 Kd 已是线性值；贴图需从 sRGB 解码到线性空间。
    vec3 albedo = uDiffuse;
    if (uUseTexture)
    {
        vec4 texel = texture(uTexture, vec2(vUv.x, 1.0 - vUv.y));
        if (uCutoff >= 0.0 && texel.a < uCutoff)
            discard;
        albedo *= srgbToLinear(texel.rgb);
    }

    // Unity shadowCast_URP.shader 使用 Cull Off + UniversalFragmentPBR，
    // 但 inputData.normalWS 只做 NormalizeNormalPerPixel，不按正面判定翻转法线。
    // 因此从幕后看到的皮影背面保持原始法线（背对幕后灯），直接光 NdotL=0，
    // 颜色只由与位置无关的环境项决定，移动皮影时始终是同一淡淡的灰白色。
    vec3 N = normalize(vWorldNormal);
    vec3 viewDir = normalize(uCameraPosition - vWorldPosition);
    bool paperBackFace = uDoubleSided && dot(N, viewDir) < 0.0;
    vec3 lit = uAmbientColor;
    lit += uDirectionalColor * max(dot(N, -normalize(uDirectionalDirection)), 0.0);
    lit += PointContribution(N, vWorldPosition, uFrontPosition, uFrontColor, uFrontRange);
    // 纸片是薄片，影子由幕布接收；若纸片也采样 shadow map 会产生自身厚度带来的黑块伪影。
    vec3 backDelta = uBackPosition - vWorldPosition;
    float backShadow = uDoubleSided ? 1.0 :
        ShadowVisibility(N, vWorldPosition,
                         backDelta * inversesqrt(max(dot(backDelta, backDelta), LIGHT_EPS)));
    lit += backShadow * SpotContribution(N, vWorldPosition, uBackPosition, uBackDirection,
                                         uBackColor, uBackRange, uBackSpotInvRange, uBackSpotOffset);
    for (int i = 0; i < DECOR_COUNT; i++)
    {
        lit += SpotContribution(N, vWorldPosition, uDecorPosition[i], uDecorDirection[i],
                                uDecorColor[i], uDecorRange[i],
                                uDecorSpotInvRange[i], uDecorSpotOffset[i]);
    }

    // Linear 空间光照合成 -> Neutral 色调映射 -> sRGB 输出编码。
    // 背面只保留与位置无关的环境漫反射 + URP dielectric 环境探针反射
    // （等效 SampleSH + indirectSpecular），因此移动皮影颜色恒定，呈淡灰白。
    vec3 linearColor = paperBackFace
        ? albedo * uPaperBackDiffuse + uPaperBackEnv
        : albedo * lit;
    outColor = vec4(linearToSrgb(NeutralTonemap(linearColor)), uAlpha);
}
