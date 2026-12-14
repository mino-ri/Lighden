namespace Lighden.View;

internal class ImageControl(RectF rect, RectF texture) : Control(rect)
{
    private readonly RectF _texture = texture;

    public override void OnParameterChanged(uint parameterId) { }

    internal override void RenderCore(IDrawingContext context)
    {
        context.DrawImage(in GlobalRect, in _texture);
    }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = 0;
        return false;
    }
}
