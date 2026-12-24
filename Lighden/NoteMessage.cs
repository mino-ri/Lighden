using Lighden.Core;
using VpBridge;

namespace Lighden;

/// <summary>プロセッサーからコントローラーへノートオン・ノートオフを伝えるメッセージの形式を定めます。</summary>
internal static class NoteMessage
{
    private const string MessageId = "Lighden.Note";
    private const string ChannelKey = "Channel";
    private const string PitchKey = "Pitch";
    private const string VelocityKey = "Velocity";

    public static void Write(IMessage message, in MidiNote note)
    {
        message.SetMessageId(MessageId);
        var attributes = message.GetAttributes();
        attributes.SetInt(ChannelKey, note.Channel);
        attributes.SetInt(PitchKey, note.Pitch);
        attributes.SetFloat(VelocityKey, note.Velocity);
    }

    public static bool TryRead(IMessage message, out MidiNote note)
    {
        note = default;
        if (message.GetMessageId() != MessageId) return false;

        var attributes = message.GetAttributes();
        if (attributes.IsNull ||
            attributes.GetInt(ChannelKey, out var channel).IsFailure ||
            attributes.GetInt(PitchKey, out var pitch).IsFailure ||
            attributes.GetFloat(VelocityKey, out var velocity).IsFailure)
        {
            return false;
        }

        note = new MidiNote((short)channel, (short)pitch, (float)velocity, 0f);
        return true;
    }
}
