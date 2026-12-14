using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Lighden.View.SnapshotTest.Rendering;

/// <summary>
/// テストに必要な範囲の PNG の読み書きを行います。
/// 読み込みはビット深度 8、インターレースなしのグレースケール・RGB・グレースケール + アルファ・RGBA に対応します。
/// </summary>
public static class Png
{
    private static ReadOnlySpan<byte> Signature => [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];

    private const byte ColorTypeGrayscale = 0;
    private const byte ColorTypeRgb = 2;
    private const byte ColorTypeGrayscaleAlpha = 4;
    private const byte ColorTypeRgba = 6;

    private const byte FilterNone = 0;
    private const byte FilterSub = 1;
    private const byte FilterUp = 2;
    private const byte FilterAverage = 3;
    private const byte FilterPaeth = 4;

    private static readonly uint[] CrcTable = CreateCrcTable();

    public static RgbaImage Read(string path)
    {
        using var stream = File.OpenRead(path);
        return Decode(stream);
    }

    public static RgbaImage Decode(Stream stream)
    {
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return Decode(memory.GetBuffer().AsSpan(0, (int)memory.Length));
    }

    public static RgbaImage Decode(ReadOnlySpan<byte> data)
    {
        if (!data.StartsWith(Signature))
        {
            throw new InvalidDataException("The data is not a PNG image.");
        }

        var position = Signature.Length;
        var width = 0;
        var height = 0;
        var colorType = byte.MaxValue;
        using var compressed = new MemoryStream();
        while (true)
        {
            var length = checked((int)BinaryPrimitives.ReadUInt32BigEndian(data[position..]));
            var type = Encoding.ASCII.GetString(data.Slice(position + 4, 4));
            var body = data.Slice(position + 8, length);
            var expectedCrc = BinaryPrimitives.ReadUInt32BigEndian(data[(position + 8 + length)..]);
            if (CalculateCrc(data.Slice(position + 4, length + 4)) != expectedCrc)
            {
                throw new InvalidDataException($"CRC mismatch in chunk '{type}'.");
            }

            position += length + 12;
            switch (type)
            {
                case "IHDR":
                    width = checked((int)BinaryPrimitives.ReadUInt32BigEndian(body));
                    height = checked((int)BinaryPrimitives.ReadUInt32BigEndian(body[4..]));
                    var bitDepth = body[8];
                    colorType = body[9];
                    var interlace = body[12];
                    if (bitDepth != 8 || interlace != 0 || colorType is not (ColorTypeGrayscale or ColorTypeRgb or ColorTypeGrayscaleAlpha or ColorTypeRgba))
                    {
                        throw new NotSupportedException($"Unsupported PNG format: bit depth {bitDepth}, color type {colorType}, interlace {interlace}.");
                    }

                    break;
                case "IDAT":
                    compressed.Write(body);
                    break;
                case "IEND":
                    compressed.Position = 0;
                    return DecodePixels(compressed, width, height, colorType);
            }
        }
    }

    private static RgbaImage DecodePixels(Stream compressed, int width, int height, byte colorType)
    {
        var channelCount = colorType switch
        {
            ColorTypeGrayscale => 1,
            ColorTypeRgb => 3,
            ColorTypeGrayscaleAlpha => 2,
            _ => 4,
        };
        var stride = width * channelCount;
        var previousRow = new byte[stride];
        var currentRow = new byte[stride];
        var image = new RgbaImage(width, height);
        using var zlib = new ZLibStream(compressed, CompressionMode.Decompress);
        for (var y = 0; y < height; y++)
        {
            var filter = zlib.ReadByte();
            zlib.ReadExactly(currentRow);
            Unfilter(filter, currentRow, previousRow, channelCount);

            var destination = image.Pixels.AsSpan(y * width * RgbaImage.BytesPerPixel, width * RgbaImage.BytesPerPixel);
            for (var x = 0; x < width; x++)
            {
                var source = currentRow.AsSpan(x * channelCount, channelCount);
                var pixel = destination.Slice(x * RgbaImage.BytesPerPixel, RgbaImage.BytesPerPixel);
                switch (channelCount)
                {
                    case 1:
                        pixel[0] = pixel[1] = pixel[2] = source[0];
                        pixel[3] = byte.MaxValue;
                        break;
                    case 2:
                        pixel[0] = pixel[1] = pixel[2] = source[0];
                        pixel[3] = source[1];
                        break;
                    case 3:
                        source.CopyTo(pixel);
                        pixel[3] = byte.MaxValue;
                        break;
                    default:
                        source.CopyTo(pixel);
                        break;
                }
            }

            (previousRow, currentRow) = (currentRow, previousRow);
        }

        return image;
    }

