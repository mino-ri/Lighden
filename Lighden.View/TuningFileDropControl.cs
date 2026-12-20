using Lighden.Core;
using VpBridge;

namespace Lighden.View;

/// <summary>
/// tun ファイルまたは scl ファイル形式のテキストのドロップを受け入れ、1 チャンネル分のチューニングを設定するコントロール。
/// ダブルクリックすると、全てのピッチを既定値に戻します。
/// 全てのピッチが既定値かどうかで、チューニング未設定・設定済みの表示を切り替えます。
/// </summary>
internal class TuningFileDropControl : TextDropControl
{
    private readonly AudioParameter[] _pitchParameters;
    private readonly HashSet<uint> _parameterIds;
    private readonly RectF _configuredTexture;
    private bool _isConfigured;

    /// <param name="tuningUnit">ピッチを設定する対象のチャンネル。</param>
    /// <param name="rect">親コントロール内での位置。</param>
    /// <param name="unconfiguredTexture">チューニング未設定時に描画するテクスチャの範囲。</param>
    /// <param name="configuredTexture">チューニング設定済み時に描画するテクスチャの範囲。</param>
    /// <param name="dragOverTexture">ドロップ可能なデータがドラッグされている間に描画するテクスチャの範囲。</param>
    public TuningFileDropControl(ChannelTuningUnitUnit tuningUnit, RectF rect, RectF unconfiguredTexture, RectF configuredTexture, RectF dragOverTexture)
        : base(rect, unconfiguredTexture, dragOverTexture)
    {
        _pitchParameters = tuningUnit.AllPitchParameters;
        _parameterIds = [.. _pitchParameters.Select(p => p.ParameterId)];
        _configuredTexture = configuredTexture;
        _isConfigured = CalculateIsConfigured();
    }

    protected override RectF NormalTexture => _isConfigured ? _configuredTexture : base.NormalTexture;

    private static double GetDefaultPlainValue(AudioParameter parameter)
    {
        return parameter.NormalizedToPlain(parameter.ParameterInfo.DefaultNormalizedValue);
    }

    private bool CalculateIsConfigured()
    {
        foreach (var parameter in _pitchParameters)
        {
            if (parameter.PlainValue != GetDefaultPlainValue(parameter)) return true;
        }

        return false;
    }

    internal override void OnDropText(string text)
    {
        // scl ファイルにはセクション行がないため、tun ファイルとして解析できなければ scl ファイルとして解析する
        if (!TuningFileParser.TryParse(text, out var pitches) && !ScalaFileParser.TryParse(text, out pitches)) return;

        for (var i = 0; i < _pitchParameters.Length; i++)
        {
            var parameter = _pitchParameters[i];
            var minimum = parameter.NormalizedToPlain(0.0);
            var maximum = parameter.NormalizedToPlain(1.0);
            using (parameter.BeginEdit())
            {
                parameter.PlainValue = Math.Clamp(pitches[i], minimum, maximum);
            }
        }
    }

    internal override void OnLeftButtonDoubleClick(PointF point)
    {
        foreach (var parameter in _pitchParameters)
        {
            using (parameter.BeginEdit())
            {
                parameter.PlainValue = GetDefaultPlainValue(parameter);
            }
        }
    }

    public override void OnParameterChanged(uint parameterId)
    {
        if (!_parameterIds.Contains(parameterId)) return;

        var isConfigured = CalculateIsConfigured();
        if (isConfigured != _isConfigured)
        {
            _isConfigured = isConfigured;
            RequestRender();
        }
    }
}
