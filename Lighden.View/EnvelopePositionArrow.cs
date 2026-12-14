using Lighden.Core;

namespace Lighden.View;

/// <summary>
/// 最新1ノートのエンベロープの再生位置を、エンベロープのハンドルの上に矢印で表示するコントロール。
/// ハンドル間の位置は、区間内の進行度で線形に補間します。音が鳴っていない間は矢印を表示しません。
/// </summary>
/// <param name="timeProvider">表示する時刻を得るための時刻源。<see cref="SpectrumMonitor"/> が要求する <see cref="System.Diagnostics.Stopwatch"/> 互換のタイムスタンプを返す必要があります。</param>
/// <param name="horizontalSlider">ハンドルの横位置を得る対象。</param>
/// <param name="arrowTexture">矢印の画像の切り取り範囲。矢印はコントロールの上端に揃えて描画される。</param>
internal class EnvelopePositionArrow(
    SpectrumMonitor monitor,
    TimeProvider timeProvider,
    ChainedHorizontalSlider horizontalSlider,
    RectF rect,
    RectF arrowTexture)
    : Control(rect)
{
    readonly SpectrumMonitor _monitor = monitor;
    readonly TimeProvider _timeProvider = timeProvider;
    readonly ChainedHorizontalSlider _horizontalSlider = horizontalSlider;
    readonly RectF _arrowTexture = arrowTexture;
    readonly SizeF _arrowSize = TextureToControl(arrowTexture.Size);
    /// <summary>描画領域全体の中での矢印の左端。矢印を表示しない場合は null。</summary>
    float? _arrowLeft;

    public override void UpdateFrame()
    {
        var arrowLeft = CalculateArrowLeft(_monitor.GetEnvelopePosition(_timeProvider.GetTimestamp()));
        if (_arrowLeft != arrowLeft)
        {
            _arrowLeft = arrowLeft;
            RequestRender();
        }
    }

    private float? CalculateArrowLeft(double? position)
    {
        if (position is not { } value) return null;

        var sectionIndex = Math.Clamp((int)value, 0, _horizontalSlider.SliderCount - 1);
        var sectionLeft = _horizontalSlider.GetGlobalHandleLeft(sectionIndex);
        var sectionRight = _horizontalSlider.GetGlobalHandleLeft(sectionIndex + 1);
        return sectionLeft + (float)(value - sectionIndex) * (sectionRight - sectionLeft);
    }

    internal override void RenderCore(IDrawingContext context)
    {
        if (_arrowLeft is not { } arrowLeft) return;

        var top = GlobalRect.Top;
        var arrowRect = new RectF(arrowLeft, top, arrowLeft + _arrowSize.Width, top + _arrowSize.Height);
        context.DrawImage(in arrowRect, in _arrowTexture);
    }

    // 表示はパラメーターの変更ではなく、フレームごとの更新で追従する
    public override void OnParameterChanged(uint parameterId) { }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = 0;
        return false;
    }
}
