using System.Numerics;
using System.Runtime.Intrinsics;
using Lighden.Core;
using VpBridge;

namespace Lighden.View;

/// <summary>
/// 1 つのオシレーターのフィルターを編集するコントロール。
/// 背景にオシレーターのスペクトルを横軸を対数軸として描画し、その上にフィルター特性カーブと 3 つのハンドルを描画します。
/// 背景のスペクトルは、フィルターによる減衰前のレベルを単色で描画し、その上に減衰後のレベルを交互配色で描画します。
/// 横軸は倍音番号の対数 (左端が 1 倍音、右端が 256 倍音) で、FilterCutoff の範囲 (0 ～ 8 オクターブ) と一致します。
/// カットオフハンドルの縦位置は上端が FilterLevel の 0、下端が 1 で、背景のスペクトルと同じ縦軸の変換で 1 - FilterLevel に対応します。
/// これにより、カットオフハンドルの高さは、フィルター特性カーブのうちフィルターの効果が及ばない帯域の高さと一致します。
/// LowCut / HighCut ハンドルはカットオフハンドルと同じ高さで左右に動くスライダーで、
/// カットオフハンドルとの中心間の距離が 1 オクターブ分で 0、<see cref="MinCutHandlePixelDistance"/> で 1 となるよう線形に対応します。
/// グラフの横範囲からはみ出す LowCut / HighCut ハンドルは表示せず、操作も受け付けません。
/// カーブは各倍音に掛かるフィルター係数を表し、上端を 100% として背景のスペクトルと同じ縦軸の変換で描画します。
/// カーブの縦の描画範囲は、ハンドルの中心が動く範囲と同じです。
/// ハンドルがコントロールからはみ出さないよう、グラフの描画範囲はハンドルの大きさの半分だけ内側に縮めています。
/// </summary>
internal sealed class FilterControl : Control
{
    private enum Handle
    {
        None = -1,
        Cutoff = 0,
        LowCut = 1,
        HighCut = 2,
    }

    private const int HandleCount = 3;
    private const float OctaveCount = 8f;
    private const float SemitonesPerOctave = 12f;
    /// <summary>値が 0 のときの、カットオフハンドルと LowCut / HighCut ハンドルの中心間の距離 (オクターブ)。</summary>
    private const float MaxCutHandleOctaveDistance = 1f;
    /// <summary>値が 1 のときの、カットオフハンドルと LowCut / HighCut ハンドルの中心間の距離 (ピクセル)。</summary>
    private const int MinCutHandlePixelDistance = 40;
    private const int CurveSamplesPerOctave = 32;
    private const int CurvePointCount = (int)OctaveCount * CurveSamplesPerOctave + 1;
    /// <summary><see cref="IDrawingContext.DrawPolyline"/> 1 回で描画できる頂点数の上限。</summary>
    private const int PolylineChunkPointCount = 16;
    private const int CurvePixelThickness = 6;
    // 連続値パラメーターのドラッグは、稼働範囲が広いためコントロールごとに丸め範囲を変える
    private const int ContinuousStepCountCutoff = 512;
    private const int ContinuousStepCountLevel = 256;
    private const int ContinuousStepCountCut = 128;

