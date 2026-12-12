cbuffer cbWorldTransform : register(b0)
{
    float4 Scale;
    float4 Location;
};

#define SPECTRUM_VALUE_COUNT 256

cbuffer cbSpectrum : register(b1)
{
    float4 SpectrumEvenBarColor;
    float4 SpectrumOddBarColor;
    // float[256] では各要素が16バイト境界に配置されるため、float4 に詰める
    float4 SpectrumValues[SPECTRUM_VALUE_COUNT / 4];
};

struct VS_INPUT
{
    float4 Pos : POSITION;
    float2 Tex : TEXCOORD;
};

struct PS_INPUT
{
    float4 Pos : SV_POSITION;
    float2 Tex : TEXCOORD;
};

Texture2D renderTexture : register(t0);
SamplerState samplerState : register(s0);

PS_INPUT VS(VS_INPUT input)
{
    PS_INPUT output;

    output.Pos = input.Pos * Scale + Location;
    output.Tex = input.Tex;

    return output;
}

float4 PixelImage(PS_INPUT input) : SV_TARGET
{
    float2 texDx = ddx(input.Tex) / 8.0;
    float2 texDy = ddy(input.Tex) / 8.0;
    float4 texColor = renderTexture.Sample(samplerState, input.Tex - texDx * 3 - texDy * 3)
                    + renderTexture.Sample(samplerState, input.Tex - texDx * 1 - texDy * 1)
                    + renderTexture.Sample(samplerState, input.Tex - texDx * 1 + texDy * 3)
                    + renderTexture.Sample(samplerState, input.Tex - texDx * 3 + texDy * 1)
                    + renderTexture.Sample(samplerState, input.Tex + texDx * 1 - texDy * 3)
                    + renderTexture.Sample(samplerState, input.Tex + texDx * 3 - texDy * 1)
                    + renderTexture.Sample(samplerState, input.Tex + texDx * 1 + texDy * 1)
                    + renderTexture.Sample(samplerState, input.Tex + texDx * 3 + texDy * 3);
    texColor /= 8;
    return texColor;
}

float4 PixelSpectrum(PS_INPUT input) : SV_TARGET
{
    float y = input.Tex.y;
    uint index = min((uint)(saturate(input.Tex.x) * SPECTRUM_VALUE_COUNT), SPECTRUM_VALUE_COUNT - 1);
    float value = SpectrumValues[index / 4][index % 4];
    float coverage = saturate((value - y) / abs(ddy(y)) + 0.5);

    float4 color = index % 2 == 0 ? SpectrumEvenBarColor : SpectrumOddBarColor;
    color.a *= coverage;
    return color;
}

// 横軸を対数軸とし、index 番目の値を対数軸上の [index, index + 1) の範囲に描画する。描画範囲は [1, SPECTRUM_VALUE_COUNT)
float4 PixelLogSpectrum(PS_INPUT input) : SV_TARGET
{
    float y = input.Tex.y;
    float position = exp2(saturate(input.Tex.x) * log2((float)SPECTRUM_VALUE_COUNT));
    uint index = clamp((uint)position, 1, SPECTRUM_VALUE_COUNT - 1);
    float value = SpectrumValues[index / 4][index % 4];
    float coverage = saturate((value - y) / abs(ddy(y)) + 0.5);

    float4 color = index % 2 == 0 ? SpectrumEvenBarColor : SpectrumOddBarColor;
    color.a *= coverage;
    return color;
}
