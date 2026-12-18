using Lighden.Core;
using Lighden.View;
using VpBridge;

namespace Lighden.Preset;

/// <summary>プリセットのパラメーターを、UI と同じ単位や計算方法で設定する補助メソッド。</summary>
internal static class PresetEditor
{
    private const int PartialCount = 256;

    /// <summary>既定の partial (のこぎり波) の実効値。<see cref="AdjustVolume"/> で音量をそろえる基準にする。</summary>
    private static readonly double SawtoothRms = CalculateRms(n => 1.0 / n);

    private const double DefaultVolume = 0.2;

    /// <summary>秒をエンベロープの時間のパラメーター値 (10^(値 / 20 - 3) 秒) に変換します。</summary>
    public static int EnvelopeTime(double seconds) => Math.Clamp((int)Math.Round(20.0 * (Math.Log10(seconds) + 3.0)), 0, 80);

    /// <summary>テンプレートを選択して共通パラメーターを設定し、UI と同じ計算で partial を設定します。</summary>
    /// <param name="ratio2">テンプレートの ratio2 (1 ～ 16)。</param>
    /// <param name="amount">テンプレートの amount (UI の balance、-1 ～ 1)。</param>
    /// <param name="color">テンプレートの color (-1 ～ 1)。</param>
    /// <param name="ratio1">テンプレートの ratio1 (1 ～ 16)。</param>
    public static void SetTemplate(PresetTemplateTarget target, PartialTemplateKind kind, int ratio2, double amount, double color = 0.0, int ratio1 = 1)
    {
        var settings = target.Settings;
        settings.SelectedKind = kind;
        SetKnobValue(settings.Ratio1, ratio1);
        SetKnobValue(settings.Ratio2, ratio2);
        SetKnobValue(settings.Balance, amount);
        SetKnobValue(settings.Color, color);

        // 読み込み後にノブを操作したときと同じ partial になるよう、設定から読み戻した値で計算する
        var levels = new double[PartialCount];
        PartialTemplateCalculator.Calculate(kind, settings.Ratio1Value, settings.Ratio2Value, settings.Balance.Value, settings.Color.Value, levels);
        SetLevels(target.Spectrum, n => levels[n - 1]);
    }

    /// <summary>既定値と同じ、のこぎり波の partial を設定します。</summary>
    public static void SetSawtooth(PresetTemplateTarget target, double color = 0.0)
    {
        SetTemplate(target, PartialTemplateKind.Harmonics, 2, 0.0, color);
    }

    private static void SetKnobValue(TemplateKnobValue knobValue, double value)
    {
        // 範囲外の値は正規化の際に丸められ、指定した値と異なる partial になるため受け付けない
        ArgumentOutOfRangeException.ThrowIfLessThan(value, knobValue.Minimum);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(value, knobValue.Maximum);
        knobValue.NormalizedValue = (value - knobValue.Minimum) / (knobValue.Maximum - knobValue.Minimum);
    }

    /// <summary>指定した倍音だけを鳴らします。指定しない倍音の音量は 0 です。</summary>
    public static void SetPartials(OscillatorSpectrumUnitUnit unit, params ReadOnlySpan<(int Harmonic, double Level)> partials)
    {
        var levels = new double[PartialCount];
        foreach (var (harmonic, level) in partials)
        {
            levels[harmonic - 1] = level;
        }

        SetLevels(unit, n => levels[n - 1]);
    }

    /// <summary>倍音の番号 (1 ～ 256) から音量を求める関数で partial を設定します。</summary>
    public static void SetLevels(OscillatorSpectrumUnitUnit unit, Func<int, double> levelOfHarmonic)
    {
        var parameters = unit.AllLevelParameters;
        for (var i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            parameter.PlainValue = parameter.NormalizedToPlain(Math.Clamp(levelOfHarmonic(i + 1), 0.0, 1.0));
        }
    }

    /// <param name="cutoff">基音からのカットオフの位置 (半音、0 ～ 96)。</param>
    public static void SetFilter(IOscillatorUnit unit, float cutoff, float filterLevel, float lowCut, float highCut)
    {
        unit.FilterCutoff = cutoff;
        unit.FilterLevel = filterLevel;
        unit.LowCut = lowCut;
        unit.HighCut = highCut;
    }

    /// <summary>エンベロープの各区間の長さを秒で設定します。</summary>
    public static void SetTimes(IEnvelopeUnit envelope, double attack, double decay, double loop, double release)
    {
        envelope.AttackTime = EnvelopeTime(attack);
        envelope.DecayTime = EnvelopeTime(decay);
        envelope.LoopTime = EnvelopeTime(loop);
        envelope.ReleaseTime = EnvelopeTime(release);
    }

    public static void SetLevelPoints(IEnvelopeUnit envelope, double attack, double sustain, double loop)
    {
        envelope.AttackLevel = attack;
        envelope.SustainLevel = sustain;
        envelope.LoopLevel = loop;
    }