    private readonly LighdenModel _model;
    private readonly AudioParameter _cutoffParameter;
    private readonly AudioParameter _levelParameter;
    private readonly AudioParameter _lowCutParameter;
    private readonly AudioParameter _highCutParameter;
    private readonly OscillatorUnitUnit _unit;
    private readonly AudioParameter[] _spectrumParameters;
    private readonly HashSet<uint> _parameterIds;
    /// <summary>各倍音の、1 倍音を 0 とするオクターブ単位の位置。</summary>
    private readonly Vector256<float>[] _partialOctaves;
    private readonly float[] _partialFilterFactors;
    private readonly float[] _unfilteredGraphValues;
    private readonly float[] _filteredGraphValues;
    private readonly Vector4 _evenBarColor;
    private readonly Vector4 _oddBarColor;
    private readonly Vector4 _unfilteredBarColor;
    private readonly Vector4 _curveColor;
    private readonly Vector4 _cutLineColor;
    private readonly float _cutLineThickness;
    private readonly PointF[] _cutLinePoints = new PointF[2];
    /// <summary><see cref="Handle"/> の順に並べた、各ハンドルの画像の切り取り範囲。</summary>
    private readonly RectF[] _knobTextures;
    /// <summary><see cref="Handle"/> の順に並べた、各ハンドルの大きさ。</summary>
    private readonly SizeF[] _knobSizes;
    /// <summary>全ハンドルの中で最大の幅と高さ。</summary>
    private readonly SizeF _maxKnobSize;
    /// <summary>カーブ上の各点の、グラフ左端を 0、右端を <see cref="OctaveCount"/> とする横位置。<see cref="Vector256{T}"/> の倍数の長さに切り上げてある。</summary>
    private readonly Vector256<float>[] _curveOctaves;
    private readonly float[] _curveBells;
    private readonly PointF[] _curvePoints = new PointF[CurvePointCount];
    /// <summary>各ハンドルの中心の、このコントロール内での位置。</summary>
    private readonly PointF[] _handleCenters = new PointF[HandleCount];
    private readonly bool[] _isHandleVisible = new bool[HandleCount];
    private Handle _dragHandle = Handle.None;
    private double _dragStartCutoff;
    /// <summary>ドラッグ開始時の FilterLevel の、<see cref="LevelToGraph"/> で変換した値。</summary>
    private double _dragStartLevelGraph;
    private double _dragStartCut;
    private WheelAccumulator _wheelAccumulator;

    /// <param name="model">複数のパラメーターをまとめて編集するためのモデル。</param>
    /// <param name="unit">編集対象のオシレーター。</param>
    /// <param name="spectrumParameters">背景に表示するオシレーターの、各倍音の音量を表すパラメーター。</param>
    /// <param name="rect">親コントロール内での位置。</param>
    /// <param name="evenBarColor">減衰後のレベルを表す、偶数番目のバーの色。</param>
    /// <param name="oddBarColor">減衰後のレベルを表す、奇数番目のバーの色。</param>
    /// <param name="unfilteredBarColor">減衰前のレベルを表すバーの色。</param>
    /// <param name="curveColor">フィルター特性カーブの色。</param>
    /// <param name="cutLineColor">LowCut / HighCut ハンドルの中心どうしを結ぶ直線の色。</param>
    /// <param name="cutLinePixelThickness">LowCut / HighCut ハンドルの中心どうしを結ぶ直線の、ピクセル単位の太さ。</param>
    /// <param name="cutoffKnobTexture">カットオフハンドルの画像の切り取り範囲。</param>
    /// <param name="lowCutKnobTexture">LowCut ハンドルの画像の切り取り範囲。</param>
    /// <param name="highCutKnobTexture">HighCut ハンドルの画像の切り取り範囲。</param>
    public FilterControl(
        LighdenModel model,
        OscillatorUnitUnit unit,
        AudioParameter[] spectrumParameters,
        RectF rect,
        Vector4 evenBarColor,
        Vector4 oddBarColor,
        Vector4 unfilteredBarColor,
        Vector4 curveColor,
        Vector4 cutLineColor,
        int cutLinePixelThickness,
        RectF cutoffKnobTexture,
        RectF lowCutKnobTexture,
        RectF highCutKnobTexture)
        : base(rect)
    {
        _model = model;
        _unit = unit;
        _cutoffParameter = unit.FilterCutoffParameter;
        _levelParameter = unit.FilterLevelParameter;
        _lowCutParameter = unit.LowCutParameter;
        _highCutParameter = unit.HighCutParameter;
        _spectrumParameters = spectrumParameters;
        _parameterIds =
        [
            _cutoffParameter.ParameterId,
            _levelParameter.ParameterId,
            _lowCutParameter.ParameterId,
            _highCutParameter.ParameterId,
            .. spectrumParameters.Select(p => p.ParameterId),
        ];
        _unfilteredGraphValues = new float[spectrumParameters.Length];
        _filteredGraphValues = new float[spectrumParameters.Length];
        _evenBarColor = evenBarColor;
        _oddBarColor = oddBarColor;
        _unfilteredBarColor = unfilteredBarColor;
        _curveColor = curveColor;
        _cutLineColor = cutLineColor;
        _cutLineThickness = cutLinePixelThickness / PixelControlHeight;
        _knobTextures = [cutoffKnobTexture, lowCutKnobTexture, highCutKnobTexture];
        _knobSizes = [.. _knobTextures.Select(texture => TextureToControl(texture.Size))];
        _maxKnobSize = new SizeF(_knobSizes.Max(size => size.Width), _knobSizes.Max(size => size.Height));

        var vectorLength = Vector256<float>.Count;
        _partialOctaves = new Vector256<float>[(spectrumParameters.Length + vectorLength - 1) / vectorLength];
        var partialOctaves = new float[_partialOctaves.Length * vectorLength];
        for (var i = 0; i < partialOctaves.Length; i++)
        {
            partialOctaves[i] = MathF.Log2(i + 1);
        }

        for (var i = 0; i < _partialOctaves.Length; i++)
        {
            _partialOctaves[i] = Vector256.Create(partialOctaves, i * vectorLength);
        }

        _partialFilterFactors = new float[partialOctaves.Length];

        _curveOctaves = new Vector256<float>[(CurvePointCount + vectorLength - 1) / vectorLength];
        var octaves = new float[_curveOctaves.Length * vectorLength];
        for (var i = 0; i < octaves.Length; i++)
        {
            octaves[i] = (float)i / CurveSamplesPerOctave;
        }

        for (var i = 0; i < _curveOctaves.Length; i++)
        {
            _curveOctaves[i] = Vector256.Create(octaves, i * vectorLength);
        }

        _curveBells = new float[octaves.Length];
    }

