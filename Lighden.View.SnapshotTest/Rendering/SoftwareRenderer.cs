using System.Numerics;

namespace Lighden.View.SnapshotTest.Rendering;

/// <summary>
/// Lighden.View.Win の Renderer (Direct3D 11) と shader.hlsl の描画結果を CPU で再現する <see cref="IDrawingContext"/>。
/// </summary>
/// <remarks>
/// Direct3D 側の次の設定を再現しています。
/// <list type="bullet">
/// <item>描画先: 8 bit UNORM。描画のたびに量子化されます。</item>
/// <item>ブレンド: 色・アルファともに SrcAlpha / InvSrcAlpha の加算。</item>
/// <item>サンプラー: 点サンプリング、範囲外は透明な黒 (ボーダー)。</item>
/// <item>ラスタライズ: ピクセル中心で判定し、左辺と上辺を含み右辺と下辺を含まない。カリングなし。</item>
/// </list>
/// GPU の浮動小数点演算とは丸めの誤差があるため、実機の描画結果とピクセル単位で一致するとは限りません。
/// </remarks>
public sealed class SoftwareRenderer : IDrawingContext
{
    private enum PixelShader
    {
        Image,
        Spectrum,
        LogSpectrum,
        Solid,
        Polyline,
    }

    private const int SpectrumValueCount = 256;
    private const int MaxPolylinePointCount = 16;
    private static readonly RectF GraphUvRect = new(0f, 1f, 1f, 0f);
    private static readonly Vector4 Background = new(0x2F / 255f, 0x3D / 255f, 0x4C / 255f, 1f);

    private readonly RgbaImage _texture;
    // 定数バッファと同様に、描画のたびに上書きされるだけで前回の値が残る
    private readonly float[] _spectrumValues = new float[SpectrumValueCount];
    private readonly Vector2[] _polylinePoints = new Vector2[MaxPolylinePointCount];
    private Vector4 _evenBarColor;
    private Vector4 _oddBarColor;
    private Vector4 _shapeColor;
    private float _lineThickness;
    private int _polylinePointCount;
    private PixelShader _pixelShader = PixelShader.Image;

    public SoftwareRenderer(RgbaImage texture, int width, int height)
    {
        _texture = texture;
        Target = new RgbaImage(width, height);
    }

    /// <summary>描画先の画像。</summary>
    public RgbaImage Target { get; private set; }

    /// <summary>描画先の大きさを変更します。変更後の描画先の内容は不定であり、<see cref="Clear"/> で初期化する必要があります。</summary>
    public void Resize(int width, int height)
    {
        Target = new RgbaImage(width, height);
    }

    public void Clear()
    {
        var pixels = Target.Pixels;
        Span<byte> background = [ToUnorm(Background.X), ToUnorm(Background.Y), ToUnorm(Background.Z), ToUnorm(Background.W)];
        for (var i = 0; i < pixels.Length; i += RgbaImage.BytesPerPixel)
        {
            background.CopyTo(pixels.AsSpan(i));
        }
    }

    public void DrawImage(in RectF clientRange, in RectF imageRange)
    {
        Rasterize(
            in clientRange,
            new Vector2(imageRange.Left, imageRange.Top),
            new Vector2(imageRange.Right, imageRange.Top),
            new Vector2(imageRange.Left, imageRange.Bottom));
    }

    public void DrawImage(in RectF clientRange, in RectF imageRange, float rotation)
    {
        if (rotation == 0f)
        {
            DrawImage(in clientRange, in imageRange);
            return;
        }

        // Renderer.DrawImage と同じ式で、回転したテクスチャ座標を頂点に割り当てる
        var dx = imageRange.Width / 2f;
        var dy = imageRange.Height / 2f;
        var centerX = imageRange.Left + dx;
        var centerY = imageRange.Top + dy;
        var sin = MathF.Sin(-rotation);
        var cos = MathF.Cos(-rotation);
        var sinX = dx * sin;
        var cosX = dx * cos;
        var sinY = dy * sin;
        var cosY = dy * cos;
        Rasterize(
            in clientRange,
            new Vector2(centerX - cosX + sinY, centerY - sinX - cosY),
            new Vector2(centerX + cosX + sinY, centerY + sinX - cosY),
            new Vector2(centerX - cosX - sinY, centerY - sinX + cosY));
    }

