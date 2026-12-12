using VpBridge;

namespace Lighden.View;

public partial class LighdenPage() : PanelBase<Control>(new RectF(0f, 0f, 1f, 1f)), IControl
{
    private PointF _mouseDownPoint;
    private Control? _hovered;
    private Control? _mouseCaptured;
    private Control? _focused;
    private Control? _dragOvered;

    public event Action<IVisual>? RenderRequested;

    public new bool OnKeyDown(char key, VirtualKeyCode keyCode, KeyModifier modifiers)
    {
        return _focused?.OnKeyDown(key, keyCode, modifiers) ?? false;
    }

    public new bool OnKeyUp(char key, VirtualKeyCode keyCode, KeyModifier modifiers)
    {
        return _focused?.OnKeyUp(key, keyCode, modifiers) ?? false;
    }

    public void OnLeftButtonDoubleClick(float x, float y)
    {
        var point = new PointF(x, y);
        var control = FindControl(point);
        control?.OnLeftButtonDoubleClick(point - control.GlobalRect.Location);
    }

    public void OnLeftButtonDown(float x, float y)
    {
        var point = new PointF(x, y);
        _mouseDownPoint = point;
        _mouseCaptured = FindControl(point);
        if (_mouseCaptured != _focused)
        {
            _focused?.OnLostFocus();
            _focused = null;
        }

        _mouseCaptured?.OnLeftButtonDown(point - _mouseCaptured.GlobalRect.Location);
    }

    public void OnLeftButtonUp(float x, float y)
    {
        var point = new PointF(x, y);
        _mouseCaptured?.OnLeftButtonUp(point - _mouseCaptured.GlobalRect.Location);
        _mouseCaptured = null;
    }

    public void OnMouseMove(float x, float y)
    {
        var point = new PointF(x, y);
        var oldHovered = _hovered;
        _hovered = FindControl(point);

        if (oldHovered != _hovered)
        {
            oldHovered?.OnMouseLeave();
            _hovered?.OnMouseEnter();
        }
        
        _hovered?.OnMouseHover(point - _hovered.GlobalRect.Location);
        _mouseCaptured?.OnMouseDrag(point - _mouseCaptured.GlobalRect.Location, _mouseDownPoint - _mouseCaptured.GlobalRect.Location);
    }

    public new bool OnWheel(float distance)
    {
        return (_mouseCaptured ?? _hovered)?.OnWheel(distance) ?? false;
    }

    public bool OnDragOver(float x, float y)
    {
        var target = FindControl(new PointF(x, y)) is { CanAcceptTextDrop: true } control ? control : null;
        if (target != _dragOvered)
        {
            _dragOvered?.OnDragLeave();
            _dragOvered = target;
            _dragOvered?.OnDragEnter();
        }

        return target is not null;
    }

    public new void OnDragLeave()
    {
        _dragOvered?.OnDragLeave();
        _dragOvered = null;
    }

    public bool OnDropText(float x, float y, string text)
    {
        OnDragOver(x, y);
        var target = _dragOvered;
        OnDragLeave();
        target?.OnDropText(text);
        return target is not null;
    }

    internal override void Focus(Control control)
    {
        if (_focused != control)
        {
            _focused?.OnLostFocus();
            _focused = control;
        }
    }

    internal override void Unfocus(Control control)
    {
        if (_focused == control)
        {
            _focused?.OnLostFocus();
            _focused = null;
        }
    }

    public bool TryFindParameter(float x, float y, out uint parameterId) => TryFindParameter(new PointF(x, y), out parameterId);

    internal override void RequestRender(Control control) => RenderRequested?.Invoke(control);
}