    private float GraphLeft => _maxKnobSize.Width / 2f;

    private float GraphWidth => Rect.Width - _maxKnobSize.Width;

    private float GraphTop => _maxKnobSize.Height / 2f;

    private float GraphHeight => Rect.Height - _maxKnobSize.Height;

    private float CutoffOctave => _unit.FilterCutoff / SemitonesPerOctave;

    private float OctaveToX(float octave) => GraphLeft + octave / OctaveCount * GraphWidth;

    private float MaxCutHandleDistance => MaxCutHandleOctaveDistance / OctaveCount * GraphWidth;

    private static float MinCutHandleDistance => MinCutHandlePixelDistance / PixelControlWidth;

    /// <summary>LowCut / HighCut の値から、カットオフハンドルとの中心間の距離を求めます。</summary>
    private float CutToHandleDistance(float cut) => MaxCutHandleDistance - cut * (MaxCutHandleDistance - MinCutHandleDistance);

    /// <summary>FilterLevel を、背景のスペクトルと同じ縦軸の変換で、下端を 0、上端を 1 とするグラフ上の位置に変換します。</summary>
    private static double LevelToGraph(double level) => SpectrumControl.ValueToGraph(1.0 - level);

    /// <summary><see cref="LevelToGraph"/> の逆変換です。</summary>
    private static float GraphToLevel(double graph) => (float)(1.0 - SpectrumControl.GraphToValue(graph));

    /// <summary>FilterLevel を、このコントロール内での縦位置に変換します。</summary>
    private float LevelToY(float level) => GraphTop + (float)(1.0 - LevelToGraph(level)) * GraphHeight;

    private static int GetStepCount(AudioParameter parameter, int continuousStepCount) => parameter.ParameterInfo.StepCount == 0 ? continuousStepCount : parameter.ParameterInfo.StepCount;

    private static double RoundToStep(AudioParameter parameter, double normalizedValue, int continuousStepCount)
    {
        var stepCount = GetStepCount(parameter, continuousStepCount);
        return Math.Round(Math.Clamp(normalizedValue, 0.0, 1.0) * stepCount) / stepCount;
    }

    private AudioParameter GetCutParameter(Handle handle) => handle == Handle.LowCut ? _lowCutParameter : _highCutParameter;

