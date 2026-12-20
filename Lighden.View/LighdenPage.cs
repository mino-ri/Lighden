namespace Lighden.View;

public partial class LighdenPage() : PanelBase<Control>(new RectF(0f, 0f, 1f, 1f)), IControl
{
    private PointF _mouseDownPoint;
    private PointF _mousePoint;
    private Control? _hovered;
    private Control? _mouseCaptured;
    private Control? _dragOvered;

    public event Action<IVisual>? RenderRequested;

    public void OnLeftButtonDoubleClick(float x, float y)
    {
        try
        {
            var point = new PointF(x, y);
            var control = FindControl(point);
            control?.OnLeftButtonDoubleClick(point - control.GlobalRect.Location);
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
        }
    }

    public void OnLeftButtonDown(float x, float y)
    {
        try
        {
            var point = new PointF(x, y);
            _mouseDownPoint = point;
            _mouseCaptured = FindControl(point);
            _mouseCaptured?.OnLeftButtonDown(point - _mouseCaptured.GlobalRect.Location);
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
        }
    }

    public void OnLeftButtonUp(float x, float y)
    {
        try
        {
            var point = new PointF(x, y);
            _mouseCaptured?.OnLeftButtonUp(point - _mouseCaptured.GlobalRect.Location);
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
        }

        _mouseCaptured = null;
    }

    public void OnMouseMove(float x, float y)
    {
        try
        {
            var point = new PointF(x, y);
            _mousePoint = point;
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
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
        }
    }

    public new void OnMouseLeave()
    {
        try
        {
            _hovered?.OnMouseLeave();
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
        }

        _hovered = null;
    }

    public bool OnWheel(float distance)
    {
        try
        {
            // ドラッグ中はドラッグ開始時の値を基準に値を決めているため、ホイールによる変更は受け付けない
            if (_mouseCaptured is not null || _hovered is null) return false;

            return _hovered.OnWheel(_mousePoint - _hovered.GlobalRect.Location, distance);
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
            return false;
        }
    }

    public bool OnDragOver(float x, float y)
    {
        try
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
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
            return false;
        }
    }

    public new void OnDragLeave()
    {
        try
        {
            _dragOvered?.OnDragLeave();
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
        }

        _dragOvered = null;
    }

    public bool OnDropText(float x, float y, string text)
    {
        try
        {
            OnDragOver(x, y);
            var target = _dragOvered;
            OnDragLeave();
            target?.OnDropText(text);
            return target is not null;
        }
        catch (Exception ex)
        {
            LighdenLogger.WriteException(ex);
            return false;
        }
    }

    /// <summary>テンプレートの種類や共通パラメーターを、コントローラーの状態の読み込みで変更した後に呼び出します。</summary>
    public new void OnTemplateSettingsLoaded() => base.OnTemplateSettingsLoaded();

    public bool TryFindParameter(float x, float y, out uint parameterId) => TryFindParameter(new PointF(x, y), out parameterId);

    internal override void RequestRender(Control control) => RenderRequested?.Invoke(control);
}
