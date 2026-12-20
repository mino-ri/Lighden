using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Lighden.View;

/// <summary>
/// Scala スケール (scl) ファイル形式のテキストを解析します。
/// キーボードマッピングは固定で、MIDI ノート 60 をスケールの 0 度 (標準の周波数のまま) とし、
/// 鍵盤 1 つごとにスケールを 1 度ずつ進めます。
/// </summary>
internal static class ScalaFileParser
{
    /// <summary>スケールの 0 度を割り当てる MIDI ノート番号。</summary>
    private const int ReferenceNote = 60;

    /// <summary>
    /// scl ファイル形式のテキストを解析し、MIDI ノート番号ごとのピッチを求めます。
    /// ピッチは、MIDI ノート 0 の標準の周波数を 0 とした半音単位の値です。
    /// </summary>
    /// <param name="text">scl ファイル形式のテキスト。</param>
    /// <param name="pitches">解析に成功した場合、要素数 <see cref="TuningFileParser.NoteCount"/> のピッチの配列。</param>
    /// <returns>scl ファイルとして正しく解析できた場合は true。</returns>
    public static bool TryParse(string text, [NotNullWhen(true)] out double[]? pitches)
    {
        pitches = null;

        // 説明行は空行でもよいため、空行を除外せずに '!' で始まるコメント行だけを除外する
        var lines = text.Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .Where(line => !line.StartsWith('!'));

        using var enumerator = lines.GetEnumerator();

        // 1 行目は説明
        if (!enumerator.MoveNext()) return false;

        if (!enumerator.MoveNext()) return false;
        if (!int.TryParse(GetFirstToken(enumerator.Current), NumberStyles.None, CultureInfo.InvariantCulture, out var pitchCount)) return false;

        var scaleCents = new double[pitchCount];
        for (var i = 0; i < pitchCount; i++)
        {
            if (!enumerator.MoveNext()) return false;
            if (!TryParsePitch(GetFirstToken(enumerator.Current), out scaleCents[i])) return false;
        }

        pitches = new double[TuningFileParser.NoteCount];

        // ピッチ数が 0 の場合は 1/1 のみのスケールとなり、全てのノートが同じ高さになる
        var period = pitchCount == 0 ? 0.0 : scaleCents[^1];
        var degreeCount = Math.Max(pitchCount, 1);
        for (var note = 0; note < TuningFileParser.NoteCount; note++)
        {
            var step = note - ReferenceNote;
            var octave = Math.DivRem(step, degreeCount, out var degree);
            if (degree < 0)
            {
                degree += degreeCount;
                octave--;
            }

            var cents = octave * period + (degree == 0 ? 0.0 : scaleCents[degree - 1]);
            pitches[note] = ReferenceNote + cents / 100.0;
        }

        return true;
    }

    /// <summary>ピッチ行や個数行では、値の後ろのテキストは無視されるため、最初の空白までを取り出します。</summary>
    private static string GetFirstToken(string line)
    {
        var trimmed = line.TrimStart();
        var endIndex = trimmed.IndexOfAny([' ', '\t']);
        return endIndex < 0 ? trimmed : trimmed[..endIndex];
    }

    /// <summary>ピリオドを含む場合はセント値、含まない場合は比 (分母省略可) として解析します。</summary>
    private static bool TryParsePitch(string token, out double cents)
    {
        cents = 0.0;
        if (token.Length == 0) return false;

        if (token.Contains('.'))
        {
            return double.TryParse(token, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out cents);
        }

        var slashIndex = token.IndexOf('/');
        var numeratorText = slashIndex < 0 ? token : token[..slashIndex];
        var denominatorText = slashIndex < 0 ? "1" : token[(slashIndex + 1)..];
        if (!double.TryParse(numeratorText, NumberStyles.None, CultureInfo.InvariantCulture, out var numerator)
            || !double.TryParse(denominatorText, NumberStyles.None, CultureInfo.InvariantCulture, out var denominator)
            || numerator <= 0.0
            || denominator <= 0.0)
        {
            return false;
        }

        cents = 1200.0 * Math.Log2(numerator / denominator);
        return true;
    }
}
