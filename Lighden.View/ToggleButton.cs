using VpBridge;

namespace Lighden.View;

/// <summary>押すたびに bool 型パラメーターの ON/OFF を切り替えるボタン。ダブルクリックすると既定値に戻します。</summary>
internal sealed class ToggleButton(
    BoolAudioParameter data,
    RectF rect,
    RectF offTexture,
    RectF offHoverTexture,
    RectF onTexture,
    RectF onHoverTexture)
    : Control<BoolAudioParameter>(data, rect)
{
    private readonly RectF _offTexture = offTexture;
    private readonly RectF _offHoverTexture = offHoverTexture;
    private readonly RectF _onTexture = onTexture;
    private readonly RectF _onHoverTexture = onHoverTexture;
    private bool _isHovered;

    internal override void OnMouseEnter()
    {
        _isHovered = true;
        RequestRender();
    }

    internal override void OnMouseLeave()
    {
        _isHovered = false;
        RequestRender();
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        using (Data.BeginEdit())
        {
            Data.Value = !Data.Value;
        }

        RequestRender();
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
        var texture = (Data.Value, _isHovered) switch
        {
            (false, false) => _offTexture,
            (false, true) => _offHoverTexture,
            (true, false) => _onTexture,
            (true, true) => _onHoverTexture,
        };
        context.DrawImage(in GlobalRect, in texture);
    }

    public override void OnParameterChanged(uint parameterId)
    {
        if (parameterId == Data.ParameterId)
        {
            RequestRender();
        }
    }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = Data.ParameterId;
        return true;
    }
}
