using System.Numerics;
using Lighden.Core;
using VpBridge;

namespace Lighden.View;

public partial class LighdenPage
{
    private static RectF KnobTexture => PixelToTexture(1213, 1663, 90, 90);
    private static RectF EnableOffTexture => PixelToTexture(1324, 1524, 60, 40);
    private static RectF BalanceEnableOnTexture => PixelToTexture(1324, 1564, 60, 40);
    private static RectF PitchEnableOnTexture => PixelToTexture(1324, 1604, 60, 40);
    // 仮の画像。デザインは後で調整する
    private static RectF TuningUnconfiguredTexture => PixelToTexture(988, 1660, 200, 100);
    private static RectF TuningConfiguredTexture => PixelToTexture(506, 1660, 200, 100);
    private static RectF TuningDragOverTexture => PixelToTexture(746, 1660, 200, 100);
    private static RectF TemplateNormalTexture => PixelToTexture(988, 1660, 200, 100);
    private static RectF TemplateHoveredTexture => PixelToTexture(746, 1660, 200, 100);
    private static RectF TemplateActiveTexture => PixelToTexture(506, 1660, 200, 100);
    private static readonly Vector4 OEvenColor = new(48f / 255f, 158f / 255f, 178f / 255f, 1f);
    private static readonly Vector4 OOddColor = new(54f / 255f, 177f / 255f, 202f / 255f, 1f);
    private static readonly Vector4 AEvenColor = new(219f / 255f, 135f / 255f, 8f / 255f, 1f);
    private static readonly Vector4 AOddColor = new(245f / 255f, 156f / 255f, 11f / 255f, 1f);
    private static readonly Vector4 BEvenColor = new(105f / 255f, 168f / 255f, 47f / 255f, 1f);
    private static readonly Vector4 BOddColor = new(124f / 255f, 199f / 255f, 55f / 255f, 1f);
    private static readonly Vector4 LevelLineColor = OOddColor;
    private static readonly Vector4 BalanceLineColor = AOddColor;
    private static readonly Vector4 PitchLineColor = BOddColor;
    private const float SubLineAlpha = 0.35f;
    private static readonly Vector4 FilterCurveColor = new(184f / 255f, 184f / 255f, 184f / 255f, 1f);
    private const int FilterCutLineThickness = 18;

    private static EnvelopeGraphLine ToSubLine(EnvelopeGraphLine line) => line with { Color = line.Color with { W = SubLineAlpha } };

    /// <summary>partial の編集画面と、template ボタンで切り替えるテンプレート選択画面を作成します。</summary>
    private static OverlayPanel CreatePartialPanel(LighdenModel model, AudioParameter[] levelParameters, TemplateSettings templateSettings, Vector4 evenColor, Vector4 oddColor)
    {
        var editor = new PartialTemplateEditor(model, levelParameters, templateSettings);
        var partialTabPanel = new TabPanel(PixelToControl(0, 0, 1536, 480))
        {
            new TabPage(PixelToControl(0, 0, 1536, 480))
            {
                new SpectrumControl(model, levelParameters, PixelToControl(0, 0, 1536, 480), evenColor, oddColor),
            },
            new TabPage(PixelToControl(0, 0, 1536, 480))
            {
                new SpectrumControl(model, levelParameters, PixelToControl(0, 0, 1536, 480), evenColor, oddColor, isEditable: false),
                // 仮の画像。デザインは後で調整する
                new TemplateSelector(editor, PixelToControl(428, 40, 680, 220), PixelToControlSize(200, 100), PixelToControlSize(240, 120), 3, TemplateNormalTexture, TemplateHoveredTexture, TemplateActiveTexture),
                new TemplateKnobControl(templateSettings.Ratio, editor, PixelToControl(531, 280, 90, 90), KnobTexture),
                new TemplateKnobControl(templateSettings.Balance, editor, PixelToControl(723, 280, 90, 90), KnobTexture),
                new TemplateKnobControl(templateSettings.Color, editor, PixelToControl(915, 280, 90, 90), KnobTexture),
            },
        };

        return new OverlayPanel(PixelToControl(0, 0, 1536, 480))
        {
            partialTabPanel,
            new TabToggleButton(partialTabPanel, editor.ClearSelection, PixelToControl(1320, 16, 200, 100), TemplateNormalTexture, TemplateHoveredTexture, TemplateActiveTexture),
        };
    }

