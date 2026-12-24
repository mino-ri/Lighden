using Lighden.Core;

namespace Lighden.View.SnapshotTest;

/// <summary>ページ全体の表示を基準画像と比較するテスト。座標は <see cref="LighdenPageFixture"/> のデザイン上のピクセル座標です。</summary>
public static class PageSnapshotTest
{
    // 左上のタブ切り替え (monitor / A / B / tuning) の各ボタンの中心
    private const float SpectrumTabX = 140f;
    private const float MonitorTabY = 100f;
    private const float ATabY = 220f;
    private const float BTabY = 340f;
    private const float TuningTabY = 460f;

    // A, B タブの右側のタブ切り替え (template / partial / filter) の各ボタンの中心
    private const float OscillatorTabX = 1913f;
    private const float TemplateTabY = 100f;
    private const float FilterTabY = 340f;

    // 左下のタブ切り替え (level / A/B / pitch) の各ボタンの中心
    private const float EnvelopeTabX = 140f;
    private const float BalanceTabY = 820f;
    private const float PitchTabY = 940f;

    // glide ノブの中心
    private const float GlideKnobX = 160f;
    private const float GlideKnobY = 1150f;

    // tuning タブのチャンネル 1 のドロップ領域の中心
    private const float TuningChannel1X = 352f;
    private const float TuningChannel1Y = 184f;

    // tuning タブのチャンネル 2 のドロップ領域の中心
    private const float TuningChannel2X = 517f;
    private const float TuningChannel2Y = 145f;

    // tuning タブの MPE ボタンの中心
    private const float MpeButtonX = 1748f;
    private const float MpeButtonY = 280f;

    [Fact]
    public static void 初期表示()
    {
        using var fixture = new LighdenPageFixture();

        fixture.MatchSnapshot("Initial");
    }

    [Theory]
    [InlineData(ATabY, "TabA")]
    [InlineData(BTabY, "TabB")]
    [InlineData(TuningTabY, "TabTuning")]
    public static void スペクトル側のタブを切り替える(float tabY, string name)
    {
        using var fixture = new LighdenPageFixture();

        fixture.Click(SpectrumTabX, tabY);

        fixture.MatchSnapshot(name);
    }

    [Theory]
    [InlineData(TemplateTabY, "TabATemplate")]
    [InlineData(FilterTabY, "TabAFilter")]
    public static void タブAの中のタブを切り替える(float tabY, string name)
    {
        using var fixture = new LighdenPageFixture();
        fixture.Click(SpectrumTabX, ATabY);

        fixture.Click(OscillatorTabX, tabY);

        fixture.MatchSnapshot(name);
    }

    [Theory]
    [InlineData(BalanceTabY, "EnvelopeBalance")]
    [InlineData(PitchTabY, "EnvelopePitch")]
    public static void エンベロープ側のタブを切り替える(float tabY, string name)
    {
        using var fixture = new LighdenPageFixture();

        fixture.Click(EnvelopeTabX, tabY);

        fixture.MatchSnapshot(name);
    }

    [Fact]
    public static void タブにマウスカーソルを重ねると強調表示する()
    {
        using var fixture = new LighdenPageFixture();

        fixture.MouseMove(SpectrumTabX, BTabY);

        fixture.MatchSnapshot("TabHover");
    }

    [Fact]
    public static void ノブを上へドラッグすると値が増えて回転する()
    {
        using var fixture = new LighdenPageFixture();
        var before = fixture.Model.Primary.GlideParameter.PlainValue;

        fixture.Drag(GlideKnobX, GlideKnobY, GlideKnobX, GlideKnobY - 60f);

        Assert.True(fixture.Model.Primary.GlideParameter.PlainValue > before);
        fixture.MatchSnapshot("KnobDragged");
    }

    [Fact]
    public static void ノブの上でホイールを回すと値が増えて回転する()
    {
        using var fixture = new LighdenPageFixture();
        var before = fixture.Model.Primary.GlideParameter.PlainValue;

        Assert.True(fixture.Wheel(GlideKnobX, GlideKnobY, 3f));

        Assert.True(fixture.Model.Primary.GlideParameter.PlainValue > before);
        fixture.MatchSnapshot("KnobWheel");
    }

    [Fact]
    public static void チューニングファイルをドラッグ中はドロップ領域を強調表示する()
    {
        using var fixture = new LighdenPageFixture();
        fixture.Click(SpectrumTabX, TuningTabY);

        Assert.True(fixture.DragOver(TuningChannel1X, TuningChannel1Y));

        fixture.MatchSnapshot("TuningDragOver");
    }

