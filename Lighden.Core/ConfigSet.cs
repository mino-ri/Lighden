using Lighden.Metadata;

namespace Lighden.Core;


[EventTiming]
internal class ConfigSet(ILighdenModel model, double sampleRate)
{
    const double BendWidth = 12.0;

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
    public double PitchBend = model.Primary.PitchBend * BendWidth;

    public void Recalculate(double sampleRate)
    {
        Volume = _model.Primary.Volume * _model.Primary.Expression;
        PitchBend = _model.Primary.PitchBend * BendWidth;

        Glide.Recalculate(sampleRate);
        Vibrato.Recalculate(sampleRate);
        Oscillator.Recalculate();
        Envelope.Recalculate(sampleRate);
        EnvelopeLevel.Recalculate();
        EnvelopeBalance.Recalculate();
        EnvelopePitch.Recalculate();
    }
}
