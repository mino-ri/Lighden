using System.Runtime.Intrinsics;
using Lighden.Metadata;

namespace Lighden.Core;

[AudioTiming]
[method: InitTiming]
internal struct Oscillator(OscillatorConfig config)
{
    private static readonly Vector256<float>[] Sequence = MathT.CreateSequence();
    private readonly OscillatorConfig _config = config;
    double _phase;

    [AudioTiming]
    public (float left, float right) TickAndRender(double delta, float balance)
    {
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
            var sin = MathT.Sin(phase);
            aLeft += _config.ALeftLevel[i] * sin;
            bLeft += _config.BLeftLevel[i] * sin;
            aRight += _config.ARightLevel[i] * sin;
            bRight += _config.BRightLevel[i] * sin;
        }

        var aBalance = balance;
        var bBalance = 1f - balance;
        return (Vector256.Sum(aLeft) * aBalance + Vector256.Sum(bLeft) * bBalance,
            Vector256.Sum(aRight) * aBalance + Vector256.Sum(bRight) * bBalance);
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

    private readonly ILighdenModel _model;
    private readonly IOscillatorUnit _unitA;
    private readonly IOscillatorUnit _unitB;
    private readonly Vector256<float>[] _panBalance;
    private readonly Vector256<float>[] _aLevel;
    private readonly Vector256<float>[] _bLevel;
    private readonly Vector256<float>[] _leftLevel;
    private readonly Vector256<float>[] _rightLevel;
    private float _pan;
    private int _stereo;

    [InitTiming]
    public OscillatorConfig(ILighdenModel model)
    {
        _model = model;
        _unitA = _model.OscillatorA;
        _unitB = _model.OscillatorB;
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
        _unitA.ReadPartials(_aLevel);
        _unitB.ReadPartials(_bLevel);

        // SIMD の CPU 効率化のため、if ⊂ for の状態を変えないこと
        if (_pan == _model.Pan && _stereo == _model.Stereo)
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
            _pan = _model.Pan;
            _stereo = _model.Stereo;
            var basePan = Vector256.Create(_model.Pan);
            var stereo = Vector256.Create(_model.Stereo / 128f);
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