    public void DrawSpectrumGraph(in RectF clientRange, in Vector4 evenBarColor, in Vector4 oddBarColor, float[] values)
    {
        DrawSpectrumGraphCore(PixelShader.Spectrum, in clientRange, in evenBarColor, in oddBarColor, values);
    }

    public void DrawLogSpectrumGraph(in RectF clientRange, in Vector4 evenBarColor, in Vector4 oddBarColor, float[] values)
    {
        DrawSpectrumGraphCore(PixelShader.LogSpectrum, in clientRange, in evenBarColor, in oddBarColor, values);
    }

    private void DrawSpectrumGraphCore(PixelShader pixelShader, in RectF clientRange, in Vector4 evenBarColor, in Vector4 oddBarColor, float[] values)
    {
        _evenBarColor = evenBarColor;
        _oddBarColor = oddBarColor;
        values.CopyTo(_spectrumValues.AsSpan());
        _pixelShader = pixelShader;
        DrawImage(in clientRange, in GraphUvRect);
        _pixelShader = PixelShader.Image;
    }

    public void FillRectangle(in RectF clientRange, in Vector4 color)
    {
        _shapeColor = color;
        _pixelShader = PixelShader.Solid;
        DrawImage(in clientRange, in clientRange);
        _pixelShader = PixelShader.Image;
    }

    public void DrawPolyline(ReadOnlySpan<PointF> points, in Vector4 color, float thickness)
    {
        if (points.Length < 2) return;
        if (points.Length > MaxPolylinePointCount)
        {
            throw new ArgumentException($"The number of points must not exceed {MaxPolylinePointCount}.", nameof(points));
        }

        _shapeColor = color;
        _lineThickness = thickness;
        _polylinePointCount = points.Length;

        var left = float.MaxValue;
        var top = float.MaxValue;
        var right = float.MinValue;
        var bottom = float.MinValue;
        for (var i = 0; i < points.Length; i++)
        {
            var point = points[i];
            _polylinePoints[i] = new Vector2(point.X, point.Y);
            left = MathF.Min(left, point.X);
            top = MathF.Min(top, point.Y);
            right = MathF.Max(right, point.X);
            bottom = MathF.Max(bottom, point.Y);
        }

        var viewSize = new Vector2(Target.Width, Target.Height);
        var marginPixels = thickness * viewSize.Y / 2f + 1f;
        var marginX = marginPixels / viewSize.X;
        var marginY = marginPixels / viewSize.Y;
        var clientRange = new RectF(left - marginX, top - marginY, right + marginX, bottom + marginY);

        _pixelShader = PixelShader.Polyline;
        DrawImage(in clientRange, in clientRange);
        _pixelShader = PixelShader.Image;
    }

    /// <summary>
    /// 矩形を描画します。テクスチャ座標は左上・右上・左下の頂点の値から線形に補間します
    /// (Renderer は 4 頂点のトライアングルストリップで描画しますが、右下の頂点の値は常に他の 3 頂点から決まる平行四辺形の頂点です)。
    /// </summary>
    private void Rasterize(in RectF clientRange, Vector2 texTopLeft, Vector2 texTopRight, Vector2 texBottomLeft)
    {
        var target = Target;
        var x0 = clientRange.Left * target.Width;
        var x1 = clientRange.Right * target.Width;
        var y0 = clientRange.Top * target.Height;
        var y1 = clientRange.Bottom * target.Height;
        if (x0 == x1 || y0 == y1) return;

        var texDx = (texTopRight - texTopLeft) / (x1 - x0);
        var texDy = (texBottomLeft - texTopLeft) / (y1 - y0);

        // ピクセル中心 (i + 0.5) が [min, max) に入るピクセルを塗る
        var startX = Math.Max(0, (int)MathF.Ceiling(MathF.Min(x0, x1) - 0.5f));
        var endX = Math.Min(target.Width, (int)MathF.Ceiling(MathF.Max(x0, x1) - 0.5f));
        var startY = Math.Max(0, (int)MathF.Ceiling(MathF.Min(y0, y1) - 0.5f));
        var endY = Math.Min(target.Height, (int)MathF.Ceiling(MathF.Max(y0, y1) - 0.5f));

        for (var y = startY; y < endY; y++)
        {
            var centerY = y + 0.5f;
            for (var x = startX; x < endX; x++)
            {
                var centerX = x + 0.5f;
                var tex = texTopLeft + texDx * (centerX - x0) + texDy * (centerY - y0);
                var color = Shade(tex, texDx, texDy);
                Blend(target.GetPixel(x, y), color);
            }
        }
    }

