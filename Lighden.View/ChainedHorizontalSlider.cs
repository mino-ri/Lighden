using VpBridge;

namespace Lighden.View;

/// <summary>
/// 横に連なった複数の水平スライダー。
/// 各スライダーは、左隣のスライダーのツマミの左端から <c>xOffset</c> だけ右の位置に配置されます。
/// </summary>
internal class ChainedHorizontalSlider : Control
{
    private readonly AudioParameter[] _parameters;
    private readonly HashSet<uint> _parameterIds;
    private readonly int[] _stepCounts;
    private readonly float _xOffset;
    private readonly RectF _knobTexture;
    private readonly SizeF _knobSize;
    private readonly float _motionWidth;
    private readonly double _xDragFactor;
    private readonly float[] _knobLefts;
    private int _dragIndex = -1;
    private double _dragStartValue;
    private WheelAccumulator _wheelAccumulator;

    /// <param name="parameters">左から順に並ぶスライダーのパラメーター。</param>
    /// <param name="firstSliderRect">最も左のスライダーの、親コントロール内での位置。全スライダーの横幅・高さはこれと同じになる。</param>
    /// <param name="xOffset">左隣のスライダーのツマミの左端から、スライダーの左端までの距離。</param>
    /// <param name="knobTexture">ツマミの画像の切り取り範囲。</param>
    /// <param name="xDragFactor">マウスの横方向の移動量に対する、正規化された値の変化量の比。</param>
    public ChainedHorizontalSlider(AudioParameter[] parameters, RectF firstSliderRect, float xOffset, RectF knobTexture, double xDragFactor = 5.0)
        : base(CalculateWholeRect(parameters.Length, firstSliderRect, xOffset, TextureToControl(knobTexture.Size).Width))
    {
        _parameters = parameters;
        _parameterIds = [.. parameters.Select(p => p.ParameterId)];
        _stepCounts = [.. parameters.Select(p => p.ParameterInfo.StepCount == 0 ? 128 : p.ParameterInfo.StepCount)];
        _xOffset = xOffset;
        _knobTexture = knobTexture;
        _knobSize = TextureToControl(knobTexture.Size);
        _motionWidth = firstSliderRect.Width - _knobSize.Width;
        _xDragFactor = xDragFactor;
        _knobLefts = new float[parameters.Length];
    }

    /// <summary>全てのツマミが右端にあるときに、全スライダーが収まる範囲を求めます。</summary>
    private static RectF CalculateWholeRect(int sliderCount, in RectF firstSliderRect, float xOffset, float knobWidth)
    {
        var motionWidth = firstSliderRect.Width - knobWidth;
        var lastSliderLeft = firstSliderRect.Left + Math.Max(sliderCount - 1, 0) * (motionWidth + xOffset);
        return new RectF(firstSliderRect.Left, firstSliderRect.Top, lastSliderLeft + firstSliderRect.Width, firstSliderRect.Bottom);
    }

    /// <summary>スライダーの数。</summary>
    internal int SliderCount => _parameters.Length;

    /// <summary>左隣のスライダーのツマミの左端から、スライダーの左端までの距離。</summary>
    internal float XOffset => _xOffset;

    /// <summary>指定したパラメーターが、このコントロールで操作されるものかどうかを判定します。</summary>
    internal bool ContainsParameter(uint parameterId) => _parameterIds.Contains(parameterId);

    /// <summary>現在のパラメーター値に基づく、指定したツマミの左端をこのコントロール内の座標で取得します。</summary>
    internal float GetKnobLeft(int index)
    {
        RecalculatePositions();
        return _knobLefts[index];
    }

    /// <summary>
    /// エンベロープのハンドル位置を、描画領域全体の中でのツマミの左端として取得します。
    /// 0 番目のハンドルは 0 番目のスライダーの左端から <see cref="XOffset"/> だけ左に固定され、
    /// n 番目 (n ≥ 1) のハンドルは n - 1 番目のツマミの位置になります。
    /// </summary>
    /// <param name="index">0 以上 <see cref="SliderCount"/> 以下のハンドルのインデックス。</param>
    internal float GetGlobalHandleLeft(int index)
    {
        return index == 0 ? GlobalRect.Left - _xOffset : GlobalRect.Left + GetKnobLeft(index - 1);
    }

