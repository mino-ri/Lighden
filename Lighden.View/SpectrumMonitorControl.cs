using System.Numerics;
using Lighden.Core;

namespace Lighden.View;

/// <summary>
/// 最新1ノートで実際に鳴っている音の相対スペクトルを、横軸を対数軸として表示するコントロール。
/// n 番目の倍音は対数軸上の [n, n + 1) の範囲に描画され、最後の倍音は描画されません。
/// </summary>
/// <param name="timeProvider">表示する時刻を得るための時刻源。<see cref="SpectrumMonitor"/> が要求する <see cref="System.Diagnostics.Stopwatch"/> 互換のタイムスタンプを返す必要があります。</param>
internal class SpectrumMonitorControl(
    SpectrumMonitor monitor,
    TimeProvider timeProvider,
    RectF rect,
    Vector4 evenBarColor,
    Vector4 oddBarColor)
    : Control(rect)
{
    readonly SpectrumMonitor _monitor = monitor;
    readonly TimeProvider _timeProvider = timeProvider;
    readonly float[] _partialLevels = new float[SpectrumMonitor.PartialCount];
    readonly float[] _graphValues = new float[SpectrumMonitor.PartialCount];
    readonly Vector4 _evenBarColor = evenBarColor;
    readonly Vector4 _oddBarColor = oddBarColor;

    public override void UpdateFrame()
    {
        _monitor.Render(_timeProvider.GetTimestamp(), _partialLevels);

        var isChanged = false;
        for (var i = 0; i < _partialLevels.Length; i++)
        {
            var graphValue = (float)SpectrumControl.ValueToGraph(_partialLevels[i]);
            if (_graphValues[i] != graphValue)
            {
                _graphValues[i] = graphValue;
                isChanged = true;
            }
        }

        if (isChanged)
        {
            RequestRender();
        }
    }

    internal override void RenderCore(IDrawingContext context)
    {
        context.DrawLogSpectrumGraph(in GlobalRect, in _evenBarColor, in _oddBarColor, _graphValues);
    }

    // 表示はパラメーターの変更ではなく、フレームごとの更新で追従する
    public override void OnParameterChanged(uint parameterId) { }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = 0;
        return false;
    }
}
