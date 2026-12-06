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
internal class VibratoConfig(IPrimaryUnit unit, double sampleRate)
{
    private readonly IPrimaryUnit _unit = unit;
    public double VibratoDelta = unit.VibratoRate / sampleRate;
    public double VibratoWidth = unit.VibratoWidth;
    public bool IsOn = unit.VibratoRate > 0f && unit.VibratoWidth > 0f;

    [EventTiming]
    public void Recalculate(double sampleRate)
    {
        var vibratoRate = _unit.VibratoRate;
        VibratoDelta = vibratoRate / sampleRate;
        VibratoWidth = _unit.VibratoWidth;
        IsOn = vibratoRate > 0f && VibratoWidth > 0f;
    }
}
