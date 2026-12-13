using Lighden.Metadata;

namespace Lighden.Core;

internal enum VoiceState
{
    Inactive = 0,
    Active = 1,
    Release = 2,
}

/// <summary>
/// Midi ボイスのイベントを処理し、各ボイスの発生状態を管理します。
/// </summary>
[AudioTiming]
[method: InitTiming]
internal struct SynthVoice(ConfigSet configSet)
{
    private readonly GlideConfig _glideConfig = configSet.Glide;
    private readonly VibratoConfig _vibratoConfig = configSet.Vibrato;
    private readonly ITuningUnit _tuningUnit = configSet.TuningUnit;
    private int _channelIndex = -1;
    private int _pitchIndex = -1;
    private double _notePitch;
    private double _basePitch;
    public float Velocity;
    public double Pitch;
    public double Delta;
    private Vibrato _vibrato = new(configSet.Vibrato);
    private Glide _pitchGlide = new(configSet.Glide);
    private Glide _velocityGlide = new(configSet.Glide);
    public VoiceEnvelope Envelope = new(configSet.Envelope, configSet.EnvelopeLevel, configSet.EnvelopeBalance, configSet.EnvelopePitch);

    [AudioTiming]
    public VoiceEvent Tick(in MidiVoice midi, double pitchBend)
    {
        var oldPitch = Pitch;
        var result = Envelope.Tick(midi.Note.IsOn);

        if (midi.Note.IsOn)
        {
            var isNoteBeginning = result is VoiceEvent.StartNote or VoiceEvent.RestartNote;
            if (isNoteBeginning || _channelIndex != midi.Note.Channel || _pitchIndex != midi.Note.Pitch)
            {
                _channelIndex = midi.Note.Channel;
                _pitchIndex = midi.Note.Pitch;
                _notePitch = _tuningUnit.Channel(midi.Note.Channel).GetPitch(midi.Note.Pitch);
            }

            var targetPitch = _notePitch + _glideConfig.PitchShift + pitchBend;
            var targetVelocity = midi.Note.Velocity;
            if (!_glideConfig.Enable || isNoteBeginning)
            {
                _basePitch = targetPitch;
                Velocity = targetVelocity;
                // EVENT CALL
                _pitchGlide.Reset(targetPitch);
                // EVENT CALL
                _velocityGlide.Reset(targetVelocity);
            }
            else
            {
                _pitchGlide.SetTarget(targetPitch);
                _velocityGlide.SetTarget(targetVelocity);
            }

            if (isNoteBeginning)
            {
                // EVENT CALL
                _vibrato.Reset();
            }
        }

        if (_glideConfig.Enable)
        {
            Velocity = (float)_velocityGlide.TickAndRender();
            var newPitch = _pitchGlide.TickAndRender();
            _basePitch = newPitch;
        }

        if (_vibratoConfig.IsOn)
        {
            var vibratoPitch = _vibrato.TickAndRender();
            Pitch = _basePitch + vibratoPitch + Envelope.Pitch.Value;
        }
        else
        {
            Pitch = _basePitch + Envelope.Pitch.Value;
        }

        if (Pitch != oldPitch)
        {
            Delta = MathT.PitchToDelta(Pitch, _glideConfig.SampleRate);
        }

        return result;
    }
}
