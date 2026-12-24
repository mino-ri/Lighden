using System.Numerics;
using System.Threading.Channels;
using Lighden.Core;
using VpBridge;

namespace Lighden.View;

public partial class LighdenPage
{
    private static RectF KnobTexture => PixelToTexture(1954, 1584, 90, 90);
    private static RectF EnableOffTexture => PixelToTexture(1924, 1344, 60, 40);
    private static RectF BalanceEnableOnTexture => PixelToTexture(1924, 1384, 60, 40);
    private static RectF PitchEnableOnTexture => PixelToTexture(1924, 1424, 60, 40);
    private static RectF TuningTexture => PixelToTexture(1414, 1764, 150, 150);
    private static RectF TuningDragOverTexture => PixelToTexture(1564, 1764, 150, 150);
    private static RectF TuningConfiguredTexture => PixelToTexture(1714, 1764, 150, 150);
    private static RectF OscillatorATabTexture => PixelToTexture(6, 1284, 224, 360);
    private static RectF OscillatorATabHoverTexture => PixelToTexture(234, 1284, 224, 360);
    private static RectF OscillatorATabActiveTexture => PixelToTexture(462, 1284, 224, 360);
    private static RectF OscillatorBTabTexture => PixelToTexture(6, 1644, 224, 360);
    private static RectF OscillatorBTabHoverTexture => PixelToTexture(234, 1644, 224, 360);
    private static RectF OscillatorBTabActiveTexture => PixelToTexture(462, 1644, 224, 360);
    private static RectF EnvelopeTimeSliderTexture => PixelToTexture(1924, 1284, 60, 60);
    private static RectF TemplateSelectorTexture => PixelToTexture(1144, 1644, 720, 120);
    private static RectF TemplateSelectorHoverTexture => PixelToTexture(694, 1764, 720, 120);
    private static RectF TemplateSelectorActiveTexture => PixelToTexture(694, 1884, 720, 120);
    private static RectF FilterCutoffHandleTexture => PixelToTexture(1984, 1464, 60, 60);
    private static RectF FilterLowCutHandleTexture => PixelToTexture(1924, 1464, 60, 60);
    private static RectF FilterHighCutHandleTexture => PixelToTexture(1924, 1524, 60, 60);
    private static RectF EnvelopeLevelSliderTexture => PixelToTexture(1984, 1284, 60, 60);
    private static RectF EnvelopeBalanceSliderTexture => PixelToTexture(1984, 1344, 60, 60);
    private static RectF EnvelopePitchSliderTexture => PixelToTexture(1984, 1404, 60, 60);
    private static RectF SpectrumTabTextureHover => PixelToTexture(688, 1284, 216, 480);
    private static RectF SpectrumTabTextureActive => PixelToTexture(906, 1284, 216, 480);
    private static RectF EnvelopePositionTexture => PixelToTexture(1984, 1524, 60, 40);
    private static RectF EnvelopeTabHoverTexture => PixelToTexture(1124, 1284, 216, 360);
    private static RectF EnvelopeTabActiveTexture => PixelToTexture(1342, 1284, 216, 360);
    private static RectF EnvelopeLoopTypeHoverTexture => PixelToTexture(1564, 1284, 168, 360);
    private static RectF EnvelopeLoopTypeActiveTexture => PixelToTexture(1744, 1284, 168, 360);
    private static RectF KnobBaseTexture => PixelToTexture(1864, 1664, 100, 100);
    private static RectF Spectrum002Texture => PixelToTexture(1986, 1704, 60, 60);
    private static RectF Spectrum004Texture => PixelToTexture(1866, 1766, 60, 60);
    private static RectF Spectrum008Texture => PixelToTexture(1926, 1766, 60, 60);
    private static RectF Spectrum016Texture => PixelToTexture(1986, 1766, 60, 60);
    private static RectF Spectrum032Texture => PixelToTexture(1866, 1828, 60, 60);
    private static RectF Spectrum064Texture => PixelToTexture(1926, 1828, 60, 60);
    private static RectF Spectrum128Texture => PixelToTexture(1986, 1828, 60, 60);
    private static RectF MpeButtonOffTexture => PixelToTexture(1537, 1914, 84, 40);
    private static RectF MpeButtonOffHoverTexture => PixelToTexture(1537, 1954, 84, 40);
    private static RectF MpeButtonOnTexture => PixelToTexture(1627, 1914, 84, 40);
    private static RectF MpeButtonOnHoverTexture => PixelToTexture(1627, 1954, 84, 40);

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

