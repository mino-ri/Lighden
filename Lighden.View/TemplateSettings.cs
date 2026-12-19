using System.Runtime.InteropServices;
using VpBridge;

namespace Lighden.View;

public enum TemplateFieldType : uint
{
    Kind = 1,
    Ratio1 = 2,
    Ratio2 = 3,
    Balance = 4,
    Color = 5,
}

/// <summary>テンプレートの共通パラメーターの 1 つの値。</summary>
/// <param name="minimum">正規化された値が 0 のときの値。</param>
/// <param name="maximum">正規化された値が 1 のときの値。</param>
/// <param name="defaultValue">既定値。</param>
/// <param name="stepCount">値の段階数。0 なら連続値。</param>
public sealed class TemplateKnobValue(TemplateFieldType fieldType, double minimum, double maximum, double defaultValue, int stepCount = 0)
{
    public TemplateFieldType FieldType { get; } = fieldType;

    public double Minimum { get; } = minimum;

    public double Maximum { get; } = maximum;

    /// <summary>値の段階数。0 なら連続値。</summary>
    public int StepCount { get; } = stepCount;

    public double DefaultValue { get; } = defaultValue;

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
    } = defaultValue;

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

    private readonly Dictionary<TemplateFieldType, TemplateKnobValue> _knobValueMap = [];

    public TemplateKnobValue Ratio1 { get; }
    public TemplateKnobValue Ratio2 { get; }
    public TemplateKnobValue Balance { get; }
    public TemplateKnobValue Color { get; }

    /// <summary>選択中のテンプレート。未選択なら null。</summary>
    internal PartialTemplateKind SelectedKind { get; set; } = PartialTemplateKind.NoSelection;

    public int Ratio1Value => (int)Math.Round(Ratio1.Value);

    public int Ratio2Value => (int)Math.Round(Ratio2.Value);

    public TemplateSettings()
    {
        Ratio1 = AddValue(TemplateFieldType.Ratio1, 1.0, 16.0, 1.0, 15);
        Ratio2 = AddValue(TemplateFieldType.Ratio2, 1.0, 16.0, 2.0, 15);
        Balance = AddValue(TemplateFieldType.Balance, -1.0, 1.0, 0.0);
        Color = AddValue(TemplateFieldType.Color, -1.0, 1.0, 0.0);
    }

    private TemplateKnobValue AddValue(TemplateFieldType fieldType, double minimum, double maximum, double defaultValue, int stepCount = 0)
    {
        var knobValue = new TemplateKnobValue(fieldType, minimum, maximum, defaultValue, stepCount);
        _knobValueMap.Add(fieldType, knobValue);
        return knobValue;
    }

    /// <summary>種類とパラメーターを <see cref="StateSize"/> バイト書き込みます。</summary>
    public void SaveState(IBStream data)
    {
        var valueCount = _knobValueMap.Count + 1;
        Span<ControllerValueEntry> entrySpan = stackalloc ControllerValueEntry[valueCount];

        entrySpan[0] = new ControllerValueEntry
        {
            Id = (uint)TemplateFieldType.Kind,
            Value = (int)SelectedKind,
        };

        var i = 1;
        foreach (var (fieldType, knobValue) in _knobValueMap)
        {
            entrySpan[i] = new ControllerValueEntry
            {
                Id = (uint)fieldType,
                Value = knobValue.Value,
            };
            i++;
        }

        data.WriteBlock([valueCount]);
        data.WriteBlock(entrySpan);
    }

    /// <summary>
    /// <see cref="SaveState"/> で書き込んだ状態を読み込みます。未知の ID の組は無視し、含まれない項目は既定値にします。
    /// パラメーターの値が範囲外の場合は、範囲内に丸めます。
    /// </summary>
    /// <returns>読み込んだ場合は <see langword="true"/>。形式や値が不正な場合は、何も変更せずに <see langword="false"/> を返します。</returns>
    public void LoadState(IBStream data)
    {
        Span<int> valueCountSpan = stackalloc int[1];
        data.ReadBlock(valueCountSpan);
        Span<ControllerValueEntry> entrySpan = stackalloc ControllerValueEntry[valueCountSpan[0]];
        data.ReadBlock(entrySpan);

        foreach (var entry in entrySpan)
        {
            if (entry.Id == (uint)TemplateFieldType.Kind)
            {
                SelectedKind = (PartialTemplateKind)(int)entry.Value;
            }
            else if (_knobValueMap.TryGetValue((TemplateFieldType)entry.Id, out var knobValue))
            {
                knobValue.Value = entry.Value;
            }
        }
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 4)]
internal struct ControllerValueEntry
{
    public uint Id;
    public double Value;
}
