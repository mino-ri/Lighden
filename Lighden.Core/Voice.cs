using Lighden.Metadata;

namespace Lighden.Core;

[EventTiming]
internal struct Voice(ConfigSet config)
{
    private readonly ConfigSet _config = config;
    private Oscillator _oscillator = new(config);

    public SynthVoice SynthVoice = new(config.Glide, config.TuningUnit);

    [AudioTiming]
    public (float left, float right) TickAndRender(in MidiVoice midi)
    {
        switch (SynthVoice.Tick(in midi, _config.PitchBend))
        {
            case VoiceEvent.StartNote:
                // EVENT CALL
                StartNote();
                break;
            case VoiceEvent.RestartNote:
                // EVENT CALL
                RestartNote();
                break;
        }

        if (SynthVoice.State == VoiceState.Inactive)
            return default;

        var noteOn = SynthVoice.State == VoiceState.Active;
        if (SynthVoice.State == VoiceState.Release /* && エンベロープ終了済み */)
        {
            SynthVoice.State = VoiceState.Inactive;
            return default;
        }

        return _oscillator.TickAndRender(noteOn, SynthVoice.Delta);
    }

    [EventTiming]
    private void StartNote()
    {
        _oscillator.StartNote();
    }

    [EventTiming]
    private void RestartNote()
    {
        _oscillator.RestartNote();
    }
}

[EventTiming]
internal class ConfigSet(ILighdenModel model, double sampleRate)
{
    const float BendWidth = 12f;

    private readonly ILighdenModel _model = model;
    private double _sampleRate = sampleRate;

    public readonly ITuningUnit TuningUnit = model.Tuning;
    public readonly GlideConfig Glide = new(model, sampleRate);
    public float Volume = model.Volume;
    public double PitchBend = model.PitchBend * BendWidth;

    public void Recalculate(double sampleRate)
    {
        _sampleRate = sampleRate;
        Volume = _model.Volume;
        PitchBend = _model.PitchBend * BendWidth;
        
        Glide.Recalculate(sampleRate);
    }
}
