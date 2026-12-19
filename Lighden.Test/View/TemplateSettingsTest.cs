using Lighden.Preset;
using Lighden.View;
using VpBridge;

namespace Lighden.Test.View;

public static class TemplateSettingsTest
{
    private static TemplateSettings CreateCustomSettings()
    {
        var settings = new TemplateSettings { SelectedKind = PartialTemplateKind.Fm };
        settings.Ratio1.Value = 3.0;
        settings.Ratio2.Value = 7.0;
        settings.Balance.Value = 0.25;
        settings.Color.Value = -0.5;
        return settings;
    }

    private static MemoryBStream Save(TemplateSettings settings)
    {
        var state = new MemoryBStream();
        settings.SaveState(state);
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
    public static void LoadState_SaveStateで書き込んだ種類とパラメーターを読み戻す()
    {
        var expected = CreateCustomSettings();
        var actual = new TemplateSettings();

        actual.LoadState(Save(expected));

        AssertSameSettings(expected, actual);
    }

    [Fact]
    public static void NormalizedValue_設定した正規化された値に対応する値になる()
    {
        var settings = new TemplateSettings();

        settings.Ratio2.NormalizedValue = 0.2;

        Assert.Equal(4.0, settings.Ratio2.Value, 1e-12);
        Assert.Equal(0.2, settings.Ratio2.NormalizedValue, 1e-12);
    }
}
