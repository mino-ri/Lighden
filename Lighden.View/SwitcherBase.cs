namespace Lighden.View;

internal abstract class SwitcherBase<T>(T data, int buttonCount, RectF control, RectF? baseTexture, RectF hoveredTexture, RectF activeTexture, bool isHorizontal) : Control<T>(data, control)
{
    private readonly RectF _hoveredTexture = hoveredTexture;
    private readonly RectF _activeTexture = activeTexture;
    private readonly RectF _baseTexture = baseTexture ?? default;
    private readonly bool _hasBaseTexture = baseTexture.HasValue;
    private readonly int _buttonCount = buttonCount;
    private readonly bool _isHorizontal = isHorizontal;
    private int _hoveredIndex = -1;

    protected abstract int ActiveIndex { get; set; }

    private int GetTabIndex(PointF point) => _isHorizontal
        ? (int)(point.X / GlobalRect.Width * _buttonCount)
        : (int)(point.Y / GlobalRect.Height * _buttonCount);

    private RectF ClipRect(in RectF rect, int index)
    {
        if (_isHorizontal)
        {
            var width = rect.Width / _buttonCount;
            return new RectF(
                rect.Left + width * index,
                rect.Top,
                rect.Left + width * (index + 1),
                rect.Bottom);
        }
        else
        {
            var height = rect.Height / _buttonCount;
            return new RectF(
                rect.Left,
                rect.Top + height * index,
                rect.Right,
                rect.Top + height * (index + 1));
        }
    }

    internal override void OnMouseHover(PointF point)
    {
        var hoveredIndex = GetTabIndex(point);
        if (0 <= hoveredIndex && hoveredIndex < _buttonCount && _hoveredIndex != hoveredIndex)
        {
            _hoveredIndex = hoveredIndex;
            RequestRender();
        }
    }

    internal override void OnMouseLeave()
    {
        _hoveredIndex = -1;
        RequestRender();
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        var clickIndex = GetTabIndex(point);
        if (0 <= clickIndex && clickIndex < _buttonCount && ActiveIndex != clickIndex)
        {
            ActiveIndex = clickIndex;
            RequestRender();
        }
    }

    internal override void RenderCore(IDrawingContext context)
    {
        var activeIndex = ActiveIndex;

        if (_hasBaseTexture)
        {
            context.DrawImage(in GlobalRect, in _baseTexture);
        }

        if (0 <= _hoveredIndex &&  _hoveredIndex != activeIndex)
        {
            context.DrawImage(
                ClipRect(in GlobalRect, _hoveredIndex),
                ClipRect(in _hoveredTexture, _hoveredIndex));
        }

        if (0 <= activeIndex && activeIndex < _buttonCount)
        {
            context.DrawImage(
                ClipRect(in GlobalRect, activeIndex),
                ClipRect(in _activeTexture, activeIndex));
        }
    }
}
