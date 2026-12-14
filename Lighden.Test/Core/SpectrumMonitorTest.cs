using System.Diagnostics;
using Lighden.Core;

namespace Lighden.Test.Core;

public static class SpectrumMonitorTest
{
    private const float Tolerance = 1e-6f;
    // SpectrumMonitor は 1 ms 刻みで時間を進め、エンベロープの状態遷移ごとに最大 1 刻み分遅れるため、経過時間に依存する値はその分の誤差を許容する
    private const float EnvelopeTimingTolerance = 0.02f;
    private const int MinimumEnvelopeTime = 0;
    private const int MaximumEnvelopeTime = 80;
    private const int PolyphonyGlide = -1;

    private static long Milliseconds(int milliseconds) => Stopwatch.Frequency * milliseconds / 1000;

    private static MidiNote NoteOn(short pitch) => new(0, pitch, 1f);

    private static MidiNote NoteOff(short pitch) => new(0, pitch, MidiNote.OffVelocity);

    /// <summary>アタックが一瞬で終わり、その後はノートオフまでレベル 1 を保つモデルを作成します。</summary>
    private static LighdenModel CreateSustainedModel()
    {
        var model = new LighdenModel();
        model.Envelope.AttackTime = MinimumEnvelopeTime;
        model.Envelope.DecayTime = MaximumEnvelopeTime;
        model.Envelope.LoopTime = MaximumEnvelopeTime;
        model.Envelope.ReleaseTime = MinimumEnvelopeTime;
        model.Envelope.AttackLevel = 1.0;
        model.Envelope.SustainLevel = 1.0;
        model.Envelope.LoopLevel = 1.0;
        return model;
    }

    private static float[] Render(SpectrumMonitor monitor, int milliseconds)
    {
        var result = new float[SpectrumMonitor.PartialCount];
        monitor.Render(Milliseconds(milliseconds), result);
        return result;
    }

    [Fact]
    public static void Render_ノートを受け取っていない場合は全て0になる()
    {
        var monitor = new SpectrumMonitor(CreateSustainedModel(), 0);

        Assert.All(Render(monitor, 10), value => Assert.Equal(0f, value));
    }

    [Fact]
    public static void Render_バランスが1の場合はAの倍音レベルにエンベロープのレベルを掛けた値になる()
    {
        var model = CreateSustainedModel();
        model.Envelope.AttackLevel = 0.5;
        model.Envelope.SustainLevel = 0.5;
        model.Envelope.LoopLevel = 0.5;
        var monitor = new SpectrumMonitor(model, 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));
        var result = Render(monitor, 10);

