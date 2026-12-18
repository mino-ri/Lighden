using Lighden.Preset;
using Lighden.View;
using VpBridge;

namespace Lighden.Test;

public static class LighdenControllerTest
{
    private static void SetCustomTemplateSettings(LighdenController controller)
    {
        controller.TemplateSettingsA.SelectedKind = PartialTemplateKind.Primes;
        controller.TemplateSettingsA.Ratio1.NormalizedValue = 0.2;
        controller.TemplateSettingsA.Balance.NormalizedValue = 0.9;
        controller.TemplateSettingsB.SelectedKind = PartialTemplateKind.Random;
        controller.TemplateSettingsB.Ratio2.NormalizedValue = 0.6;
        controller.TemplateSettingsB.Color.NormalizedValue = 0.1;
    }

    private static byte[] GetState(LighdenController controller)
    {
        var stream = new MemoryBStream();
        ((IEditController)controller).GetState(stream).ThrowIfFailed();
        return stream.ToArray();
    }

    private static byte[] SaveTemplateSettings(TemplateSettings settings)
    {
        var state = new byte[TemplateSettings.StateSize];
        settings.SaveState(state);
        return state;
    }

    [Fact]
    public static void GetState_AとBのテンプレートの設定をこの順に書き込む()
    {
        var controller = new LighdenController();
        SetCustomTemplateSettings(controller);

        Assert.Equal(
            [.. SaveTemplateSettings(controller.TemplateSettingsA), .. SaveTemplateSettings(controller.TemplateSettingsB)],
            GetState(controller));
    }

    [Fact]
    public static void SetState_GetStateで書き込んだテンプレートの設定を読み戻す()
    {
        var source = new LighdenController();
        SetCustomTemplateSettings(source);
        var controller = new LighdenController();

        ((IEditController)controller).SetState(new MemoryBStream(GetState(source))).ThrowIfFailed();

        Assert.Equal(GetState(source), GetState(controller));
        Assert.Equal(PartialTemplateKind.Primes, controller.TemplateSettingsA.SelectedKind);
        Assert.Equal(PartialTemplateKind.Random, controller.TemplateSettingsB.SelectedKind);
    }

    [Fact]
    public static void SetState_空の状態ではテンプレートの設定を既定に戻す()
    {
        var controller = new LighdenController();
        SetCustomTemplateSettings(controller);

        ((IEditController)controller).SetState(new MemoryBStream([])).ThrowIfFailed();

        Assert.Equal(GetState(new LighdenController()), GetState(controller));
    }

    [Fact]
    public static void SetState_Bの設定が不正ならAも既定に戻す()
    {
        var source = new LighdenController();
        SetCustomTemplateSettings(source);
        var state = GetState(source);
        BitConverter.TryWriteBytes(state.AsSpan(TemplateSettings.StateSize), 100);
        var controller = new LighdenController();

        ((IEditController)controller).SetState(new MemoryBStream(state)).ThrowIfFailed();

        Assert.Equal(GetState(new LighdenController()), GetState(controller));
    }
}
