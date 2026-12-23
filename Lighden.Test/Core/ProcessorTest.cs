using Lighden.Core;

namespace Lighden.Test.Core;

public static class ProcessorTest
{
    private const double SampleRate = 48000.0;
    private const int SampleCount = 4800;
    private const short NotePitch = 60;

    /// <summary>チャンネル 1 だけ音高を変えたモデルで、指定したチャンネルのノートを発音した結果を取得します。</summary>
    private static float[] RenderNote(bool mpeMode, short channel)
    {
        var model = new LighdenModel();
        model.Tuning.Channel1.Pitch060 = 67.0;
        model.Tuning.MpeMode = mpeMode;
        var processor = new Processor(model, SampleRate);
        processor.OnActive(true);
        processor.ReserveNote(new(new MidiNote(channel, NotePitch, 1f), 0));

        var left = new float[SampleCount];
        var right = new float[SampleCount];
        processor.ProcessMain(left, right);
        return left;
    }

    /// <summary>1 つのノートを、チューニングとピッチベンドを指定して発音した結果を取得します。</summary>
    private static float[] RenderBentNote(short channel, double notePitch, Action<LighdenModel> setPitchBend)
    {
        var model = new LighdenModel();
        model.Tuning.Channel1.Pitch060 = notePitch;
        model.Tuning.MpeMode = true;
        setPitchBend(model);
        var processor = new Processor(model, SampleRate);
        processor.OnActive(true);
        processor.ReserveNote(new(new MidiNote(channel, NotePitch, 1f), 0));

        var left = new float[SampleCount];
        var right = new float[SampleCount];
        processor.ProcessMain(left, right);
        return left;
    }

    [Fact]
    public static void ProcessMain_MPEモードではメンバーチャンネルのピッチベンドが48半音の幅でそのチャンネルだけにかかる()
    {
        static void SetPitchBend(LighdenModel model) => model.Tuning.MpePitchBend.PitchBendChannel5 = 0.25f;

        Assert.Equal(RenderBentNote(4, 72.0, _ => { }), RenderBentNote(4, 60.0, SetPitchBend));
        Assert.Equal(RenderBentNote(5, 60.0, _ => { }), RenderBentNote(5, 60.0, SetPitchBend));
        Assert.Equal(RenderBentNote(0, 60.0, _ => { }), RenderBentNote(0, 60.0, SetPitchBend));
    }

    [Theory]
    [InlineData(0, 62.0)]
    [InlineData(4, 74.0)]
    public static void ProcessMain_MPEモードではマスターチャンネルのピッチベンドが2半音の幅で全チャンネルに加算される(short channel, double expectedPitch)
    {
        static void SetPitchBend(LighdenModel model)
        {
            model.Primary.PitchBend = 1f;
            model.Tuning.MpePitchBend.PitchBendChannel5 = 0.25f;
        }

        Assert.Equal(RenderBentNote(channel, expectedPitch, _ => { }), RenderBentNote(channel, 60.0, SetPitchBend));
    }

    [Fact]
    public static void ProcessMain_MPEモードがOFFの場合はピッチベンドが12半音の幅で全チャンネルにかかりメンバーチャンネルの値は使わない()
    {
        var expected = RenderBentNote(4, 72.0, model => model.Tuning.Channel5.Pitch060 = 72.0);

        var actual = RenderBentNote(4, 60.0, model =>
        {
            model.Tuning.MpeMode = false;
            model.Primary.PitchBend = 1f;
            model.Tuning.MpePitchBend.PitchBendChannel5 = 0.5f;
        });

        Assert.Equal(expected, actual);
    }

    [Fact]
    public static void ProcessMain_MPEモードがONの場合は他のチャンネルのノートもチャンネル1と同じ音になる()
    {
        var expected = RenderNote(mpeMode: false, channel: 0);

        Assert.Contains(expected, sample => sample != 0f);
        Assert.NotEqual(expected, RenderNote(mpeMode: false, channel: 4));
        Assert.Equal(expected, RenderNote(mpeMode: true, channel: 4));
    }
}
