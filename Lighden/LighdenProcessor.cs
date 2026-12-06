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
                    _processor.ReserveNote(new(new MidiNote(noteOn.Channel, noteOn.Pitch, noteOn.Velocity), audioEvent.SampleOffset));
                    break;

                case EventType.NoteOffEvent:
                    ref readonly var noteOff = ref audioEvent.Content.NoteOff;
                    _processor.ReserveNote(new(new MidiNote(noteOff.Channel, noteOff.Pitch, MidiNote.OffVelocity), audioEvent.SampleOffset));
                    break;
            }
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
