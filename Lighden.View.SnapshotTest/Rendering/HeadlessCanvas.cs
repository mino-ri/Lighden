using VpBridge;

namespace Lighden.View.SnapshotTest.Rendering;

/// <summary>
/// ウィンドウを持たない <see cref="ILighdenCanvas"/>。
/// Lighden.View.Win の LighdenCanvas と Renderer.Frame の振る舞い (入力座標の正規化と、要求された部分だけを描き直す差分描画) を再現し、
/// 描画先を <see cref="SoftwareRenderer"/> の画像にします。
/// </summary>
public sealed class HeadlessCanvas : ILighdenCanvas
{
    private static readonly Lazy<RgbaImage> SharedTexture = new(LoadTexture);

    private readonly Queue<IVisual> _visuals = new();
    private readonly HashSet<IVisual> _renderedVisuals = [];
    private readonly Queue<IVisual> _prevVisuals = new();
    private readonly IControl _control;
    private readonly SoftwareRenderer _renderer;
    private (int Width, int Height)? _changedSize;

    public HeadlessCanvas(IControl control, int width, int height)
    {
        _control = control;
        _renderer = new SoftwareRenderer(SharedTexture.Value, width, height);
        _control.RenderRequested += RegisterVisual;
        _visuals.Enqueue(_control);
        _renderer.Clear();
    }

    /// <summary>描画範囲の幅 (ピクセル単位)。</summary>
    public int Width => _renderer.Target.Width;

    /// <summary>描画範囲の高さ (ピクセル単位)。</summary>
    public int Height => _renderer.Target.Height;

    /// <summary>ウィンドウを持たないため発生しません。</summary>
    public event Action<float>? ContentScaleChanged { add { } remove { } }

    /// <summary>実機で使われる、Lighden.View.Win の埋め込み画像と同じ内容のテクスチャ。</summary>
    public static RgbaImage Texture => SharedTexture.Value;

    /// <summary>LighdenCanvas と同様に、縦横比 8:5 に収まる大きさへ変更します。変更は次の <see cref="Frame"/> で反映されます。</summary>
    public void Resize(ViewRect rect)
    {
        var widthByWidth = rect.Width / 8 * 8;
        var widthByHeight = rect.Height / 5 * 8;
        _changedSize = widthByWidth < widthByHeight
            ? (widthByWidth, rect.Width / 8 * 5)
            : (widthByHeight, rect.Height / 5 * 5);
    }

    /// <summary>Renderer.Frame と同じ手順で 1 フレームを描画します。</summary>
    public void Frame()
    {
        if (_changedSize is var (width, height))
        {
            _changedSize = null;
            _renderer.Resize(width, height);
            _visuals.Clear();
            _visuals.Enqueue(_control);
            _renderer.Clear();
        }

        _control.UpdateFrame();

        while (_prevVisuals.TryDequeue(out var visual))
        {
            visual.Render(_renderer);
        }

        _renderedVisuals.Clear();
        while (_visuals.TryDequeue(out var visual))
        {
            if (_renderedVisuals.Add(visual))
            {
                visual.Render(_renderer);
                _prevVisuals.Enqueue(visual);
            }
        }
    }

    /// <summary>現在の描画結果の複製を返します。</summary>
    public RgbaImage Capture() => _renderer.Target.Clone();

    /// <summary>
    /// 差分描画を使わず、現在の状態で全体を描画した画像を返します。描画先の内容は変更しません。
    /// <see cref="Capture"/> の結果と異なる場合、再描画の要求が漏れているか、要求された部分だけでは描き直せない表示があります。
    /// </summary>
    public RgbaImage RenderFull()
    {
        var renderer = new SoftwareRenderer(SharedTexture.Value, Width, Height);
        renderer.Clear();
        _control.Render(renderer);
        return renderer.Target;
    }

    public void MouseMove(int x, int y) => _control.OnMouseMove(ToNormalizedX(x), ToNormalizedY(y));

    public void MouseLeave() => _control.OnMouseLeave();

    public void LeftButtonDown(int x, int y) => _control.OnLeftButtonDown(ToNormalizedX(x), ToNormalizedY(y));

    public void LeftButtonUp(int x, int y) => _control.OnLeftButtonUp(ToNormalizedX(x), ToNormalizedY(y));

    public void LeftButtonDoubleClick(int x, int y) => _control.OnLeftButtonDoubleClick(ToNormalizedX(x), ToNormalizedY(y));

    /// <summary>ホイールを回転させます。実機と同様に、位置は直前のマウス移動の位置が使われます。</summary>
    /// <param name="distance">回転量 (ノッチ数)。</param>
    public bool Wheel(float distance) => _control.OnWheel(distance);

    public bool DragOver(int x, int y) => _control.OnDragOver(ToNormalizedX(x), ToNormalizedY(y));

    public void DragLeave() => _control.OnDragLeave();

    public bool DropText(int x, int y, string text) => _control.OnDropText(ToNormalizedX(x), ToNormalizedY(y), text);

    private float ToNormalizedX(int x) => (float)x / Width;

    private float ToNormalizedY(int y) => (float)y / Height;

    private void RegisterVisual(IVisual visual) => _visuals.Enqueue(visual);

    public void Dispose()
    {
        _control.RenderRequested -= RegisterVisual;
    }

    private static RgbaImage LoadTexture()
    {
        using var stream = typeof(HeadlessCanvas).Assembly.GetManifestResourceStream("Main.png")
            ?? throw new InvalidOperationException("The embedded resource 'Main.png' was not found.");
        return Png.Decode(stream);
    }
}
