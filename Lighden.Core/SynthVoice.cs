using Lighden.Metadata;

namespace Lighden.Core;

internal enum VoiceState
{
    Inactive = 0,
    Active = 1,
    Release = 2,
}

internal enum VoiceEvent
{
    /// <summary>イベントは発生しない</summary>
    None = 0,
    /// <summary>無音状態から発音状態に移行する</summary>
    StartNote = 1,
    /// <summary>リリース途中から発音状態に移行する</summary>
    RestartNote = 2,
}

/// <summary>
/// Midi ボイスのイベントを処理し、各ボイスの発生状態を管理します。
/// </summary>
[AudioTiming]
[method: InitTiming]
internal struct SynthVoice(GlideConfig glideConfig, VibratoConfig vibratoConfig, ITuningUnit tuningUnit)
{
    private readonly GlideConfig _glideConfig = glideConfig;
    private readonly VibratoConfig _vibratoConfig = vibratoConfig;
    private readonly ITuningUnit _tuningUnit = tuningUnit;
    private int _channelIndex = -1;
    private int _pitchIndex = -1;
    private double _notePitch;
    private double _basePitch;
    public VoiceState State;
    public float Velocity;
    public double Pitch;
    public double Delta;
    private Vibrato _vibrato = new(vibratoConfig);
    private Glide _pitchGlide = new(glideConfig);
    private Glide _velocityGlide = new(glideConfig);

    [AudioTiming]
    public VoiceEvent Tick(in MidiVoice midi, double pitchBend)
    {
        VoiceEvent result;
        var oldPitch = Pitch;
        if (midi.Note.IsOn)
        {
            var oldState = State;
            State = VoiceState.Active;
            if (oldState != VoiceState.Active || _channelIndex != midi.Note.Channel || _pitchIndex != midi.Note.Pitch)
            {
                _channelIndex = midi.Note.Channel;
                _pitchIndex = midi.Note.Pitch;
                _notePitch = _tuningUnit.Channel(midi.Note.Channel).GetPitch(midi.Note.Pitch);
            }

            var targetPitch = _notePitch + _glideConfig.PitchShift + pitchBend;
            var targetVelocity = midi.Note.Velocity;
            if (!_glideConfig.Enable || oldState != VoiceState.Active)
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

            if (oldState != VoiceState.Active)
            {
                // EVENT CALL
                _vibrato.Reset();
            }

            result = oldState switch
            {
                VoiceState.Inactive => VoiceEvent.StartNote,
                VoiceState.Release => VoiceEvent.RestartNote,
                _ => VoiceEvent.None,
            };
        }
        else
        {
            if (State == VoiceState.Active)
            {
                State = VoiceState.Release;
            }

            result = VoiceEvent.None;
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
            Pitch = _basePitch + vibratoPitch;
        }
        else
        {
            Pitch = _basePitch;
        }

        if (Pitch != oldPitch)
        {
            Delta = MathT.PitchToDelta(Pitch, _glideConfig.SampleRate);
        }

        return result;
    }
}
