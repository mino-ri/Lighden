using VpBridge;

namespace Lighden.View;

internal abstract class DragControl(AudioParameter data, RectF control, RectF texture, bool isHitAllArea = true)
    : Control<AudioParameter>(data, control)
{
    private readonly int _stepCount = data.ParameterInfo.StepCount == 0 ? 128 : data.ParameterInfo.StepCount;
    private readonly bool _isHitAllArea = isHitAllArea;
    protected double _dragStartValue;
    private double _lastValue = -1f;
    private RectF _textureRect = texture;
    private RectF _controlRect = control;
    private float _rotation = 0f;
    private WheelAccumulator _wheelAccumulator;

    protected abstract void RecalculateRect(double value, ref RectF controlRect, ref RectF textureRect, ref float rotation);

    protected abstract double GetDragDelta(PointF pointDelta);

    private void Recalculate()
    {
        var newValue = ((IAudioParameter)Data).NormalizedValue;
        if (newValue == _lastValue) return;
        _lastValue = newValue;

        _controlRect = GlobalRect;
        RecalculateRect(_lastValue, ref _controlRect, ref _textureRect, ref _rotation);
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        _dragStartValue = ((IAudioParameter)Data).NormalizedValue;
        Data.BeginEdit();
    }

    internal override void OnLeftButtonUp(PointF point)
    {
        Data.EndEdit();
    }

    internal override void OnMouseDrag(PointF point, PointF mouseDownPoint)
    {
        var delta = GetDragDelta(point - mouseDownPoint);
        var newValue = Math.Round(Math.Clamp(_dragStartValue + delta, 0.0, 1.0) * _stepCount) / _stepCount;

        Data.PlainValue = Data.NormalizedToPlain(newValue);
        RequestRender();
    }

    internal override bool OnWheel(PointF point, float distance)
    {
        if (_wheelAccumulator.Apply(Data, distance))
        {
            RequestRender();
        }

        return true;
    }

    internal override void OnLeftButtonDoubleClick(PointF point)
    {
        using (Data.BeginEdit())
        {
            Data.PlainValue = Data.NormalizedToPlain(Data.ParameterInfo.DefaultNormalizedValue);
        }

        RequestRender();
    }

    internal override void RenderCore(IDrawingContext context)
    {
        Recalculate();
        context.DrawImage(in _controlRect, in _textureRect, _rotation);
    }

    internal override Control? FindControl(PointF point)
    {
        return _isHitAllArea || _controlRect.Contains(point + GlobalRect.Location) ? base.FindControl(point) : null;
    }

    public override void OnParameterChanged(uint parameterId)
    {
        if (parameterId != Data.ParameterId) return;

        RequestRender();
    }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = Data.ParameterId;
        return true;
    }
}
