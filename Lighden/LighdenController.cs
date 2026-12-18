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
    private const int ControllerStateSize = TemplateSettings.StateSize * 2;

    private readonly Dictionary<ControllerNumber, uint> _controllerAssignments;
    private readonly SpectrumMonitor _spectrumMonitor;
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

    /// <summary>オシレーター A の partial に適用するテンプレートの設定。コントローラーの状態として保存します。</summary>
    internal TemplateSettings TemplateSettingsA { get; } = new();

    /// <summary>オシレーター B の partial に適用するテンプレートの設定。コントローラーの状態として保存します。</summary>
    internal TemplateSettings TemplateSettingsB { get; } = new();

    /// <summary>コントローラーの状態として、A と B のテンプレートの設定をこの順に書き込みます。</summary>
    protected override void GetState(IBStream state)
    {
        Span<byte> buffer = stackalloc byte[ControllerStateSize];
        TemplateSettingsA.SaveState(buffer);
        TemplateSettingsB.SaveState(buffer[TemplateSettings.StateSize..]);
        state.WriteBlock<byte>(buffer);
    }

    /// <summary>
    /// <see cref="GetState"/> で書き込んだ状態を読み込みます。
    /// 状態が不正な場合は、プリセットや保存したプロジェクトと異なる設定のままテンプレートが適用されないよう、既定の設定 (未選択) に戻します。
    /// </summary>
    protected override void SetState(IBStream state)
    {
        Span<byte> buffer = stackalloc byte[ControllerStateSize];
        var isValid = state.GetLength() >= buffer.Length;
        if (isValid)
        {
            state.ReadBlock(buffer);
            // A だけが読み込まれた状態にしないため、B の検証が失敗した場合は A も既定の設定に戻す
            isValid = TemplateSettingsA.TryLoadState(buffer) && TemplateSettingsB.TryLoadState(buffer[TemplateSettings.StateSize..]);
        }

        if (!isValid)
        {
            TemplateSettingsA.Reset();
            TemplateSettingsB.Reset();
        }

        _view?.OnTemplateSettingsLoaded();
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
        return _view = new LighdenPluginView(Model, _spectrumMonitor, TemplateSettingsA, TemplateSettingsB);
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
