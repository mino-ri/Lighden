namespace Lighden.View.SnapshotTest.Rendering;

/// <summary>1 ピクセルあたり RGBA 各 8 bit (straight alpha) の画像。</summary>
public sealed class RgbaImage
{
    public const int BytesPerPixel = 4;

    public int Width { get; }
    public int Height { get; }

    /// <summary>左上から行優先で並べた、R, G, B, A の順のピクセルデータ。</summary>
    public byte[] Pixels { get; }

    public RgbaImage(int width, int height)
        : this(width, height, new byte[checked(width * height * BytesPerPixel)])
    {
    }

    public RgbaImage(int width, int height, byte[] pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        if (pixels.Length != width * height * BytesPerPixel)
        {
            throw new ArgumentException("The length of pixels does not match the image size.", nameof(pixels));
        }

        Width = width;
        Height = height;
        Pixels = pixels;
    }

    public Span<byte> GetPixel(int x, int y) => Pixels.AsSpan((y * Width + x) * BytesPerPixel, BytesPerPixel);

    public RgbaImage Clone() => new(Width, Height, (byte[])Pixels.Clone());

    /// <summary>指定した矩形の部分を切り出した画像を返します。</summary>
    public RgbaImage Crop(int left, int top, int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(left);
        ArgumentOutOfRangeException.ThrowIfNegative(top);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(left + width, Width);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(top + height, Height);

        var result = new RgbaImage(width, height);
        var rowLength = width * BytesPerPixel;
        for (var y = 0; y < height; y++)
        {
            Pixels.AsSpan(((top + y) * Width + left) * BytesPerPixel, rowLength)
                .CopyTo(result.Pixels.AsSpan(y * rowLength, rowLength));
        }

        return result;
    }

    /// <summary>幅の等しい画像を、上から順に縦に並べた画像を返します。</summary>
    public static RgbaImage StackVertically(params ReadOnlySpan<RgbaImage> images)
    {
        var width = images[0].Width;
        var height = 0;
        foreach (var image in images)
        {
            if (image.Width != width)
            {
                throw new ArgumentException("The widths of images do not match.", nameof(images));
            }

            height += image.Height;
        }

        var result = new RgbaImage(width, height);
        var offset = 0;
        foreach (var image in images)
        {
            image.Pixels.CopyTo(result.Pixels, offset);
            offset += image.Pixels.Length;
        }

        return result;
    }

    /// <summary>アルファ値を全て不透明にした複製を返します。</summary>
    public RgbaImage ToOpaque()
    {
        var clone = Clone();
        for (var i = BytesPerPixel - 1; i < clone.Pixels.Length; i += BytesPerPixel)
        {
            clone.Pixels[i] = byte.MaxValue;
        }

        return clone;
    }
}
