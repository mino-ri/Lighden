using System.Numerics;
using Lighden.View.SnapshotTest.Rendering;

namespace Lighden.View.SnapshotTest;

public static class SoftwareRendererTest
{
    private static SoftwareRenderer CreateRenderer(int width, int height)
    {
        var renderer = new SoftwareRenderer(HeadlessCanvas.Texture, width, height);
        renderer.Clear();
        return renderer;
    }

    [Fact]
    public static void Clear_背景色で塗りつぶす()
    {
        var renderer = CreateRenderer(4, 4);

        Assert.Equal([0x2F, 0x3D, 0x4C, 0xFF], renderer.Target.GetPixel(3, 3).ToArray());
    }

    [Fact]
    public static void FillRectangle_中心が左辺と上辺を含み右辺と下辺を含まない範囲にあるピクセルを塗る()
    {
        var renderer = CreateRenderer(8, 8);

        // ピクセル単位で [1.5, 4.5) x [2.5, 6.5) の範囲
        renderer.FillRectangle(new RectF(1.5f / 8f, 2.5f / 8f, 4.5f / 8f, 6.5f / 8f), new Vector4(1f, 0f, 0f, 1f));

        for (var y = 0; y < 8; y++)
        {
            for (var x = 0; x < 8; x++)
            {
                var isFilled = 1 <= x && x < 4 && 2 <= y && y < 6;
                Assert.Equal(isFilled, renderer.Target.GetPixel(x, y)[0] == byte.MaxValue);
            }
        }
    }

    [Fact]
    public static void FillRectangle_半透明の色はアルファで背景と合成する()
    {
        var renderer = CreateRenderer(2, 2);

        renderer.FillRectangle(new RectF(0f, 0f, 1f, 1f), new Vector4(1f, 1f, 1f, 0.5f));

        var pixel = renderer.Target.GetPixel(0, 0);
        Assert.Equal((byte)MathF.Round((1f + 0x2F / 255f) / 2f * 255f), pixel[0]);
        Assert.Equal((byte)MathF.Round((1f + 0x4C / 255f) / 2f * 255f), pixel[2]);
    }

    [Fact]
    public static void DrawImage_テクスチャの範囲外は透明として扱う()
    {
        var renderer = CreateRenderer(4, 4);

        renderer.DrawImage(new RectF(0f, 0f, 1f, 1f), new RectF(-2f, -2f, -1f, -1f));

        Assert.Equal([0x2F, 0x3D, 0x4C], renderer.Target.GetPixel(1, 1)[..3].ToArray());
    }

    [Fact]
    public static void DrawPolyline_頂点が16個を超える場合は例外を投げる()
    {
        var renderer = CreateRenderer(4, 4);
        var points = new PointF[17];

        Assert.Throws<ArgumentException>(() => renderer.DrawPolyline(points, Vector4.One, 0.1f));
    }
}
