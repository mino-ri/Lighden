using Lighden.Core;
using VpBridge;

namespace Lighden.View;

/// <summary>
/// tun ファイル形式のテキストのドロップを受け入れ、1 チャンネル分のチューニングを設定するコントロール。
/// ダブルクリックすると、全てのピッチを既定値に戻します。
/// </summary>
/// <param name="tuningUnit">ピッチを設定する対象のチャンネル。</param>
/// <param name="rect">親コントロール内での位置。</param>
/// <param name="normalTexture">通常時に描画するテクスチャの範囲。</param>
/// <param name="dragOverTexture">ドロップ可能なデータがドラッグされている間に描画するテクスチャの範囲。</param>
internal class TuningFileDropControl(ChannelTuningUnitUnit tuningUnit, RectF rect, RectF normalTexture, RectF dragOverTexture)
    : TextDropControl(rect, normalTexture, dragOverTexture)
{
    private readonly AudioParameter[] _pitchParameters = tuningUnit.AllPitchParameters;

    internal override void OnDropText(string text)
    {
        if (!TuningFileParser.TryParse(text, out var pitches)) return;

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
                parameter.PlainValue = parameter.NormalizedToPlain(parameter.ParameterInfo.DefaultNormalizedValue);
            }
        }
    }
}