    private void RecalculateHandleCenters()
    {
        var cutoffCenter = new PointF(OctaveToX(CutoffOctave), LevelToY(_unit.FilterLevel));
        var lowCutX = cutoffCenter.X - CutToHandleDistance(_unit.LowCut);
        var highCutX = cutoffCenter.X + CutToHandleDistance(_unit.HighCut);

        _handleCenters[(int)Handle.Cutoff] = cutoffCenter;
        _handleCenters[(int)Handle.LowCut] = new PointF(lowCutX, cutoffCenter.Y);
        _handleCenters[(int)Handle.HighCut] = new PointF(highCutX, cutoffCenter.Y);
        _isHandleVisible[(int)Handle.Cutoff] = true;
        _isHandleVisible[(int)Handle.LowCut] = lowCutX >= GraphLeft;
        _isHandleVisible[(int)Handle.HighCut] = highCutX <= GraphLeft + GraphWidth;
    }

    private bool IsInHandle(Handle handle, PointF point)
    {
        if (!_isHandleVisible[(int)handle]) return false;

        var center = _handleCenters[(int)handle];
        var knobSize = _knobSizes[(int)handle];
        return MathF.Abs(point.X - center.X) <= knobSize.Width / 2f && MathF.Abs(point.Y - center.Y) <= knobSize.Height / 2f;
    }

    private Handle FindHandle(PointF point)
    {
        RecalculateHandleCenters();

        // ハンドルが重なる場合は、最前面に描画するカットオフハンドルを優先する
        if (IsInHandle(Handle.Cutoff, point)) return Handle.Cutoff;
        if (IsInHandle(Handle.HighCut, point)) return Handle.HighCut;
        if (IsInHandle(Handle.LowCut, point)) return Handle.LowCut;
        return Handle.None;
    }

    internal override Control? FindControl(PointF point)
    {
        return FindHandle(point) != Handle.None ? base.FindControl(point) : null;
    }

    internal override void OnLeftButtonDown(PointF point)
    {
        _dragHandle = FindHandle(point);
        switch (_dragHandle)
        {
            case Handle.Cutoff:
                _dragStartCutoff = ((IAudioParameter)_cutoffParameter).NormalizedValue;
                _dragStartLevelGraph = LevelToGraph(_unit.FilterLevel);
                _model.BeginGroupEdit();
                break;
            case Handle.LowCut:
            case Handle.HighCut:
                var parameter = GetCutParameter(_dragHandle);
                _dragStartCut = ((IAudioParameter)parameter).NormalizedValue;
                parameter.BeginEdit();
                break;
        }
    }

    internal override void OnLeftButtonUp(PointF point)
    {
        switch (_dragHandle)
        {
            case Handle.Cutoff:
                _model.EndGroupEdit();
                break;
            case Handle.LowCut:
            case Handle.HighCut:
                GetCutParameter(_dragHandle).EndEdit();
                break;
        }

        _dragHandle = Handle.None;
    }

    internal override void OnMouseDrag(PointF point, PointF mouseDownPoint)
    {
        var delta = point - mouseDownPoint;
        switch (_dragHandle)
        {
            case Handle.Cutoff:
                // ハンドルがマウスにそのまま追従するよう、グラフの大きさを値の全範囲に対応させる
                var newCutoff = RoundToStep(_cutoffParameter, _dragStartCutoff + delta.X / GraphWidth, ContinuousStepCountCutoff);
                // 下端付近でハンドルが大きく飛ばないよう、FilterLevel は値ではなくグラフ上の位置で段階に丸める
                var newLevelGraph = RoundToStep(_levelParameter, _dragStartLevelGraph - delta.Y / GraphHeight, ContinuousStepCountLevel);
                using (_cutoffParameter.BeginEdit())
                {
                    _cutoffParameter.PlainValue = _cutoffParameter.NormalizedToPlain(newCutoff);
                }
                using (_levelParameter.BeginEdit())
                {
                    _levelParameter.PlainValue = GraphToLevel(newLevelGraph);
                }
                break;
            case Handle.LowCut:
            case Handle.HighCut:
                var parameter = GetCutParameter(_dragHandle);
                // ハンドルがマウスにそのまま追従するよう、カットオフハンドルに近づく向きの移動量を値の変化量に換算する
                var towardCutoff = _dragHandle == Handle.LowCut ? delta.X : -delta.X;
                var newCut = RoundToStep(parameter, _dragStartCut + towardCutoff * 8f, ContinuousStepCountCut);
                parameter.PlainValue = parameter.NormalizedToPlain(newCut);
                break;
            default:
                return;
        }

        RequestRender();
    }

