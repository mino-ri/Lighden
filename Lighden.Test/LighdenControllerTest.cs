using System.Buffers.Binary;
using Lighden.Preset;
using Lighden.View;
using VpBridge;

namespace Lighden.Test;

public static class LighdenControllerTest
{
    private const int SectionIdA = 1;
    private const int SectionIdB = 2;

    private static void SetCustomTemplateSettings(LighdenController controller)
    {
        controller.TemplateSettingsA.SelectedKind = PartialTemplateKind.Primes;
        controller.TemplateSettingsA.Ratio1.Value = 4.0;
        controller.TemplateSettingsA.Balance.Value = 0.8;
        controller.TemplateSettingsB.SelectedKind = PartialTemplateKind.Random;
        controller.TemplateSettingsB.Ratio2.Value = 10.0;
        controller.TemplateSettingsB.Color.Value = -0.8;
    }

    private static byte[] GetState(LighdenController controller)
    {
        var stream = new MemoryBStream();
        ((IEditController)controller).GetState(stream).ThrowIfFailed();
        return stream.ToArray();
    }

    private static void SetState(LighdenController controller, byte[] state)
    {
        ((IEditController)controller).SetState(new MemoryBStream(state)).ThrowIfFailed();
    }

    private static byte[] SaveTemplateSettings(TemplateSettings settings)
    {
        var state = new byte[TemplateSettings.StateSize];
        settings.SaveState(state);
        return state;
    }

    /// <summary>セクション (ID: int32, 本体の大きさ: int32, 本体) を書き込みます。</summary>
    private static byte[] CreateSection(int id, byte[] body)
    {
        var section = new byte[sizeof(int) * 2 + body.Length];
        BinaryPrimitives.WriteInt32LittleEndian(section, id);
        BinaryPrimitives.WriteInt32LittleEndian(section.AsSpan(sizeof(int)), body.Length);
        body.CopyTo(section, sizeof(int) * 2);
        return section;
    }

    private static LighdenController CreateCustomController()
    {
        var controller = new LighdenController();
        SetCustomTemplateSettings(controller);
        return controller;
    }

    private static void AssertSameTemplateSettings(TemplateSettings expected, TemplateSettings actual)
    {
        Assert.Equal(SaveTemplateSettings(expected), SaveTemplateSettings(actual));
    }

    [Fact]
    public static void GetState_AとBのテンプレートの設定をセクションとして書き込む()
    {
        var controller = CreateCustomController();

        Assert.Equal(
            [.. CreateSection(SectionIdA, SaveTemplateSettings(controller.TemplateSettingsA)), .. CreateSection(SectionIdB, SaveTemplateSettings(controller.TemplateSettingsB))],
            GetState(controller));
    }

    [Fact]
    public static void SetState_GetStateで書き込んだテンプレートの設定を読み戻す()
    {
        var source = CreateCustomController();
        var controller = new LighdenController();

        SetState(controller, GetState(source));

        Assert.Equal(GetState(source), GetState(controller));
        Assert.Equal(PartialTemplateKind.Primes, controller.TemplateSettingsA.SelectedKind);
        Assert.Equal(PartialTemplateKind.Random, controller.TemplateSettingsB.SelectedKind);
    }

    [Fact]
    public static void SetState_空の状態ではテンプレートの設定を既定に戻す()
    {
        var controller = CreateCustomController();

        SetState(controller, []);

        Assert.Equal(GetState(new LighdenController()), GetState(controller));
    }

    [Fact]
    public static void SetState_セクションの順序によらず読み込む()
    {
        var source = CreateCustomController();
        var controller = new LighdenController();

        SetState(controller, [
            .. CreateSection(SectionIdB, SaveTemplateSettings(source.TemplateSettingsB)),
            .. CreateSection(SectionIdA, SaveTemplateSettings(source.TemplateSettingsA))]);

        Assert.Equal(GetState(source), GetState(controller));
    }

