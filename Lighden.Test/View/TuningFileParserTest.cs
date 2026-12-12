using Lighden.View;

namespace Lighden.Test.View;

public static class TuningFileParserTest
{
    private const double Tolerance = 1e-9;

    [Fact]
    public static void TryParse_Tuningセクションのみの場合はその値を使い不足分は既定値になる()
    {
        const string text = """
            ; comment
            [Tuning]
            note 0 = 50
            NOTE 1=150
            """;

        Assert.True(TuningFileParser.TryParse(text, out var pitches));
        Assert.Equal(0.5, pitches[0], Tolerance);
        Assert.Equal(1.5, pitches[1], Tolerance);
        Assert.Equal(2.0, pitches[2], Tolerance);
        Assert.Equal(127.0, pitches[127], Tolerance);
    }

    [Fact]
    public static void TryParse_ExactTuningセクションがあればTuningセクションより優先する()
    {
        const string text = """
            [Tuning]
            note 0 = 100
            [Exact Tuning]
            note 0 = 12.5
            note 127 = 12700
            """;

        Assert.True(TuningFileParser.TryParse(text, out var pitches));
        Assert.Equal(0.125, pitches[0], Tolerance);
        Assert.Equal(1.0, pitches[1], Tolerance);
    }

    [Fact]
    public static void TryParse_ExactTuningセクションでは最高ノートを周期として補完する()
    {
        const string text = """
            [Exact Tuning]
            note 4 = 412.5
            note 12 = 1200
            """;

        Assert.True(TuningFileParser.TryParse(text, out var pitches));
        Assert.Equal(4.125, pitches[4], Tolerance);
        Assert.Equal(12.0, pitches[12], Tolerance);
        Assert.Equal(16.125, pitches[16], Tolerance);
        Assert.Equal(17.0, pitches[17], Tolerance);
        Assert.Equal(124.125, pitches[124], Tolerance);
    }

    [Fact]
    public static void TryParse_BaseFreqが指定された場合はピッチがずれる()
    {
        const string text = """
            [Exact Tuning]
            BaseFreq = 16.3515978312874146672
            note 0 = 0
            note 1 = 100
            """;

        Assert.True(TuningFileParser.TryParse(text, out var pitches));
        Assert.Equal(12.0, pitches[0], Tolerance);
        Assert.Equal(13.0, pitches[1], Tolerance);
        Assert.Equal(14.0, pitches[2], Tolerance);
    }

    [Fact]
    public static void TryParse_ScaleEnd以降は無視する()
    {
        const string text = """
            [Scale Begin]
            [Tuning]
            note 0 = 50
            [Scale End]
            [Scale Begin]
            [Exact Tuning]
            note 0 = 20
            [Scale End]
            """;

        Assert.True(TuningFileParser.TryParse(text, out var pitches));
        Assert.Equal(0.5, pitches[0], Tolerance);
    }

    [Fact]
    public static void TryParse_対応するセクションがなければ失敗する()
    {
        const string text = """
            [Functional Tuning]
            note 1="#=0 % 26.086957"
            """;

        Assert.False(TuningFileParser.TryParse(text, out _));
    }
}
