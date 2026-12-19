namespace Lighden.View;

/// <summary>テンプレートの共通パラメーターを操作するノブ。値を変えるたびに、選択中のテンプレートを partial に反映します。</summary>
internal sealed class TemplateKnobControl(TemplateKnobValue value, PartialTemplateEditor editor, RectF rect, RectF texture) : Control(rect)
{
    // ドラッグ量と連続値の段階数は KnobControl と同じにする
    private const double YDragFactor = -4.0;
    private const int ContinuousStepCount = 128;

    private readonly TemplateKnobValue _value = value;
    private readonly PartialTemplateEditor _editor = editor;
    private readonly RectF _texture = texture;
    private readonly int _stepCount = value.StepCount == 0 ? ContinuousStepCount : value.StepCount;
    private double _dragStartValue;
    private WheelAccumulator _wheelAccumulator;

    private void SetValue(double normalizedValue)
    {
        if (normalizedValue == _value.NormalizedValue) return;

        _value.NormalizedValue = normalizedValue;
        _editor.OnKnobValueChanged();
        RequestRender();
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        _dragStartValue = _value.NormalizedValue;
        _editor.BeginKnobEdit();
    }

    internal override void OnLeftButtonUp(PointF point)
    {
        _editor.EndKnobEdit();
    }

    internal override void OnMouseDrag(PointF point, PointF mouseDownPoint)
    {
        var delta = (point.Y - mouseDownPoint.Y) * YDragFactor;
        SetValue(Math.Round(Math.Clamp(_dragStartValue + delta, 0.0, 1.0) * _stepCount) / _stepCount);
    }

    internal override bool OnWheel(PointF point, float distance)
    {
        if (_wheelAccumulator.TryStep(_value.NormalizedValue, _value.StepCount, distance, out var newValue))
        {
            _editor.BeginKnobEdit();
            SetValue(newValue);
            _editor.EndKnobEdit();
        }

        return true;
    }

    internal override void OnLeftButtonDoubleClick(PointF point)
    {
        _editor.BeginKnobEdit();
        SetValue(_value.DefaultNormalizedValue);
        _editor.EndKnobEdit();
    }

    internal override void RenderCore(IDrawingContext context)
    {
        context.DrawImage(in GlobalRect, in _texture, (float)(_value.NormalizedValue - 0.5) * 4f);
    }

    public override void OnParameterChanged(uint parameterId) { }

    internal override void OnTemplateSettingsLoaded() => RequestRender();

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = 0;
        return false;
    }
}
