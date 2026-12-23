using Lighden.Core;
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

    private sealed class RecordingComponentHandler(HResult restartResult) : IComponentHandler
    {
        public List<RestartFlags> RestartRequests { get; } = [];

        public HResult BeginEdit(uint id) => HResult.Ok;

        public HResult PerformEdit(uint id, double valueNormalized) => HResult.Ok;

        public HResult EndEdit(uint id) => HResult.Ok;

        public HResult RestartComponent(RestartFlags flags)
        {
            RestartRequests.Add(flags);
            return restartResult;
        }
    }

    private static uint GetAssignment(LighdenController controller, short channel, ControllerNumber controllerNumber)
    {
        ((IMidiMapping)controller).GetMidiControllerAssignment(0, channel, controllerNumber, out var parameterId).ThrowIfFailed();
        return parameterId;
    }

    [Fact]
    public static void GetMidiControllerAssignment_MPEモードがOFFの場合は全チャンネルのピッチベンドを同じパラメーターに割り当てる()
    {
        var controller = new LighdenController();

        Assert.All(
            Enumerable.Range(0, 16),
            channel => Assert.Equal(controller.Model.Primary.PitchBendParameter.ParameterId, GetAssignment(controller, (short)channel, ControllerNumber.PitchBend)));
    }

    [Fact]
    public static void GetMidiControllerAssignment_MPEモードがONの場合はメンバーチャンネルのピッチベンドを別々のパラメーターに割り当てる()
    {
        var controller = new LighdenController();
        var model = controller.Model;
        model.Tuning.MpeMode = true;

        Assert.Equal(model.Primary.PitchBendParameter.ParameterId, GetAssignment(controller, 0, ControllerNumber.PitchBend));
        Assert.Equal(model.Tuning.MpePitchBend.PitchBendChannel2Parameter.ParameterId, GetAssignment(controller, 1, ControllerNumber.PitchBend));
        Assert.Equal(model.Tuning.MpePitchBend.PitchBendChannel16Parameter.ParameterId, GetAssignment(controller, 15, ControllerNumber.PitchBend));
        Assert.Equal(15, Enumerable.Range(1, 15).Select(channel => GetAssignment(controller, (short)channel, ControllerNumber.PitchBend)).Distinct().Count());
        Assert.Equal(model.Primary.ExpressionParameter.ParameterId, GetAssignment(controller, 1, ControllerNumber.CtrlExpression));
    }

    [Fact]
    public static void SetParamNormalized_MPEモードが変わったときだけ割り当ての変更をホストに伝える()
    {
        var controller = new LighdenController();
        var handler = new RecordingComponentHandler(HResult.Ok);
        IEditController editController = controller;
        editController.SetComponentHandler(handler).ThrowIfFailed();
        var mpeModeId = controller.Model.Tuning.MpeModeParameter.ParameterId;

        editController.SetParamNormalized(controller.Model.Primary.PanParameter.ParameterId, 0.25);
        Assert.Empty(handler.RestartRequests);

        editController.SetParamNormalized(mpeModeId, 1.0);
        editController.SetParamNormalized(mpeModeId, 1.0);
        Assert.Equal([RestartFlags.MidiCCAssignmentChanged], handler.RestartRequests);
    }

    [Fact]
    public static void SetComponentState_ホストが割り当ての変更の通知に失敗しても全てのパラメーターを読み込む()
    {
        var source = new LighdenModel();
        source.Tuning.MpeMode = true;
        source.Tuning.Channel16.Pitch127 = 64.0;
        var state = new MemoryBStream();
        source.SaveState(state);
        var controller = new LighdenController();
        IEditController editController = controller;
        editController.SetComponentHandler(new RecordingComponentHandler(HResult.NotImplemented)).ThrowIfFailed();

        editController.SetComponentState(new MemoryBStream(state.ToArray())).ThrowIfFailed();

        Assert.True(controller.Model.Tuning.MpeMode);
        Assert.Equal(64.0, controller.Model.Tuning.Channel16.Pitch127);
    }
}
