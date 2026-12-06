using Lighden.Metadata;
namespace Lighden.Core;

public class Processor
{
    public const int MaxVoices = MathT.MaxVoices;
    private readonly ILighdenModel _model;
    private readonly ConfigSet _config;
    private double _sampleRate;
    private MidiVoiceContainer _container;
    private Voice[] _voices;

    public bool IsActive => _voices.Length > 0;

    [InitTiming]
    public Processor(ILighdenModel model, double sampleRate)
    {
        _model = model;
        _config = new(model, sampleRate);
        _sampleRate = sampleRate;
        _container = new(0);
        _voices = [];
    }

    [InitTiming]
    public void OnActive(bool isActive)
    {
        if (isActive)
        {
            _container = new MidiVoiceContainer(MaxVoices);
            _voices = GC.AllocateArray<Voice>(MaxVoices, true);
            for (var i = 0; i < MaxVoices; i++)
            {
                _voices[i] = new(_config);
            }
            Recalculate();
        }
        else
        {
            _container = new(0);
            _voices = [];
        }
    }

    [EventTiming]
    public void ChangeSampleRate(double sampleRate)
    {
        _sampleRate = sampleRate;
        Recalculate();
    }

    [EventTiming]
    public void Recalculate()
    {
        LighdenLogger.WriteAccess([]);
        _config.Recalculate(_sampleRate);
    }

    [EventTiming]
    public void ReserveNote(in MidiEventReservation<MidiNote> reservation)
    {
        _container.Reserve(in reservation);
    }

    [EventTiming]
    public void ProcessMain(Span<float> leftOutput, Span<float> rightOutput)
    {
        var masterVolume = _config.Volume;

        for (var sample = 0; sample < leftOutput.Length; sample++)
        {
            var left = 0f;
            var right = 0f;
            _container.Tick();

            if (_config.Glide.Polyphony)
            {
                for (var i = 0; i < MaxVoices; i++)
                {
                    var (l, r) = _voices[i].TickAndRender(in _container.Voices[i]);
                    left += l;
                    right += r;
                }
            }
            else
            {
                var (l, r) = _voices[0].TickAndRender(in _container.Voices[_container.Selector.LatestIndex]);
                left += l;
                right += r;
            }

            leftOutput[sample] = left * masterVolume;
            rightOutput[sample] = right * masterVolume;
        }
    }
}
