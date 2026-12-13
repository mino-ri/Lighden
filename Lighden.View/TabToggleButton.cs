namespace Lighden.View;

/// <summary>押すたびに <see cref="TabPanel"/> の 0 番目と 1 番目のページを切り替えるボタン。1 番目のページの表示中は強調表示します。</summary>
/// <param name="secondPageShown">1 番目のページに切り替えたときに呼ばれる処理。</param>
internal sealed class TabToggleButton(
    TabPanel tabPanel,
    Action? secondPageShown,
    RectF rect,
    RectF normalTexture,
    RectF hoveredTexture,
    RectF activeTexture)
    : Control<TabPanel>(tabPanel, rect)
{
    private readonly Action? _secondPageShown = secondPageShown;
    private readonly RectF _normalTexture = normalTexture;
    private readonly RectF _hoveredTexture = hoveredTexture;
    private readonly RectF _activeTexture = activeTexture;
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
        if (Data.ActiveIndex == 0)
        {
            _secondPageShown?.Invoke();
            Data.ActiveIndex = 1;
        }
        else
        {
            Data.ActiveIndex = 0;
        }

        RequestRender();
    }

    internal override void RenderCore(IDrawingContext context)
    {
        var texture = Data.ActiveIndex == 1 ? _activeTexture
            : _isHovered ? _hoveredTexture
            : _normalTexture;
        context.DrawImage(in GlobalRect, in texture);
    }

    public override void OnParameterChanged(uint parameterId) { }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = 0;
        return false;
    }
}
