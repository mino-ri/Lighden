using System.Numerics;
using VpBridge;

namespace Lighden.View;

/// <summary>エンベロープの背景に描画する折れ線。</summary>
/// <param name="Parameters">
/// 左の縦線から順に、各縦線上の頂点の高さを表すパラメーター。null の頂点は高さ 0 として扱う。
/// 要素数は <see cref="ChainedHorizontalSlider.SliderCount"/> + 1 である必要がある。
/// </param>
/// <param name="EnableParameters">
/// 左の縦線から順に、各縦線上の頂点の有効・無効を表すパラメーター。null の頂点は常に有効として扱う。
/// 無効な頂点の高さは直前の頂点と同じになる。要素数は <paramref name="Parameters"/> と同じである必要がある。
/// </param>
/// <param name="Color">線の色。</param>
internal sealed record EnvelopeGraphLine(AudioParameter?[] Parameters, BoolAudioParameter?[] EnableParameters, Vector4 Color);

/// <summary>
/// エンベロープの縦線・ループ区間・折れ線を背景として描画するパネル。
/// 0 本目の縦線は <see cref="ChainedHorizontalSlider"/> の 0 番目のスライダーの左端から
/// <see cref="ChainedHorizontalSlider.XOffset"/> だけ左のツマミ位置に固定され、
/// n 本目 (n ≥ 1) の縦線は n - 1 番目のツマミの横位置に同期します。
/// 子コントロールの再描画要求は、背景を含むこのパネル全体の再描画要求に置き換えられます。
/// 縦線とループ区間はパネルの下端まで描画し、折れ線は下端の Enable トグルボタン列を除いた領域に描画します。
/// </summary>
internal sealed class EnvelopeBackgroundPanel : Panel
{
    private const int KnobPixelSize = 60;
    private const int VerticalLinePixelOffset = 28;
    private const int VerticalLinePixelWidth = 4;
    private const int GraphLinePixelThickness = 8;
    private const int EnableToggleAreaPixelHeight = 40;
    private const int LoopStartLineIndex = 2;
    private const int LoopEndLineIndex = 3;
    private static readonly Vector4 VerticalLineColor = new(184f / 255f, 184f / 255f, 184f / 255f, 1f);
    private static readonly Vector4 LoopAreaColor = new(229f / 255f, 229f / 255f, 229f / 255f, 1f);

    private readonly ChainedHorizontalSlider _horizontalSlider;
    /// <summary>描画順に並べた折れ線。最後の要素が最前面に描画される。</summary>
    private readonly EnvelopeGraphLine[] _graphLines;
    private readonly HashSet<uint> _parameterIds;
    /// <summary>各縦線に対応するツマミの左端の、描画領域全体の中での横位置。</summary>
    private readonly float[] _lineKnobLefts;
    private readonly PointF[] _graphPoints;

    /// <param name="horizontalSlider">縦線の横位置を同期する対象。</param>
    /// <param name="rect">親コントロール内での位置。</param>
    /// <param name="mainLine">最前面に描画するメインの折れ線。</param>
    /// <param name="subLines">メインの折れ線の背後に描画するサブの折れ線。</param>
    public EnvelopeBackgroundPanel(ChainedHorizontalSlider horizontalSlider, RectF rect, EnvelopeGraphLine mainLine, params EnvelopeGraphLine[] subLines)
        : base(rect)
    {
        var lineCount = horizontalSlider.SliderCount + 1;
        _graphLines = [.. subLines, mainLine];
        if (_graphLines.Any(line => line.Parameters.Length != lineCount || line.EnableParameters.Length != lineCount))
        {
            throw new ArgumentException("The number of parameters of each line must be the slider count of the horizontal slider plus one.", nameof(mainLine));
        }

        _horizontalSlider = horizontalSlider;
        _parameterIds =
        [
            .. _graphLines.SelectMany(line => line.Parameters).OfType<AudioParameter>().Select(p => p.ParameterId),
            .. _graphLines.SelectMany(line => line.EnableParameters).OfType<BoolAudioParameter>().Select(p => p.ParameterId),
        ];
        _lineKnobLefts = new float[lineCount];
        _graphPoints = new PointF[lineCount];
    }

    internal override void RequestRender(Control control) => Parent?.RequestRender(this);

    public override void OnParameterChanged(uint parameterId)
    {
        if (_parameterIds.Contains(parameterId) || _horizontalSlider.ContainsParameter(parameterId))
        {
            RequestRender();
        }

        base.OnParameterChanged(parameterId);
    }

    internal override void RenderCore(IDrawingContext context)
    {
        RecalculateLineKnobLefts();

        var top = GlobalRect.Top;
        var bottom = GlobalRect.Bottom;
        var lineOffset = VerticalLinePixelOffset / PixelControlWidth;
        var lineWidth = VerticalLinePixelWidth / PixelControlWidth;

        var loopArea = new RectF(
            _lineKnobLefts[LoopStartLineIndex] + lineOffset,
            top,
            _lineKnobLefts[LoopEndLineIndex] + lineOffset + lineWidth,
            bottom);
        context.FillRectangle(in loopArea, in LoopAreaColor);

        foreach (var knobLeft in _lineKnobLefts)
        {
            var lineRect = new RectF(knobLeft + lineOffset, top, knobLeft + lineOffset + lineWidth, bottom);
            context.FillRectangle(in lineRect, in VerticalLineColor);
        }

        var knobCenterX = KnobPixelSize / 2f / PixelControlWidth;
        var knobCenterY = KnobPixelSize / 2f / PixelControlHeight;
        var motionHeight = GlobalRect.Height - (EnableToggleAreaPixelHeight + KnobPixelSize) / PixelControlHeight;
        var thickness = GraphLinePixelThickness / PixelControlHeight;
        foreach (var graphLine in _graphLines)
        {
            var value = 0f;
            for (var i = 0; i < _graphPoints.Length; i++)
            {
                if (graphLine.EnableParameters[i] is not { Value: false })
                {
                    value = graphLine.Parameters[i] is IAudioParameter parameter ? (float)parameter.NormalizedValue : 0f;
                }

                // 値が大きいほど上に表示する
                _graphPoints[i] = new PointF(_lineKnobLefts[i] + knobCenterX, top + knobCenterY + (1f - value) * motionHeight);
            }

            context.DrawPolyline(_graphPoints, graphLine.Color, thickness);
        }

        base.RenderCore(context);
    }

    private void RecalculateLineKnobLefts()
    {
        var sliderLeft = _horizontalSlider.GlobalRect.Left;
        _lineKnobLefts[0] = sliderLeft - _horizontalSlider.XOffset;
        for (var i = 1; i < _lineKnobLefts.Length; i++)
        {
            _lineKnobLefts[i] = sliderLeft + _horizontalSlider.GetKnobLeft(i - 1);
        }
    }
}
