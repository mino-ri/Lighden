using System.Numerics;
using Lighden.Core;
using VpBridge;

namespace Lighden.View;

public partial class LighdenPage
{
    private static RectF KnobTexture => PixelToTexture(1213, 1663, 90, 90);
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

    private static EnvelopeGraphLine ToSubLine(EnvelopeGraphLine line) => line with { Color = line.Color with { W = SubLineAlpha } };

    public static LighdenPage Create(LighdenModel model, SpectrumMonitor spectrumMonitor)
    {
        AudioParameter[] envelopeTimeParameters = [model.Envelope.AttackTimeParameter, model.Envelope.DecayTimeParameter, model.Envelope.LoopTimeParameter, model.Envelope.ReleaseTimeParameter];
        AudioParameter[] envelopeLevelParameters = [model.Envelope.AttackLevelParameter, model.Envelope.SustainLevelParameter, model.Envelope.LoopLevelParameter];
        AudioParameter[] elvelopeBalanceParameters = [model.Envelope.AttackBalanceParameter, model.Envelope.SustainBalanceParameter, model.Envelope.LoopBalanceParameter, model.Envelope.ReleaseBalanceParameter];
        AudioParameter[] elvelopePitchParameters = [model.Envelope.AttackPitchParameter, model.Envelope.SustainPitchParameter, model.Envelope.LoopPitchParameter, model.Envelope.ReleasePitchParameter];

        var spectrumTabPanel = new TabPanel(PixelToControl(256, 40, 1760, 480))
        {
            new TabPage(PixelToControl(0, 0, 1760, 480))
            {
                new SpectrumMonitorControl(spectrumMonitor, PixelToControl(0, 0, 1536, 480), OEvenColor, OOddColor),
            },
            new TabPage(PixelToControl(0, 0, 1760, 480))
            {
                new SpectrumControl(model, model.OscillatorSpectrumA.AllLevelParameters, PixelToControl(0, 0, 1536, 480), AEvenColor, AOddColor),
            },
            new TabPage(PixelToControl(0, 0, 1760, 480))
            {
                new SpectrumControl(model, model.OscillatorSpectrumB.AllLevelParameters, PixelToControl(0, 0, 1536, 480), BEvenColor, BOddColor),
            },
            new TabPage(PixelToControl(0, 0, 1760, 480)),
        };
        var envelopeTimeSlider = new ChainedHorizontalSlider(envelopeTimeParameters, PixelToControl(280, 1010, 403, 60), 24f / PixelControlWidth, PixelToTexture(1324, 1284, 60, 60));
        var levelGraphLine = new EnvelopeGraphLine([null, .. envelopeLevelParameters, null], LevelLineColor);
        var balanceGraphLine = new EnvelopeGraphLine([model.Envelope.InitialBalanceParameter, .. elvelopeBalanceParameters], BalanceLineColor);
        var pitchGraphLine = new EnvelopeGraphLine([model.Envelope.InitialPitchParameter, .. elvelopePitchParameters], PitchLineColor);
        var envelopePanel = new TabPanel(PixelToControl(256, 640, 1536, 360))
        {
            new TabPage(PixelToControl(0, 0, 1536, 360))
            {
                new EnvelopeBackgroundPanel(envelopeTimeSlider, PixelToControl(0, 0, 1536, 360), levelGraphLine, ToSubLine(balanceGraphLine), ToSubLine(pitchGraphLine))
                {
                    new SyncedVerticalSliderList(envelopeTimeSlider, envelopeLevelParameters, PixelToControl(24, 0, 1512, 360), PixelToTexture(1324, 1344, 60, 60)),
                },
            },
            new TabPage(PixelToControl(0, 0, 1536, 360))
            {
                new EnvelopeBackgroundPanel(envelopeTimeSlider, PixelToControl(0, 0, 1536, 360), balanceGraphLine, ToSubLine(levelGraphLine), ToSubLine(pitchGraphLine))
                {
                    new SyncedVerticalSliderList(envelopeTimeSlider, elvelopeBalanceParameters, PixelToControl(24, 0, 1512, 360), PixelToTexture(1324, 1404, 60, 60), model.Envelope.InitialBalanceParameter),
                },
            },
            new TabPage(PixelToControl(0, 0, 1536, 360))
            {
                new EnvelopeBackgroundPanel(envelopeTimeSlider, PixelToControl(0, 0, 1536, 360), pitchGraphLine, ToSubLine(levelGraphLine), ToSubLine(balanceGraphLine))
                {
                    new SyncedVerticalSliderList(envelopeTimeSlider, elvelopePitchParameters, PixelToControl(24, 0, 1512, 360), PixelToTexture(1324, 1464, 60, 60), model.Envelope.InitialPitchParameter),
                },
            },
        };

        return
        [
            spectrumTabPanel,
            new TabSwitcher(spectrumTabPanel, PixelToControl(32, 40, 216, 480), PixelToTexture(4, 1284, 216, 480), PixelToTexture(244, 1284, 216, 480)),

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
            new TabSwitcher(envelopePanel, PixelToControl(32, 640, 216, 360), PixelToTexture(484, 1284, 216, 360), PixelToTexture(724, 1284, 216, 360)),
            new Switcher(model.Envelope.EnvelopLoopTypeParameter, PixelToControl(1819, 640, 180, 360), PixelToTexture(964, 1284, 180, 360), PixelToTexture(1144, 1284, 180, 360)),
        ];
    }
}
