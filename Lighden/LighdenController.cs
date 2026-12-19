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
    /// <summary>コントローラーの状態の、セクションのヘッダー (ID: int32, 本体の大きさ: int32) の大きさ。</summary>
    private const int StateSectionHeaderSize = sizeof(int) + sizeof(int);
    private const int StateReadBufferSize = 256;

    /// <summary>コントローラーの状態のセクションの ID。保存データの互換性のため、値を変更・再利用しないこと。</summary>
    private enum StateSection
    {
        TemplateSettingsA = 1,
        TemplateSettingsB = 2,
    }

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

    /// <summary>
    /// コントローラーの状態として、A と B のテンプレートの設定をセクションの列で書き込みます。
    /// </summary>
    protected override void GetState(IBStream state)
    {
        // セクション数
        state.WriteBlock([2]);
        WriteSection(state, StateSection.TemplateSettingsA, TemplateSettingsA);
        WriteSection(state, StateSection.TemplateSettingsB, TemplateSettingsB);
    }

    private static void WriteSection(IBStream state, StateSection section, TemplateSettings settings)
    {
        state.WriteBlock([section]);
        settings.SaveState(state);
    }

    /// <summary>
    /// <see cref="GetState"/> で書き込んだ状態を読み込みます。
    /// </summary>
    protected override void SetState(IBStream state)
    {
        Span<int> sectionCountSpan = stackalloc int[1];
        state.ReadBlock(sectionCountSpan);
        var sectionCount = sectionCountSpan[0];

        Span<StateSection> sectionSpan = stackalloc StateSection[1];
        for (var i = 0; i < sectionCount; i++)
        {
            state.ReadBlock(sectionSpan);
            switch (sectionSpan[0])
            {
                case StateSection.TemplateSettingsA:
                    TemplateSettingsA.LoadState(state);
                    break;

                case StateSection.TemplateSettingsB:
                    TemplateSettingsB.LoadState(state);
                    break;
            }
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
