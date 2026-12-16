using System.Buffers.Binary;
using System.Text;

namespace Lighden.Preset;

/// <summary>.vstpreset ファイルの中身。</summary>
/// <param name="ClassId">プロセッサーのクラス ID を表す 32 文字の 16 進数。</param>
/// <param name="ComponentState">プロセッサーの状態 (Comp チャンク)。</param>
/// <param name="ControllerState">コントローラーの状態 (Cont チャンク)。チャンクがなければ null。</param>
internal sealed record VstPresetContent(string ClassId, byte[] ComponentState, byte[]? ControllerState);

/// <summary>
/// VST3 SDK のプリセットファイル形式 (.vstpreset) を読み書きします。
/// </summary>
/// <remarks>
/// <para>ヘッダー: "VST3"、形式のバージョン (int32)、クラス ID (ASCII 32 文字)、チャンク一覧の位置 (int64)。</para>
/// <para>その後にチャンクのデータが続き、末尾にチャンク一覧: "List"、項目数 (int32)、項目ごとに ID (4 バイト)・位置 (int64)・大きさ (int64)。</para>
/// <para>整数はすべてリトルエンディアンです。</para>
/// </remarks>
internal static class VstPresetFile
{
    public const int FormatVersion = 1;
    public const int ClassIdLength = 32;
    public const int HeaderSize = 4 + 4 + ClassIdLength + 8;
    private const int ListHeaderSize = 4 + 4;
    private const int ListEntrySize = 4 + 8 + 8;

    private static ReadOnlySpan<byte> HeaderId => "VST3"u8;
    private static ReadOnlySpan<byte> ListId => "List"u8;
    private static ReadOnlySpan<byte> ComponentStateId => "Comp"u8;
    private static ReadOnlySpan<byte> ControllerStateId => "Cont"u8;

    /// <summary>
    /// GUID を、プリセットファイルに書き込むクラス ID の文字列に変換します。
    /// VST3 SDK の FUID::toString と同じく、GUID の正準表記から区切りを除いた大文字の 16 進数です。
    /// </summary>
    public static string ToClassIdString(Guid classId) => classId.ToString("N").ToUpperInvariant();

    /// <summary>プリセットファイルのバイト列を作成します。</summary>
    /// <param name="controllerState">コントローラーの状態。null なら Cont チャンクを書き込みません。</param>
    public static byte[] Create(Guid classId, byte[] componentState, byte[]? controllerState)
    {
        var entryCount = controllerState is null ? 1 : 2;
        var componentOffset = HeaderSize;
        var controllerOffset = componentOffset + componentState.Length;
        var listOffset = controllerOffset + (controllerState?.Length ?? 0);
        var result = new byte[listOffset + ListHeaderSize + ListEntrySize * entryCount];
        var span = result.AsSpan();

        HeaderId.CopyTo(span);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], FormatVersion);
        Encoding.ASCII.GetBytes(ToClassIdString(classId), span.Slice(8, ClassIdLength));
        BinaryPrimitives.WriteInt64LittleEndian(span[(8 + ClassIdLength)..], listOffset);

        componentState.CopyTo(span[componentOffset..]);
        controllerState?.CopyTo(span[controllerOffset..]);

        var list = span[listOffset..];
        ListId.CopyTo(list);
        BinaryPrimitives.WriteInt32LittleEndian(list[4..], entryCount);
        WriteEntry(list[ListHeaderSize..], ComponentStateId, componentOffset, componentState.Length);
        if (controllerState is not null)
        {
            WriteEntry(list[(ListHeaderSize + ListEntrySize)..], ControllerStateId, controllerOffset, controllerState.Length);
        }

        return result;
    }

    private static void WriteEntry(Span<byte> destination, ReadOnlySpan<byte> id, long offset, long size)
    {
        id.CopyTo(destination);
        BinaryPrimitives.WriteInt64LittleEndian(destination[4..], offset);
        BinaryPrimitives.WriteInt64LittleEndian(destination[12..], size);
    }

    /// <summary>プリセットファイルのバイト列を読み込みます。</summary>
    /// <exception cref="InvalidDataException">形式が正しくない場合。</exception>
    public static VstPresetContent Read(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderSize || !data[..4].SequenceEqual(HeaderId))
        {
            throw new InvalidDataException("VST3 プリセットのヘッダーがありません。");
        }

        var version = BinaryPrimitives.ReadInt32LittleEndian(data[4..]);
        if (version != FormatVersion)
        {
            throw new InvalidDataException($"対応していない形式のバージョンです: {version}");
        }

        var classId = Encoding.ASCII.GetString(data.Slice(8, ClassIdLength));
        var listOffset = BinaryPrimitives.ReadInt64LittleEndian(data[(8 + ClassIdLength)..]);
        if (listOffset < HeaderSize || listOffset + ListHeaderSize > data.Length)
        {
            throw new InvalidDataException($"チャンク一覧の位置が範囲外です: {listOffset}");
        }

        var list = data[(int)listOffset..];
        if (!list[..4].SequenceEqual(ListId))
        {
            throw new InvalidDataException("チャンク一覧がありません。");
        }

        var entryCount = BinaryPrimitives.ReadInt32LittleEndian(list[4..]);
        if (entryCount < 0 || ListHeaderSize + (long)ListEntrySize * entryCount > list.Length)
        {
            throw new InvalidDataException($"チャンク一覧の項目数が正しくありません: {entryCount}");
        }

        byte[]? componentState = null;
        byte[]? controllerState = null;
        for (var i = 0; i < entryCount; i++)
        {
            var entry = list.Slice(ListHeaderSize + ListEntrySize * i, ListEntrySize);
            var offset = BinaryPrimitives.ReadInt64LittleEndian(entry[4..]);
            var size = BinaryPrimitives.ReadInt64LittleEndian(entry[12..]);
            if (offset < HeaderSize || size < 0 || offset + size > listOffset)
            {
                throw new InvalidDataException($"チャンクの範囲が正しくありません: {offset}, {size}");
            }

            var chunk = data.Slice((int)offset, (int)size).ToArray();
            if (entry[..4].SequenceEqual(ComponentStateId))
            {
                componentState = chunk;
            }
            else if (entry[..4].SequenceEqual(ControllerStateId))
            {
                controllerState = chunk;
            }
        }

        return new VstPresetContent(classId, componentState ?? throw new InvalidDataException("Comp チャンクがありません。"), controllerState);
    }
}
