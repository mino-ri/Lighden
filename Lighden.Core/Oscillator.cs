using Lighden.Metadata;

namespace Lighden.Core;

[AudioTiming]
[method: InitTiming]
internal struct Oscillator(ConfigSet config)
{
    private readonly ConfigSet _config = config;
    double _phase;

    [AudioTiming]
    public (float left, float right) TickAndRender(bool noteOn, double delta)
    {
        if (!noteOn)
        {
            return (0f, 0f);
        }

        _phase += delta;
        _phase -= (int)_phase;
        var output = MathT.Sin((float)_phase);
        return (output, output);
    }

    [EventTiming]
    public void StartNote()
    {
        _phase = 0f;
    }

    [EventTiming]
    public void RestartNote()
    {
    }
}
