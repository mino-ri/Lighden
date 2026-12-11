using System.Numerics;
using Lighden.Core;
using VpBridge;

namespace Lighden.View;

internal class SpectrumControl(
    LighdenModel model,
    AudioParameter[] parameters,
    RectF rect,
    Vector4 evenBarColor,
    Vector4 oddBarColor)
    : Control(rect)
{
    readonly AudioParameter[] _parameters = parameters;
    readonly HashSet<uint> _parameterIds = [.. parameters.Select(p => p.ParameterId)];
    readonly float[] _parameterValues = new float[parameters.Length];
    readonly Vector4 _evenBarColor = evenBarColor;
    readonly Vector4 _oddBarColor = oddBarColor;

    internal override void RenderCore(IDrawingContext context)
    {
        for (var i = 0; i < _parameters.Length; i++)
        {
            _parameterValues[i] = (float)((IAudioParameter)_parameters[i]).NormalizedValue;
        }

        context.DrawSpectrumGraph(in GlobalRect, in _evenBarColor, in _oddBarColor, _parameterValues);
    }

    public override void OnParameterChanged(uint parameterId)
    {
        if (_parameterIds.Contains(parameterId))
        {
            RequestRender();
        }
    }

    private bool GetIndex(PointF point, out int index)
    {
        index = (int)(point.X / Rect.Width * _parameters.Length);
        return 0 <= index && index < _parameters.Length;
    }

    private void SetParameterValue(PointF point)
    {
        if (!GetIndex(point, out var index)) return;

        var parameter = _parameters[index];
        using var _ = parameter.BeginEdit();
        parameter.PlainValue = parameter.NormalizedToPlain(Math.Clamp(1.0 - point.Y / Rect.Height, 0.0, 1.0));
    }

    internal override void OnLeftButtonDoubleClick(PointF point)
    {
        using (model.BeginGroupEdit())
        using (model.BeginAggregateEvent())
        {
            foreach (var parameter in _parameters)
            {
                using var _ = parameter.BeginEdit();
                parameter.PlainValue = parameter.NormalizedToPlain(parameter.ParameterInfo.DefaultNormalizedValue);
            }
        }

        RequestRender();
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        model.BeginGroupEdit();
        SetParameterValue(point);
    }

    internal override void OnLeftButtonUp(PointF point)
    {
        model.EndGroupEdit();
    }

    internal override void OnMouseDrag(PointF point, PointF mouseDownPoint) => SetParameterValue(point);

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        if (GetIndex(point, out var index))
        {
            parameterId = _parameters[index].ParameterId;
            return true;
        }

        parameterId = 0;
        return false;
    }
}