    /// <summary>A/B のバランス (1 で A のみ、0 で B のみ) の各点を設定します。null の点は無効にします。</summary>
    public static void SetBalancePoints(IEnvelopeUnit envelope, double initial, double? attack = null, double? sustain = null, double? loop = null, double? release = null)
    {
        envelope.InitialBalance = initial;
        envelope.AttackBalanceEnable = attack.HasValue;
        envelope.AttackBalance = attack ?? 1.0;
        envelope.SustainBalanceEnable = sustain.HasValue;
        envelope.SustainBalance = sustain ?? 1.0;
        envelope.LoopBalanceEnable = loop.HasValue;
        envelope.LoopBalance = loop ?? 1.0;
        envelope.ReleaseBalanceEnable = release.HasValue;
        envelope.ReleaseBalance = release ?? 1.0;
    }

    /// <summary>ピッチ (半音) の各点を設定します。null の点は無効にします。</summary>
    public static void SetPitchPoints(IEnvelopeUnit envelope, double initial, double? attack = null, double? sustain = null, double? loop = null, double? release = null)
    {
        envelope.InitialPitch = initial;
        envelope.AttackPitchEnable = attack.HasValue;
        envelope.AttackPitch = attack ?? 0.0;
        envelope.SustainPitchEnable = sustain.HasValue;
        envelope.SustainPitch = sustain ?? 0.0;
        envelope.LoopPitchEnable = loop.HasValue;
        envelope.LoopPitch = loop ?? 0.0;
        envelope.ReleasePitchEnable = release.HasValue;
        envelope.ReleasePitch = release ?? 0.0;
    }

    /// <summary>
    /// フィルターをかけた後の A と B のうち、A/B のエンベロープで鳴る方の実効値の大きい方が、既定の音色 (のこぎり波、volume 0.2) と同程度になるように volume を設定します。
    /// </summary>
    /// <remarks>A/B のエンベロープが A のみのままなら B は既定では鳴らない (ユーザーが混ぜるためのバリエーション) ため、B を音量の計算に含めません。</remarks>
    /// <param name="loudness">既定の音色に対する音量の倍率。</param>
    public static void AdjustVolume(LighdenModel model, double loudness = 1.0)
    {
        var balances = GetBalancePoints(model.Envelope).ToArray();
        var rmsA = balances.Any(balance => balance > 0.0) ? CalculateRms(model.OscillatorSpectrumA, model.OscillatorA) : 0.0;
        var rmsB = balances.Any(balance => balance < 1.0) ? CalculateRms(model.OscillatorSpectrumB, model.OscillatorB) : 0.0;
        var rms = Math.Max(rmsA, rmsB);
        model.Primary.Volume = (float)Math.Round(Math.Clamp(DefaultVolume * loudness * SawtoothRms / rms, 0.05, 0.6), 3);
    }

    /// <summary>A/B のバランスの、有効な点の値を列挙します。</summary>
    private static IEnumerable<double> GetBalancePoints(IEnvelopeUnit envelope)
    {
        yield return envelope.InitialBalance;
        if (envelope.AttackBalanceEnable) yield return envelope.AttackBalance;
        if (envelope.SustainBalanceEnable) yield return envelope.SustainBalance;
        if (envelope.LoopBalanceEnable) yield return envelope.LoopBalance;
        if (envelope.ReleaseBalanceEnable) yield return envelope.ReleaseBalance;
    }

    private static double CalculateRms(OscillatorSpectrumUnitUnit spectrum, IOscillatorUnit filter)
    {
        var parameters = spectrum.AllLevelParameters;
        return CalculateRms(n => parameters[n - 1].PlainValue * GetFilterFactor(filter, n));
    }

    private static double CalculateRms(Func<int, double> amplitudeOfHarmonic)
    {
        var sum = 0.0;
        for (var n = 1; n <= PartialCount; n++)
        {
            var amplitude = amplitudeOfHarmonic(n);
            sum += amplitude * amplitude / 2.0;
        }

        return Math.Sqrt(sum);
    }

    /// <summary>Lighden.Core の Oscillator.CalculateFilterFactors と同じ式で、倍音に掛かるフィルターの係数を求めます。</summary>
    private static double GetFilterFactor(IOscillatorUnit filter, int harmonic)
    {
        var octaveFromCutoff = Math.Log2(harmonic) - filter.FilterCutoff / 12.0;
        var lowFactor = -4.0 * filter.LowCut * filter.LowCut;
        var highFactor = 4.0 * filter.HighCut * filter.HighCut;
        var distance = Math.Max(octaveFromCutoff * lowFactor, octaveFromCutoff * highFactor);
        var bell = Math.Exp(-distance * distance);
        return Math.Min(1.0, 1.0 - filter.FilterLevel) + filter.FilterLevel * bell;
    }
}
