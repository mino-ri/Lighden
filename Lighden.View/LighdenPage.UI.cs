using Lighden.Core;

namespace Lighden.View;

public partial class LighdenPage
{
    private static RectF KnobTexture => PixelToTexture(1213, 1663, 90, 90);

    public static LighdenPage Create(LighdenModel model)
    {
        var spectrumPanel = new TabPanel(PixelToControl(256, 40, 1760, 480))
        {
            new TabPage(PixelToControl(0, 0, 1760, 480)),
            new TabPage(PixelToControl(0, 0, 1760, 480)),
            new TabPage(PixelToControl(0, 0, 1760, 480)),
            new TabPage(PixelToControl(0, 0, 1760, 480)),
        };
        var envelopePanel = new TabPanel(PixelToControl(256, 640, 1536, 360))
        {
            new TabPage(PixelToControl(0, 0, 1536, 360)),
            new TabPage(PixelToControl(0, 0, 1536, 360)),
            new TabPage(PixelToControl(0, 0, 1536, 360)),
        };

        return
        [
            spectrumPanel,
            new TabSwitcher(spectrumPanel, PixelToControl(32, 40, 224, 480), PixelToTexture(4, 1284, 224, 480), PixelToTexture(244, 1284, 224, 480)),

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
            new TabSwitcher(envelopePanel, PixelToControl(32, 640, 224, 360), PixelToTexture(484, 1284, 224, 360), PixelToTexture(724, 1284, 224, 360)),
            new Switcher(model.Envelope.EnvelopLoopTypeParameter, PixelToControl(1819, 640, 180, 360), PixelToTexture(964, 1284, 180, 360), PixelToTexture(1144, 1284, 180, 360)),
        ];
    }
}
