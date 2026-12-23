using Lighden.Metadata;

namespace Lighden.Core;


[EventTiming]
internal class ConfigSet(ILighdenModel model, double sampleRate)
{
    const int ChannelCount = 16;
    const double BendWidth = 12.0;
    // MPE の仕様で定められた、ピッチベンド幅の既定値
    const double MpeMasterBendWidth = 2.0;
    const double MpeMemberBendWidth = 48.0;

    private readonly ILighdenModel _model = model;

    public readonly ITuningUnit TuningUnit = model.Tuning;
    public readonly GlideConfig Glide = new(model.Primary, sampleRate);
    public readonly VibratoConfig Vibrato = new(model.Primary, sampleRate);
    public readonly OscillatorConfig Oscillator = new(model);
    public readonly EnvelopeConfig Envelope = new(model.Envelope, sampleRate);
    public readonly EnvelopePointConfig EnvelopeLevel = new(model.Envelope, EnvelopePointType.Level);
    public readonly EnvelopePointConfig EnvelopeBalance = new(model.Envelope, EnvelopePointType.Balance);
    public readonly EnvelopePointConfig EnvelopePitch = new(model.Envelope, EnvelopePointType.Pitch);

    public float Volume = model.Primary.Volume * model.Primary.Expression;
    /// <summary>チャンネルごとの、半音単位のピッチベンド。</summary>
    public readonly double[] PitchBends = new double[ChannelCount];

    public void Recalculate(double sampleRate)
    {
        Volume = _model.Primary.Volume * _model.Primary.Expression;
        RecalculatePitchBends();

        Glide.Recalculate(sampleRate);
        Vibrato.Recalculate(sampleRate);
        Oscillator.Recalculate();
        Envelope.Recalculate(sampleRate);
        EnvelopeLevel.Recalculate();
        EnvelopeBalance.Recalculate();
        EnvelopePitch.Recalculate();
    }

    [EventTiming]
    private void RecalculatePitchBends()
    {
        if (!TuningUnit.MpeMode)
        {
            Array.Fill(PitchBends, _model.Primary.PitchBend * BendWidth);
            return;
        }

        var masterPitchBend = _model.Primary.PitchBend * MpeMasterBendWidth;
        for (var i = 0; i < PitchBends.Length; i++)
        {
            PitchBends[i] = masterPitchBend + TuningUnit.MpePitchBend.GetMemberPitchBend(i) * MpeMemberBendWidth;
        }
    }
}
