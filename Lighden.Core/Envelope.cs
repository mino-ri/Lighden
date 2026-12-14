using System.Runtime.CompilerServices;
using Lighden.Metadata;

namespace Lighden.Core;

internal enum VoiceEvent
{
    /// <summary>イベントは発生しない</summary>
    None = 0,
    /// <summary>無音状態から発音状態に移行する</summary>
    StartNote = 1,
    /// <summary>リリース途中から発音状態に移行する</summary>
    RestartNote = 2,
    /// <summary>発音状態が完了する</summary>
    NoteOff = 3,
}

[AudioTiming]
[method: InitTiming]
internal struct Envelope(EnvelopeConfig config, EnvelopePointConfig pointConfig)
{
    private readonly EnvelopeConfig _config = config;
    private EnvelopeValue _envValue = new(pointConfig);
    private double _phase;

    public double Value;
    public EnvelopeState State = EnvelopeState.NoteOff;

    /// <summary>現在の状態の区間内での進行度。0 以上 1 以下。</summary>
    public readonly double Phase => _phase;

    /// <summary>ループ区間で値の補間に使う進行度。Sin のループでは <see cref="Phase"/> を正弦波状に変換した値になる。</summary>
    public readonly double LoopValuePhase => _config.LoopType == EnvelopLoopType.Sin ? MathT.TriToSin((float)(_phase * 2.0 - 1.0)) * 0.5 + 0.5 : _phase;

    [AudioTiming]
    public VoiceEvent Tick(bool noteOn)
    {
        var isActive = noteOn || !pointConfig.ReleaseEnable;
        switch (State)
        {
            case EnvelopeState.NoteOff:
                if (noteOn)
                {
                    TransferState(EnvelopeState.Attack);
                    return VoiceEvent.StartNote;
                }
                return VoiceEvent.None;

            case EnvelopeState.Attack or EnvelopeState.Reattack:
                if (isActive)
                {
                    _phase += _config.AttackRate;
                    if (_phase >= 1.0)
                    {
                        TransferState(EnvelopeState.Decay);
                    }
                }
                else
                {
                    TransferState(EnvelopeState.Release);
                }
                Tick();
                return VoiceEvent.None;

            case EnvelopeState.Decay:
                if (isActive)
                {
                    _phase += _config.DecayRate;
                    if (_phase >= 1.0)
                    {
                        TransferState(EnvelopeState.Loop);
                    }
                }
                else
                {
                    TransferState(EnvelopeState.Release);
                }
                Tick();
                return VoiceEvent.None;

            case EnvelopeState.Loop:
                if (isActive)
                {
                    _phase += _config.LoopRate;
                    if (_phase >= 1.0)
                    {
                        switch (_config.LoopType)
                        {
                            case EnvelopLoopType.Straight:
                                _phase = 1.0;
                                break;

                            case EnvelopLoopType.Loop:
                                _phase -= (int)_phase;
                                break;

                            case EnvelopLoopType.Turn:
                                _phase = 1 + (int)_phase - _phase;
                                State = EnvelopeState.LoopBack;
                                break;

                            case EnvelopLoopType.Sin:
                                _phase = 1 + (int)_phase - _phase;
                                State = EnvelopeState.LoopBack;
                                break;
                        }
                    }
                }
                else
                {
                    TransferState(EnvelopeState.Release);
                }
                TickInLoop();
                return VoiceEvent.None;

            case EnvelopeState.LoopBack:
                if (isActive)
                {
                    _phase -= _config.LoopRate;
                    if (_phase <= 0.0)
                    {
                        _phase = -_phase;
                        State = EnvelopeState.Loop;
                    }
                }
                else
                {
                    TransferState(EnvelopeState.Release);
                }
                TickInLoop();
                return VoiceEvent.None;

            case EnvelopeState.Release:
                if (isActive)
                {
                    TransferState(EnvelopeState.Reattack);
                    Tick();
                    return VoiceEvent.RestartNote;
                }
                else
                {
                    _phase += _config.ReleaseRate;
                    if (_phase >= 1.0)
                    {
                        TransferState(EnvelopeState.NoteOff);
                        return VoiceEvent.NoteOff;
                    }
                    Tick();
                    return VoiceEvent.None;
                }

            default:
                return VoiceEvent.None;
        }
    }

    [EventTiming]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Reset()
    {
        TransferState(EnvelopeState.NoteOff);
    }

    [EventTiming]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Restart()
    {
        State = EnvelopeState.Release;
    }

    [AudioTiming]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void TransferState(EnvelopeState state)
    {
        State = state;
        _phase = 0.0;
        _envValue.TransferState(State);
    }

    [AudioTiming]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Tick()
    {
        Value = _envValue.Render(_phase);
    }

    [AudioTiming]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void TickInLoop()
    {
        Value = _envValue.Render(LoopValuePhase);
    }
}

