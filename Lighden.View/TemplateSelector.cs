namespace Lighden.View;

internal sealed class TemplateSelector(
    PartialTemplateEditor editor,
    RectF control, RectF? baseTexture, RectF hoveredTexture, RectF activeTexture)
    : SwitcherBase<PartialTemplateEditor>(editor, Enum.GetValues<PartialTemplateKind>().Length, control, baseTexture, hoveredTexture, activeTexture, true)
{
    protected override int ActiveIndex
    {
        get => (int)(Data.SelectedKind ?? (PartialTemplateKind)(-1));
        set => Data.Select((PartialTemplateKind)value);
    }

    public override void OnParameterChanged(uint parameterId) { }

    internal override void OnTemplateSettingsLoaded() => RequestRender();

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = 0;
        return false;
    }
}
