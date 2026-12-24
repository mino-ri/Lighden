using System;
using Lighden.Core;
using VpBridge;

namespace Lighden;

internal class LighdenProcessor : ModelProcessor<LighdenModel>, IPluginClassInfoProvider
{
    public static PluginClassInfo ClassInfo { get; } = new PluginClassInfo
    {
        Category = PluginCategory.Processor,
        Name = "Lighden",
        ClassId = new("8acf435f-a782-4dbe-a1cd-935141192642"),
        Vendor = "Minori",
        SubCategories = PluginSubCategory.Instrument,
    };

    private double _sampleRate;
    private readonly Processor _processor;

    public override Guid ControllerClassId => LighdenController.ClassInfo.ClassId;

    public LighdenProcessor()
    {
        _processor = new Processor(Model, 48000);
        Model.ParameterValueChanged += ParameterChanged;
        _processor.Recalculate();
    }

    protected override BusContainer CreateBusContainer()
    {
        return new BusContainer(
            eventInputBuses: [new EventBus("MIDI Input", 16)],
            audioOutputBuses: [new AudioBus("Main")]);
    }

    protected override void OnSetup(in ProcessSetup processSetup)
    {
        _sampleRate = processSetup.SampleRate;
        _processor.ChangeSampleRate(_sampleRate);
    }

    public override void OnActivate(bool isActive)
    {
        _processor.OnActive(isActive);
    }

    private void ProcessEvent(in ProcessData data)
    {
        foreach (var audioEvent in data.InputEvents)
        {
            switch (audioEvent.Type)
            {
                case EventType.NoteOnEvent:
                    ref readonly var noteOn = ref audioEvent.Content.NoteOn;
                    ProcessNote(new MidiNote(noteOn.Channel, noteOn.Pitch, noteOn.Velocity, noteOn.Tuning), audioEvent.SampleOffset);
                    break;

                case EventType.NoteOffEvent:
                    ref readonly var noteOff = ref audioEvent.Content.NoteOff;
                    ProcessNote(new MidiNote(noteOff.Channel, noteOff.Pitch, MidiNote.OffVelocity, 0f), audioEvent.SampleOffset);
                    break;
            }
        }
    }

    private void ProcessNote(in MidiNote note, int sampleOffset)
    {
        _processor.ReserveNote(new(in note, sampleOffset));
        SendNote(in note);
    }

    /// <summary>コントローラーがスペクトルを表示するために、ノートオン・ノートオフを伝えます。</summary>
    private void SendNote(in MidiNote note)
    {
        if (Host is not { } host || !ComActivator.CreateInstance<IMessage>(host, out var message))
        {
            return;
        }

        using (message)
        {
            NoteMessage.Write(message.Value, in note);
            SendMessage(message.Value);
        }
    }

    private void ParameterChanged(ReadOnlySpan<ParameterValueChange> valueChanges)
    {
        if (valueChanges.Length == 0)
        {
            return;
        }

        _processor.Recalculate();
    }

    protected override void Process(in ProcessData data)
    {
        if (!data.ProcessContext.IsNull &&
            double.IsFinite(data.ProcessContext.Value.SampleRate) &&
            data.ProcessContext.Value.SampleRate > 0.0 &&
            _sampleRate != data.ProcessContext.Value.SampleRate)
        {
            _sampleRate = data.ProcessContext.Value.SampleRate;
            _processor.ChangeSampleRate(_sampleRate);
        }

        var leftChannel = data.GetOutputAudioBufferAsFloat32(0, 0);
        var rightChannel = data.GetOutputAudioBufferAsFloat32(0, 1);

        if (!_processor.IsActive)
        {
            leftChannel.Clear();
            rightChannel.Clear();
            return;
        }

        Model.LoadState(in data);
        ProcessEvent(in data);

        _processor.ProcessMain(leftChannel, rightChannel);
    }
}
