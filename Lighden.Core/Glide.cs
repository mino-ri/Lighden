using System.Runtime.CompilerServices;
using Lighden.Metadata;

namespace Lighden.Core;

[AudioTiming]
[method: InitTiming]
internal struct Glide(GlideConfig glideConfig)
{
    private const double Threshold = 1.0 / 128.0;
    private readonly GlideConfig _config = glideConfig;
    private double _target;
    private double _current;

    [AudioTiming]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetTarget(double value)
    {
        _target = value;
    }

    [AudioTiming]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Reset(double value)
    {
        _target = value;
        _current = value;
    }

    [AudioTiming]
    public double TickAndRender()
    {
        var diff = _target - _current;
        if (Math.Abs(diff) <= Threshold)
        {
            _current = _target;
            return _current;
        }

        _current += diff * _config.GlideRate;
        return _current;
    }
}

[EventTiming]
[method: InitTiming]
internal class GlideConfig(ILighdenModel model, double sampleRate)
{
    private readonly ILighdenModel _unit = model;
    private int _glide;
    public double SampleRate = sampleRate;
    public bool Enable = model.Glide > 0;
    public bool Polyphony = model.Glide < 0;
    public int PitchShift = model.Octave * 12;
    public double GlideRate = MathT.GetGlideRate(model.Glide, sampleRate);

    [EventTiming]
    public void Recalculate(double sampleRate)
    {
        PitchShift = _unit.Octave * 12;

        var glide = _unit.Glide;
        if (_glide == glide && SampleRate == sampleRate) return;

        _glide = glide;
        SampleRate = sampleRate;

        Enable = _glide > 0;
        Polyphony = _glide < 0;
        if (_glide > 0)
        {
            GlideRate = MathT.GetGlideRate(_unit.Glide, sampleRate);
        }
    }
}
