using System.Buffers.Binary;
using Lighden.View;

namespace Lighden.Test.View;

public static class TemplateSettingsTest
{
    private static TemplateSettings CreateCustomSettings()
    {
        var settings = new TemplateSettings { SelectedKind = PartialTemplateKind.Fm };
        settings.Ratio1.Value = 3.0;
        settings.Ratio2.Value = 7.0;
        settings.Balance.Value = 0.25;
        settings.Color.Value = -0.5;
        return settings;
    }

    private static byte[] Save(TemplateSettings settings)
    {
        var state = new byte[TemplateSettings.StateSize];
        settings.SaveState(state);
        return state;
    }

    /// <summary>(ID, 値) の組の列を、保存データの形式で書き込みます。</summary>
    private static byte[] CreateState(params ReadOnlySpan<(int Id, double Value)> entries)
    {
        var state = new byte[entries.Length * TemplateSettings.StateEntrySize];
        for (var i = 0; i < entries.Length; i++)
        {
            var entry = state.AsSpan(i * TemplateSettings.StateEntrySize);
            BinaryPrimitives.WriteUInt32LittleEndian(entry, (uint)entries[i].Id);
            BinaryPrimitives.WriteDoubleLittleEndian(entry[sizeof(uint)..], entries[i].Value);
        }

        return state;
    }

    private static void AssertSameSettings(TemplateSettings expected, TemplateSettings actual)
    {
        Assert.Equal(expected.SelectedKind, actual.SelectedKind);
        Assert.Equal(expected.Ratio1.Value, actual.Ratio1.Value);
        Assert.Equal(expected.Ratio2.Value, actual.Ratio2.Value);
        Assert.Equal(expected.Balance.Value, actual.Balance.Value);
        Assert.Equal(expected.Color.Value, actual.Color.Value);
    }

    [Fact]
    public static void TryLoadState_SaveStateで書き込んだ種類とパラメーターを読み戻す()
    {
        var expected = CreateCustomSettings();
        var actual = new TemplateSettings();

        Assert.True(actual.TryLoadState(Save(expected)));

        AssertSameSettings(expected, actual);
    }

    [Fact]
    public static void TryLoadState_未選択の状態を読み戻す()
    {
        var expected = CreateCustomSettings();
        expected.SelectedKind = null;
        var actual = CreateCustomSettings();

        Assert.True(actual.TryLoadState(Save(expected)));

        Assert.Null(actual.SelectedKind);
    }

    /// <summary>このバージョンで保存した状態を、以降のバージョンでも読み込めることを確かめるため、形式を直接書いて読み込む。</summary>
    [Fact]
    public static void TryLoadState_IDと値の組の列を読み込む()
    {
        var actual = new TemplateSettings();

        Assert.True(actual.TryLoadState(CreateState((1, 4.0), (2, 3.0), (3, 7.0), (4, 0.25), (5, -0.5))));

        AssertSameSettings(CreateCustomSettings(), actual);
    }

    [Fact]
    public static void SaveState_IDと値の組の列を書き込む()
    {
        Assert.Equal(CreateState((1, 4.0), (2, 3.0), (3, 7.0), (4, 0.25), (5, -0.5)), Save(CreateCustomSettings()));
    }

    [Fact]
    public static void TryLoadState_組の順序によらず読み込む()
    {
        var actual = new TemplateSettings();

        Assert.True(actual.TryLoadState(CreateState((5, -0.5), (4, 0.25), (3, 7.0), (2, 3.0), (1, 4.0))));

        AssertSameSettings(CreateCustomSettings(), actual);
    }

    [Fact]
    public static void TryLoadState_未知のIDの組を無視する()
    {
        var actual = new TemplateSettings();

        Assert.True(actual.TryLoadState(CreateState((1, 4.0), (100, double.NaN), (2, 3.0), (3, 7.0), (4, 0.25), (5, -0.5))));

        AssertSameSettings(CreateCustomSettings(), actual);
    }

    [Fact]
    public static void TryLoadState_含まれない項目は既定値にする()
    {
        var actual = CreateCustomSettings();

        Assert.True(actual.TryLoadState(CreateState((3, 7.0))));

        var expected = new TemplateSettings();
        expected.Ratio2.Value = 7.0;
        AssertSameSettings(expected, actual);
    }

    [Fact]
    public static void TryLoadState_範囲外の値は範囲内に丸める()
    {
        var actual = new TemplateSettings();

        Assert.True(actual.TryLoadState(CreateState((2, 32.0), (4, -2.0))));

        Assert.Equal(16.0, actual.Ratio1.Value);
        Assert.Equal(-1.0, actual.Balance.Value);
    }

    [Fact]
    public static void TryLoadState_組の大きさの倍数でない場合は変更せずにfalseを返す()
    {
        var actual = CreateCustomSettings();

        Assert.False(actual.TryLoadState(Save(new TemplateSettings()).AsSpan(..^1)));

        AssertSameSettings(CreateCustomSettings(), actual);
    }

    [Theory]
    [InlineData(-2.0)]
    [InlineData(6.0)]
    [InlineData(1.5)]
    [InlineData(double.NaN)]
    [InlineData(1e300)]
    public static void TryLoadState_未定義の種類の場合は変更せずにfalseを返す(double kind)
    {
        var actual = CreateCustomSettings();

        Assert.False(actual.TryLoadState(CreateState((2, 5.0), (1, kind))));

        AssertSameSettings(CreateCustomSettings(), actual);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public static void TryLoadState_有限でない値の場合は変更せずにfalseを返す(double value)
    {
        var actual = CreateCustomSettings();

        // 不正な値より前の組も適用されないことを確かめる
        Assert.False(actual.TryLoadState(CreateState((1, 0.0), (5, value))));

        AssertSameSettings(CreateCustomSettings(), actual);
    }

    [Fact]
    public static void Reset_未選択と既定値に戻す()
    {
        var settings = CreateCustomSettings();

        settings.Reset();

        AssertSameSettings(new TemplateSettings(), settings);
    }

    [Fact]
    public static void NormalizedValue_設定した正規化された値に対応する値になる()
    {
        var settings = new TemplateSettings();

        settings.Ratio2.NormalizedValue = 0.2;

        Assert.Equal(4.0, settings.Ratio2.Value, 1e-12);
        Assert.Equal(0.2, settings.Ratio2.NormalizedValue, 1e-12);
    }
}
