using VpBridge;

namespace Lighden.View;

internal class KnobControl(AudioParameter data, RectF control, RectF texture, bool isHitAllArea = true, double yDragFactor = -4.0)
    : DragControl(data, control, texture, isHitAllArea)
{
    private readonly double _yDragFactor = yDragFactor;

    protected override double GetDragDelta(PointF pointDelta) => pointDelta.Y * _yDragFactor;

    protected override void RecalculateRect(double value, ref RectF controlRect, ref RectF textureRect, ref float rotation)
    {
        rotation = (float)(value - 0.5) * 4f;
    }
}