    private static Control[] CreateLinearSpectrum()
    {
        return
        [
            new ImageControl(PixelToControl(3 + 6 * 3, 490, 60, 60), Spectrum004Texture),
            new ImageControl(PixelToControl(3 + 6 * 7, 490, 60, 60), Spectrum008Texture),
            new ImageControl(PixelToControl(3 + 6 * 15, 490, 60, 60), Spectrum016Texture),
            new ImageControl(PixelToControl(3 + 6 * 32, 490, 60, 60), Spectrum032Texture),
            new ImageControl(PixelToControl(3 + 6 * 64, 490, 60, 60), Spectrum064Texture),
            new ImageControl(PixelToControl(3 + 6 * 128, 490, 60, 60), Spectrum128Texture),
        ];
    }

    private static Control[] CreateLogSpectrum()
    {
        return
        [
            new ImageControl(PixelToControl(3 + 192 * 1, 490, 60, 60), Spectrum002Texture),
            new ImageControl(PixelToControl(3 + 192 * 2, 490, 60, 60), Spectrum004Texture),
            new ImageControl(PixelToControl(3 + 192 * 3, 490, 60, 60), Spectrum008Texture),
            new ImageControl(PixelToControl(3 + 192 * 4, 490, 60, 60), Spectrum016Texture),
            new ImageControl(PixelToControl(3 + 192 * 5, 490, 60, 60), Spectrum032Texture),
            new ImageControl(PixelToControl(3 + 192 * 6, 490, 60, 60), Spectrum064Texture),
            new ImageControl(PixelToControl(3 + 192 * 7, 490, 60, 60), Spectrum128Texture),
        ];
    }

    private static TabPanel CreateOscillatorPanel(LighdenModel model, OscillatorUnitUnit oscillatorUnit, OscillatorSpectrumUnitUnit spectrumUnit, TemplateSettings templateSettings, Vector4 evenColor, Vector4 oddColor)
    {
        var levelParameters = spectrumUnit.AllLevelParameters;
        var editor = new PartialTemplateEditor(model, levelParameters, templateSettings);
        var partialTabPanel = new TabPanel(PixelToControl(0, 0, 1596, 560))
        {
            new TabPage(PixelToControl(0, 0, 1596, 560))
            {
                new OverlayPanel(PixelToControl(0, 0, 1596, 480))
                {
                    new SpectrumControl(model, levelParameters, PixelToControl(30, 0, 1536, 480), evenColor, oddColor, isEditable: false),
                    new TemplateSelector(editor, PixelToControl(846, 0, 720, 120), TemplateSelectorTexture, TemplateSelectorHoverTexture, TemplateSelectorActiveTexture),
                    new ImageControl(PixelToControl(1100, 150, 100, 100), KnobBaseTexture),
                    new ImageControl(PixelToControl(1220, 150, 100, 100), KnobBaseTexture),
                    new ImageControl(PixelToControl(1340, 150, 100, 100), KnobBaseTexture),
                    new ImageControl(PixelToControl(1460, 150, 100, 100), KnobBaseTexture),
                    new ImageControl(PixelToControl(1084, 250, 120, 40), PixelToTexture(1444, 2004, 120, 40)),
                    new ImageControl(PixelToControl(1204, 250, 120, 40), PixelToTexture(1564, 2004, 120, 40)),
                    new ImageControl(PixelToControl(1324, 250, 120, 40), PixelToTexture(1684, 2004, 120, 40)),
                    new ImageControl(PixelToControl(1444, 250, 120, 40), PixelToTexture(1804, 2004, 120, 40)),
                    new TemplateKnobControl(templateSettings.Ratio1, editor, PixelToControl(1100, 150, 90, 90), KnobTexture),
                    new TemplateKnobControl(templateSettings.Ratio2, editor, PixelToControl(1220, 150, 90, 90), KnobTexture),
                    new TemplateKnobControl(templateSettings.Balance, editor, PixelToControl(1340, 150, 90, 90), KnobTexture),
                    new TemplateKnobControl(templateSettings.Color, editor, PixelToControl(1460, 150, 90, 90), KnobTexture),
                },
                CreateLinearSpectrum(),
            },
            new TabPage(PixelToControl(0, 0, 1596, 560))
            {
                new SpectrumControl(model, levelParameters, PixelToControl(30, 0, 1536, 480), evenColor, oddColor),
                CreateLinearSpectrum(),
            },
            new TabPage(PixelToControl(0, 0, 1596, 560))
            {
                new FilterControl(model, oscillatorUnit, levelParameters, PixelToControl(0, 0, 1596, 480), evenColor, oddColor, oddColor with { W = SubLineAlpha }, FilterCurveColor, OOddColor, FilterCutLineThickness, FilterCutoffHandleTexture, FilterLowCutHandleTexture, FilterHighCutHandleTexture),
                CreateLogSpectrum(),
            },
        };
        partialTabPanel.ActiveIndex = 1;

        return partialTabPanel;
    }