    private static void Unfilter(int filter, Span<byte> row, ReadOnlySpan<byte> previousRow, int bytesPerPixel)
    {
        for (var i = 0; i < row.Length; i++)
        {
            var left = i >= bytesPerPixel ? row[i - bytesPerPixel] : (byte)0;
            var up = previousRow[i];
            var upperLeft = i >= bytesPerPixel ? previousRow[i - bytesPerPixel] : (byte)0;
            row[i] += filter switch
            {
                FilterNone => 0,
                FilterSub => left,
                FilterUp => up,
                FilterAverage => (byte)((left + up) / 2),
                FilterPaeth => PaethPredictor(left, up, upperLeft),
                _ => throw new InvalidDataException($"Unknown PNG filter type {filter}."),
            };
        }
    }

    private static byte PaethPredictor(byte left, byte up, byte upperLeft)
    {
        var estimate = left + up - upperLeft;
        var distanceLeft = Math.Abs(estimate - left);
        var distanceUp = Math.Abs(estimate - up);
        var distanceUpperLeft = Math.Abs(estimate - upperLeft);
        if (distanceLeft <= distanceUp && distanceLeft <= distanceUpperLeft) return left;
        if (distanceUp <= distanceUpperLeft) return up;
        return upperLeft;
    }

    /// <summary>画像を PNG として保存します。</summary>
    /// <param name="includeAlpha"><see langword="false"/> の場合はアルファを捨てて RGB として保存します。</param>
    public static void Write(string path, RgbaImage image, bool includeAlpha = false)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var stream = File.Create(path);
        Encode(stream, image, includeAlpha);
    }

    public static void Encode(Stream stream, RgbaImage image, bool includeAlpha = false)
    {
        stream.Write(Signature);

        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header, (uint)image.Width);
        BinaryPrimitives.WriteUInt32BigEndian(header[4..], (uint)image.Height);
        header[8] = 8;
        header[9] = includeAlpha ? ColorTypeRgba : ColorTypeRgb;
        header[10] = 0;
        header[11] = 0;
        header[12] = 0;
        WriteChunk(stream, "IHDR", header);
        WriteChunk(stream, "IDAT", CompressPixels(image, includeAlpha ? 4 : 3));
        WriteChunk(stream, "IEND", []);
    }

    private static byte[] CompressPixels(RgbaImage image, int channelCount)
    {
        var stride = image.Width * channelCount;
        var previousRow = new byte[stride];
        var currentRow = new byte[stride];
        var filtered = new byte[stride];
        var bestFiltered = new byte[stride];
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    image.Pixels.AsSpan((y * image.Width + x) * RgbaImage.BytesPerPixel, channelCount)
                        .CopyTo(currentRow.AsSpan(x * channelCount));
                }

                // 行ごとに差分の絶対値の和が最小になるフィルターを選ぶ (PNG 仕様で推奨される経験則)
                var bestFilter = FilterNone;
                var bestScore = long.MaxValue;
                for (var filter = FilterNone; filter <= FilterPaeth; filter++)
                {
                    var score = Filter(filter, currentRow, previousRow, channelCount, filtered);
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestFilter = filter;
                        filtered.CopyTo(bestFiltered, 0);
                    }
                }

                zlib.WriteByte(bestFilter);
                zlib.Write(bestFiltered);
                (previousRow, currentRow) = (currentRow, previousRow);
            }
        }

        return output.ToArray();
    }

    private static long Filter(byte filter, ReadOnlySpan<byte> row, ReadOnlySpan<byte> previousRow, int bytesPerPixel, Span<byte> result)
    {
        long score = 0;
        for (var i = 0; i < row.Length; i++)
        {
            var left = i >= bytesPerPixel ? row[i - bytesPerPixel] : (byte)0;
            var up = previousRow[i];
            var upperLeft = i >= bytesPerPixel ? previousRow[i - bytesPerPixel] : (byte)0;
            var predictor = filter switch
            {
                FilterSub => left,
                FilterUp => up,
                FilterAverage => (byte)((left + up) / 2),
                FilterPaeth => PaethPredictor(left, up, upperLeft),
                _ => (byte)0,
            };
            var value = (byte)(row[i] - predictor);
            result[i] = value;
            score += Math.Abs((int)(sbyte)value);
        }

        return score;
    }

    private static void WriteChunk(Stream stream, string type, ReadOnlySpan<byte> body)
    {
        Span<byte> buffer = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(buffer, (uint)body.Length);
        stream.Write(buffer);

        var typeAndBody = new byte[4 + body.Length];
        Encoding.ASCII.GetBytes(type, typeAndBody);
        body.CopyTo(typeAndBody.AsSpan(4));
        stream.Write(typeAndBody);

        BinaryPrimitives.WriteUInt32BigEndian(buffer, CalculateCrc(typeAndBody));
        stream.Write(buffer);
    }

    private static uint CalculateCrc(ReadOnlySpan<byte> data)
    {
        var crc = uint.MaxValue;
        foreach (var value in data)
        {
            crc = CrcTable[(crc ^ value) & 0xFF] ^ (crc >> 8);
        }

        return ~crc;
    }

    private static uint[] CreateCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < table.Length; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}
