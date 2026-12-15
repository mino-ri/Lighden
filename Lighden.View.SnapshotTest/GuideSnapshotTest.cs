using Lighden.Core;
using Lighden.View.SnapshotTest.Rendering;

namespace Lighden.View.SnapshotTest;

/// <summary>
/// 使い方ガイド (GUIDE.md, GUIDE-ja.md) に載せる画像を撮影するテスト。
/// 基準画像は Snapshots/Guide に置き、ガイドから直接参照します。
/// 座標は <see cref="LighdenPageFixture"/> のデザイン上のピクセル座標です。
/// </summary>
/// <remarks>
/// 実機では操作の間にもフレームが描画されるため、複数の操作の間で <see cref="LighdenPageFixture.RenderUntilIdle"/> を呼び出します。
/// 呼び出さないと、操作中に非表示になったタブのページへの再描画の要求が次のフレームで描画され、表示中のページの上に残ります。
/// </remarks>
public static class GuideSnapshotTest
{
    // 部分の画像はテクスチャと同じ解像度で撮影し、拡大せずに読めるようにする
    private const int DesignWidth = (int)LighdenPageFixture.DesignWidth;
    private const int DesignHeight = (int)LighdenPageFixture.DesignHeight;

    private const float SpectrumTabX = 140f;
    private const float ATabY = 220f;
    private const float TuningTabY = 460f;
    private const float OscillatorTabX = 1913f;
    private const float TemplateTabY = 100f;
    private const float PartialTabY = 220f;
    private const float FilterTabY = 340f;
    private const float EnvelopeTabX = 140f;
    private const float BalanceTabY = 820f;
    private const float PitchTabY = 940f;

    // テンプレート選択ボタン (Harmonics, Octaves, Primes, Pulse, FM, Random) の中心
    private const float TemplateButtonY = 100f;
    private const float PrimesTemplateX = 1372f;
    private const float PulseTemplateX = 1492f;

    // テンプレートの amount ノブの中心
    private const float TemplateAmountKnobX = 1611f;
    private const float TemplateAmountKnobY = 235f;

    private const float TuningChannel1X = 352f;
    private const float TuningChannel1Y = 184f;

    // 撮影範囲 (left, top, width, height)
    private static readonly (int Left, int Top, int Width, int Height) SpectrumArea = (0, 20, DesignWidth, 580);
    private static readonly (int Left, int Top, int Width, int Height) EnvelopeArea = (0, 590, DesignWidth, 470);
    private static readonly (int Left, int Top, int Width, int Height) KnobArea = (0, 1090, 1620, 180);

    private static void MatchArea(LighdenPageFixture fixture, (int Left, int Top, int Width, int Height) area, string name)
    {
        Snapshot.Match(fixture.Frame().Crop(area.Left, area.Top, area.Width, area.Height), "Guide/" + name);
    }

    private static void NoteOn(LighdenPageFixture fixture, int elapsedMilliseconds)
    {
        fixture.SpectrumMonitor.AddNote(new MidiNote(0, 60, 1f), fixture.TimeProvider.GetTimestamp());
        fixture.TimeProvider.Advance(TimeSpan.FromMilliseconds(elapsedMilliseconds));
    }

    [Fact]
    public static void 全体()
    {
        using var fixture = new LighdenPageFixture();
        NoteOn(fixture, 500);

        Snapshot.Match(fixture.Frame(), "Guide/Overview");
    }

    [Fact]
    public static void モニター()
    {
        using var fixture = new LighdenPageFixture(DesignWidth, DesignHeight);
        NoteOn(fixture, 500);

        MatchArea(fixture, SpectrumArea, "Monitor");
    }