    internal override bool OnWheel(PointF point, float distance)
    {
        var handle = FindHandle(point);
        var isChanged = handle switch
        {
            Handle.Cutoff => ApplyLevelWheel(distance),
            Handle.LowCut or Handle.HighCut => _wheelAccumulator.Apply(GetCutParameter(handle), distance),
            _ => false,
        };

        if (isChanged)
        {
            RequestRender();
        }

        return handle != Handle.None;
    }

    /// <summary>ホイールの回転量に応じて、FilterLevel をドラッグと同じくグラフ上の位置を基準として増減します。上方向の回転でハンドルが上に動き、FilterLevel は減少します。</summary>
    private bool ApplyLevelWheel(float distance)
    {
        var currentValue = _unit.FilterLevel;
        var currentGraph = LevelToGraph(currentValue);
        if (_wheelAccumulator.TryStep(currentGraph, _levelParameter.ParameterInfo.StepCount, distance, out var newGraph))
        {
            var newValue = GraphToLevel(newGraph);
            if (newValue != currentValue)
            {
                using var _ = _levelParameter.BeginEdit();
                _levelParameter.PlainValue = newValue;
            }
        }

        return true;
    }

    internal override void OnLeftButtonDoubleClick(PointF point)
    {
        switch (FindHandle(point))
        {
            case Handle.Cutoff:
                using (_model.BeginGroupEdit())
                {
                    ResetParameter(_cutoffParameter);
                    ResetParameter(_levelParameter);
                }

                break;
            case Handle.LowCut:
                ResetParameter(_lowCutParameter);
                break;
            case Handle.HighCut:
                ResetParameter(_highCutParameter);
                break;
            default:
                return;
        }

        RequestRender();
    }

    private static void ResetParameter(AudioParameter parameter)
    {
        using (parameter.BeginEdit())
        {
            parameter.PlainValue = parameter.NormalizedToPlain(parameter.ParameterInfo.DefaultNormalizedValue);
        }
    }

    internal override void RenderCore(IDrawingContext context)
    {
        var globalLeft = GlobalRect.Left;
        var globalTop = GlobalRect.Top;

        RecalculatePartialFilterFactors();
        for (var i = 0; i < _spectrumParameters.Length; i++)
        {
            var level = ((IAudioParameter)_spectrumParameters[i]).NormalizedValue;
            _unfilteredGraphValues[i] = (float)SpectrumControl.ValueToGraph(level);
            _filteredGraphValues[i] = (float)SpectrumControl.ValueToGraph(level * _partialFilterFactors[i]);
        }

        var graphRect = new RectF(globalLeft + GraphLeft, globalTop, globalLeft + GraphLeft + GraphWidth, GlobalRect.Bottom);
        context.DrawLogSpectrumGraph(in graphRect, in _unfilteredBarColor, in _unfilteredBarColor, _unfilteredGraphValues);
        context.DrawLogSpectrumGraph(in graphRect, in _evenBarColor, in _oddBarColor, _filteredGraphValues);

        RenderCurve(context);

        RecalculateHandleCenters();
        RenderCutLine(context);
        RenderHandle(context, Handle.LowCut);
        RenderHandle(context, Handle.Cutoff);
        RenderHandle(context, Handle.HighCut);
    }

