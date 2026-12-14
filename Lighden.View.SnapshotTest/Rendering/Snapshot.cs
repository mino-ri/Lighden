using System.Reflection;
using Xunit.Sdk;

namespace Lighden.View.SnapshotTest.Rendering;

/// <summary>
/// 画像を基準画像 (Snapshots/&lt;名前&gt;.png) と比較します。
/// 環境変数 <c>LIGHDEN_UPDATE_SNAPSHOTS</c> が <c>1</c> の場合は、比較せずに基準画像を書き換えます。
/// 一致しない場合は TestResults/Snapshots に実際の画像 (*.actual.png) と差分画像 (*.diff.png) を書き出します。
/// </summary>
public static class Snapshot
{
    public const string UpdateEnvironmentVariable = "LIGHDEN_UPDATE_SNAPSHOTS";

    /// <summary>
    /// 同じとみなす、チャンネルごとの値の差の上限。
    /// 浮動小数点演算の丸め誤差が実行環境 (OS や CPU) によって変わり、色がわずかにずれることを許容するため。
    /// </summary>
    public const int DefaultChannelTolerance = 2;

    /// <summary>
    /// 許容する、異なるピクセルの数の全体に対する割合。
    /// 三角関数などの誤差によってテクスチャの点サンプリングで選ばれるテクセルが変わり、境界上のピクセルだけが大きく変わることを許容するため。
    /// </summary>
    public const double DefaultDifferentPixelRatio = 0.0002;

    private static readonly Lazy<string> ProjectDirectory = new(() =>
        typeof(Snapshot).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(attribute => attribute.Key == "ProjectDirectory").Value!);

    public static string SnapshotDirectory => Path.Combine(ProjectDirectory.Value, "Snapshots");

    public static string ResultDirectory => Path.Combine(ProjectDirectory.Value, "TestResults", "Snapshots");

    private static bool IsUpdateMode => Environment.GetEnvironmentVariable(UpdateEnvironmentVariable) == "1";

    /// <summary>画像が基準画像と一致することを確認します。</summary>
    /// <param name="name">基準画像のファイル名 (拡張子を除く)。</param>
    public static void Match(RgbaImage image, string name,
        int channelTolerance = DefaultChannelTolerance,
        double differentPixelRatio = DefaultDifferentPixelRatio)
    {
        var actual = image.ToOpaque();
        var snapshotPath = Path.Combine(SnapshotDirectory, name + ".png");
        var actualPath = Path.Combine(ResultDirectory, name + ".actual.png");
        var diffPath = Path.Combine(ResultDirectory, name + ".diff.png");
        DeleteIfExists(actualPath);
        DeleteIfExists(diffPath);

        if (IsUpdateMode)
        {
            Png.Write(snapshotPath, actual);
            return;
        }

        if (!File.Exists(snapshotPath))
        {
            Png.Write(actualPath, actual);
            throw new XunitException(
                $"基準画像 {snapshotPath} がありません。実際の画像を {actualPath} に書き出しました。" +
                $"内容が正しければ、環境変数 {UpdateEnvironmentVariable}=1 を設定してテストを実行し、基準画像を作成してください。");
        }

        var expected = Png.Read(snapshotPath);
        var comparison = Compare(expected, actual, channelTolerance);
        var allowedPixelCount = (int)(actual.Width * actual.Height * differentPixelRatio);
        if (comparison.IsSizeMismatch || comparison.DifferentPixelCount > allowedPixelCount)
        {
            Png.Write(actualPath, actual);
            if (comparison.Diff is { } diff)
            {
                Png.Write(diffPath, diff);
            }

            var reason = comparison.IsSizeMismatch
                ? $"大きさが異なります (基準: {expected.Width}x{expected.Height}, 実際: {actual.Width}x{actual.Height})。"
                : $"{comparison.DifferentPixelCount} ピクセルが異なります (許容: {allowedPixelCount} ピクセル)。";
            throw new XunitException(
                $"画像が基準画像 {snapshotPath} と一致しません。{reason}" +
                $"実際の画像を {actualPath} に書き出しました。" +
                $"変更が意図したものであれば、環境変数 {UpdateEnvironmentVariable}=1 を設定してテストを実行し、基準画像を更新してください。");
        }
    }

    /// <summary>2 つの画像が許容範囲内で一致することを確認します。</summary>
    /// <param name="name">一致しない場合に書き出す画像のファイル名 (拡張子を除く)。</param>
    public static void Equal(RgbaImage expected, RgbaImage actual, string name, int channelTolerance = 0)
    {
        var expectedPath = Path.Combine(ResultDirectory, name + ".expected.png");
        var actualPath = Path.Combine(ResultDirectory, name + ".actual.png");
        var diffPath = Path.Combine(ResultDirectory, name + ".diff.png");
        DeleteIfExists(expectedPath);
        DeleteIfExists(actualPath);
        DeleteIfExists(diffPath);

        var comparison = Compare(expected.ToOpaque(), actual.ToOpaque(), channelTolerance);
        if (comparison.IsSizeMismatch || comparison.DifferentPixelCount > 0)
        {
            Png.Write(expectedPath, expected);
            Png.Write(actualPath, actual);
            if (comparison.Diff is { } diff)
            {
                Png.Write(diffPath, diff);
            }

            throw new XunitException(
                $"画像が一致しません ({comparison.DifferentPixelCount} ピクセルが異なります)。" +
                $"期待した画像を {expectedPath}、実際の画像を {actualPath}、差分を {diffPath} に書き出しました。");
        }
    }

    private readonly record struct Comparison(bool IsSizeMismatch, int DifferentPixelCount, RgbaImage? Diff);

    /// <summary>
    /// 画像を比較します。差分画像では、一致するピクセルを暗くした期待画像の上に、異なるピクセルを赤で示します。
    /// </summary>
    private static Comparison Compare(RgbaImage expected, RgbaImage actual, int channelTolerance)
    {
        if (expected.Width != actual.Width || expected.Height != actual.Height)
        {
            return new Comparison(true, 0, null);
        }

        var diff = new RgbaImage(expected.Width, expected.Height);
        var differentPixelCount = 0;
        for (var i = 0; i < expected.Pixels.Length; i += RgbaImage.BytesPerPixel)
        {
            var isDifferent = false;
            for (var channel = 0; channel < RgbaImage.BytesPerPixel; channel++)
            {
                if (Math.Abs(expected.Pixels[i + channel] - actual.Pixels[i + channel]) > channelTolerance)
                {
                    isDifferent = true;
                }
            }

            if (isDifferent)
            {
                differentPixelCount++;
                diff.Pixels[i] = byte.MaxValue;
                diff.Pixels[i + 1] = 0;
                diff.Pixels[i + 2] = 0;
            }
            else
            {
                diff.Pixels[i] = (byte)(expected.Pixels[i] / 4);
                diff.Pixels[i + 1] = (byte)(expected.Pixels[i + 1] / 4);
                diff.Pixels[i + 2] = (byte)(expected.Pixels[i + 2] / 4);
            }

            diff.Pixels[i + 3] = byte.MaxValue;
        }

        return new Comparison(false, differentPixelCount, diff);
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
