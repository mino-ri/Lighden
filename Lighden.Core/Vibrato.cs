using Lighden.Metadata;

namespace Lighden.Core;

[AudioTiming]
[method: InitTiming]
internal struct Vibrato(VibratoConfig config)
{
    private readonly VibratoConfig _config = config;
    private double _phase;

    [AudioTiming]
    public double TickAndRender()
    {
        if (!_config.IsOn)
        {
            return 0;
        }

        _phase += _config.VibratoDelta;
        _phase -= (int)_phase;

        return MathT.Sin((float)_phase) * _config.VibratoWidth;
    }

    [EventTiming]
    public void Reset()
    {
        _phase = 0;
    }
}

[EventTiming]
[method: InitTiming]
internal class VibratoConfig(ILighdenModel model, double sampleRate)
{
    private readonly ILighdenModel _model = model;
    public double VibratoDelta = model.VibratoRate / sampleRate;
    public double VibratoWidth = model.VibratoWidth;
    public bool IsOn = model.VibratoRate > 0f && model.VibratoWidth > 0f;

    [EventTiming]
    public void Recalculate(double sampleRate)
    {
        var vibratoRate = _model.VibratoRate;
        VibratoDelta = vibratoRate / sampleRate;
        VibratoWidth = _model.VibratoWidth;
        IsOn = vibratoRate > 0f && VibratoWidth > 0f;
    }
}
