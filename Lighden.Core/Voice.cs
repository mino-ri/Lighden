using Lighden.Metadata;

namespace Lighden.Core;

[EventTiming]
internal struct Voice(ConfigSet config)
{
    private readonly ConfigSet _config = config;
    private Oscillator _oscillator = new(config.Oscillator);
    private SynthVoice _synthVoice = new(config);

    [AudioTiming]
    public (float left, float right) TickAndRender(in MidiVoice midi)
    {
        switch (_synthVoice.Tick(in midi, _config.PitchBend))
        {
            case VoiceEvent.StartNote:
                // EVENT CALL
                StartNote();
                break;
        }

        if (_synthVoice.LevelEnvelope.State == EnvelopeState.NoteOff)
            return default;

        var (l, r) = _oscillator.TickAndRender(_synthVoice.Delta, (float)_synthVoice.BalanceEnvelope.Value);
        var level = (float)(_synthVoice.Velocity * _synthVoice.LevelEnvelope.Value);
        return (l * level, r * level);
    }

    [EventTiming]
    private void StartNote()
    {
        _oscillator.StartNote();
    }
}