    [Fact]
    public static void SetState_未知のセクションを読み飛ばす()
    {
        var source = CreateCustomController();
        var controller = new LighdenController();

        SetState(controller, [
            .. CreateSection(SectionIdA, SaveTemplateSettings(source.TemplateSettingsA)),
            .. CreateSection(100, [1, 2, 3, 4, 5]),
            .. CreateSection(SectionIdB, SaveTemplateSettings(source.TemplateSettingsB))]);

        Assert.Equal(GetState(source), GetState(controller));
    }

    [Fact]
    public static void SetState_大きさが変わったテンプレートの設定のセクションを読み込む()
    {
        var source = CreateCustomController();
        var controller = new LighdenController();
        // 以降のバージョンで項目が追加された場合を想定し、未知の ID の組を末尾に加える
        byte[] extraEntry = new byte[TemplateSettings.StateEntrySize];
        BinaryPrimitives.WriteUInt32LittleEndian(extraEntry, 100);

        SetState(controller, [
            .. CreateSection(SectionIdA, [.. SaveTemplateSettings(source.TemplateSettingsA), .. extraEntry]),
            .. CreateSection(SectionIdB, SaveTemplateSettings(source.TemplateSettingsB))]);

        Assert.Equal(GetState(source), GetState(controller));
    }

    [Fact]
    public static void SetState_Bのセクションが不正でもAを読み込みBを既定に戻す()
    {
        var source = CreateCustomController();
        var controller = CreateCustomController();
        controller.TemplateSettingsA.Reset();

        SetState(controller, [
            .. CreateSection(SectionIdA, SaveTemplateSettings(source.TemplateSettingsA)),
            .. CreateSection(SectionIdB, [.. SaveTemplateSettings(source.TemplateSettingsB)[..^1]])]);

        AssertSameTemplateSettings(source.TemplateSettingsA, controller.TemplateSettingsA);
        AssertSameTemplateSettings(new TemplateSettings(), controller.TemplateSettingsB);
    }

    [Fact]
    public static void SetState_Aのセクションが不正でもBを読み込みAを既定に戻す()
    {
        var source = CreateCustomController();
        var controller = CreateCustomController();
        controller.TemplateSettingsB.Reset();
        var invalidA = SaveTemplateSettings(source.TemplateSettingsA);
        // 種類の値を未定義の値にする
        BinaryPrimitives.WriteDoubleLittleEndian(invalidA.AsSpan(sizeof(uint)), 100.0);

        SetState(controller, [
            .. CreateSection(SectionIdA, invalidA),
            .. CreateSection(SectionIdB, SaveTemplateSettings(source.TemplateSettingsB))]);

        AssertSameTemplateSettings(new TemplateSettings(), controller.TemplateSettingsA);
        AssertSameTemplateSettings(source.TemplateSettingsB, controller.TemplateSettingsB);
    }

    [Fact]
    public static void SetState_途中で終わっている場合は終わる前のセクションだけを読み込む()
    {
        var source = CreateCustomController();
        var controller = CreateCustomController();
        controller.TemplateSettingsA.Reset();
        var state = GetState(source);

        SetState(controller, state[..^1]);

        AssertSameTemplateSettings(source.TemplateSettingsA, controller.TemplateSettingsA);
        AssertSameTemplateSettings(new TemplateSettings(), controller.TemplateSettingsB);
    }

    [Fact]
    public static void SetState_含まれないセクションの設定を既定に戻す()
    {
        var source = CreateCustomController();
        var controller = CreateCustomController();

        SetState(controller, CreateSection(SectionIdB, SaveTemplateSettings(source.TemplateSettingsB)));

        AssertSameTemplateSettings(new TemplateSettings(), controller.TemplateSettingsA);
        AssertSameTemplateSettings(source.TemplateSettingsB, controller.TemplateSettingsB);
    }
}