    /// <summary>DSP と同じ計算で、各倍音に掛かるフィルター係数を求めます。</summary>
    private void RecalculatePartialFilterFactors()
    {
        var cutoff = Vector256.Create(CutoffOctave);
        var lowCut = _unit.LowCut;
        var highCut = _unit.HighCut;
        var level = _unit.FilterLevel;
        var filteredFactor = Vector256.Create(level);
        var dryFactor = Vector256.Create(OscillatorFilter.GetDryLevel(level));
        var vectorLength = Vector256<float>.Count;
        for (var i = 0; i < _partialOctaves.Length; i++)
        {
            var factors = dryFactor + filteredFactor * OscillatorFilter.CalculateBell(_partialOctaves[i] - cutoff, lowCut, highCut);
            factors.CopyTo(_partialFilterFactors, i * vectorLength);
        }
    }

    private void RenderCurve(IDrawingContext context)
    {
        var cutoff = Vector256.Create(CutoffOctave);
        var lowCut = _unit.LowCut;
        var highCut = _unit.HighCut;
        var vectorLength = Vector256<float>.Count;
        for (var i = 0; i < _curveOctaves.Length; i++)
        {
            OscillatorFilter.CalculateBell(_curveOctaves[i] - cutoff, lowCut, highCut).CopyTo(_curveBells, i * vectorLength);
        }

        var level = _unit.FilterLevel;
        var dryLevel = OscillatorFilter.GetDryLevel(level);
        var globalLeft = GlobalRect.Left;
        var globalTop = GlobalRect.Top;
        for (var i = 0; i < _curvePoints.Length; i++)
        {
            var factor = dryLevel + level * _curveBells[i];
            _curvePoints[i] = new PointF(
                globalLeft + OctaveToX((float)i / CurveSamplesPerOctave),
                globalTop + GraphTop + (float)(1.0 - SpectrumControl.ValueToGraph(factor)) * GraphHeight);
        }

        // 1 回で描画できる頂点数に上限があるため、隣り合う区間で端点を共有しながら分けて描画する
        var thickness = CurvePixelThickness / PixelControlHeight;
        for (var start = 0; start < _curvePoints.Length - 1; start += PolylineChunkPointCount - 1)
        {
            var count = Math.Min(PolylineChunkPointCount, _curvePoints.Length - start);
            context.DrawPolyline(_curvePoints.AsSpan(start, count), in _curveColor, thickness);
        }
    }

    private void RenderCutLine(IDrawingContext context)
    {
        // 隠れているハンドルの側は、グラフの端で打ち切る
        var graphLeft = GlobalRect.Left + GraphLeft;
        var graphRight = graphLeft + GraphWidth;
        var lowCutCenter = _handleCenters[(int)Handle.LowCut];
        var highCutCenter = _handleCenters[(int)Handle.HighCut];
        _cutLinePoints[0] = new PointF(Math.Max(GlobalRect.Left + lowCutCenter.X, graphLeft), GlobalRect.Top + lowCutCenter.Y);
        _cutLinePoints[1] = new PointF(Math.Min(GlobalRect.Left + highCutCenter.X, graphRight), GlobalRect.Top + highCutCenter.Y);
        context.DrawPolyline(_cutLinePoints, in _cutLineColor, _cutLineThickness);
    }

    private void RenderHandle(IDrawingContext context, Handle handle)
    {
        if (!_isHandleVisible[(int)handle]) return;

        var center = _handleCenters[(int)handle];
        var knobSize = _knobSizes[(int)handle];
        var left = GlobalRect.Left + center.X - knobSize.Width / 2f;
        var top = GlobalRect.Top + center.Y - knobSize.Height / 2f;
        var knobRect = new RectF(left, top, left + knobSize.Width, top + knobSize.Height);
        context.DrawImage(in knobRect, in _knobTextures[(int)handle]);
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
        switch (FindHandle(point))
        {
            case Handle.Cutoff:
                parameterId = _cutoffParameter.ParameterId;
                return true;
            case Handle.LowCut:
                parameterId = _lowCutParameter.ParameterId;
                return true;
            case Handle.HighCut:
                parameterId = _highCutParameter.ParameterId;
                return true;
            default:
                parameterId = 0;
                return false;
        }
    }
}
