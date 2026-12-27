#version 330 core
in vec2 vNdc;
out vec4 outColor;

uniform mat4 uInvViewProjection;
uniform samplerCube uSkybox;
uniform float uExposure;

// Unity Skybox/Cubemap: 屏幕像素反投影得到世界方向，直接采样 cubemap * _Exposure。
// 六面 PNG 已按 Unity sRGBTexture 导入语义编码，此处直通输出，不经过主 shader 的 tonemap。
void main()
{
    vec4 nearP = uInvViewProjection * vec4(vNdc, -1.0, 1.0);
    vec4 farP  = uInvViewProjection * vec4(vNdc,  1.0, 1.0);
    vec3 dir = normalize(farP.xyz / farP.w - nearP.xyz / nearP.w);
    outColor = vec4(texture(uSkybox, dir).rgb * uExposure, 1.0);
}
