using VpBridge;

namespace Lighden.View;

/// <summary>
/// パラメーターが ON の間、子コントロールを非表示にして操作も受け付けないパネル。
/// 非表示の間に子コントロールが単独で描画されないよう、再描画は <see cref="OverlayPanel"/> と同様にパネル全体で行います。
/// </summary>
/// <param name="hiddenParameter">ON の間、パネルを非表示にするパラメーター。</param>
/// <param name="rect">親コントロール内での位置。</param>
internal sealed class HideablePanel(BoolAudioParameter hiddenParameter, RectF rect) : OverlayPanel(rect)
{
    private readonly BoolAudioParameter _hiddenParameter = hiddenParameter;

    internal override Control? FindControl(PointF point) => _hiddenParameter.Value ? null : base.FindControl(point);

    internal override void RenderCore(IDrawingContext context)
    {
        if (!_hiddenParameter.Value)
        {
            base.RenderCore(context);
        }
    }

    public override void OnParameterChanged(uint parameterId)
    {
        base.OnParameterChanged(parameterId);
        if (parameterId == _hiddenParameter.ParameterId)
        {
            RequestRender();
        }
    }
}
