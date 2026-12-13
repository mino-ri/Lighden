namespace Lighden.View;

/// <summary>
/// 子コントロールを重ねて配置するパネル。
/// 子コントロールだけを再描画すると重なった他の子コントロールが上書きされるため、再描画の要求をパネル全体の再描画に置き換えます。
/// </summary>
internal class OverlayPanel(RectF rect) : Panel(rect)
{
    internal override void RequestRender(Control control) => Parent?.RequestRender(this);
}