    /// <param name="timeProvider">スペクトルモニターとエンベロープの再生位置の表示時刻を得るための時刻源。省略した場合は <see cref="TimeProvider.System"/> を使います。</param>
    public static LighdenPage Create(LighdenModel model, SpectrumMonitor spectrumMonitor, TemplateSettings templateSettingsA, TemplateSettings templateSettingsB, TimeProvider? timeProvider = null)
    {
        timeProvider ??= TimeProvider.System;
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
        var tuningPage = new TabPage(PixelToControl(0, 0, 1776, 560))
        {
            CreateLinearSpectrum(),
            new ToggleButton(model.Tuning.Mpe.MpeModeParameter, PixelToControl(36, 30, 84, 40), MpeButtonOffTexture, MpeButtonOffHoverTexture, MpeButtonOnTexture, MpeButtonOnHoverTexture),
            new ConditionalImageControl<bool>(model.Tuning.Mpe.MpeModeParameter, PixelToControl(180, 180, 90, 40), new()
            {
                [false] = PixelToTexture(4, 2004, 90, 40),
            }),
            new TuningFileDropControl(tuningChannels[0], PixelToControl(150, 30, 150, 150), TuningTexture, TuningConfiguredTexture, TuningDragOverTexture),
        };

        for (var channel = 1; channel < tuningChannels.Length; channel++)
        {
            var column = channel % 8;
            var row = channel / 8;
            var channelRect = PixelToControl(150 + column * 180, 30 + row * 230, 150, 190);
            // MPE モードではチャンネル 1 のチューニングだけを使うため、他のチャンネルは非表示にする
            var channelPanel = channel == 0 ? new Panel(channelRect) : new HideablePanel(model.Tuning.Mpe.MpeModeParameter, channelRect);
            channelPanel.Add(new ImageControl(PixelToControl(30, 150, 90, 40), PixelToTexture(4 + channel * 90, 2004, 90, 40)));
            channelPanel.Add(new TuningFileDropControl(tuningChannels[channel], PixelToControl(0, 0, 150, 150), TuningTexture, TuningConfiguredTexture, TuningDragOverTexture));
            tuningPage.Add(channelPanel);
        }

        var spectrumATabPanel = CreateOscillatorPanel(model, model.OscillatorA, model.OscillatorSpectrumA, templateSettingsA, AEvenColor, AOddColor);
        var spectrumBTabPanel = CreateOscillatorPanel(model, model.OscillatorB, model.OscillatorSpectrumB, templateSettingsB, BEvenColor, BOddColor);
        var spectrumTabPanel = new TabPanel(PixelToControl(226, 40, 1822, 560))
        {
            new TabPage(PixelToControl(0, 0, 1822, 560))
            {
                new SpectrumMonitorControl(spectrumMonitor, timeProvider, PixelToControl(30, 0, 1536, 480), OEvenColor, OOddColor),
                CreateLogSpectrum(),
            },
            new TabPage(PixelToControl(0, 0, 1822, 560))
            {
                spectrumATabPanel,
                new TabSwitcher(spectrumATabPanel, PixelToControl(1598, 0, 224, 360), OscillatorATabTexture, OscillatorATabHoverTexture, OscillatorATabActiveTexture),
            },
            new TabPage(PixelToControl(0, 0, 1822, 560))
            {
                spectrumBTabPanel,
                new TabSwitcher(spectrumBTabPanel, PixelToControl(1598, 0, 224, 360), OscillatorBTabTexture, OscillatorBTabHoverTexture, OscillatorBTabActiveTexture),
            },
            tuningPage,
        };
        var envelopeTimeSlider = new ChainedHorizontalSlider(envelopeTimeParameters, PixelToControl(250, 1010, 418, 60), 24f / PixelControlWidth, EnvelopeTimeSliderTexture);
        var levelGraphLine = new EnvelopeGraphLine([null, .. envelopeLevelParameters, null], new BoolAudioParameter?[envelopeTimeParameters.Length + 1], LevelLineColor);
        var balanceGraphLine = new EnvelopeGraphLine([model.Envelope.InitialBalanceParameter, .. elvelopeBalanceParameters], envelopeBalanceLineEnableParameters, BalanceLineColor);
        var pitchGraphLine = new EnvelopeGraphLine([model.Envelope.InitialPitchParameter, .. elvelopePitchParameters], envelopePitchLineEnableParameters, PitchLineColor);
        var envelopePanel = new TabPanel(PixelToControl(226, 640, 1596, 360))
        {
            new TabPage(PixelToControl(0, 0, 1596, 360))
            {
                new EnvelopeBackgroundPanel(envelopeTimeSlider, PixelToControl(0, 0, 1596, 360), levelGraphLine, ToSubLine(balanceGraphLine), ToSubLine(pitchGraphLine))
                {
                    new SyncedVerticalSliderList(envelopeTimeSlider, envelopeLevelParameters, PixelToControl(24, 0, 1572, 320), EnvelopeLevelSliderTexture),
                },
            },
            new TabPage(PixelToControl(0, 0, 1596, 360))
            {
                new EnvelopeBackgroundPanel(envelopeTimeSlider, PixelToControl(0, 0, 1596, 360), balanceGraphLine, ToSubLine(levelGraphLine), ToSubLine(pitchGraphLine))
                {
                    new SyncedVerticalSliderList(envelopeTimeSlider, elvelopeBalanceParameters, PixelToControl(24, 0, 1572, 320), EnvelopeBalanceSliderTexture, model.Envelope.InitialBalanceParameter, envelopeBalanceEnableParameters),
                    new EnvelopeEnableToggleList(envelopeTimeSlider, envelopeBalanceLineEnableParameters, PixelToControl(24, 320, 1572, 40), EnableOffTexture, BalanceEnableOnTexture),
                },
            },
            new TabPage(PixelToControl(0, 0, 1596, 360))
            {
                new EnvelopeBackgroundPanel(envelopeTimeSlider, PixelToControl(0, 0, 1596, 360), pitchGraphLine, ToSubLine(levelGraphLine), ToSubLine(balanceGraphLine))
                {
                    new SyncedVerticalSliderList(envelopeTimeSlider, elvelopePitchParameters, PixelToControl(24, 0, 1572, 320), EnvelopePitchSliderTexture, model.Envelope.InitialPitchParameter, envelopePitchEnableParameters),
                    new EnvelopeEnableToggleList(envelopeTimeSlider, envelopePitchLineEnableParameters, PixelToControl(24, 320, 1572, 40), EnableOffTexture, PitchEnableOnTexture),
                },
            },
        };

        return
        [
            spectrumTabPanel,
            new TabSwitcher(spectrumTabPanel, PixelToControl(8, 40, 216, 480), null, SpectrumTabTextureHover, SpectrumTabTextureActive),

            // 下部ノブ群
            new KnobControl(model.Primary.GlideParameter, PixelToControl(115, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.VibratoWidthParameter, PixelToControl(307, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.VibratoRateParameter, PixelToControl(499, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.StereoParameter, PixelToControl(691, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.OctaveParameter, PixelToControl(883, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.PanParameter, PixelToControl(1075, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.ExpressionParameter, PixelToControl(1267, 1105, 90, 90), KnobTexture),
            new KnobControl(model.Primary.VolumeParameter, PixelToControl(1459, 1105, 90, 90), KnobTexture),
            new ConditionalImageControl<double>(model.Primary.GlideParameter, PixelToControl(100, 1206, 120, 40), new()
            {
                [-1] = PixelToTexture(1414, 1918, 120, 40),
                [0] = PixelToTexture(1414, 1958, 120, 40),
            }),

            // エンベロープパネル
            envelopePanel,
            envelopeTimeSlider,
            new EnvelopePositionArrow(spectrumMonitor, timeProvider, envelopeTimeSlider, PixelToControl(226, 600, 1596, 40), EnvelopePositionTexture),
            new TabSwitcher(envelopePanel, PixelToControl(8, 640, 216, 360), null, EnvelopeTabHoverTexture, EnvelopeTabActiveTexture),
            new Switcher(model.Envelope.EnvelopLoopTypeParameter, PixelToControl(1843, 640, 168, 360), null, EnvelopeLoopTypeHoverTexture, EnvelopeLoopTypeActiveTexture),
        ];
    }
}
