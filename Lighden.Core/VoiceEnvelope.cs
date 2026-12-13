using Lighden.Metadata;

namespace Lighden.Core;

/// <summary>
/// 1つのボイスが持つレベル・バランス・ピッチのエンベロープを、レベルエンベロープの状態に連動させて進めます。
/// </summary>
[AudioTiming]
[method: InitTiming]
internal struct VoiceEnvelope(
    EnvelopeConfig config,
    EnvelopePointConfig levelConfig,
    EnvelopePointConfig balanceConfig,
    EnvelopePointConfig pitchConfig)
{
    public Envelope Level = new(config, levelConfig);
    public Envelope Balance = new(config, balanceConfig);
    public Envelope Pitch = new(config, pitchConfig);

    [AudioTiming]
    public VoiceEvent Tick(bool noteOn)
    {
        var result = Level.Tick(noteOn);
        switch (result)
        {
            case VoiceEvent.StartNote or VoiceEvent.NoteOff:
                // EVENT CALL
                Balance.Reset();
                // EVENT CALL
                Pitch.Reset();
                break;

            case VoiceEvent.RestartNote:
                // EVENT CALL
                Balance.Restart();
                // EVENT CALL
                Pitch.Restart();
                break;
        }

        if (Level.State != EnvelopeState.NoteOff)
        {
            Balance.Tick(noteOn);
            Pitch.Tick(noteOn);
        }

        return result;
    }
}
