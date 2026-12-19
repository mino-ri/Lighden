using Lighden.Preset;
using Lighden.View;
using VpBridge;

namespace Lighden.Test;

public static class LighdenControllerTest
{
    private static LighdenController CreateCustomSettings()
    {
        return new LighdenController
        {
            TemplateSettingsA =
            {
                SelectedKind = PartialTemplateKind.Fm,
                Ratio1 = { Value = 3.0 },
                Ratio2 = { Value = 7.0 },
                Balance = { Value = 0.25 },
                Color = { Value = -0.5 },
            },
            TemplateSettingsB =
            {
                SelectedKind = PartialTemplateKind.Harmonics,
                Ratio1 = { Value = 2.0 },
                Ratio2 = { Value = 5.0 },
                Balance = { Value = 0.75 },
                Color = { Value = 1.0 },
            },
        };
    }

    private static MemoryBStream Save(LighdenController controller)
    {
        var state = new MemoryBStream();
        ((IEditController)controller).GetState(state);
        state.Seek(0, StreamSeekMode.Set, default);
        return state;
    }

    private static void AssertSameSettings(TemplateSettings expected, TemplateSettings actual)
    {
        Assert.Equal(expected.SelectedKind, actual.SelectedKind);
        Assert.Equal(expected.Ratio1.Value, actual.Ratio1.Value);
        Assert.Equal(expected.Ratio2.Value, actual.Ratio2.Value);
        Assert.Equal(expected.Balance.Value, actual.Balance.Value);
        Assert.Equal(expected.Color.Value, actual.Color.Value);
    }

    [Fact]
    public static void SetState_GetStateで書き込んだ種類とパラメーターを読み戻す()
    {
        var expected = CreateCustomSettings();
        var actual = new LighdenController();

        ((IEditController)actual).SetState(Save(expected));

        AssertSameSettings(expected.TemplateSettingsA, actual.TemplateSettingsA);
        AssertSameSettings(expected.TemplateSettingsB, actual.TemplateSettingsB);
    }
}
