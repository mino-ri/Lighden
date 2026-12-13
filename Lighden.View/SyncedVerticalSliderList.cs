using VpBridge;

namespace Lighden.View;

/// <summary>
/// 横に連なった複数の垂直スライダー。
/// 各スライダーの横位置は、指定した <see cref="ChainedHorizontalSlider"/> の同じインデックスのツマミの、
/// そのコントロール内での横位置と同期します。
/// 先頭パラメーターを指定した場合、0 番目のスライダーの <see cref="ChainedHorizontalSlider.XOffset"/> だけ左に、
/// 位置が固定された「-1 番目」のスライダーが追加され、コントロールの範囲もその分だけ左に広がります。
/// Enable パラメーターが無効を示すスライダーは表示せず、操作も受け付けません。
/// </summary>
internal class SyncedVerticalSliderList : Control
{
    private readonly ChainedHorizontalSlider _horizontalSlider;
    /// <summary>「-1 番目」のスライダーがあれば 1、なければ 0。</summary>
    private readonly int _leadingSliderCount;
    /// <summary>左端から <see cref="ChainedHorizontalSlider"/> の座標系の原点までの距離。</summary>
    private readonly float _horizontalOriginX;
    /// <summary>「-1 番目」のスライダーを含む、左から順に並ぶスライダーのパラメーター。</summary>
    private readonly AudioParameter[] _parameters;
    /// <summary><see cref="_parameters"/> の各スライダーの Enable パラメーター。null のスライダーは常に有効。</summary>
    private readonly BoolAudioParameter?[] _enableParameters;
    private readonly HashSet<uint> _parameterIds;
    private readonly int[] _stepCounts;
    private readonly RectF _knobTexture;
    private readonly SizeF _knobSize;
    private readonly float _motionHeight;
    private readonly double _yDragFactor;
    private readonly float[] _knobLefts;
    private int _dragIndex = -1;
    private double _dragStartValue;
    private WheelAccumulator _wheelAccumulator;

    /// <param name="horizontalSlider">横位置を同期する対象。</param>
    /// <param name="parameters">左から順に並ぶスライダーのパラメーター。<paramref name="horizontalSlider"/> のスライダー数以下である必要がある。</param>
    /// <param name="rect">「-1 番目」のスライダーを除いたスライダー群の、親コントロール内での位置。全スライダーの高さはこれと同じになる。</param>
    /// <param name="knobTexture">ツマミの画像の切り取り範囲。</param>
    /// <param name="leadingParameter">「-1 番目」のスライダーのパラメーター。null なら「-1 番目」のスライダーは置かない。</param>
    /// <param name="enableParameters">
    /// <paramref name="parameters"/> の各スライダーの Enable パラメーター。null のスライダーは常に有効。
    /// null を指定すると全スライダーが常に有効になる。要素数は <paramref name="parameters"/> と同じである必要がある。
    /// </param>
    /// <param name="yDragFactor">マウスの縦方向の移動量に対する、正規化された値の変化量の比。</param>
    public SyncedVerticalSliderList(ChainedHorizontalSlider horizontalSlider, AudioParameter[] parameters, RectF rect, RectF knobTexture, AudioParameter? leadingParameter = null, BoolAudioParameter?[]? enableParameters = null, double yDragFactor = -3.5)
        : base(CalculateWholeRect(rect, leadingParameter is null ? 0f : horizontalSlider.XOffset))
    {
        if (parameters.Length > horizontalSlider.SliderCount)
        {
            throw new ArgumentException("The number of parameters must not exceed the slider count of the horizontal slider.", nameof(parameters));
        }

        enableParameters ??= new BoolAudioParameter?[parameters.Length];
        if (enableParameters.Length != parameters.Length)
        {
            throw new ArgumentException("The number of enable parameters must be the same as the number of parameters.", nameof(enableParameters));
        }

        _horizontalSlider = horizontalSlider;
        _leadingSliderCount = leadingParameter is null ? 0 : 1;
        _horizontalOriginX = leadingParameter is null ? 0f : horizontalSlider.XOffset;
        _parameters = leadingParameter is null ? parameters : [leadingParameter, .. parameters];
        _enableParameters = leadingParameter is null ? enableParameters : [null, .. enableParameters];
        _parameterIds =
        [
            .. _parameters.Select(p => p.ParameterId),
            .. _enableParameters.OfType<BoolAudioParameter>().Select(p => p.ParameterId),
        ];
        _stepCounts = [.. _parameters.Select(p => p.ParameterInfo.StepCount == 0 ? 128 : p.ParameterInfo.StepCount)];
        _knobTexture = knobTexture;
        _knobSize = TextureToControl(knobTexture.Size);
        _motionHeight = rect.Height - _knobSize.Height;
        _yDragFactor = yDragFactor;
        _knobLefts = new float[_parameters.Length];
    }

    private static RectF CalculateWholeRect(in RectF rect, float leadingWidth)
    {
        return new RectF(rect.Left - leadingWidth, rect.Top, rect.Right, rect.Bottom);
    }

    private void RecalculatePositions()
    {
        for (var i = 0; i < _parameters.Length; i++)
        {
            var horizontalIndex = i - _leadingSliderCount;
            _knobLefts[i] = horizontalIndex < 0 ? 0f : _horizontalOriginX + _horizontalSlider.GetKnobLeft(horizontalIndex);
        }
    }

    private bool IsEnabled(int index) => _enableParameters[index] is not { Value: false };

    /// <summary>指定した点を含む有効なスライダーのインデックスを求めます。見つからなければ -1 を返します。</summary>
    private int FindSliderIndex(PointF point)
    {
        RecalculatePositions();

        // スライダーが重なる場合は後から描画される右側を優先する
        for (var i = _parameters.Length - 1; i >= 0; i--)
        {
            if (IsEnabled(i)
                && _knobLefts[i] <= point.X && point.X <= _knobLefts[i] + _knobSize.Width
                && 0f <= point.Y && point.Y <= Rect.Height)
            {
                return i;
            }
        }

        return -1;
    }

    internal override Control? FindControl(PointF point)
    {
        return FindSliderIndex(point) >= 0 ? base.FindControl(point) : null;
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        _dragIndex = FindSliderIndex(point);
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

        var delta = (point.Y - mouseDownPoint.Y) * _yDragFactor;
        var newValue = Math.Round(Math.Clamp(_dragStartValue + delta, 0.0, 1.0) * stepCount) / stepCount;

        parameter.PlainValue = parameter.NormalizedToPlain(newValue);
        RequestRender();
    }

    internal override bool OnWheel(PointF point, float distance)
    {
        var index = FindSliderIndex(point);
        if (index < 0) return false;

        if (_wheelAccumulator.Apply(_parameters[index], distance))
        {
            RequestRender();
        }

        return true;
    }

    internal override void OnLeftButtonDoubleClick(PointF point)
    {
        var index = FindSliderIndex(point);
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
            if (!IsEnabled(i)) continue;

            // 値が大きいほど上に表示する
            var knobTop = (float)(1.0 - ((IAudioParameter)_parameters[i]).NormalizedValue) * _motionHeight;
            var knobRect = new RectF(
                globalLeft + _knobLefts[i],
                globalTop + knobTop,
                globalLeft + _knobLefts[i] + _knobSize.Width,
                globalTop + knobTop + _knobSize.Height);
            context.DrawImage(in knobRect, in _knobTexture);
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
        var index = FindSliderIndex(point);
        if (index >= 0)
        {
            parameterId = _parameters[index].ParameterId;
            return true;
        }

        parameterId = 0;
        return false;
    }
}
