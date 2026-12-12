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

#define MAX_POLYLINE_POINT_COUNT 16

cbuffer cbShape : register(b2)
{
    float4 ShapeColor;
    // 描画領域全体のピクセル単位のサイズ
    float2 ViewSize;
    // 描画領域全体の高さを 1 とする単位での線の太さ
    float LineThickness;
    uint PolylinePointCount;
    // float2[16] では各要素が16バイト境界に配置されるため、float4 に 2 点ずつ詰める
    float4 PolylinePoints[MAX_POLYLINE_POINT_COUNT / 2];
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

// 横軸を対数軸とし、index 番目の値を対数軸上の [index + 1, index + 2) の範囲に描画する。描画範囲は [1, SPECTRUM_VALUE_COUNT)
float4 PixelLogSpectrum(PS_INPUT input) : SV_TARGET
{
    float y = input.Tex.y;
    float position = exp2(saturate(input.Tex.x) * log2((float)SPECTRUM_VALUE_COUNT));
    // position は [1, SPECTRUM_VALUE_COUNT] の範囲にあるため、1 を引いても負にならない
    uint index = min((uint)position - 1, SPECTRUM_VALUE_COUNT - 2);
    float value = SpectrumValues[index / 4][index % 4];
    float coverage = saturate((value - y) / abs(ddy(y)) + 0.5);

    float4 color = index % 2 == 0 ? SpectrumEvenBarColor : SpectrumOddBarColor;
    color.a *= coverage;
    return color;
}

float4 PixelSolid(PS_INPUT input) : SV_TARGET
{
    return ShapeColor;
}

float2 GetPolylinePoint(uint index)
{
    float4 pair = PolylinePoints[index / 2];
    return index % 2 == 0 ? pair.xy : pair.zw;
}

// テクスチャ座標をクライアント座標として受け取り、折れ線を描画する。
// 線分ごとに描画すると半透明時に接続部が二重に塗られるため、全線分への最短距離から被覆率を求める
float4 PixelPolyline(PS_INPUT input) : SV_TARGET
{
    float2 position = input.Tex * ViewSize;
    float distance = 1e30;
    float2 start = GetPolylinePoint(0) * ViewSize;
    for (uint i = 1; i < PolylinePointCount; i++)
    {
        float2 end = GetPolylinePoint(i) * ViewSize;
        float2 segment = end - start;
        float2 relative = position - start;
        float t = saturate(dot(relative, segment) / max(dot(segment, segment), 1e-6));
        distance = min(distance, length(relative - segment * t));
        start = end;
    }

    float coverage = saturate(LineThickness * ViewSize.y * 0.5 - distance + 0.5);
    float4 color = ShapeColor;
    color.a *= coverage;
    return color;
}
