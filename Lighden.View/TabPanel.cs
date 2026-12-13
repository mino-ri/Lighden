namespace Lighden.View;

internal class TabPanel(RectF rect) : PanelBase<TabPage>(rect)
{
    public int ActiveIndex
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                RequestRender();
            }
        }
    } = 0;

    public TabPage ActivePage
    {
        get => Children[ActiveIndex];
        set => ActiveIndex = Children.IndexOf(value);
    }

    internal override Control? FindControl(PointF point)
    {
        return ActivePage is { } page &&
            page.Rect.Contains(point) &&
            page.FindControl(point - page.Rect.Location) is { } target
            ? target
            : this;
    }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        if (ActivePage is { } page && page.Rect.Contains(point))
        {
            return page.TryFindParameter(point - page.Rect.Location, out parameterId);
        }

        parameterId = default;
        return false;
    }

    internal override void RenderCore(IDrawingContext context)
    {
        ActivePage?.RenderCore(context);
    }

    // 表示されていないページの表示は更新しても描画されないため、表示中のページだけを更新する
    public override void UpdateFrame()
    {
        ActivePage?.UpdateFrame();
    }
}

internal class TabPage(RectF rect) : Panel(rect)
{
    internal override void RequestRender(Control control)
    {
        if (Parent is not TabPanel tab || tab.ActivePage == this)
        {
            Parent?.RequestRender(control);
        }
    }
}
