using VpBridge;

namespace Lighden.View;

/// <summary>
/// エンベロープの各縦線の真下に並ぶ、頂点の有効・無効を切り替えるトグルボタン群。
/// 0 番目のボタンは <see cref="ChainedHorizontalSlider"/> の 0 番目のスライダーの左端から
/// <see cref="ChainedHorizontalSlider.XOffset"/> だけ左のツマミ位置に固定され、
/// n 番目 (n ≥ 1) のボタンは n - 1 番目のツマミの横位置に同期します。
/// コントロールの範囲は、指定した範囲から <see cref="ChainedHorizontalSlider.XOffset"/> だけ左に広がります。
/// </summary>
internal sealed class EnvelopeEnableToggleList : Control
{
    private readonly ChainedHorizontalSlider _horizontalSlider;
    /// <summary>左の縦線から順に並ぶ、各頂点の Enable パラメーター。null の位置にはボタンを置かない。</summary>
    private readonly BoolAudioParameter?[] _parameters;
    private readonly HashSet<uint> _parameterIds;
    private readonly RectF _offTexture;
    private readonly RectF _onTexture;
    private readonly SizeF _buttonSize;
    private readonly float[] _buttonLefts;

    /// <param name="horizontalSlider">横位置を同期する対象。</param>
    /// <param name="parameters">
    /// 左の縦線から順に並ぶ、各頂点の Enable パラメーター。null の位置にはボタンを置かない。
    /// 要素数は <see cref="ChainedHorizontalSlider.SliderCount"/> + 1 である必要がある。
    /// </param>
    /// <param name="rect">0 番目のボタンを除いたボタン群の、親コントロール内での位置。</param>
    /// <param name="offTexture">無効状態のボタンの画像の切り取り範囲。</param>
    /// <param name="onTexture">有効状態のボタンの画像の切り取り範囲。</param>
    public EnvelopeEnableToggleList(ChainedHorizontalSlider horizontalSlider, BoolAudioParameter?[] parameters, RectF rect, RectF offTexture, RectF onTexture)
        : base(new RectF(rect.Left - horizontalSlider.XOffset, rect.Top, rect.Right, rect.Bottom))
    {
        if (parameters.Length != horizontalSlider.SliderCount + 1)
        {
            throw new ArgumentException("The number of parameters must be the slider count of the horizontal slider plus one.", nameof(parameters));
        }

        _horizontalSlider = horizontalSlider;
        _parameters = parameters;
        _parameterIds = [.. parameters.OfType<BoolAudioParameter>().Select(p => p.ParameterId)];
        _offTexture = offTexture;
        _onTexture = onTexture;
        _buttonSize = TextureToControl(offTexture.Size);
        _buttonLefts = new float[parameters.Length];
    }

    private void RecalculatePositions()
    {
        var xOffset = _horizontalSlider.XOffset;
        _buttonLefts[0] = 0f;
        for (var i = 1; i < _buttonLefts.Length; i++)
        {
            _buttonLefts[i] = xOffset + _horizontalSlider.GetKnobLeft(i - 1);
        }
    }

    /// <summary>指定した点を含むボタンのインデックスを求めます。見つからなければ -1 を返します。</summary>
    private int FindButtonIndex(PointF point)
    {
        RecalculatePositions();

        // ボタンが重なる場合は後から描画される右側を優先する
        for (var i = _parameters.Length - 1; i >= 0; i--)
        {
            if (_parameters[i] is not null
                && _buttonLefts[i] <= point.X && point.X <= _buttonLefts[i] + _buttonSize.Width
                && 0f <= point.Y && point.Y <= _buttonSize.Height)
            {
                return i;
            }
        }

        return -1;
    }

    internal override Control? FindControl(PointF point)
    {
        return FindButtonIndex(point) >= 0 ? base.FindControl(point) : null;
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        if (FindButtonIndex(point) is var index and >= 0 && _parameters[index] is { } parameter)
        {
            using (parameter.BeginEdit())
            {
                parameter.Value = !parameter.Value;
            }

            RequestRender();
        }
    }

    internal override void OnLeftButtonDoubleClick(PointF point)
    {
        if (FindButtonIndex(point) is var index and >= 0 && _parameters[index] is { } parameter)
        {
            using (parameter.BeginEdit())
            {
                parameter.PlainValue = parameter.NormalizedToPlain(parameter.ParameterInfo.DefaultNormalizedValue);
            }

            RequestRender();
        }
    }

    internal override void RenderCore(IDrawingContext context)
    {
        RecalculatePositions();

        var globalLeft = GlobalRect.Left;
        var globalTop = GlobalRect.Top;

        for (var i = 0; i < _parameters.Length; i++)
        {
            if (_parameters[i] is not { } parameter) continue;

            var buttonRect = new RectF(
                globalLeft + _buttonLefts[i],
                globalTop,
                globalLeft + _buttonLefts[i] + _buttonSize.Width,
                globalTop + _buttonSize.Height);
            var texture = parameter.Value ? _onTexture : _offTexture;
            context.DrawImage(in buttonRect, in texture);
        }
    }

    public override void OnParameterChanged(uint parameterId)
    {
        if (_parameterIds.Contains(parameterId) || _horizontalSlider.ContainsParameter(parameterId))
        {
            RequestRender();
        }
    }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        if (FindButtonIndex(point) is var index and >= 0 && _parameters[index] is { } parameter)
        {
            parameterId = parameter.ParameterId;
            return true;
        }

        parameterId = 0;
        return false;
    }
}
