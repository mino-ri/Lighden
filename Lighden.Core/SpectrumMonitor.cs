using System.Diagnostics;
using System.Runtime.Intrinsics;
using Lighden.Metadata;

namespace Lighden.Core;

/// <summary>
/// 最新1ノートで実際に鳴っている音の相対スペクトルを、プロセッサーとは独立に算出します。
/// ノートオン・ノートオフとその受信時刻から、<see cref="Processor"/> と同じ規則でボイスの割り当てとエンベロープを再現します。
/// Expression, Volume, Velocity, Pan, Stereo による音量変化と、音高の変化は反映しません。
/// 各メソッドは異なるスレッドから呼び出すことができます。
/// </summary>
[EventTiming]
public class SpectrumMonitor
{
    /// <summary>算出する倍音の数。</summary>
    public const int PartialCount = 256;

    // エンベロープを進める時間の刻み。描画間隔より十分に細かければよく、オーディオのサンプルレートに合わせる必要はない。
    // 刻みを粗くしているのは、エディターを閉じている間に進まなかった時間を後からまとめて進める際の負荷を抑えるため
    private const double SampleRate = 1000.0;

    private readonly ILighdenModel _model;
    private readonly Lock _lock = new();
    private readonly EnvelopeConfig _envelopeConfig;
    private readonly EnvelopePointConfig _levelConfig;
    private readonly EnvelopePointConfig _balanceConfig;
    private readonly EnvelopePointConfig _pitchConfig;
    private readonly GlideConfig _glideConfig;
    private readonly MidiVoiceContainer _container;
    private readonly VoiceEnvelope[] _envelopes;
    private readonly Vector256<float>[] _aLevels;
    private readonly Vector256<float>[] _bLevels;
    private readonly Vector256<float>[] _filterFactors;
    private readonly long _originTimestamp;
    private long _processedSampleCount;

    /// <param name="originTimestamp">時刻の基準とする、<see cref="Stopwatch.GetTimestamp"/> で得たタイムスタンプ。</param>
    [InitTiming]
    public SpectrumMonitor(ILighdenModel model, long originTimestamp)
    {
        _model = model;
        _envelopeConfig = new EnvelopeConfig(model.Envelope, SampleRate);
        _levelConfig = new EnvelopePointConfig(model.Envelope, EnvelopePointType.Level);
        _balanceConfig = new EnvelopePointConfig(model.Envelope, EnvelopePointType.Balance);
        _pitchConfig = new EnvelopePointConfig(model.Envelope, EnvelopePointType.Pitch);
        _glideConfig = new GlideConfig(model.Primary, SampleRate);
        _container = new MidiVoiceContainer(Processor.MaxVoices);
        _envelopes = new VoiceEnvelope[Processor.MaxVoices];
        for (var i = 0; i < _envelopes.Length; i++)
        {
            _envelopes[i] = new VoiceEnvelope(_envelopeConfig, _levelConfig, _balanceConfig, _pitchConfig);
        }

        _aLevels = MathT.CreateSequence();
        _bLevels = MathT.CreateSequence();
        _filterFactors = MathT.CreateSequence();
        _originTimestamp = originTimestamp;
    }

    /// <summary>ノートオンまたはノートオフを受け取ります。</summary>
    /// <param name="timestamp">ノートを受け取った時刻を表す、<see cref="Stopwatch.GetTimestamp"/> で得たタイムスタンプ。</param>
    [EventTiming]
    public void AddNote(in MidiNote note, long timestamp)
    {
        lock (_lock)
        {
            AdvanceTo(timestamp);
            _container.Reserve(new MidiEventReservation<MidiNote>(in note, 0));
        }
    }

