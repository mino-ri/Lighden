using Lighden.View;

namespace Lighden.Test.View;

public static class TemplateSettingsTest
{
    private static TemplateSettings CreateCustomSettings()
    {
        var settings = new TemplateSettings { SelectedKind = PartialTemplateKind.Fm };
        settings.Ratio1.NormalizedValue = 0.2;
        settings.Ratio2.NormalizedValue = 0.4;
        settings.Balance.NormalizedValue = 0.6;
        settings.Color.NormalizedValue = 0.8;
        return settings;
    }

    private static byte[] Save(TemplateSettings settings)
    {
        var state = new byte[TemplateSettings.StateSize];
        settings.SaveState(state);
        return state;
    }

    private static void AssertSameSettings(TemplateSettings expected, TemplateSettings actual)
    {
        Assert.Equal(expected.SelectedKind, actual.SelectedKind);
        Assert.Equal(expected.Ratio1.NormalizedValue, actual.Ratio1.NormalizedValue);
        Assert.Equal(expected.Ratio2.NormalizedValue, actual.Ratio2.NormalizedValue);
        Assert.Equal(expected.Balance.NormalizedValue, actual.Balance.NormalizedValue);
        Assert.Equal(expected.Color.NormalizedValue, actual.Color.NormalizedValue);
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

    [Fact]
    public static void TryLoadState_大きさが足りない場合は変更せずにfalseを返す()
    {
        var actual = new TemplateSettings();

        Assert.False(actual.TryLoadState(Save(CreateCustomSettings()).AsSpan(..^1)));

        AssertSameSettings(new TemplateSettings(), actual);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(6)]
    public static void TryLoadState_未定義の種類の場合は変更せずにfalseを返す(int kind)
    {
        var state = Save(CreateCustomSettings());
        BitConverter.TryWriteBytes(state, kind);
        var actual = new TemplateSettings();

        Assert.False(actual.TryLoadState(state));

        AssertSameSettings(new TemplateSettings(), actual);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public static void TryLoadState_範囲外の値の場合は変更せずにfalseを返す(double normalizedValue)
    {
        var state = Save(CreateCustomSettings());
        // Color (最後のパラメーター) だけを不正にして、それより前の値も適用されないことを確かめる
        BitConverter.TryWriteBytes(state.AsSpan(TemplateSettings.StateSize - sizeof(double)), normalizedValue);
        var actual = new TemplateSettings();

        Assert.False(actual.TryLoadState(state));

        AssertSameSettings(new TemplateSettings(), actual);
    }

    [Fact]
    public static void Reset_未選択と既定値に戻す()
    {
        var settings = CreateCustomSettings();

        settings.Reset();

        AssertSameSettings(new TemplateSettings(), settings);
    }
}