    [Fact]
    public static void チューニングファイルをドロップすると設定済みの表示になる()
    {
        using var fixture = new LighdenPageFixture();
        fixture.Click(SpectrumTabX, TuningTabY);
        fixture.DragOver(TuningChannel1X, TuningChannel1Y);

        Assert.True(fixture.DropText(TuningChannel1X, TuningChannel1Y, """
            [Tuning]
            note 60 = 6050
            """));

        fixture.MatchSnapshot("TuningDropped");
    }

    [Fact]
    public static void MPEボタンを押すとMPEモードがONになりチャンネル2以降のドロップ領域が非表示になる()
    {
        using var fixture = new LighdenPageFixture();
        fixture.Click(SpectrumTabX, TuningTabY);
        fixture.RenderUntilIdle();

        fixture.Click(MpeButtonX, MpeButtonY);

        Assert.True(fixture.Model.Tuning.Mpe.MpeMode);
        Assert.True(fixture.DragOver(TuningChannel1X, TuningChannel1Y));
        Assert.False(fixture.DragOver(TuningChannel2X, TuningChannel2Y));
        Assert.False(fixture.DropText(TuningChannel2X, TuningChannel2Y, "[Tuning]\nnote 60 = 6050"));
        Assert.Equal(60.0, fixture.Model.Tuning.Channel2.Pitch060);
        fixture.MouseMove(MpeButtonX, 1250f);
        fixture.MatchSnapshot("TuningMpe");
    }

    [Fact]
    public static void MPEボタンをもう一度押すとMPEモードがOFFになりチャンネル2以降のドロップ領域が使える()
    {
        using var fixture = new LighdenPageFixture();
        fixture.Click(SpectrumTabX, TuningTabY);
        fixture.Click(MpeButtonX, MpeButtonY);

        fixture.Click(MpeButtonX, MpeButtonY);

        Assert.False(fixture.Model.Tuning.Mpe.MpeMode);
        Assert.True(fixture.DragOver(TuningChannel2X, TuningChannel2Y));
    }

    [Theory]
    [InlineData(false, "TuningMpeOffHover")]
    [InlineData(true, "TuningMpeOnHover")]
    public static void MPEボタンにマウスカーソルを重ねると強調表示する(bool mpeMode, string name)
    {
        using var fixture = new LighdenPageFixture();
        fixture.Model.Tuning.Mpe.MpeMode = mpeMode;
        fixture.Click(SpectrumTabX, TuningTabY);

        fixture.MouseMove(MpeButtonX, MpeButtonY);

        fixture.MatchSnapshot(name);
    }

    [Fact]
    public static void ノートを受け取るとモニターに鳴っている音のスペクトルを表示する()
    {
        using var fixture = new LighdenPageFixture();

        fixture.SpectrumMonitor.AddNote(new MidiNote(0, 60, 1f), fixture.TimeProvider.GetTimestamp());
        fixture.TimeProvider.Advance(TimeSpan.FromMilliseconds(500));

        fixture.MatchSnapshot("MonitorNoteOn");
    }
    [Theory]
    [InlineData(EnvelopLoopType.Straight, 1500, null, "EnvelopeArrowDecay")]
    [InlineData(EnvelopLoopType.Straight, 4000, 3500, "EnvelopeArrowRelease")]
    // Sin のループ区間では矢印が正弦波状に動き、区間の 1/4 の時点ではまだ始点寄りにある
    [InlineData(EnvelopLoopType.Sin, 2250, null, "EnvelopeArrowSinQuarter")]
    [InlineData(EnvelopLoopType.Sin, 2500, null, "EnvelopeArrowSinHalf")]
    public static void ノートを受け取るとエンベロープの再生位置に矢印を表示する(EnvelopLoopType loopType, int elapsedMilliseconds, int? noteOffMilliseconds, string name)
    {
        // 各区間の長さを 1 秒 (10^(60/20-3)) にする
        const int OneSecondEnvelopeTime = 60;
        using var fixture = new LighdenPageFixture();
        fixture.Model.Envelope.AttackTime = OneSecondEnvelopeTime;
        fixture.Model.Envelope.DecayTime = OneSecondEnvelopeTime;
        fixture.Model.Envelope.LoopTime = OneSecondEnvelopeTime;
        fixture.Model.Envelope.ReleaseTime = OneSecondEnvelopeTime;
        fixture.Model.Envelope.EnvelopLoopType = loopType;
        var origin = fixture.TimeProvider.GetTimestamp();
        var frequency = fixture.TimeProvider.TimestampFrequency;

        fixture.SpectrumMonitor.AddNote(new MidiNote(0, 60, 1f), origin);
        if (noteOffMilliseconds is { } noteOff)
        {
            fixture.SpectrumMonitor.AddNote(new MidiNote(0, 60, MidiNote.OffVelocity), origin + frequency * noteOff / 1000);
        }

        fixture.TimeProvider.Advance(TimeSpan.FromMilliseconds(elapsedMilliseconds));

        fixture.MatchSnapshot(name);
    }
}