    /// <summary>指定した時刻に鳴っている音の各倍音の音量を求めます。音が鳴っていない場合は全て 0 になります。</summary>
    /// <param name="timestamp">算出する時刻を表す、<see cref="Stopwatch.GetTimestamp"/> で得たタイムスタンプ。</param>
    /// <param name="result">長さが <see cref="PartialCount"/> の、各倍音の音量の格納先。</param>
    [EventTiming]
    public void Render(long timestamp, Span<float> result)
    {
        lock (_lock)
        {
            AdvanceTo(timestamp);

            ref readonly var envelope = ref _envelopes[_glideConfig.Polyphony ? _container.Selector.LatestIndex : 0];
            if (envelope.Level.State == EnvelopeState.NoteOff)
            {
                result.Clear();
                return;
            }

            var aBalance = (float)envelope.Balance.Value;
            var bBalance = 1f - aBalance;
            var unitA = _model.OscillatorA;
            var unitB = _model.OscillatorB;
            Oscillator.CalculateFilterFactors(
                aBalance * unitA.LowCut + bBalance * unitB.LowCut,
                aBalance * unitA.HighCut + bBalance * unitB.HighCut,
                (aBalance * unitA.FilterCutoff + bBalance * unitB.FilterCutoff) / 12f,
                aBalance * unitA.FilterLevel + bBalance * unitB.FilterLevel,
                _filterFactors);
            _model.OscillatorSpectrumA.ReadPartials(_aLevels);
            _model.OscillatorSpectrumB.ReadPartials(_bLevels);

            var level = (float)envelope.Level.Value;
            var aFactor = Vector256.Create(aBalance * level);
            var bFactor = Vector256.Create(bBalance * level);
            for (var i = 0; i < _filterFactors.Length; i++)
            {
                var partials = (_aLevels[i] * aFactor + _bLevels[i] * bFactor) * _filterFactors[i];
                partials.CopyTo(result[(i * Vector256<float>.Count)..]);
            }
        }
    }

    /// <summary>
    /// 指定した時刻の、最新1ノートのレベルエンベロープの進行位置を求めます。
    /// 整数部はエンベロープの区間 (0: Attack, 1: Decay, 2: Loop, 3: Release) を、小数部は区間内の進行度を表します。
    /// Sin のループ区間では、進行度はエンベロープの値と同様に正弦波状に変化します。
    /// </summary>
    /// <param name="timestamp">算出する時刻を表す、<see cref="Stopwatch.GetTimestamp"/> で得たタイムスタンプ。</param>
    /// <returns>0 以上 4 以下の進行位置。音が鳴っていない場合は <see langword="null"/>。</returns>
    [EventTiming]
    public double? GetEnvelopePosition(long timestamp)
    {
        lock (_lock)
        {
            AdvanceTo(timestamp);

            ref readonly var level = ref _envelopes[_glideConfig.Polyphony ? _container.Selector.LatestIndex : 0].Level;
            return level.State switch
            {
                EnvelopeState.Attack or EnvelopeState.Reattack => level.Phase,
                EnvelopeState.Decay => 1.0 + level.Phase,
                EnvelopeState.Loop or EnvelopeState.LoopBack => 2.0 + level.LoopValuePhase,
                EnvelopeState.Release => 3.0 + level.Phase,
                _ => null,
            };
        }
    }

    [EventTiming]
    private void AdvanceTo(long timestamp)
    {
        _envelopeConfig.Recalculate(SampleRate);
        _levelConfig.Recalculate();
        _balanceConfig.Recalculate();
        _pitchConfig.Recalculate();
        _glideConfig.Recalculate(SampleRate);

        var targetSampleCount = (long)((timestamp - _originTimestamp) * SampleRate / Stopwatch.Frequency);
        if (IsSilent())
        {
            // 無音の間はボイスの状態が変わらず、ボイスの経過サンプル数も全て等しく増えるだけで選択に影響しないため、時間を飛ばす
            _processedSampleCount = Math.Max(_processedSampleCount, targetSampleCount);
            return;
        }

        for (; _processedSampleCount < targetSampleCount; _processedSampleCount++)
        {
            Tick();
        }
    }

    [EventTiming]
    private bool IsSilent()
    {
        foreach (var voice in _container.Voices)
        {
            if (voice.Note.IsOn) return false;
        }

        // 単音モードでは先頭以外のエンベロープは進まないため、状態を問わない
        var envelopeCount = _glideConfig.Polyphony ? _envelopes.Length : 1;
        for (var i = 0; i < envelopeCount; i++)
        {
            if (_envelopes[i].Level.State != EnvelopeState.NoteOff) return false;
        }

        return true;
    }

    /// <summary><see cref="Processor.ProcessMain"/> のうち、ボイスの割り当てとエンベロープに関わる処理を1サンプル分行います。</summary>
    [AudioTiming]
    private void Tick()
    {
        _container.Tick();
        if (_glideConfig.Polyphony)
        {
            for (var i = 0; i < _envelopes.Length; i++)
            {
                _envelopes[i].Tick(_container.Voices[i].Note.IsOn);
            }
        }
        else
        {
            _envelopes[0].Tick(_container.Voices[_container.Selector.LatestIndex].Note.IsOn);
        }
    }
}
