using System.Runtime.Intrinsics;
using Lighden.Metadata;

namespace Lighden.Core;

[AudioTiming]
[method: InitTiming]
internal struct Oscillator(OscillatorConfig config)
{
    private static readonly Vector256<float>[] Sequence = MathT.CreateSequence();
    private static readonly Vector256<float>[] PartialPitches = Array.ConvertAll(Sequence, Vector256.Log2);
    private readonly Vector256<float>[] _filterFactors = Array.ConvertAll(Sequence, _ => Vector256.Create(1f));
    private readonly OscillatorConfig _config = config;
    private double _phase;
    private float _lowCut, _highCut, _filterCutoff, _filteredLevel;

    [AudioTiming]
    public (float left, float right) TickAndRender(double delta, float balance)
    {
        var aBalance = balance;
        var bBalance = 1f - balance;
        var lowCut = aBalance * _config.LowCutA + bBalance * _config.LowCutB;
        var highCut = aBalance * _config.HighCutA + bBalance * _config.HighCutB;
        var filterCutoff = (aBalance * _config.FilterCutoffA + bBalance * _config.FilterCutoffB) / 12f;
        var filteredLevel = aBalance * _config.FilterLevelA + bBalance * _config.FilterLevelB;
        if (lowCut != _lowCut || highCut != _highCut || filterCutoff != _filterCutoff || filteredLevel != _filteredLevel)
        {
            _lowCut = lowCut;
            _highCut = highCut;
            _filterCutoff = filterCutoff;
            _filteredLevel = filteredLevel;
            CalculateFilterFactors(lowCut, highCut, filterCutoff, filteredLevel, _filterFactors);
        }

        _phase += delta;
        _phase -= (int)_phase;
        Vector256<float> aLeft = default;
        Vector256<float> aRight = default;
        Vector256<float> bLeft = default;
        Vector256<float> bRight = default;

        var basePhase = Vector256.Create((float)_phase);
        for (var i = 0; i < Sequence.Length; i++)
        {
            var phase = Sequence[i] * basePhase;
            phase -= Vector256.Floor(phase);
            var wave = MathT.Sin(phase) * _filterFactors[i];
            aLeft += _config.ALeftLevel[i] * wave;
            bLeft += _config.BLeftLevel[i] * wave;
            aRight += _config.ARightLevel[i] * wave;
            bRight += _config.BRightLevel[i] * wave;
        }

        return (Vector256.Sum(aLeft) * aBalance + Vector256.Sum(bLeft) * bBalance,
            Vector256.Sum(aRight) * aBalance + Vector256.Sum(bRight) * bBalance);
    }

    /// <summary>A/B バランスを反映した後のフィルター設定から、各倍音に掛けるフィルター係数を求めます。</summary>
    /// <param name="filterCutoff">オクターブ単位のカットオフ周波数。</param>
    /// <param name="result">倍音を 8 本ずつ格納する、<see cref="MathT.CreateSequence"/> と同じ長さの配列。</param>
    [AudioTiming]
    public static void CalculateFilterFactors(float lowCut, float highCut, float filterCutoff, float filteredLevel, Span<Vector256<float>> result)
    {
        var cutoff = Vector256.Create(filterCutoff);
        var lowFactor = Vector256.Create(-4f * lowCut * lowCut);
        var highFactor = Vector256.Create(4f * highCut * highCut);
        var filteredFactor = Vector256.Create(filteredLevel);
        var dryFactor = Vector256.Create(MathF.Min(1f, 1f - filteredLevel));

        for (var i = 0; i < PartialPitches.Length; i++)
        {
            var acm = PartialPitches[i] - cutoff;
            acm = Vector256.Max(acm * lowFactor, acm * highFactor);
            result[i] = dryFactor + filteredFactor * Vector256.Exp(-acm * acm);
        }
    }

    [EventTiming]
    public void StartNote()
    {
        _phase = 0f;
    }
}

[EventTiming]
internal class OscillatorConfig
{
    public readonly Vector256<float>[] ALeftLevel;
    public readonly Vector256<float>[] ARightLevel;
    public readonly Vector256<float>[] BLeftLevel;
    public readonly Vector256<float>[] BRightLevel;

