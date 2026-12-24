using Lighden.Core;

namespace Lighden.Test.Core;

public static class LighdenModelExtensionsTest
{
    private const short NotePitch = 60;
    private const double Channel1Pitch = 60.5;
    private const double Channel2Pitch = 61.25;

    private static LighdenModel CreateTunedModel(bool mpeMode)
    {
        var model = new LighdenModel();
        model.Tuning.Channel1.Pitch060 = Channel1Pitch;
        model.Tuning.Channel2.Pitch060 = Channel2Pitch;
        model.Tuning.Mpe.MpeMode = mpeMode;
        return model;
    }

    [Fact]
    public static void GetNotePitch_MPEモードの既定値はOFFでチャンネルごとのチューニングを使う()
    {
        Assert.False(new LighdenModel().Tuning.Mpe.MpeMode);

        var tuning = CreateTunedModel(mpeMode: false).Tuning;

        Assert.Equal(Channel1Pitch, tuning.GetNotePitch(new MidiNote(0, NotePitch, 1f)));
        Assert.Equal(Channel2Pitch, tuning.GetNotePitch(new MidiNote(1, NotePitch, 1f)));
        Assert.Equal(NotePitch, tuning.GetNotePitch(new MidiNote(15, NotePitch, 1f)));
    }

    [Fact]
    public static void GetNotePitch_MPEモードがONの場合は全チャンネルでチャンネル1のチューニングを使う()
    {
        var tuning = CreateTunedModel(mpeMode: true).Tuning;

        Assert.All(
            Enumerable.Range(0, 16),
            channel => Assert.Equal(Channel1Pitch, tuning.GetNotePitch(new MidiNote((short)channel, NotePitch, 1f))));
    }
}