        // 既定ではフィルターは掛かっていない
        Assert.Equal(model.OscillatorSpectrumA.Level001 * 0.5f, result[0], Tolerance);
        Assert.Equal(model.OscillatorSpectrumA.Level002 * 0.5f, result[1], Tolerance);
        Assert.Equal(model.OscillatorSpectrumA.Level256 * 0.5f, result[255], Tolerance);
    }

    [Fact]
    public static void Render_バランスが0の場合はBの倍音レベルを使う()
    {
        var model = CreateSustainedModel();
        model.Envelope.InitialBalance = 0.0;
        model.OscillatorSpectrumA.Level002 = 0f;
        model.OscillatorSpectrumB.Level002 = 1f;
        var monitor = new SpectrumMonitor(model, 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));
        var result = Render(monitor, 10);

        Assert.Equal(1f, result[1], Tolerance);
    }

    [Fact]
    public static void Render_アタック中は経過時間に応じてレベルが上がる()
    {
        var model = CreateSustainedModel();
        // アタック時間 100 ms
        model.Envelope.AttackTime = 40;
        var monitor = new SpectrumMonitor(model, 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));

        Assert.Equal(0.5f, Render(monitor, 50)[0], EnvelopeTimingTolerance);
    }

    [Fact]
    public static void Render_ノートオフ後にリリースが終わると全て0になる()
    {
        var monitor = new SpectrumMonitor(CreateSustainedModel(), 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));
        monitor.AddNote(NoteOff(60), Milliseconds(10));

        Assert.All(Render(monitor, 20), value => Assert.Equal(0f, value));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(PolyphonyGlide)]
    public static void Render_最新ノートがノートオフされると押鍵中の他のノートを表示する(int glide)
    {
        var model = CreateSustainedModel();
        model.Primary.Glide = glide;
        var monitor = new SpectrumMonitor(model, 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));
        monitor.AddNote(NoteOn(62), Milliseconds(10));
        monitor.AddNote(NoteOff(62), Milliseconds(20));

        Assert.Equal(1f, Render(monitor, 30)[0], Tolerance);
    }

    [Fact]
    public static void Render_複音モードでは最新ノートの発音開始からの経過時間で算出する()
    {
        var model = CreateSustainedModel();
        model.Primary.Glide = PolyphonyGlide;
        // アタック時間 100 ms
        model.Envelope.AttackTime = 40;
        var monitor = new SpectrumMonitor(model, 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));
        monitor.AddNote(NoteOn(62), Milliseconds(100));

        Assert.Equal(0.5f, Render(monitor, 150)[0], EnvelopeTimingTolerance);
    }

    [Fact]
    public static void Render_単音モードでは押鍵中に次のノートを受け取ってもエンベロープが続く()
    {
        var model = CreateSustainedModel();
        // アタック時間 100 ms
        model.Envelope.AttackTime = 40;
        var monitor = new SpectrumMonitor(model, 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));
        monitor.AddNote(NoteOn(62), Milliseconds(50));

        Assert.Equal(1f, Render(monitor, 150)[0], Tolerance);
    }
    // 区間の長さが 1 秒 (10^(60/20-3)) になるエンベロープ時間
    private const int OneSecondEnvelopeTime = 60;

    private static LighdenModel CreateOneSecondSectionModel(EnvelopLoopType loopType)
    {
        var model = new LighdenModel();
        model.Envelope.AttackTime = OneSecondEnvelopeTime;
        model.Envelope.DecayTime = OneSecondEnvelopeTime;
        model.Envelope.LoopTime = OneSecondEnvelopeTime;
        model.Envelope.ReleaseTime = OneSecondEnvelopeTime;
        model.Envelope.EnvelopLoopType = loopType;
        return model;
    }

    [Fact]
    public static void GetEnvelopePosition_ノートを受け取っていない場合はnullになる()
    {
        var monitor = new SpectrumMonitor(CreateOneSecondSectionModel(EnvelopLoopType.Straight), 0);

        Assert.Null(monitor.GetEnvelopePosition(Milliseconds(10)));
    }

    [Theory]
    [InlineData(500, 0.5)]
    [InlineData(1500, 1.5)]
    [InlineData(2500, 2.5)]
    [InlineData(5000, 3.0)]
    public static void GetEnvelopePosition_押鍵中は区間番号に区間内の進行度を加えた値になる(int milliseconds, double expected)
    {
        var monitor = new SpectrumMonitor(CreateOneSecondSectionModel(EnvelopLoopType.Straight), 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));

        Assert.Equal(expected, monitor.GetEnvelopePosition(Milliseconds(milliseconds))!.Value, EnvelopeTimingTolerance);
    }

    [Fact]
    public static void GetEnvelopePosition_ターンのループで折り返すと位置が戻る()
    {
        var monitor = new SpectrumMonitor(CreateOneSecondSectionModel(EnvelopLoopType.Turn), 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));

        Assert.Equal(2.75, monitor.GetEnvelopePosition(Milliseconds(3250))!.Value, EnvelopeTimingTolerance);
    }

    [Theory]
    // 2 + (sin(π/2 · (2p - 1)) + 1) / 2 (p はループ区間内の経過時間の比)
    [InlineData(2250, 2.0 + 0.1464466)]
    [InlineData(2500, 2.5)]
    [InlineData(3250, 2.0 + 0.8535534)]
    public static void GetEnvelopePosition_サインのループでは正弦波状に動く(int milliseconds, double expected)
    {
        var monitor = new SpectrumMonitor(CreateOneSecondSectionModel(EnvelopLoopType.Sin), 0);

        monitor.AddNote(NoteOn(60), Milliseconds(0));

        Assert.Equal(expected, monitor.GetEnvelopePosition(Milliseconds(milliseconds))!.Value, EnvelopeTimingTolerance);
    }

    [Fact]
    public static void GetEnvelopePosition_ノートオフ後はリリース区間になりリリースが終わるとnullになる()
    {
        var monitor = new SpectrumMonitor(CreateOneSecondSectionModel(EnvelopLoopType.Straight), 0);
        monitor.AddNote(NoteOn(60), Milliseconds(0));

        monitor.AddNote(NoteOff(60), Milliseconds(500));

        Assert.Equal(3.5, monitor.GetEnvelopePosition(Milliseconds(1000))!.Value, EnvelopeTimingTolerance);
        Assert.Null(monitor.GetEnvelopePosition(Milliseconds(2000)));
    }
}
