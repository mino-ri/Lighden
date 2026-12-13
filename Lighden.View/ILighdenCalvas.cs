using System.Numerics;
using VpBridge;

namespace Lighden.View;

public interface ILighdenCanvas : IDisposable
{
    /// <summary>描画範囲を変更します。</summary>
    void Resize(ViewRect rect);

    /// <summary>OS の表示設定の変更やモニター間の移動によって、描画先のコンテンツスケールが変わったときに発生します。</summary>
    event Action<float>? ContentScaleChanged;
}

public readonly record struct PointF(float X, float Y)
{
    public static PointF operator +(PointF a, PointF b)
        => new(a.X + b.X, a.Y + b.Y);

    public static PointF operator -(PointF a, PointF b)
        => new(a.X - b.X, a.Y - b.Y);

    public static PointF operator *(PointF a, float b)
        => new(a.X * b, a.Y * b);
}

public readonly record struct SizeF(float Width, float Height)
{
    public static SizeF operator +(SizeF a, SizeF b)
        => new(a.Width + b.Width, a.Height + b.Height);

    public static SizeF operator -(SizeF a, SizeF b)
        => new(a.Width - b.Width, a.Height - b.Height);

    public static SizeF operator *(SizeF a, float b)
        => new(a.Width * b, a.Height * b);

    public bool Contains(float x, float y)
        => 0f <= x && x <= Width && 0f <= y && y <= Height;

    public bool Contains(PointF point)
        => Contains(point.X, point.Y);
}

public readonly record struct RectF(float Left, float Top, float Right, float Bottom)
{
    public readonly float Width => Right - Left;
    public readonly float Height => Bottom - Top;
    public readonly PointF Location => new(Left, Top);
    public readonly SizeF Size => new(Width, Height);

    public bool Contains(PointF point)
        => Contains(point.X, point.Y);

    public bool Contains(float x, float y)
        => x >= Left && x <= Right && y >= Top && y <= Bottom;

    public static RectF operator +(RectF rect, PointF point)
        => new(rect.Left + point.X, rect.Top + point.Y, rect.Right + point.X, rect.Bottom + point.Y);

    public static RectF operator -(RectF rect, PointF point)
        => new(rect.Left - point.X, rect.Top - point.Y, rect.Right - point.X, rect.Bottom - point.Y);
}

public interface IControl : IVisual
{
    event Action<IVisual>? RenderRequested;

    bool OnKeyDown(char key, VirtualKeyCode keyCode, KeyModifier modifiers);
    bool OnKeyUp(char key, VirtualKeyCode keyCode, KeyModifier modifiers);
    bool OnWheel(float distance);
    void OnMouseMove(float x, float y);
    /// <summary>マウスカーソルが描画範囲外へ出たときに呼ばれます。</summary>
    void OnMouseLeave();
    void OnLeftButtonDown(float x, float y);
    void OnLeftButtonUp(float x, float y);
    void OnLeftButtonDoubleClick(float x, float y);
    void OnParameterChanged(uint parameterId);
    /// <summary>テキストを含むデータが指定位置へドラッグされたときに呼ばれます。</summary>
    /// <returns>指定位置でテキストのドロップを受け入れる場合は <see langword="true"/>。</returns>
    bool OnDragOver(float x, float y);
    /// <summary>ドラッグ中のデータが描画範囲外へ出たか、ドラッグが取り消されたときに呼ばれます。</summary>
    void OnDragLeave();
    /// <summary>テキストを含むデータが指定位置へドロップされたときに呼ばれます。</summary>
    /// <returns>テキストを受け入れた場合は <see langword="true"/>。</returns>
    bool OnDropText(float x, float y, string text);
    bool TryFindParameter(float x, float y, out uint parameterId);
}

public interface IVisual
{
    void Render(IDrawingContext context);

    /// <summary>描画のフレームごとに、描画する前に呼ばれます。時間とともに変わる表示を更新し、必要に応じて再描画を要求します。</summary>
    void UpdateFrame();
}

public interface IDrawingContext
{
    void Clear();
    void DrawImage(in RectF clientRange, in RectF imageRange);
    void DrawImage(in RectF clientRange, in RectF imageRange, float rotation);
    void DrawSpectrumGraph(in RectF clientRange, in Vector4 evenBarColor, in Vector4 oddBarColor, float[] values);
    /// <summary>横軸を対数軸としてスペクトルを描画します。<paramref name="values"/> の最後の要素は描画されません。</summary>
    void DrawLogSpectrumGraph(in RectF clientRange, in Vector4 evenBarColor, in Vector4 oddBarColor, float[] values);
    /// <summary>指定範囲を単色で塗りつぶします。</summary>
    void FillRectangle(in RectF clientRange, in Vector4 color);
    /// <summary>折れ線を描画します。</summary>
    /// <param name="points">描画領域全体を基準とした座標で表した頂点。</param>
    /// <param name="thickness">描画領域全体の高さを 1 とする単位での線の太さ。</param>
    void DrawPolyline(ReadOnlySpan<PointF> points, in Vector4 color, float thickness);
}
