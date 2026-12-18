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
        DefaultValue = defaultValue;
        Value = defaultValue;
    }

    public double Minimum { get; }

    public double Maximum { get; }

    /// <summary>値の段階数。0 なら連続値。</summary>
    public int StepCount { get; }

    public double DefaultValue { get; }

    public double DefaultNormalizedValue => ToNormalized(DefaultValue);

    /// <summary><see cref="Minimum"/> ～ <see cref="Maximum"/> の値。範囲外の値は範囲内に丸めます。</summary>
    /// <remarks>
    /// 保存した値を正規化と逆変換で読み戻すと誤差が生じるため、正規化された値ではなくこの値を保持します。
    /// 将来範囲が変わっても、保存された値が同じ意味を保つように、保存にもこの値を使います。
    /// </remarks>
    public double Value
    {
        get;
        set => field = Math.Clamp(value, Minimum, Maximum);
    }

    /// <summary>0 ～ 1 に正規化された値。</summary>
    public double NormalizedValue
    {
        get => ToNormalized(Value);
        set => Value = Minimum + Math.Clamp(value, 0.0, 1.0) * (Maximum - Minimum);
    }

    private double ToNormalized(double value) => (value - Minimum) / (Maximum - Minimum);
}

/// <summary>
/// 1 つのオシレーターの partial に適用するテンプレートの種類と共通パラメーター。
/// オーディオ処理には使わないため、プロセッサーのパラメーターではなくコントローラーの状態として保存します。
/// </summary>
/// <remarks>
/// 状態は (ID: uint32, 値: double) の組の列 (リトルエンディアン) です。
/// 以降のバージョンで項目を増減しても読み込めるように、読み込みでは未知の ID を無視し、含まれない項目は既定値にします。
/// 一度使った ID の意味は変更しないでください。
/// </remarks>
public sealed class TemplateSettings
{
    private const double NoSelection = -1.0;

    /// <summary>状態に含める項目の ID。保存データの互換性のため、値を変更・再利用しないこと。</summary>
    private enum StateField : uint
    {
        /// <summary>テンプレートの種類。値は <see cref="PartialTemplateKind"/> の整数値で、未選択なら -1。</summary>
        Kind = 1,
        Ratio1 = 2,
        Ratio2 = 3,
        Balance = 4,
        Color = 5,
    }

    /// <summary>状態の 1 組 (ID: uint32, 値: double) の大きさ。</summary>
    public const int StateEntrySize = sizeof(uint) + sizeof(double);

    /// <summary><see cref="SaveState"/> が書き込む大きさ。</summary>
    public const int StateSize = 5 * StateEntrySize;

    public TemplateKnobValue Ratio1 { get; } = new(1.0, 16.0, 1.0, 15);

    public TemplateKnobValue Ratio2 { get; } = new(1.0, 16.0, 2.0, 15);

    public TemplateKnobValue Balance { get; } = new(-1.0, 1.0, 0.0);

    public TemplateKnobValue Color { get; } = new(-1.0, 1.0, 0.0);

    /// <summary>選択中のテンプレート。未選択なら null。</summary>
    internal PartialTemplateKind? SelectedKind { get; set; }

    public int Ratio1Value => (int)Math.Round(Ratio1.Value);

    public int Ratio2Value => (int)Math.Round(Ratio2.Value);

    /// <summary><see cref="StateField.Ratio1"/> ～ <see cref="StateField.Color"/> の順に並べたパラメーター。</summary>
    private TemplateKnobValue[] KnobValues => [Ratio1, Ratio2, Balance, Color];

    private static int GetKnobIndex(StateField field) => (int)(field - StateField.Ratio1);

    /// <summary>未選択の状態とパラメーターの既定値に戻します。</summary>
    public void Reset()
    {
        SelectedKind = null;
        foreach (var knobValue in KnobValues)
        {
            knobValue.Value = knobValue.DefaultValue;
        }
    }

    /// <summary>種類とパラメーターを <see cref="StateSize"/> バイト書き込みます。</summary>
    public void SaveState(Span<byte> destination)
    {
        WriteEntry(destination, 0, StateField.Kind, SelectedKind is { } kind ? (int)kind : NoSelection);
        var knobValues = KnobValues;
        for (var field = StateField.Ratio1; field <= StateField.Color; field++)
        {
            WriteEntry(destination, 1 + GetKnobIndex(field), field, knobValues[GetKnobIndex(field)].Value);
        }
    }

    private static void WriteEntry(Span<byte> destination, int index, StateField field, double value)
    {
        var entry = destination.Slice(index * StateEntrySize, StateEntrySize);
        BinaryPrimitives.WriteUInt32LittleEndian(entry, (uint)field);
        BinaryPrimitives.WriteDoubleLittleEndian(entry[sizeof(uint)..], value);
    }

    /// <summary>
    /// <see cref="SaveState"/> で書き込んだ状態を読み込みます。未知の ID の組は無視し、含まれない項目は既定値にします。
    /// パラメーターの値が範囲外の場合は、範囲内に丸めます。
    /// </summary>
    /// <returns>読み込んだ場合は <see langword="true"/>。形式や値が不正な場合は、何も変更せずに <see langword="false"/> を返します。</returns>
    public bool TryLoadState(ReadOnlySpan<byte> source)
    {
        if (source.Length % StateEntrySize != 0) return false;

        PartialTemplateKind? kind = null;
        var knobValues = KnobValues;
        Span<double> values = stackalloc double[knobValues.Length];
        for (var i = 0; i < knobValues.Length; i++)
        {
            values[i] = knobValues[i].DefaultValue;
        }

        for (var offset = 0; offset < source.Length; offset += StateEntrySize)
        {
            var field = (StateField)BinaryPrimitives.ReadUInt32LittleEndian(source[offset..]);
            var value = BinaryPrimitives.ReadDoubleLittleEndian(source[(offset + sizeof(uint))..]);
            switch (field)
            {
                case StateField.Kind:
                    if (value == NoSelection)
                    {
                        kind = null;
                    }
                    else if (double.IsInteger(value) && value is >= int.MinValue and <= int.MaxValue && Enum.IsDefined((PartialTemplateKind)(int)value))
                    {
                        kind = (PartialTemplateKind)(int)value;
                    }
                    else
                    {
                        return false;
                    }

                    break;
                case StateField.Ratio1 or StateField.Ratio2 or StateField.Balance or StateField.Color:
                    if (!double.IsFinite(value)) return false;

                    values[GetKnobIndex(field)] = value;
                    break;
                default:
                    // 以降のバージョンで追加された項目
                    break;
            }
        }

        SelectedKind = kind;
        for (var i = 0; i < knobValues.Length; i++)
        {
            knobValues[i].Value = values[i];
        }

        return true;
    }
}
