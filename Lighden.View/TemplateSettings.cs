namespace Lighden.View;

/// <summary>テンプレートの共通パラメーターの 1 つの値。プリセットには保存しません。</summary>
public sealed class TemplateKnobValue
{
    /// <param name="minimum">正規化された値が 0 のときの値。</param>
    /// <param name="maximum">正規化された値が 1 のときの値。</param>
    /// <param name="defaultValue">既定値。</param>
    /// <param name="stepCount">値の段階数。0 なら連続値。</param>
    public TemplateKnobValue(double minimum, double maximum, double defaultValue, int stepCount = 0)
    {
        Minimum = minimum;
        Maximum = maximum;
        StepCount = stepCount;
        DefaultNormalizedValue = (defaultValue - minimum) / (maximum - minimum);
        NormalizedValue = DefaultNormalizedValue;
    }

    public double Minimum { get; }

    public double Maximum { get; }

    /// <summary>値の段階数。0 なら連続値。</summary>
    public int StepCount { get; }

    public double DefaultNormalizedValue { get; }

    /// <summary>0 ～ 1 に正規化された値。</summary>
    public double NormalizedValue
    {
        get;
        set => field = Math.Clamp(value, 0.0, 1.0);
    }

    public double Value => Minimum + NormalizedValue * (Maximum - Minimum);
}

/// <summary>1 つのオシレーターの partial に適用するテンプレートの共通パラメーター。</summary>
public sealed class TemplateSettings
{
    public TemplateKnobValue Ratio1 { get; } = new(1.0, 16.0, 1.0, 15);

    public TemplateKnobValue Ratio2 { get; } = new(1.0, 16.0, 2.0, 15);

    public TemplateKnobValue Balance { get; } = new(-1.0, 1.0, 0.0);

    public TemplateKnobValue Color { get; } = new(-1.0, 1.0, 0.0);

    public int Ratio1Value => (int)Math.Round(Ratio1.Value);

    public int Ratio2Value => (int)Math.Round(Ratio2.Value);
}
