using System.Numerics;
using VpBridge;

namespace Lighden.View;

/// <summary>
/// 横軸を対数軸として、パラメーターの値をスペクトル状に表示するパネル。
/// n 番目のパラメーターは対数軸上の [n + 1, n + 2) の範囲に描画され、最後のパラメーターは描画されません。
/// パラメーターを操作する機能は持ちません。
/// </summary>
internal class LogSpectrumPanel(
    AudioParameter[] parameters,
    RectF rect,
    Vector4 evenBarColor,
    Vector4 oddBarColor)
    : Panel(rect)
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
            _parameterValues[i] = (float)SpectrumControl.ValueToGraph(((IAudioParameter)_parameters[i]).NormalizedValue);
        }

        context.DrawLogSpectrumGraph(in GlobalRect, in _evenBarColor, in _oddBarColor, _parameterValues);
        base.RenderCore(context);
    }

    public override void OnParameterChanged(uint parameterId)
    {
        if (_parameterIds.Contains(parameterId))
        {
            RequestRender();
        }

        base.OnParameterChanged(parameterId);
    }
}
