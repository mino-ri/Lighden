using System;
using System.Buffers.Binary;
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
    /// <remarks>
    /// 各セクションは ID (int32)、本体の大きさ (int32)、本体の順に並びます (リトルエンディアン)。
    /// 読み込みでは未知の ID のセクションを読み飛ばし、セクションごとに読み込むため、
    /// 以降のバージョンでセクションや各設定の項目が増減しても、読み込める部分は読み込めます。
    /// </remarks>
    protected override void GetState(IBStream state)
    {
        const int sectionSize = StateSectionHeaderSize + TemplateSettings.StateSize;
        Span<byte> buffer = stackalloc byte[sectionSize * 2];
        WriteSection(buffer, StateSection.TemplateSettingsA, TemplateSettingsA);
        WriteSection(buffer[sectionSize..], StateSection.TemplateSettingsB, TemplateSettingsB);
        state.WriteBlock<byte>(buffer);
    }

    private static void WriteSection(Span<byte> destination, StateSection section, TemplateSettings settings)
    {
        BinaryPrimitives.WriteInt32LittleEndian(destination, (int)section);
        BinaryPrimitives.WriteInt32LittleEndian(destination[sizeof(int)..], TemplateSettings.StateSize);
        settings.SaveState(destination.Slice(StateSectionHeaderSize, TemplateSettings.StateSize));
    }

    /// <summary>
    /// <see cref="GetState"/> で書き込んだ状態を読み込みます。
    /// 含まれない、または不正なセクションの設定は、プリセットや保存したプロジェクトと異なる設定のままテンプレートが適用されないよう、既定の設定 (未選択) に戻します。
    /// </summary>
    protected override void SetState(IBStream state)
    {
        var data = ReadToEnd(state);
        var isLoadedA = false;
        var isLoadedB = false;
        var offset = 0;
        while (data.Length - offset >= StateSectionHeaderSize)
        {
            var section = (StateSection)BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset));
            var size = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset + sizeof(int)));
            offset += StateSectionHeaderSize;
            // 大きさが壊れている場合は以降のセクションの位置もわからないため、読み込みを打ち切る
            if (size < 0 || size > data.Length - offset) break;

            var body = data.AsSpan(offset, size);
            offset += size;
            switch (section)
            {
                case StateSection.TemplateSettingsA:
                    isLoadedA = TemplateSettingsA.TryLoadState(body);
                    break;
                case StateSection.TemplateSettingsB:
                    isLoadedB = TemplateSettingsB.TryLoadState(body);
                    break;
                default:
                    // 以降のバージョンで追加されたセクション
                    break;
            }
        }

        if (!isLoadedA) TemplateSettingsA.Reset();
        if (!isLoadedB) TemplateSettingsB.Reset();

        _view?.OnTemplateSettingsLoaded();
    }

    /// <summary>現在の位置から終端までを読み込みます。</summary>
    /// <remarks>状態の大きさはバージョンによって異なり、ホストのストリームがシークに対応するとは限らないため、読み込めなくなるまで読み込みます。</remarks>
    private static byte[] ReadToEnd(IBStream state)
    {
        var buffer = new byte[StateReadBufferSize];
        var length = 0;
        while (true)
        {
            if (length == buffer.Length)
            {
                Array.Resize(ref buffer, buffer.Length * 2);
            }

            var read = 0;
            if (state.Read(buffer.AsSpan(length), new(ref read)).IsFailure || read <= 0) break;

            length += read;
        }

        return buffer[..length];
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
