namespace Lighden.View;

/// <summary>
/// ファイルまたはテキストのドロップを受け入れるコントロールの基底クラス。
/// ファイルがドロップされた場合は、そのファイルの内容がテキストとして渡されます。
/// </summary>
/// <param name="rect">親コントロール内での位置。</param>
/// <param name="normalTexture">通常時に描画するテクスチャの範囲。</param>
/// <param name="dragOverTexture">ドロップ可能なデータがドラッグされている間に、<paramref name="normalTexture"/> の代わりに描画するテクスチャの範囲。</param>
internal abstract class TextDropControl(RectF rect, RectF normalTexture, RectF dragOverTexture) : Control(rect)
{
    private readonly RectF _normalTexture = normalTexture;
    private readonly RectF _dragOverTexture = dragOverTexture;
    private bool _isDragOver;

    internal override bool CanAcceptTextDrop => true;

    internal override void OnDragEnter()
    {
        _isDragOver = true;
        RequestRender();
    }

    internal override void OnDragLeave()
    {
        _isDragOver = false;
        RequestRender();
    }

    internal abstract override void OnDropText(string text);

    /// <summary>ドラッグされていないときに描画するテクスチャの範囲。</summary>
    protected virtual RectF NormalTexture => _normalTexture;

    internal override void RenderCore(IDrawingContext context)
    {
        var texture = _isDragOver ? _dragOverTexture : NormalTexture;
        context.DrawImage(in GlobalRect, in texture);
    }

    public override void OnParameterChanged(uint parameterId) { }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = default;
        return false;
    }
}
