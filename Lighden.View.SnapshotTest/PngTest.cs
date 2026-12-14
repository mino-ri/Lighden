using Lighden.View.SnapshotTest.Rendering;

namespace Lighden.View.SnapshotTest;

public static class PngTest
{
    private static RgbaImage CreateGradient()
    {
        var image = new RgbaImage(37, 23);
        for (var y = 0; y < image.Height; y++)
        {
            for (var x = 0; x < image.Width; x++)
            {
                var pixel = image.GetPixel(x, y);
                pixel[0] = (byte)(x * 7);
                pixel[1] = (byte)(y * 11);
                pixel[2] = (byte)(x * y);
                pixel[3] = (byte)(255 - x - y);
            }
        }

        return image;
    }

    [Fact]
    public static void Encode_アルファを含めて保存したものを読み込むと元の画像に戻る()
    {
        var image = CreateGradient();
        using var stream = new MemoryStream();

        Png.Encode(stream, image, includeAlpha: true);
        stream.Position = 0;
        var decoded = Png.Decode(stream);

        Assert.Equal(image.Width, decoded.Width);
        Assert.Equal(image.Height, decoded.Height);
        Assert.Equal(image.Pixels, decoded.Pixels);
    }

    [Fact]
    public static void Encode_アルファを含めずに保存したものを読み込むと不透明になる()
    {
        var image = CreateGradient();
        using var stream = new MemoryStream();

        Png.Encode(stream, image, includeAlpha: false);
        stream.Position = 0;
        var decoded = Png.Decode(stream);

        Assert.Equal(image.ToOpaque().Pixels, decoded.Pixels);
    }

    [Fact]
    public static void Decode_実機のテクスチャの元画像を読み込める()
    {
        var texture = HeadlessCanvas.Texture;

        Assert.Equal(2048, texture.Width);
        Assert.Equal(2048, texture.Height);
    }
}