    [Fact]
    public static void テンプレート()
    {
        using var fixture = new LighdenPageFixture(DesignWidth, DesignHeight);
        fixture.Click(SpectrumTabX, ATabY);
        fixture.RenderUntilIdle();
        fixture.Click(OscillatorTabX, TemplateTabY);
        fixture.RenderUntilIdle();
        fixture.Click(PrimesTemplateX, TemplateButtonY);
        fixture.RenderUntilIdle();
        fixture.Drag(TemplateAmountKnobX, TemplateAmountKnobY, TemplateAmountKnobX, TemplateAmountKnobY - 60f);

        MatchArea(fixture, SpectrumArea, "Template");
    }

    [Fact]
    public static void パーシャル()
    {
        using var fixture = new LighdenPageFixture(DesignWidth, DesignHeight);
        fixture.Click(SpectrumTabX, ATabY);
        fixture.RenderUntilIdle();
        fixture.Click(OscillatorTabX, TemplateTabY);
        fixture.RenderUntilIdle();
        fixture.Click(PulseTemplateX, TemplateButtonY);
        fixture.RenderUntilIdle();
        fixture.Click(OscillatorTabX, PartialTabY);

        MatchArea(fixture, SpectrumArea, "Partial");
    }

    [Fact]
    public static void フィルター()
    {
        using var fixture = new LighdenPageFixture(DesignWidth, DesignHeight);
        fixture.Model.OscillatorA.FilterCutoff = 36f;
        fixture.Model.OscillatorA.FilterLevel = 0.8f;
        fixture.Model.OscillatorA.LowCut = 0.25f;
        fixture.Model.OscillatorA.HighCut = 0.4f;
        fixture.Click(SpectrumTabX, ATabY);
        fixture.RenderUntilIdle();
        fixture.Click(OscillatorTabX, FilterTabY);

        MatchArea(fixture, SpectrumArea, "Filter");
    }

    [Fact]
    public static void チューニング()
    {
        using var fixture = new LighdenPageFixture(DesignWidth, DesignHeight);
        fixture.Click(SpectrumTabX, TuningTabY);
        fixture.RenderUntilIdle();
        fixture.DropText(TuningChannel1X, TuningChannel1Y, """
            [Tuning]
            note 60 = 6050
            """);

        MatchArea(fixture, SpectrumArea, "Tuning");
    }

    [Fact]
    public static void エンベロープのレベル()
    {
        using var fixture = new LighdenPageFixture(DesignWidth, DesignHeight);

        MatchArea(fixture, EnvelopeArea, "EnvelopeLevel");
    }

    [Fact]
    public static void エンベロープのバランス()
    {
        using var fixture = new LighdenPageFixture(DesignWidth, DesignHeight);
        fixture.Model.Envelope.InitialBalance = 1.0;
        fixture.Model.Envelope.SustainBalanceEnable = true;
        fixture.Model.Envelope.SustainBalance = 0.4;
        fixture.Model.Envelope.LoopBalanceEnable = true;
        fixture.Model.Envelope.LoopBalance = 0.0;
        fixture.Model.Envelope.EnvelopLoopType = EnvelopLoopType.Turn;
        fixture.Click(EnvelopeTabX, BalanceTabY);

        MatchArea(fixture, EnvelopeArea, "EnvelopeBalance");
    }

    [Fact]
    public static void エンベロープのピッチ()
    {
        using var fixture = new LighdenPageFixture(DesignWidth, DesignHeight);
        fixture.Model.Envelope.InitialPitch = 12.0;
        fixture.Model.Envelope.AttackPitchEnable = true;
        fixture.Model.Envelope.AttackPitch = 0.0;
        fixture.Model.Envelope.ReleasePitchEnable = true;
        fixture.Model.Envelope.ReleasePitch = -24.0;
        fixture.Click(EnvelopeTabX, PitchTabY);

        MatchArea(fixture, EnvelopeArea, "EnvelopePitch");
    }

    [Fact]
    public static void 下部のノブ()
    {
        using var fixture = new LighdenPageFixture(DesignWidth, DesignHeight);

        MatchArea(fixture, KnobArea, "Knobs");
    }
}
