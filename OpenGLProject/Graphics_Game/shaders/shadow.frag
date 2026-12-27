#version 330 core
uniform bool uDepthUseTexture;
uniform sampler2D uDepthTexture;
uniform float uDepthCutoff;
in vec2 vUv;
void main()
{
    if (uDepthUseTexture && uDepthCutoff >= 0.0 &&
        texture(uDepthTexture, vec2(vUv.x, 1.0 - vUv.y)).a < uDepthCutoff)
        discard;
}
