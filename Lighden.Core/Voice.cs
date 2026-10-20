using Lighden.Metadata;

namespace Lighden.Core;

[EventTiming]
internal struct Voice(ConfigSet config)
{
    private readonly ConfigSet _config = config;
    private Oscillator _oscillator = new(config);

    public SynthVoice SynthVoice = new(config.Glide, config.Vibrato, config.TuningUnit);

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

        var (l, r) = _oscillator.TickAndRender(noteOn, SynthVoice.Delta);
        return (l * SynthVoice.Velocity, r * SynthVoice.Velocity);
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
