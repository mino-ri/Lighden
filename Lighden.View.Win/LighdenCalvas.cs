using IndirectX.Helper;
using VpBridge;

namespace Lighden.View.Win;

public sealed partial class LighdenCanvas : ILighdenCanvas
{
    private readonly nint _hwnd;
    private readonly Renderer _renderer;
    private readonly RenderLoop _renderLoop;
    private readonly IControl _control;
    private readonly DropTargetRegistration? _dropTargetRegistration;
    private int _width;
    private int _height;

    public event Action<float>? ContentScaleChanged;

    /// <summary>ウィンドウ外へのマウスカーソルの移動を監視しているかどうか。</summary>
    internal bool IsTrackingMouseLeave { get; set; }

    public unsafe static ILighdenCanvas? Create(nint parentHandle, ViewRect rect, IControl control)
    {
        WinInterop.RegisterClass();
        var hwnd = WinInterop.CreateWindow(parentHandle, rect);
        return hwnd == nint.Zero ? null : new LighdenCanvas(hwnd, rect.Width, rect.Height, control);
    }

    /// <summary>指定したウィンドウの DPI から求めたコンテンツスケールを取得します。</summary>
    public static float GetContentScale(nint hwnd)
    {
        return (float)WinInterop.GetDpi(hwnd) / WinInterop.StandardDpi;
    }

    private LighdenCanvas(nint hwnd, int width, int height, IControl page)
    {
        _hwnd = hwnd;
        _renderer = new Renderer(hwnd, width, height, page);
        _renderLoop = RenderLoop.Run(_renderer.Frame);
        _width = width;
        _height = height;
        _control = page;
        _control.RenderRequested += _renderer.RegisterVisual;
        WinInterop.AddCanvas(hwnd, this);
        _dropTargetRegistration = DropTargetRegistration.Register(hwnd, this);
    }

    public void Resize(ViewRect rect)
    {
        var normalizedByWidth = new ViewRect
        {
            Left = rect.Left,
            Top = rect.Top,
            Right = rect.Left + rect.Width / 8 * 8,
            Bottom = rect.Top + rect.Width / 8 * 5,
        };
        var normalizedByHeight = new ViewRect
        {
            Left = rect.Left,
            Top = rect.Top,
            Right = rect.Left + rect.Height / 5 * 8,
            Bottom = rect.Top + rect.Height / 5 * 5,
        };
        var normalized = normalizedByWidth.Width < normalizedByHeight.Width
            ? normalizedByWidth
            : normalizedByHeight;
        _width = normalized.Width;
        _height = normalized.Height;
        WinInterop.ResizeWindow(_hwnd, normalized);
        _renderer.Resize(normalized.Width, normalized.Height);
    }

    internal void OnDpiChanged()
    {
        ContentScaleChanged?.Invoke(GetContentScale(_hwnd));
    }

    internal void OnMouseMove(short x, short y)
    {
        _control.OnMouseMove((float)x / _width, (float)y / _height);
    }

    internal void OnMouseLeave()
    {
        _control.OnMouseLeave();
    }

    internal void OnLeftButtonDown(short x, short y)
    {
        _control.OnLeftButtonDown((float)x / _width, (float)y / _height);
    }

    internal void OnLeftButtonUp(short x, short y)
    {
        _control.OnLeftButtonUp((float)x / _width, (float)y / _height);
    }

    internal void OnLeftButtonDoubleClick(short x, short y)
    {
        _control.OnLeftButtonDoubleClick((float)x / _width, (float)y / _height);
    }

    internal bool OnDragOver(int screenX, int screenY)
    {
        var (x, y) = WinInterop.ScreenToClient(_hwnd, screenX, screenY);
        return _control.OnDragOver((float)x / _width, (float)y / _height);
    }

    internal void OnDragLeave()
    {
        _control.OnDragLeave();
    }

    internal bool OnDropText(int screenX, int screenY, string text)
    {
        var (x, y) = WinInterop.ScreenToClient(_hwnd, screenX, screenY);
        return _control.OnDropText((float)x / _width, (float)y / _height, text);
    }

    private bool _isDisposed;
    private bool Dispose(bool disposing)
    {
        if (!_isDisposed)
        {
            if (disposing)
            {
                // マネージドリソースの解放
                _control.RenderRequested -= _renderer.RegisterVisual;
            }

            _dropTargetRegistration?.Dispose();
            _renderLoop.Stop();
            _renderer.Dispose();
            WinInterop.RemoveCanvas(_hwnd);
            WinInterop.DisposeWindow(_hwnd);

            _isDisposed = true;
        }

        return _isDisposed;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    ~LighdenCanvas()
    {
        Dispose(false);
    }
}
