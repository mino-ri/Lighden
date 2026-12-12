using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Lighden.View;

/// <summary>
/// AnaMark tuning (tun) ファイル形式のテキストを解析します。
/// [Tuning] および [Exact Tuning] セクションに対応し、両方がある場合は [Exact Tuning] を優先します。
/// [Functional Tuning] セクションには対応していません。
/// </summary>
internal static class TuningFileParser
{
    public const int NoteCount = 128;

    /// <summary>tun ファイルのセント値の既定の基準周波数 (MIDI ノート 0 の周波数)。</summary>
    private const double DefaultBaseFrequency = 8.1757989156437073336;

    private const string TuningSection = "tuning";
    private const string ExactTuningSection = "exact tuning";

    /// <summary>
    /// tun ファイル形式のテキストを解析し、MIDI ノート番号ごとのピッチを求めます。
    /// ピッチは、MIDI ノート 0 の標準の周波数を 0 とした半音単位の値です。
    /// </summary>
    /// <param name="text">tun ファイル形式のテキスト。</param>
    /// <param name="pitches">解析に成功した場合、要素数 <see cref="NoteCount"/> のピッチの配列。</param>
    /// <returns>対応するチューニングセクションが見つかった場合は true。</returns>
    public static bool TryParse(string text, [NotNullWhen(true)] out double[]? pitches)
    {
        var tuningCents = new double?[NoteCount];
        var exactTuningCents = new double?[NoteCount];
        var hasTuning = false;
        var hasExactTuning = false;
        var baseFrequency = DefaultBaseFrequency;
        string? currentSection = null;

        foreach (var rawLine in text.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line[0] == ';') continue;

            if (line[0] == '[')
            {
                currentSection = line.TrimStart('[').TrimEnd(']').Trim().ToLowerInvariant();

                // 複数のスケールを含むファイルでは、最初のスケールだけを読み込む
                if (currentSection == "scale end") break;

                hasTuning |= currentSection == TuningSection;
                hasExactTuning |= currentSection == ExactTuningSection;
                continue;
            }

            if (currentSection is not (TuningSection or ExactTuningSection)) continue;

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex < 0) continue;

            var keyWords = line[..separatorIndex].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (!double.TryParse(line[(separatorIndex + 1)..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)) continue;

            if (keyWords is [var noteKey, var noteNumberText]
                && noteKey.Equals("note", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(noteNumberText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var noteNumber)
                && noteNumber is >= 0 and < NoteCount)
            {
                var cents = currentSection == ExactTuningSection ? exactTuningCents : tuningCents;
                cents[noteNumber] = value;
            }
            else if (currentSection == ExactTuningSection
                && keyWords is [var baseFrequencyKey]
                && baseFrequencyKey.Equals("basefreq", StringComparison.OrdinalIgnoreCase)
                && value > 0.0)
            {
                baseFrequency = value;
            }
        }

        double[] resultCents;
        if (hasExactTuning)
        {
            resultCents = CompleteExactTuning(exactTuningCents);
        }
        else if (hasTuning)
        {
            resultCents = FillDefaults(tuningCents);
        }
        else
        {
            pitches = null;
            return false;
        }

        var basePitch = 12.0 * Math.Log2(baseFrequency / DefaultBaseFrequency);
        pitches = new double[NoteCount];
        for (var i = 0; i < NoteCount; i++)
        {
            pitches[i] = basePitch + resultCents[i] / 100.0;
        }

        return true;
    }

    private static double[] FillDefaults(double?[] cents)
    {
        var result = new double[NoteCount];
        for (var i = 0; i < NoteCount; i++)
        {
            result[i] = cents[i] ?? 100.0 * i;
        }

        return result;
    }

    /// <summary>仕様の「Auto completion (Periodic scales)」に従い、指定されなかったノートを補完します。</summary>
    private static double[] CompleteExactTuning(double?[] cents)
    {
        var result = FillDefaults(cents);
        var highestNote = Array.FindLastIndex(cents, c => c.HasValue);

        // 最高ノートが 0 以下の場合は周期を定義できないため補完しない
        if (highestNote <= 0) return result;

        var period = result[highestNote];

        // 仕様のアルゴリズムは i = H から始まるが、それでは f(0) が 0 でない場合に
        // ファイルで指定された f(H) 自体が書き換わってしまうため、H + 1 から補完する
        for (var i = highestNote + 1; i < NoteCount; i++)
        {
            result[i] = result[i - highestNote] + period;
        }

        return result;
    }
}
