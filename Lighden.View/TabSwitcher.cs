namespace Lighden.View;

internal class TabSwitcher(TabPanel tabPanel, RectF control, RectF? baseTexture, RectF hoveredTexture, RectF activeTexture)
    : SwitcherBase<TabPanel>(tabPanel, tabPanel.Count, control, baseTexture, hoveredTexture, activeTexture, false)
{
    protected override int ActiveIndex
    {
        get => Data.ActiveIndex;
        set => Data.ActiveIndex = value;
    }

    public override void OnParameterChanged(uint parameterId) { }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = 0;
        return false;
    }
}
