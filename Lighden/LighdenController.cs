using System;
using System.Collections.Generic;
using System.Diagnostics;
using Lighden.Core;
using Lighden.View;
using VpBridge;

namespace Lighden;

public class LighdenController : ModelEditController<LighdenModel>, IPluginClassInfoProvider
{
    public static PluginClassInfo ClassInfo { get; } = new PluginClassInfo
    {
        Category = PluginCategory.Controller,
        Name = "Lighden Controller",
        ClassId = new("0586733e-57cd-47a4-8e54-9dd4bc0148a6"),
        Vendor = "Minori",
    };

    private const string EditorViewName = "editor";

    private readonly Dictionary<ControllerNumber, uint> _controllerAssignments;
    private readonly SpectrumMonitor _spectrumMonitor;
    // テンプレートの共通パラメーターはプリセットに保存しないが、エディターを開き直しても保持する
    private readonly TemplateSettings _templateSettingsA = new();
    private readonly TemplateSettings _templateSettingsB = new();
    private LighdenPluginView? _view;

    public LighdenController() : base()
    {
        _spectrumMonitor = new SpectrumMonitor(Model, Stopwatch.GetTimestamp());
        _controllerAssignments = new()
        {
            [ControllerNumber.PitchBend] = Model.Primary.PitchBendParameter.ParameterId,
            [ControllerNumber.CtrlModWheel] = Model.Primary.VibratoWidthParameter.ParameterId,
            [ControllerNumber.CtrlExpression] = Model.Primary.ExpressionParameter.ParameterId,
            [ControllerNumber.CtrlPan] = Model.Primary.PanParameter.ParameterId,
        };
        // ホストからの変更・UI からの変更・状態の読み込みはすべてこのイベントで通知される
        Model.ParameterValueChanged += OnModelParameterValueChanged;
    }

    protected override bool TryGetMidiControllerAssignment(int busIndex, short channel, ControllerNumber midiControllerNumber, out uint parameterId)
    {
        return _controllerAssignments.TryGetValue(midiControllerNumber, out parameterId);
    }

    protected override IPlugView? CreateView(string name)
    {
        LighdenLogger.WriteAccess([name]);
        if (name != EditorViewName) return null;

        // ネイティブ側の参照が切れたビューは再利用できない可能性があるため、毎回新しく作成する
        return _view = new LighdenPluginView(Model, _spectrumMonitor, _templateSettingsA, _templateSettingsB);
    }

    protected override bool OnReceiveMessage(IMessage message)
    {
        // エディターを閉じている間もノートの状態を追い続けるため、ビューの有無に関わらず受け取る
        if (NoteMessage.TryRead(message, out var note))
        {
            _spectrumMonitor.AddNote(in note, Stopwatch.GetTimestamp());
            return true;
        }

        return base.OnReceiveMessage(message);
    }

    private void OnModelParameterValueChanged(ReadOnlySpan<ParameterValueChange> valueChanges)
    {
        if (_view is not { } view) return;

        foreach (var valueChange in valueChanges)
        {
            view.OnParameterChanged(valueChange.Sender.ParameterId);
        }
    }
}
