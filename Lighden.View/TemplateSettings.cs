using System.Buffers.Binary;

namespace Lighden.View;

/// <summary>テンプレートの共通パラメーターの 1 つの値。</summary>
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

/// <summary>
/// 1 つのオシレーターの partial に適用するテンプレートの種類と共通パラメーター。
/// オーディオ処理には使わないため、プロセッサーのパラメーターではなくコントローラーの状態として保存します。
/// </summary>
public sealed class TemplateSettings
{
    private const int NoSelection = -1;

    /// <summary><see cref="SaveState"/> が書き込む大きさ。種類 (int32、未選択なら -1) と、4 つのパラメーターの正規化された値 (double) です。</summary>
    public const int StateSize = sizeof(int) + 4 * sizeof(double);

    public TemplateKnobValue Ratio1 { get; } = new(1.0, 16.0, 1.0, 15);

    public TemplateKnobValue Ratio2 { get; } = new(1.0, 16.0, 2.0, 15);

    public TemplateKnobValue Balance { get; } = new(-1.0, 1.0, 0.0);

    public TemplateKnobValue Color { get; } = new(-1.0, 1.0, 0.0);

    /// <summary>選択中のテンプレート。未選択なら null。</summary>
    internal PartialTemplateKind? SelectedKind { get; set; }

    public int Ratio1Value => (int)Math.Round(Ratio1.Value);

    public int Ratio2Value => (int)Math.Round(Ratio2.Value);

    private TemplateKnobValue[] KnobValues => [Ratio1, Ratio2, Balance, Color];

    /// <summary>未選択の状態とパラメーターの既定値に戻します。</summary>
    public void Reset()
    {
        SelectedKind = null;
        foreach (var knobValue in KnobValues)
        {
            knobValue.NormalizedValue = knobValue.DefaultNormalizedValue;
        }
    }

    /// <summary>種類とパラメーターを、リトルエンディアンで <see cref="StateSize"/> バイト書き込みます。</summary>
    public void SaveState(Span<byte> destination)
    {
        BinaryPrimitives.WriteInt32LittleEndian(destination, SelectedKind is { } kind ? (int)kind : NoSelection);
        var offset = sizeof(int);
        foreach (var knobValue in KnobValues)
        {
            BinaryPrimitives.WriteDoubleLittleEndian(destination[offset..], knobValue.NormalizedValue);
            offset += sizeof(double);
        }
    }

    /// <summary><see cref="SaveState"/> で書き込んだ状態を読み込みます。</summary>
    /// <returns>読み込んだ場合は <see langword="true"/>。大きさや値が不正な場合は、何も変更せずに <see langword="false"/> を返します。</returns>
    public bool TryLoadState(ReadOnlySpan<byte> source)
    {
        if (source.Length < StateSize) return false;

        var kindValue = BinaryPrimitives.ReadInt32LittleEndian(source);
        if (kindValue != NoSelection && !Enum.IsDefined((PartialTemplateKind)kindValue)) return false;

        var knobValues = KnobValues;
        Span<double> normalizedValues = stackalloc double[knobValues.Length];
        for (var i = 0; i < normalizedValues.Length; i++)
        {
            var normalizedValue = BinaryPrimitives.ReadDoubleLittleEndian(source[(sizeof(int) + i * sizeof(double))..]);
            // NaN もここで除外される
            if (normalizedValue is not (>= 0.0 and <= 1.0)) return false;

            normalizedValues[i] = normalizedValue;
        }

        SelectedKind = kindValue == NoSelection ? null : (PartialTemplateKind)kindValue;
        for (var i = 0; i < knobValues.Length; i++)
        {
            knobValues[i].NormalizedValue = normalizedValues[i];
        }

        return true;
    }
}
