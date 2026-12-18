using Lighden.Core;
using VpBridge;

namespace Lighden.View;

/// <summary>選択中のテンプレートと共通パラメーターから計算した値を、partial に書き込みます。</summary>
internal sealed class PartialTemplateEditor(LighdenModel model, AudioParameter[] levelParameters, TemplateSettings settings)
{
    private readonly PartialTemplateCalculator _calculator = new();
    private readonly double[] _levels = new double[levelParameters.Length];
    private bool _isKnobEditing;

    public TemplateSettings Settings { get; } = settings;

    /// <summary>選択中のテンプレート。未選択なら null。</summary>
    public PartialTemplateKind? SelectedKind { get; private set; }

    public void Select(PartialTemplateKind kind)
    {
        SelectedKind = kind;
        using (model.BeginGroupEdit())
        {
            Write(kind);
        }
    }

    public void ClearSelection() => SelectedKind = null;

    /// <summary>ノブの操作を開始します。操作の終了までに行う書き込みを 1 回の編集としてまとめます。</summary>
    public void BeginKnobEdit()
    {
        if (SelectedKind is null || _isKnobEditing) return;

        model.BeginGroupEdit();
        _isKnobEditing = true;
    }

    public void EndKnobEdit()
    {
        if (!_isKnobEditing) return;

        model.EndGroupEdit();
        _isKnobEditing = false;
    }

    public void OnKnobValueChanged()
    {
        if (SelectedKind is not { } kind) return;

        if (_isKnobEditing)
        {
            Write(kind);
        }
        else
        {
            using (model.BeginGroupEdit())
            {
                Write(kind);
            }
        }
    }

    private void Write(PartialTemplateKind kind)
    {
        _calculator.Calculate(kind, Settings.Ratio1Value, Settings.Ratio2Value, Settings.Balance.Value, Settings.Color.Value, _levels);

        using (model.BeginAggregateEvent())
        {
            for (var i = 0; i < levelParameters.Length; i++)
            {
                var parameter = levelParameters[i];
                using var _ = parameter.BeginEdit();
                parameter.PlainValue = parameter.NormalizedToPlain(_levels[i]);
            }
        }
    }
}
