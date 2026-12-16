using System.Buffers.Binary;
using System.Text;
using Lighden.Preset;

namespace Lighden.Test.Preset;

public static class VstPresetFileTest
{
    private static readonly Guid ClassId = new("8acf435f-a782-4dbe-a1cd-935141192642");

    [Fact]
    public static void ToClassIdString_GUIDの正準表記から区切りを除いた大文字の16進数になる()
    {
        Assert.Equal("8ACF435FA7824DBEA1CD935141192642", VstPresetFile.ToClassIdString(ClassId));
    }

    [Fact]
    public static void Create_ヘッダーとチャンクとチャンク一覧をSDKの形式で書き込む()
    {
        byte[] componentState = [1, 2, 3];
        byte[] controllerState = [4, 5];

        var data = VstPresetFile.Create(ClassId, componentState, controllerState);

        Assert.Equal("VST3"u8.ToArray(), data[..4]);
        Assert.Equal(1, BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(4)));
        Assert.Equal("8ACF435FA7824DBEA1CD935141192642", Encoding.ASCII.GetString(data, 8, 32));
        var listOffset = BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(40));
        Assert.Equal(48 + 3 + 2, listOffset);
        Assert.Equal(componentState, data[48..51]);
        Assert.Equal(controllerState, data[51..53]);

        var list = data.AsSpan((int)listOffset);
        Assert.Equal("List"u8.ToArray(), list[..4].ToArray());
        Assert.Equal(2, BinaryPrimitives.ReadInt32LittleEndian(list[4..]));
        Assert.Equal("Comp"u8.ToArray(), list.Slice(8, 4).ToArray());
        Assert.Equal(48, BinaryPrimitives.ReadInt64LittleEndian(list[12..]));
        Assert.Equal(3, BinaryPrimitives.ReadInt64LittleEndian(list[20..]));
        Assert.Equal("Cont"u8.ToArray(), list.Slice(28, 4).ToArray());
        Assert.Equal(51, BinaryPrimitives.ReadInt64LittleEndian(list[32..]));
        Assert.Equal(2, BinaryPrimitives.ReadInt64LittleEndian(list[40..]));
        Assert.Equal(48, list.Length);
    }

    [Fact]
    public static void Create_コントローラーの状態がnullならContチャンクを書き込まない()
    {
        var data = VstPresetFile.Create(ClassId, [1, 2, 3], null);

        var content = VstPresetFile.Read(data);

        Assert.Equal([1, 2, 3], content.ComponentState);
        Assert.Null(content.ControllerState);
        Assert.Equal(48 + 3 + 8 + 20, data.Length);
    }

    [Fact]
    public static void Read_Createで書き込んだ内容を読み込める()
    {
        byte[] componentState = [10, 20, 30, 40];

        var content = VstPresetFile.Read(VstPresetFile.Create(ClassId, componentState, []));

        Assert.Equal("8ACF435FA7824DBEA1CD935141192642", content.ClassId);
        Assert.Equal(componentState, content.ComponentState);
        Assert.NotNull(content.ControllerState);
        Assert.Empty(content.ControllerState);
    }

    [Fact]
    public static void Read_ヘッダーがなければ例外を投げる()
    {
        var data = VstPresetFile.Create(ClassId, [1], null);
        data[0] = (byte)'X';

        Assert.Throws<InvalidDataException>(() => VstPresetFile.Read(data));
    }

    [Fact]
    public static void Read_チャンクの範囲がチャンク一覧に重なれば例外を投げる()
    {
        var data = VstPresetFile.Create(ClassId, [1, 2, 3], null);
        var listOffset = (int)BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(40));
        BinaryPrimitives.WriteInt64LittleEndian(data.AsSpan(listOffset + 20), 100);

        Assert.Throws<InvalidDataException>(() => VstPresetFile.Read(data));
    }
}
