using System.Collections;

namespace Lighden.View;

public abstract class PanelBase(RectF rect) : Control(rect)
{
    internal virtual void RequestRender(Control control) => Parent?.RequestRender(control);
}

public abstract class PanelBase<T>(RectF rect) : PanelBase(rect), IReadOnlyCollection<T>
    where T : Control
{
    private readonly List<T> _controls = [];
    private T[]? _children;

    public T[] Children => _children ??= [.. _controls];

    public int Count => _controls.Count;

    internal override Control? FindControl(PointF point)
    {
        for (var i = Children.Length - 1; i >= 0; i--)
        {
            var control = Children[i];
            if (control.Rect.Contains(point) && control.FindControl(point - control.Rect.Location) is { } target)
            {
                return target;
            }
        }

        return this;
    }

    public override void OnParameterChanged(uint parameterId)
    {
        foreach (var control in Children)
        {
            control.OnParameterChanged(parameterId);
        }
    }

    internal override void OnTemplateSettingsLoaded()
    {
        foreach (var control in Children)
        {
            control.OnTemplateSettingsLoaded();
        }
    }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        for (var i = Children.Length - 1; i >= 0; i--)
        {
            var control = Children[i];
            if (control.Rect.Contains(point))
            {
                return control.TryFindParameter(point - control.Rect.Location, out parameterId);
            }
        }

        parameterId = default;
        return false;
    }

    internal override void RenderCore(IDrawingContext context)
    {
        foreach (var control in Children)
        {
            control.RenderCore(context);
        }
    }

    public override void UpdateFrame()
    {
        foreach (var control in Children)
        {
            control.UpdateFrame();
        }
    }

    internal override void SetParent(PanelBase parent)
    {
        base.SetParent(parent);
        foreach (var control in Children)
        {
            control.SetParent(this);
        }
    }

    internal void Add(T control)
    {
        control.SetParent(this);
        _controls.Add(control);
        _children = null;
    }

    internal void Add(T[] controls)
    {
        foreach (var control in controls)
        {
            Add(control);
        }
    }

    IEnumerator<T> IEnumerable<T>.GetEnumerator() => ((IEnumerable<T>)_controls).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)_controls).GetEnumerator();
}

public class Panel(RectF rect) : PanelBase<Control>(rect);