    /// <summary>各ツマミの左端を、コントロール内の座標で再計算します。</summary>
    private void RecalculatePositions()
    {
        var sliderLeft = 0f;
        for (var i = 0; i < _parameters.Length; i++)
        {
            _knobLefts[i] = sliderLeft + (float)((IAudioParameter)_parameters[i]).NormalizedValue * _motionWidth;
            sliderLeft = _knobLefts[i] + _xOffset;
        }
    }

    /// <summary>指定した点にあるツマミのインデックスを求めます。見つからなければ -1 を返します。</summary>
    private int FindKnobIndex(PointF point)
    {
        RecalculatePositions();

        // ツマミが重なる場合は後から描画される右側を優先する
        for (var i = _parameters.Length - 1; i >= 0; i--)
        {
            if (_knobLefts[i] <= point.X && point.X <= _knobLefts[i] + _knobSize.Width
                && 0f <= point.Y && point.Y <= _knobSize.Height)
            {
                return i;
            }
        }

        return -1;
    }

    internal override Control? FindControl(PointF point)
    {
        return FindKnobIndex(point) >= 0 ? base.FindControl(point) : null;
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        _dragIndex = FindKnobIndex(point);
        if (_dragIndex < 0) return;

        var parameter = _parameters[_dragIndex];
        _dragStartValue = ((IAudioParameter)parameter).NormalizedValue;
        parameter.BeginEdit();
    }

    internal override void OnLeftButtonUp(PointF point)
    {
        if (_dragIndex < 0) return;

        _parameters[_dragIndex].EndEdit();
        _dragIndex = -1;
    }

    internal override void OnMouseDrag(PointF point, PointF mouseDownPoint)
    {
        if (_dragIndex < 0) return;

        var parameter = _parameters[_dragIndex];
        var stepCount = _stepCounts[_dragIndex];

        var delta = (point.X - mouseDownPoint.X) * _xDragFactor;
        var newValue = Math.Round(Math.Clamp(_dragStartValue + delta, 0.0, 1.0) * stepCount) / stepCount;

        parameter.PlainValue = parameter.NormalizedToPlain(newValue);
        RequestRender();
    }

    internal override bool OnWheel(PointF point, float distance)
    {
        var index = FindKnobIndex(point);
        if (index < 0) return false;

        if (_wheelAccumulator.Apply(_parameters[index], distance))
        {
            RequestRender();
        }

        return true;
    }

    internal override void OnLeftButtonDoubleClick(PointF point)
    {
        var index = FindKnobIndex(point);
        if (index < 0) return;

        var parameter = _parameters[index];
        using (parameter.BeginEdit())
        {
            parameter.PlainValue = parameter.NormalizedToPlain(parameter.ParameterInfo.DefaultNormalizedValue);
        }

        RequestRender();
    }

    internal override void RenderCore(IDrawingContext context)
    {
        RecalculatePositions();

        var globalLeft = GlobalRect.Left;
        var globalTop = GlobalRect.Top;

        for (var i = 0; i < _parameters.Length; i++)
        {
            var knobRect = new RectF(
                globalLeft + _knobLefts[i],
                globalTop,
                globalLeft + _knobLefts[i] + _knobSize.Width,
                globalTop + _knobSize.Height);
            context.DrawImage(in knobRect, in _knobTexture);
        }
    }

    public override void OnParameterChanged(uint parameterId)
    {
        if (_parameterIds.Contains(parameterId))
        {
            RequestRender();
        }
    }

    internal override bool TryFindParameter(PointF point, out uint parameterId)
    {
        var index = FindKnobIndex(point);
        if (index >= 0)
        {
            parameterId = _parameters[index].ParameterId;
            return true;
        }

        parameterId = 0;
        return false;
    }
}
