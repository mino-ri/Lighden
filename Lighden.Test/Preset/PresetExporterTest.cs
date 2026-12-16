using Lighden.Core;
using Lighden.Preset;
using VpBridge;

namespace Lighden.Test.Preset;

public static class PresetExporterTest
{
    public static TheoryData<string> PresetNames => [.. LighdenPresets.All.Select(preset => preset.ToString())];

    private static LighdenPreset FindPreset(string name) => LighdenPresets.All.Single(preset => preset.ToString() == name);

    private static VstPresetContent ReadRepositoryFile(LighdenPreset preset)
    {
        var path = Path.Combine(PresetExporter.DefaultOutputDirectory, preset.RelativePath);
        return VstPresetFile.Read(File.ReadAllBytes(path));
    }

    private static LighdenModel CreateExpectedModel(LighdenPreset preset)
    {
        var model = new LighdenModel();
        preset.Configure(model);
        return model;
    }

    private static void AssertSameParameters(LighdenModel expected, LighdenModel actual)
    {
        var expectedParameters = ((IContainer<uint, IAudioParameter>)expected).GetAll().ToArray();
        var actualParameters = ((IContainer<uint, IAudioParameter>)actual).GetAll().ToArray();
        Assert.Equal(expectedParameters.Length, actualParameters.Length);
        for (var i = 0; i < expectedParameters.Length; i++)
        {
            Assert.Equal(expectedParameters[i].ParameterInfo.Id, actualParameters[i].ParameterInfo.Id);
            Assert.True(
                expectedParameters[i].NormalizedValue == actualParameters[i].NormalizedValue,
                $"{expectedParameters[i].ParameterInfo.Title} (ID {expectedParameters[i].ParameterInfo.Id}): expected {expectedParameters[i].NormalizedValue}, actual {actualParameters[i].NormalizedValue}");
        }
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void Export_リポジトリのプリセットファイルが定義から書き出した内容と一致する(string name)
    {
        var preset = FindPreset(name);
        var path = Path.Combine(PresetExporter.DefaultOutputDirectory, preset.RelativePath);

        Assert.Equal(PresetExporter.Export(preset), File.ReadAllBytes(path));
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void Export_書き出したプリセットのクラスIDがLighdenのプロセッサーと一致する(string name)
    {
        var content = ReadRepositoryFile(FindPreset(name));

        Assert.Equal(LighdenProcessor.ClassInfo.ClassId.ToString("N").ToUpperInvariant(), content.ClassId);
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void Export_プロセッサーの状態の読み込みで読み戻すと定義と同じ値になる(string name)
    {
        var preset = FindPreset(name);
        var content = ReadRepositoryFile(preset);
        var processor = new LighdenProcessor();

        ((IComponent)processor).SetState(new MemoryBStream(content.ComponentState)).ThrowIfFailed();

        AssertSameParameters(CreateExpectedModel(preset), processor.Model);
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void Export_コントローラーの状態の読み込みで読み戻すと定義と同じ値になる(string name)
    {
        var preset = FindPreset(name);
        var content = ReadRepositoryFile(preset);
        var controller = new LighdenController();

        ((IEditController)controller).SetComponentState(new MemoryBStream(content.ComponentState)).ThrowIfFailed();
        Assert.NotNull(content.ControllerState);
        ((IEditController)controller).SetState(new MemoryBStream(content.ControllerState)).ThrowIfFailed();

        AssertSameParameters(CreateExpectedModel(preset), controller.Model);
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void Export_プリセットは既定値と異なる値を持つ(string name)
    {
        var preset = FindPreset(name);
        var defaultParameters = ((IContainer<uint, IAudioParameter>)new LighdenModel()).GetAll().ToArray();
        var presetParameters = ((IContainer<uint, IAudioParameter>)CreateExpectedModel(preset)).GetAll().ToArray();

        Assert.Contains(Enumerable.Range(0, defaultParameters.Length), i => defaultParameters[i].NormalizedValue != presetParameters[i].NormalizedValue);
    }

    [Fact]
    public static void All_プリセットの名前とファイルのパスが重複しない()
    {
        Assert.Equal(LighdenPresets.All.Count, LighdenPresets.All.Select(preset => preset.RelativePath).Distinct().Count());
    }

    [Fact]
    public static void All_リポジトリのPresetsに定義にないプリセットファイルが残っていない()
    {
        var expected = LighdenPresets.All.Select(preset => preset.RelativePath.Replace('\\', '/')).Order();
        var actual = Directory.EnumerateFiles(PresetExporter.DefaultOutputDirectory, "*.vstpreset", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(PresetExporter.DefaultOutputDirectory, path).Replace('\\', '/'))
            .Order();

        Assert.Equal(expected, actual);
    }
}
