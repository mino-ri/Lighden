using System.Numerics;
using Lighden.Core;
using VpBridge;

namespace Lighden.View;

/// <param name="isEditable">false なら表示だけを行い、操作を受け付けない。</param>
internal class SpectrumControl(
    LighdenModel model,
    AudioParameter[] parameters,
    RectF rect,
    Vector4 evenBarColor,
    Vector4 oddBarColor,
    bool isEditable = true)
    : Control(rect)
{
    private readonly AudioParameter[] _parameters = parameters;
    private readonly HashSet<uint> _parameterIds = [.. parameters.Select(p => p.ParameterId)];
    private readonly float[] _parameterValues = new float[parameters.Length];
    private readonly Vector4 _evenBarColor = evenBarColor;
    private readonly Vector4 _oddBarColor = oddBarColor;
    private readonly bool _isEditable = isEditable;
    private AudioParameter? _latestEditedParameter;
    private WheelAccumulator _wheelAccumulator;

    private const double RangeLevel = 1000.0;

    // 単純に dB 表記にし、下端を切る表示
    // private static double GraphToValue(double s) => Math.Clamp(Math.Pow(RangeDb, s - 1.0), 0.0, 1.0);
    // private static double ValueToGraph(double g) => Math.Clamp(Math.Log(g, RangeDb) + 1.0, 0.0, 1.0);

    // 上端付近で dB、下端付近で線形に近い表示
    internal static double GraphToValue(double s) => Math.Clamp((Math.Pow(RangeLevel, s) - 1.0) / (RangeLevel - 1.0), 0.0, 1.0);
    internal static double ValueToGraph(double g) => Math.Clamp(Math.Log(1 + g * (RangeLevel - 1.0), RangeLevel), 0.0, 1.0);

    // 線形
    // private static double GraphToValue(double s) => s;
    // private static double ValueToGraph(double g) => g;

    internal override void RenderCore(IDrawingContext context)
    {
        for (var i = 0; i < _parameters.Length; i++)
        {
            _parameterValues[i] = (float)ValueToGraph(((IAudioParameter)_parameters[i]).NormalizedValue);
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

        _latestEditedParameter?.EndEdit();
        _latestEditedParameter = parameter;

        parameter.BeginEdit();
        parameter.PlainValue = parameter.NormalizedToPlain(GraphToValue(1.0 - point.Y / Rect.Height));
    }

    internal override void OnLeftButtonDoubleClick(PointF point)
    {
        using (model.BeginGroupEdit())
        using (model.BeginAggregateEvent())
        {
            foreach (var parameter in _parameters)
            {
                var newPlainValue = parameter.NormalizedToPlain(parameter.ParameterInfo.DefaultNormalizedValue);
                if (parameter.PlainValue != newPlainValue)
                {
                    using var _ = parameter.BeginEdit();
                    parameter.PlainValue = newPlainValue;
                }
            }
        }

        RequestRender();
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        model.BeginGroupEdit();
        SetParameterValue(point);
    }

    internal override void OnMouseDrag(PointF point, PointF mouseDownPoint)
    {
        SetParameterValue(point);
    }

    internal override void OnLeftButtonUp(PointF point)
    {
        _latestEditedParameter?.EndEdit();
        _latestEditedParameter = null;
        model.EndGroupEdit();
    }

    internal override bool OnWheel(PointF point, float distance)
    {
        if (!GetIndex(point, out var index)) return false;

        var parameter = _parameters[index];
        var oldValue = parameter.PlainValue;
        var currentGraph = ValueToGraph(oldValue);
        if (_wheelAccumulator.TryStep(currentGraph, parameter.ParameterInfo.StepCount, distance, out var newGraph))
        {
            var newValue = parameter.NormalizedToPlain(GraphToValue(newGraph));
            if (newValue != oldValue)
            {
                using var _ = parameter.BeginEdit();
                parameter.PlainValue = newValue;
            }
        }

        return true;
    }

    internal override Control? FindControl(PointF point) => _isEditable ? base.FindControl(point) : null;

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        if (_isEditable && GetIndex(point, out var index))
        {
            parameterId = _parameters[index].ParameterId;
            return true;
        }

        parameterId = 0;
        return false;
    }
}