[AudioTiming]
[method: InitTiming]
internal struct EnvelopeValue(EnvelopePointConfig config)
{
    private readonly EnvelopePointConfig _config = config;
    private double _beforeValue;
    private double _delta;
    private double _currentValue;

    [AudioTiming]
    public void TransferState(EnvelopeState state)
    {
        switch (state)
        {
            case EnvelopeState.NoteOff:
                _delta = 0.0;
                _currentValue = _config.Initial;
                _beforeValue = _config.Initial;
                break;

            case EnvelopeState.Reattack:
                _beforeValue = _currentValue;
                _delta = _config.Attack - _beforeValue;
                break;

            case EnvelopeState.Attack:
                _currentValue = _config.Initial;
                _beforeValue = _currentValue;
                _delta = _config.Attack - _beforeValue;
                break;

            case EnvelopeState.Decay:
                _currentValue = _config.Attack;
                _beforeValue = _currentValue;
                _delta = _config.Sustain - _beforeValue;
                break;

            case EnvelopeState.Loop:
                _currentValue = _config.Sustain;
                _beforeValue = _currentValue;
                _delta = _config.Loop - _beforeValue;
                break;

            case EnvelopeState.LoopBack:
                // ループ中の currentValue と delta を使いまわす
                break;

            case EnvelopeState.Release:
                _beforeValue = _currentValue;
                _delta = _config.ReleaseEnable ? _config.Release - _beforeValue : 0;
                break;
        }
    }

    [AudioTiming]
    public double Render(double phase)
    {
        return _currentValue = _beforeValue + _delta * phase;
    }
}

/// <summary>
/// エンベロープの現在の状態を表します。
/// </summary>
internal enum EnvelopeState
{
    NoteOff,
    Attack,
    Reattack, // 一度 NoteOff した後、リリースしきらない内に行われた Attack
    Decay,
    Loop,
    LoopBack,
    Release,
}

[EventTiming]
[method: InitTiming]
internal class EnvelopeConfig(IEnvelopeUnit unit, double sampleRate)
{
    private readonly IEnvelopeUnit _unit = unit;
    public EnvelopLoopType LoopType = unit.EnvelopLoopType;
    public double AttackRate = MathT.GetEnvelopeDelta(unit.AttackTime, sampleRate);
    public double DecayRate = MathT.GetEnvelopeDelta(unit.DecayTime, sampleRate);
    public double LoopRate = MathT.GetEnvelopeDelta(unit.LoopTime, sampleRate);
    public double ReleaseRate = MathT.GetEnvelopeDelta(unit.ReleaseTime, sampleRate);

    [EventTiming]
    public void Recalculate(double sampleRate)
    {
        LoopType = _unit.EnvelopLoopType;
        AttackRate = MathT.GetEnvelopeDelta(_unit.AttackTime, sampleRate);
        DecayRate = MathT.GetEnvelopeDelta(_unit.DecayTime, sampleRate);
        LoopRate = MathT.GetEnvelopeDelta(_unit.LoopTime, sampleRate);
        ReleaseRate = MathT.GetEnvelopeDelta(_unit.ReleaseTime, sampleRate);
    }
}

[EventTiming]
internal class EnvelopePointConfig
{
    private readonly IEnvelopeUnit _unit;
    private readonly EnvelopePointType _type;
    public double Initial;
    public double Attack;
    public double Sustain;
    public double Loop;
    public double Release;
    public bool ReleaseEnable;

    [InitTiming]
    public EnvelopePointConfig(IEnvelopeUnit unit, EnvelopePointType type)
    {
        _unit = unit;
        _type = type;
        Recalculate();
    }

    [EventTiming]
    public void Recalculate()
    {
        switch (_type)
        {
            case EnvelopePointType.Level:
                Initial = 0f;
                Attack = _unit.AttackLevel;
                Sustain = _unit.SustainLevel;
                Loop = _unit.LoopLevel;
                Release = 0f;
                ReleaseEnable = true;
                break;

            case EnvelopePointType.Balance:
                Initial = _unit.InitialBalance;
                Attack = _unit.AttackBalanceEnable ? _unit.AttackBalance : Initial;
                Sustain = _unit.SustainBalanceEnable ? _unit.SustainBalance : Attack;
                Loop = _unit.LoopBalanceEnable ? _unit.LoopBalance : Sustain;
                Release = _unit.ReleaseBalance;
                ReleaseEnable = _unit.ReleaseBalanceEnable;
                break;

            case EnvelopePointType.Pitch:
                Initial = _unit.InitialPitch;
                Attack = _unit.AttackPitchEnable ? _unit.AttackPitch : Initial;
                Sustain = _unit.SustainPitchEnable ? _unit.SustainPitch : Attack;
                Loop = _unit.LoopPitchEnable ? _unit.LoopPitch : Sustain;
                Release = _unit.ReleasePitch;
                ReleaseEnable = _unit.ReleasePitchEnable;
                break;
        }
    }
}

internal enum EnvelopePointType
{
    Level,
    Balance,
    Pitch,
}