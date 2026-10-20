using Lighden.Metadata;

namespace Lighden.Core;


[EventTiming]
internal class ConfigSet(ILighdenModel model, double sampleRate)
{
    const double BendWidth = 12.0;

    private readonly ILighdenModel _model = model;
    private double _sampleRate = sampleRate;

    public readonly ITuningUnit TuningUnit = model.Tuning;
    public readonly GlideConfig Glide = new(model, sampleRate);
    public readonly VibratoConfig Vibrato = new(model, sampleRate);
    public float Volume = model.Volume * model.Expression;
    public double PitchBend = model.PitchBend * BendWidth;

    public void Recalculate(double sampleRate)
    {
        _sampleRate = sampleRate;
        Volume = _model.Volume * _model.Expression;
        PitchBend = _model.PitchBend * BendWidth;

        Glide.Recalculate(sampleRate);
        Vibrato.Recalculate(sampleRate);
    }
}