    private readonly IPrimaryUnit _primary;
    private readonly IOscillatorUnit _unitA;
    private readonly IOscillatorUnit _unitB;
    private readonly IOscillatorSpectrumUnit _spectrumUnitA;
    private readonly IOscillatorSpectrumUnit _spectrumUnitB;
    private readonly Vector256<float>[] _panBalance;
    private readonly Vector256<float>[] _aLevel;
    private readonly Vector256<float>[] _bLevel;
    private readonly Vector256<float>[] _leftLevel;
    private readonly Vector256<float>[] _rightLevel;
    private float _pan;
    private int _stereo;
    public float FilterCutoffA;
    public float FilterCutoffB;
    public float FilterLevelA;
    public float FilterLevelB;
    public float HighCutA;
    public float HighCutB;
    public float LowCutA;
    public float LowCutB;

    [InitTiming]
    public OscillatorConfig(ILighdenModel model)
    {
        _primary = model.Primary;
        _unitA = model.OscillatorA;
        _unitB = model.OscillatorB;
        _spectrumUnitA = model.OscillatorSpectrumA;
        _spectrumUnitB = model.OscillatorSpectrumB;
        _panBalance = MathT.CreateSequence();
        var v1 = Vector256.Create(1);
        var v2 = Vector256.Create(2);
        var v8inv = Vector256.Create(1f / 8f);
        for (var i = 0; i < _panBalance.Length; i++)
        {
            var bits = Vector256.ConvertToInt32(_panBalance[i]);
            bits = bits >> 4 ^ bits;
            bits = bits >> 2 ^ bits;
            bits = bits >> 1 ^ bits;
            bits = (bits & v1) * v2 - v1;
            _panBalance[i] = Vector256.Log2(_panBalance[i]) * v8inv * Vector256.ConvertToSingle(bits);
        }
        _aLevel = new Vector256<float>[_panBalance.Length];
        _bLevel = new Vector256<float>[_panBalance.Length];
        _leftLevel = new Vector256<float>[_panBalance.Length];
        _rightLevel = new Vector256<float>[_panBalance.Length];
        ALeftLevel = new Vector256<float>[_panBalance.Length];
        ARightLevel = new Vector256<float>[_panBalance.Length];
        BLeftLevel = new Vector256<float>[_panBalance.Length];
        BRightLevel = new Vector256<float>[_panBalance.Length];
        // stereo を入力不能な値にすることで、初期化時に処理スキップが起きないようにする
        _stereo = -1;

        Recalculate();
    }

    [EventTiming]
    public void Recalculate()
    {
        _spectrumUnitA.ReadPartials(_aLevel);
        _spectrumUnitB.ReadPartials(_bLevel);

        FilterCutoffA = _unitA.FilterCutoff;
        FilterCutoffB = _unitB.FilterCutoff;
        FilterLevelA = _unitA.FilterLevel;
        FilterLevelB = _unitB.FilterLevel;
        HighCutA = _unitA.HighCut;
        HighCutB = _unitB.HighCut;
        LowCutA = _unitA.LowCut;
        LowCutB = _unitB.LowCut;

        // SIMD の CPU 効率化のため、if ⊂ for の状態を変えないこと
        if (_pan == _primary.Pan && _stereo == _primary.Stereo)
        {
            for (var i = 0; i < _panBalance.Length; i++)
            {
                var left = _leftLevel[i];
                var right = _rightLevel[i];
                var aLevel = _aLevel[i];
                var bLevel = _bLevel[i];
                ALeftLevel[i] = aLevel * left;
                BLeftLevel[i] = bLevel * left;
                ARightLevel[i] = aLevel * right;
                BRightLevel[i] = bLevel * right;
            }
        }
        else
        {
            _pan = _primary.Pan;
            _stereo = _primary.Stereo;
            var basePan = Vector256.Create(_primary.Pan);
            var stereo = Vector256.Create(_primary.Stereo / 128f);
            for (var i = 0; i < _panBalance.Length; i++)
            {
                var pan = Vector256.MultiplyAddEstimate(_panBalance[i], stereo, basePan);
                var (left, right) = MathT.GetPanLevel(pan);

                var aLevel = _aLevel[i];
                var bLevel = _bLevel[i];
                _leftLevel[i] = left;
                _rightLevel[i] = right;
                ALeftLevel[i] = aLevel * left;
                BLeftLevel[i] = bLevel * left;
                ARightLevel[i] = aLevel * right;
                BRightLevel[i] = bLevel * right;
            }
        }
    }
}
