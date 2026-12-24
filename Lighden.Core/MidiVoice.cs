using Lighden.Metadata;

namespace Lighden.Core;

[EventTiming]
[method: EventTiming]
public readonly struct MidiNote(short channel, short pitch, float velocity, float tuning)
{
    public const float OffVelocity = -1f;
    public static readonly MidiNote Off = new(0, 0, OffVelocity, 0f);

    public readonly short Channel = channel;
    public readonly short Pitch = pitch;
    public readonly float Velocity = velocity;
    public readonly float Tuning = tuning;

    public readonly bool IsOn => Velocity >= 0f;

    [EventTiming]
    public bool IsSame(in MidiNote other)
    {
        return Channel == other.Channel && Pitch == other.Pitch;
    }
}

[AudioTiming]
[method: EventTiming]
public struct MidiEventReservation<T>(in T @event, int sampleOffset)
    where T : struct
{
    public readonly T Event = @event;
    /// <summary>発音を開始するまでに必要なサンプル数</summary>
    public int SampleOffset = sampleOffset;
}

[AudioTiming]
[method: EventTiming]
internal struct MidiVoice(in MidiNote note)
{
    public MidiNote Note = note;
    public int Length = 0;
}

[EventTiming]
internal class VoiceSelector
{
    public int LatestIndex = 0;
}

[InitTiming]
internal readonly struct MidiVoiceContainer
{
    public readonly MidiEventReservation<MidiNote>[] Reservations;
    public readonly MidiVoice[] Voices;
    public readonly VoiceSelector Selector;

    [InitTiming]
    public MidiVoiceContainer(int voiceCount)
    {
        if (voiceCount == 0)
        {
            Reservations = [];
            Voices = [];
            Selector = null!;
            return;
        }

        Reservations = GC.AllocateArray<MidiEventReservation<MidiNote>>(voiceCount, true);
        Voices = GC.AllocateArray<MidiVoice>(voiceCount, true);
        Selector = new VoiceSelector();

        for (var i = 0; i < voiceCount; i++)
        {
            Reservations[i] = new(in MidiNote.Off, -1);
            Voices[i] = new(in MidiNote.Off);
        }
    }

    [EventTiming]
    private static void Reserve<T>(MidiEventReservation<T>[] storage, in MidiEventReservation<T> reservation)
        where T : struct
    {

        var oldestIndex = 0;
        for (var i = 0; i < storage.Length; i++)
        {
            if (storage[i].SampleOffset <= 0)
            {
                storage[i] = reservation;
                return;
            }
            if (storage[i].SampleOffset > storage[oldestIndex].SampleOffset)
            {
                oldestIndex = i;
            }
        }

        // 予約枠が空いていない場合、最も古いものを上書きする
        storage[oldestIndex] = reservation;
    }

    /// <summary>ノート・オンまたはノート・オフを予約します。</summary>
    [EventTiming]
    public readonly void Reserve(in MidiEventReservation<MidiNote> reservation)
    {
        if (reservation.SampleOffset <= 0)
        {
            ProcessNote(in reservation.Event);
        }
        else
        {
            Reserve(Reservations, in reservation);
        }
    }

    /// <summary>時刻を1サンプル分進めます。</summary>
    [AudioTiming]
    public readonly void Tick()
    {
        // 発音予約の実行
        for (var i = 0; i < Reservations.Length; i++)
        {
            ref var reservation = ref Reservations[i];
            if (reservation.SampleOffset < 0)
                continue;

            reservation.SampleOffset--;
            if (reservation.SampleOffset == -1)
            {
                // EVENT CALL
                ProcessNote(in reservation.Event);
            }
        }

        // 発音済みボイスの時間進行
        for (var i = 0; i < Voices.Length; i++)
        {
            Voices[i].Length++;
        }
    }

    /// <summary>ノート・オンまたはノート・オフを実行します。</summary>
    [EventTiming]
    private readonly void ProcessNote(in MidiNote note)
    {
        if (note.IsOn)
        {
            NoteOn(in note);
        }
        else
        {
            NoteOff(in note);
        }
    }

    [EventTiming]
    private readonly void NoteOn(in MidiNote note)
    {
        var oldestOnIndex = 0;
        var targetIndex = -1;
        for (var i = 0; i < Voices.Length; i++)
        {
            ref var voice = ref Voices[i];
            if (voice.Note.IsOn)
            {
                if (Voices[oldestOnIndex].Length < voice.Length)
                {
                    oldestOnIndex = i;
                }
            }
            else if (targetIndex == -1 || Voices[targetIndex].Length < voice.Length)
            {
                targetIndex = i;
            }
        }

        if (targetIndex == -1)
        {
            targetIndex = oldestOnIndex;
        }

        Voices[targetIndex].Note = note;
        Voices[targetIndex].Length = 0;
        Selector.LatestIndex = targetIndex;
    }

    [EventTiming]
    private readonly void NoteOff(in MidiNote note)
    {
        var isLatestNoteOff = false;
        if (Voices[Selector.LatestIndex].Note.IsOn && Voices[Selector.LatestIndex].Note.IsSame(in note))
        {
            Voices[Selector.LatestIndex].Note = MidiNote.Off;
            Voices[Selector.LatestIndex].Length = 0;
            isLatestNoteOff = true;
        }

        for (var i = 0; i < Voices.Length; i++)
        {
            if (i != Selector.LatestIndex && Voices[i].Note.IsOn)
            {
                if (Voices[i].Note.IsSame(in note))
                {
                    Voices[i].Note = MidiNote.Off;
                    Voices[i].Length = 0;
                }
                else if (isLatestNoteOff || Voices[i].Length < Voices[Selector.LatestIndex].Length)
                {
                    isLatestNoteOff = false;
                    Selector.LatestIndex = i;
                }
            }
        }
    }
}
