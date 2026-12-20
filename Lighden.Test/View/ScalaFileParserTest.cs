using Lighden.View;

namespace Lighden.Test.View;

public static class ScalaFileParserTest
{
    private const double Tolerance = 1e-6;

    [Fact]
    public static void TryParse_セント値で書かれた平均律をノート60基準で展開する()
    {
        const string text = """
            ! 31 edo.scl
            !
            31 equal divisions of 2/1
             31
            !
             38.709677
             77.419355
             116.129032
             154.838710
             193.548387
             232.258065
             270.967742
             309.677419
             348.387097
             387.096774
             425.806452
             464.516129
             503.225806
             541.935484
             580.645161
             619.354839
             658.064516
             696.774194
             735.483871
             774.193548
             812.903226
             851.612903
             890.322581
             929.032258
             967.741935
             1006.451613
             1045.161290
             1083.870968
             1122.580645
             1161.290323
             2/1
            """;

        Assert.True(ScalaFileParser.TryParse(text, out var pitches));
        for (var note = 0; note < pitches.Length; note++)
        {
            Assert.Equal(60.0 + (note - 60) * 12.0 / 31.0, pitches[note], Tolerance);
        }
    }

    [Fact]
    public static void TryParse_比と後続テキストと空の説明行を解釈する()
    {
        const string text = "!comment\r\n\r\n 3 notes\r\n 5/4 major third\r\n3/2\r\n 2\r\n";

        Assert.True(ScalaFileParser.TryParse(text, out var pitches));
        Assert.Equal(60.0, pitches[60], Tolerance);
        Assert.Equal(60.0 + 12.0 * Math.Log2(5.0 / 4.0), pitches[61], Tolerance);
        Assert.Equal(60.0 + 12.0 * Math.Log2(3.0 / 2.0), pitches[62], Tolerance);
        Assert.Equal(72.0, pitches[63], Tolerance);
        Assert.Equal(48.0 + 12.0 * Math.Log2(3.0 / 2.0), pitches[59], Tolerance);
        Assert.Equal(48.0, pitches[57], Tolerance);
    }

    [Fact]
    public static void TryParse_ピッチ行が個数に満たなければ失敗する()
    {
        const string text = """
            short
            3
            100.0
            200.0
            """;

        Assert.False(ScalaFileParser.TryParse(text, out _));
    }

    [Fact]
    public static void TryParse_負の比は失敗する()
    {
        const string text = """
            negative
            1
            -2/1
            """;

        Assert.False(ScalaFileParser.TryParse(text, out _));
    }

    [Fact]
    public static void TryParse_tunファイルは失敗する()
    {
        const string text = """
            [Tuning]
            note 0 = 50
            """;

        Assert.False(ScalaFileParser.TryParse(text, out _));
    }
}
