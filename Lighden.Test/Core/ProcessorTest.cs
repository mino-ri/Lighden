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

    [Fact]
    public static void ProcessMain_MPEモードがONの場合は他のチャンネルのノートもチャンネル1と同じ音になる()
    {
        var expected = RenderNote(mpeMode: false, channel: 0);

        Assert.Contains(expected, sample => sample != 0f);
        Assert.NotEqual(expected, RenderNote(mpeMode: false, channel: 4));
        Assert.Equal(expected, RenderNote(mpeMode: true, channel: 4));
    }
}
