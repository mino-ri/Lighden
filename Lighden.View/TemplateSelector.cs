namespace Lighden.View;

/// <summary>
/// 行ごとに中央ぞろえで並んだテンプレートのアイコン。
/// アイコンを押すとそのテンプレートを partial に反映し、選択中のアイコンを強調表示します。
/// </summary>
/// <param name="rect">幅は 1 行目 (アイコンが <paramref name="columnCount"/> 個並んだ行) の幅に合わせる。</param>
/// <param name="iconSize">各アイコンの大きさ。</param>
/// <param name="iconSpacing">横に隣り合うアイコンの左端どうしの距離と、縦に隣り合うアイコンの上端どうしの距離。</param>
/// <param name="columnCount">1 行に並べるアイコンの最大数。</param>
internal sealed class TemplateSelector(
    PartialTemplateEditor editor,
    RectF rect,
    SizeF iconSize,
    SizeF iconSpacing,
    int columnCount,
    RectF normalTexture,
    RectF hoveredTexture,
    RectF selectedTexture)
    : Control(rect)
{
    private static readonly PartialTemplateKind[] Kinds = Enum.GetValues<PartialTemplateKind>();

    private readonly PartialTemplateEditor _editor = editor;
    private readonly SizeF _iconSize = iconSize;
    private readonly SizeF _iconSpacing = iconSpacing;
    private readonly int _columnCount = columnCount;
    private readonly RectF _normalTexture = normalTexture;
    private readonly RectF _hoveredTexture = hoveredTexture;
    private readonly RectF _selectedTexture = selectedTexture;
    private int _hoveredIndex = -1;

    private RectF GetIconRect(int index)
    {
        var row = index / _columnCount;
        var column = index % _columnCount;
        var iconCountInRow = Math.Min(_columnCount, Kinds.Length - row * _columnCount);
        var rowOffset = (_columnCount - iconCountInRow) * _iconSpacing.Width / 2f;
        var left = rowOffset + column * _iconSpacing.Width;
        var top = row * _iconSpacing.Height;
        return new RectF(left, top, left + _iconSize.Width, top + _iconSize.Height);
    }

    /// <summary>指定した点を含むアイコンのインデックスを求めます。見つからなければ -1 を返します。</summary>
    private int FindIconIndex(PointF point)
    {
        for (var i = 0; i < Kinds.Length; i++)
        {
            if (GetIconRect(i).Contains(point)) return i;
        }

        return -1;
    }

    internal override Control? FindControl(PointF point)
    {
        return FindIconIndex(point) >= 0 ? base.FindControl(point) : null;
    }

    internal override void OnMouseHover(PointF point)
    {
        var hoveredIndex = FindIconIndex(point);
        if (_hoveredIndex != hoveredIndex)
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
        var index = FindIconIndex(point);
        if (index < 0) return;

        _editor.Select(Kinds[index]);
        RequestRender();
    }

    internal override void RenderCore(IDrawingContext context)
    {
        var location = GlobalRect.Location;
        for (var i = 0; i < Kinds.Length; i++)
        {
            var texture = _editor.SelectedKind == Kinds[i] ? _selectedTexture
                : _hoveredIndex == i ? _hoveredTexture
                : _normalTexture;
            context.DrawImage(GetIconRect(i) + location, in texture);
        }
    }

    public override void OnParameterChanged(uint parameterId) { }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        parameterId = 0;
        return false;
    }
}