    private Vector4 Shade(Vector2 tex, Vector2 texDx, Vector2 texDy)
    {
        return _pixelShader switch
        {
            PixelShader.Image => ShadeImage(tex, texDx, texDy),
            PixelShader.Spectrum => ShadeSpectrum(tex, texDy),
            PixelShader.LogSpectrum => ShadeLogSpectrum(tex, texDy),
            PixelShader.Solid => _shapeColor,
            PixelShader.Polyline => ShadePolyline(tex),
            _ => throw new InvalidOperationException(),
        };
    }

    private Vector4 ShadeImage(Vector2 tex, Vector2 texDx, Vector2 texDy)
    {
        var dx = texDx / 8f;
        var dy = texDy / 8f;
        var color = Sample(tex - dx * 3 - dy * 3)
                  + Sample(tex - dx * 1 - dy * 1)
                  + Sample(tex - dx * 1 + dy * 3)
                  + Sample(tex - dx * 3 + dy * 1)
                  + Sample(tex + dx * 1 - dy * 3)
                  + Sample(tex + dx * 3 - dy * 1)
                  + Sample(tex + dx * 1 + dy * 1)
                  + Sample(tex + dx * 3 + dy * 3);
        return color / 8f;
    }

    private Vector4 ShadeSpectrum(Vector2 tex, Vector2 texDy)
    {
        var index = Math.Min((uint)(Saturate(tex.X) * SpectrumValueCount), SpectrumValueCount - 1);
        return ShadeSpectrumBar(index, tex.Y, texDy.Y);
    }

    private Vector4 ShadeLogSpectrum(Vector2 tex, Vector2 texDy)
    {
        var position = MathF.Pow(2f, Saturate(tex.X) * MathF.Log2(SpectrumValueCount));
        var index = Math.Min((uint)position - 1, SpectrumValueCount - 2);
        return ShadeSpectrumBar(index, tex.Y, texDy.Y);
    }

    private Vector4 ShadeSpectrumBar(uint index, float y, float yDy)
    {
        var value = _spectrumValues[index];
        var coverage = Saturate((value - y) / MathF.Abs(yDy) + 0.5f);
        var color = index % 2 == 0 ? _evenBarColor : _oddBarColor;
        color.W *= coverage;
        return color;
    }

    private Vector4 ShadePolyline(Vector2 tex)
    {
        var viewSize = new Vector2(Target.Width, Target.Height);
        var position = tex * viewSize;
        var distance = 1e30f;
        var start = _polylinePoints[0] * viewSize;
        for (var i = 1; i < _polylinePointCount; i++)
        {
            var end = _polylinePoints[i] * viewSize;
            var segment = end - start;
            var relative = position - start;
            var t = Saturate(Vector2.Dot(relative, segment) / MathF.Max(Vector2.Dot(segment, segment), 1e-6f));
            distance = MathF.Min(distance, (relative - segment * t).Length());
            start = end;
        }

        var coverage = Saturate(_lineThickness * viewSize.Y * 0.5f - distance + 0.5f);
        var color = _shapeColor;
        color.W *= coverage;
        return color;
    }

    private Vector4 Sample(Vector2 tex)
    {
        var x = MathF.Floor(tex.X * _texture.Width);
        var y = MathF.Floor(tex.Y * _texture.Height);
        if (x < 0f || y < 0f || x >= _texture.Width || y >= _texture.Height)
        {
            return Vector4.Zero;
        }

        var texel = _texture.GetPixel((int)x, (int)y);
        return new Vector4(texel[0], texel[1], texel[2], texel[3]) / 255f;
    }

    private static void Blend(Span<byte> destination, Vector4 source)
    {
        var sourceAlpha = Saturate(source.W);
        var inverseAlpha = 1f - sourceAlpha;
        destination[0] = ToUnorm(source.X * sourceAlpha + destination[0] / 255f * inverseAlpha);
        destination[1] = ToUnorm(source.Y * sourceAlpha + destination[1] / 255f * inverseAlpha);
        destination[2] = ToUnorm(source.Z * sourceAlpha + destination[2] / 255f * inverseAlpha);
        destination[3] = ToUnorm(source.W * sourceAlpha + destination[3] / 255f * inverseAlpha);
    }

    private static float Saturate(float value) => Math.Clamp(value, 0f, 1f);

    private static byte ToUnorm(float value) => (byte)MathF.Round(Saturate(value) * 255f);
}