    /// <param name="timeProvider">スペクトルモニターの表示時刻を得るための時刻源。省略した場合は <see cref="TimeProvider.System"/> を使います。</param>
    public static LighdenPage Create(LighdenModel model, SpectrumMonitor spectrumMonitor, TemplateSettings templateSettingsA, TemplateSettings templateSettingsB, TimeProvider? timeProvider = null)
    {
        AudioParameter[] envelopeTimeParameters = [model.Envelope.AttackTimeParameter, model.Envelope.DecayTimeParameter, model.Envelope.LoopTimeParameter, model.Envelope.ReleaseTimeParameter];
        AudioParameter[] envelopeLevelParameters = [model.Envelope.AttackLevelParameter, model.Envelope.SustainLevelParameter, model.Envelope.LoopLevelParameter];
        AudioParameter[] elvelopeBalanceParameters = [model.Envelope.AttackBalanceParameter, model.Envelope.SustainBalanceParameter, model.Envelope.LoopBalanceParameter, model.Envelope.ReleaseBalanceParameter];
        AudioParameter[] elvelopePitchParameters = [model.Envelope.AttackPitchParameter, model.Envelope.SustainPitchParameter, model.Envelope.LoopPitchParameter, model.Envelope.ReleasePitchParameter];
        BoolAudioParameter[] envelopeBalanceEnableParameters = [model.Envelope.AttackBalanceEnableParameter, model.Envelope.SustainBalanceEnableParameter, model.Envelope.LoopBalanceEnableParameter, model.Envelope.ReleaseBalanceEnableParameter];
        BoolAudioParameter[] envelopePitchEnableParameters = [model.Envelope.AttackPitchEnableParameter, model.Envelope.SustainPitchEnableParameter, model.Envelope.LoopPitchEnableParameter, model.Envelope.ReleasePitchEnableParameter];
        BoolAudioParameter?[] envelopeBalanceLineEnableParameters = [null, .. envelopeBalanceEnableParameters];
        BoolAudioParameter?[] envelopePitchLineEnableParameters = [null, .. envelopePitchEnableParameters];
        ChannelTuningUnitUnit[] tuningChannels =
        [
            model.Tuning.Channel1, model.Tuning.Channel2, model.Tuning.Channel3, model.Tuning.Channel4,
            model.Tuning.Channel5, model.Tuning.Channel6, model.Tuning.Channel7, model.Tuning.Channel8,
            model.Tuning.Channel9, model.Tuning.Channel10, model.Tuning.Channel11, model.Tuning.Channel12,
            model.Tuning.Channel13, model.Tuning.Channel14, model.Tuning.Channel15, model.Tuning.Channel16,
        ];
        var tuningPage = new TabPage(PixelToControl(0, 0, 1776, 480));
        for (var channel = 0; channel < tuningChannels.Length; channel++)
        {
            var column = channel % 8;
            var row = channel / 8;
            tuningPage.Add(new TuningFileDropControl(tuningChannels[channel], PixelToControl(8 + column * 192, 56 + row * 192, 176, 176), TuningUnconfiguredTexture, TuningConfiguredTexture, TuningDragOverTexture));
        }

        var spectrumATabPanel = new TabPanel(PixelToControl(0, 0, 1536, 480))
        {
            new TabPage(PixelToControl(0, 0, 1536, 480))
            {
                CreatePartialPanel(model, model.OscillatorSpectrumA.AllLevelParameters, templateSettingsA, AEvenColor, AOddColor),
            },
            new TabPage(PixelToControl(0, 0, 1536, 480))
            {
                new FilterControl(model, model.OscillatorA, model.OscillatorSpectrumA.AllLevelParameters, PixelToControl(0, 0, 1536, 480), AEvenColor, AOddColor, AOddColor with { W = SubLineAlpha }, FilterCurveColor, AEvenColor, FilterCutLineThickness, PixelToTexture(1384, 1344, 60, 60), PixelToTexture(1384, 1284, 60, 60), PixelToTexture(1384, 1404, 60, 60)),
            },
        };
        var spectrumBTabPanel = new TabPanel(PixelToControl(0, 0, 1536, 480))
        {
            new TabPage(PixelToControl(0, 0, 1536, 480))
            {
                CreatePartialPanel(model, model.OscillatorSpectrumB.AllLevelParameters, templateSettingsB, BEvenColor, BOddColor),
            },
            new TabPage(PixelToControl(0, 0, 1536, 480))
            {
                new FilterControl(model, model.OscillatorB, model.OscillatorSpectrumB.AllLevelParameters, PixelToControl(0, 0, 1536, 480), BEvenColor, BOddColor, BOddColor with { W = SubLineAlpha }, FilterCurveColor, BEvenColor, FilterCutLineThickness, PixelToTexture(1384, 1524, 60, 60), PixelToTexture(1384, 1464, 60, 60), PixelToTexture(1384, 1584, 60, 60)),
            },
        };
        var spectrumTabPanel = new TabPanel(PixelToControl(256, 40, 1776, 480))
        {
            new TabPage(PixelToControl(0, 0, 1776, 480))
            {
                new SpectrumMonitorControl(spectrumMonitor, timeProvider ?? TimeProvider.System, PixelToControl(0, 0, 1536, 480), OEvenColor, OOddColor),
            },
            new TabPage(PixelToControl(0, 0, 1776, 480))
            {
                spectrumATabPanel,
                new TabSwitcher(spectrumATabPanel, PixelToControl(1544, 0, 226, 240), PixelToTexture(18, 1764, 226, 240), PixelToTexture(258, 1764, 226, 240), PixelToTexture(498, 1764, 226, 240)),
            },
            new TabPage(PixelToControl(0, 0, 1776, 480))
            {
                spectrumBTabPanel,
                new TabSwitcher(spectrumBTabPanel, PixelToControl(1544, 0, 226, 240), PixelToTexture(738, 1764, 226, 240), PixelToTexture(978, 1764, 226, 240), PixelToTexture(1218, 1764, 226, 240)),
            },
            tuningPage,
        };
        var envelopeTimeSlider = new ChainedHorizontalSlider(envelopeTimeParameters, PixelToControl(280, 1010, 403, 60), 24f / PixelControlWidth, PixelToTexture(1324, 1284, 60, 60));
        var levelGraphLine = new EnvelopeGraphLine([null, .. envelopeLevelParameters, null], new BoolAudioParameter?[envelopeTimeParameters.Length + 1], LevelLineColor);
        var balanceGraphLine = new EnvelopeGraphLine([model.Envelope.InitialBalanceParameter, .. elvelopeBalanceParameters], envelopeBalanceLineEnableParameters, BalanceLineColor);
        var pitchGraphLine = new EnvelopeGraphLine([model.Envelope.InitialPitchParameter, .. elvelopePitchParameters], envelopePitchLineEnableParameters, PitchLineColor);
        var envelopePanel = new TabPanel(PixelToControl(256, 640, 1536, 360))
        {
            new TabPage(PixelToControl(0, 0, 1536, 360))
            {
                new EnvelopeBackgroundPanel(envelopeTimeSlider, PixelToControl(0, 0, 1536, 360), levelGraphLine, ToSubLine(balanceGraphLine), ToSubLine(pitchGraphLine))
                {
                    new SyncedVerticalSliderList(envelopeTimeSlider, envelopeLevelParameters, PixelToControl(24, 0, 1512, 320), PixelToTexture(1324, 1344, 60, 60)),
                },
            },
            new TabPage(PixelToControl(0, 0, 1536, 360))
            {
                new EnvelopeBackgroundPanel(envelopeTimeSlider, PixelToControl(0, 0, 1536, 360), balanceGraphLine, ToSubLine(levelGraphLine), ToSubLine(pitchGraphLine))
                {
                    new SyncedVerticalSliderList(envelopeTimeSlider, elvelopeBalanceParameters, PixelToControl(24, 0, 1512, 320), PixelToTexture(1324, 1404, 60, 60), model.Envelope.InitialBalanceParameter, envelopeBalanceEnableParameters),
                    new EnvelopeEnableToggleList(envelopeTimeSlider, envelopeBalanceLineEnableParameters, PixelToControl(24, 320, 1512, 40), EnableOffTexture, BalanceEnableOnTexture),
                },
            },
            new TabPage(PixelToControl(0, 0, 1536, 360))
            {
                new EnvelopeBackgroundPanel(envelopeTimeSlider, PixelToControl(0, 0, 1536, 360), pitchGraphLine, ToSubLine(levelGraphLine), ToSubLine(balanceGraphLine))
                {
                    new SyncedVerticalSliderList(envelopeTimeSlider, elvelopePitchParameters, PixelToControl(24, 0, 1512, 320), PixelToTexture(1324, 1464, 60, 60), model.Envelope.InitialPitchParameter, envelopePitchEnableParameters),
                    new EnvelopeEnableToggleList(envelopeTimeSlider, envelopePitchLineEnableParameters, PixelToControl(24, 320, 1512, 40), EnableOffTexture, PitchEnableOnTexture),
                },
            },
        };

        return
        [
            spectrumTabPanel,
            new TabSwitcher(spectrumTabPanel, PixelToControl(32, 40, 216, 480), null, PixelToTexture(4, 1284, 216, 480), PixelToTexture(244, 1284, 216, 480)),

            // 下部ノブ群
            new KnobControl(model.Primary.GlideParameter, PixelToControl(307, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.VibratoWidthParameter, PixelToControl(499, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.VibratoRateParameter, PixelToControl(691, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.StereoParameter, PixelToControl(883, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.OctaveParameter, PixelToControl(1075, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.PanParameter, PixelToControl(1267, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.ExpressionParameter, PixelToControl(1459, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.VolumeParameter, PixelToControl(1651, 1105, 90, 90), KnobTexture),

            // エンベロープパネル
            envelopePanel,
            envelopeTimeSlider,
            new TabSwitcher(envelopePanel, PixelToControl(32, 640, 216, 360), null, PixelToTexture(484, 1284, 216, 360), PixelToTexture(724, 1284, 216, 360)),
            new Switcher(model.Envelope.EnvelopLoopTypeParameter, PixelToControl(1819, 640, 180, 360), null, PixelToTexture(964, 1284, 180, 360), PixelToTexture(1144, 1284, 180, 360)),
        ];
    }
}
