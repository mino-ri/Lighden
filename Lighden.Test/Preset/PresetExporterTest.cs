using Lighden.Core;
using Lighden.Preset;
using Lighden.View;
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
        preset.Apply(model, new TemplateSettings(), new TemplateSettings());
        return model;
    }

    private static (TemplateSettings A, TemplateSettings B) CreateExpectedTemplateSettings(LighdenPreset preset)
    {
        var templateSettings = (A: new TemplateSettings(), B: new TemplateSettings());
        preset.Apply(new LighdenModel(), templateSettings.A, templateSettings.B);
        return templateSettings;
    }

    private static void AssertSameTemplateSettings(TemplateSettings expected, TemplateSettings actual)
    {
        Assert.Equal(expected.SelectedKind, actual.SelectedKind);
        Assert.Equal(expected.Ratio1.NormalizedValue, actual.Ratio1.NormalizedValue);
        Assert.Equal(expected.Ratio2.NormalizedValue, actual.Ratio2.NormalizedValue);
        Assert.Equal(expected.Balance.NormalizedValue, actual.Balance.NormalizedValue);
        Assert.Equal(expected.Color.NormalizedValue, actual.Color.NormalizedValue);
    }

    private static IAudioParameter[] GetParameters(AudioUnit unit) => ((IContainer<uint, IAudioParameter>)unit).GetAll().ToArray();

    private static HashSet<uint> GetTuningParameterIds(LighdenModel model) => [.. GetParameters(model.Tuning).Select(parameter => parameter.ParameterInfo.Id)];

    /// <summary>読み込みで変わらないことを確かめるため、チューニングのパラメーターを全て既定値と異なる値にします。</summary>
    private static void SetCustomTuning(LighdenModel model)
    {
        foreach (var parameter in GetParameters(model.Tuning))
        {
            parameter.NormalizedValue = 0.75;
        }
    }

    private static void AssertCustomTuning(LighdenModel model)
    {
        Assert.All(GetParameters(model.Tuning), parameter => Assert.Equal(0.75, parameter.NormalizedValue));
    }

    /// <summary>チューニング以外の全パラメーターの値が一致することを確認します。</summary>
    private static void AssertSameParametersExceptTuning(LighdenModel expected, LighdenModel actual)
    {
        var tuningIds = GetTuningParameterIds(expected);
        var expectedParameters = GetParameters(expected).Where(parameter => !tuningIds.Contains(parameter.ParameterInfo.Id)).ToArray();
        var actualParameters = GetParameters(actual).Where(parameter => !tuningIds.Contains(parameter.ParameterInfo.Id)).ToArray();
        Assert.Equal(expectedParameters.Length, actualParameters.Length);
        for (var i = 0; i < expectedParameters.Length; i++)
        {
            Assert.Equal(expectedParameters[i].ParameterInfo.Id, actualParameters[i].ParameterInfo.Id);
            Assert.True(
                expectedParameters[i].NormalizedValue == actualParameters[i].NormalizedValue,
                $"{expectedParameters[i].ParameterInfo.Title} (ID {expectedParameters[i].ParameterInfo.Id}): expected {expectedParameters[i].NormalizedValue}, actual {actualParameters[i].NormalizedValue}");
        }
    }

    /// <summary>Comp チャンク (組の数のヘッダーと、(値: double, ID: uint32) の組の列) から、ID を取り出します。</summary>
    private static uint[] ReadStateParameterIds(byte[] componentState)
    {
        var count = BitConverter.ToInt32(componentState);
        Assert.Equal(PresetExporter.StateHeaderSize + count * PresetExporter.StateEntrySize, componentState.Length);
        return [.. Enumerable.Range(0, count)
            .Select(i => BitConverter.ToUInt32(componentState, PresetExporter.StateHeaderSize + i * PresetExporter.StateEntrySize + sizeof(double)))];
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
    public static void Export_プロセッサーの状態の読み込みで読み戻すとチューニング以外が定義と同じ値になりチューニングは変わらない(string name)
    {
        var preset = FindPreset(name);
        var content = ReadRepositoryFile(preset);
        var processor = new LighdenProcessor();
        SetCustomTuning(processor.Model);

        ((IComponent)processor).SetState(new MemoryBStream(content.ComponentState)).ThrowIfFailed();

        AssertSameParametersExceptTuning(CreateExpectedModel(preset), processor.Model);
        AssertCustomTuning(processor.Model);
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void Export_コントローラーの状態の読み込みで読み戻すとチューニング以外が定義と同じ値になりチューニングは変わらない(string name)
    {
        var preset = FindPreset(name);
        var content = ReadRepositoryFile(preset);
        var controller = new LighdenController();
        SetCustomTuning(controller.Model);

        ((IEditController)controller).SetComponentState(new MemoryBStream(content.ComponentState)).ThrowIfFailed();
        Assert.NotNull(content.ControllerState);
        ((IEditController)controller).SetState(new MemoryBStream(content.ControllerState)).ThrowIfFailed();

        AssertSameParametersExceptTuning(CreateExpectedModel(preset), controller.Model);
        AssertCustomTuning(controller.Model);
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void Export_コントローラーの状態の読み込みでテンプレートの設定が定義と同じになる(string name)
    {
        var preset = FindPreset(name);
        var content = ReadRepositoryFile(preset);
        var controller = new LighdenController();

        Assert.NotNull(content.ControllerState);
        ((IEditController)controller).SetState(new MemoryBStream(content.ControllerState)).ThrowIfFailed();

        var expected = CreateExpectedTemplateSettings(preset);
        AssertSameTemplateSettings(expected.A, controller.TemplateSettingsA);
        AssertSameTemplateSettings(expected.B, controller.TemplateSettingsB);
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void Export_テンプレートを選択したオシレーターのpartialは選択中のテンプレートから計算した値と一致する(string name)
    {
        var preset = FindPreset(name);
        var model = new LighdenModel();
        var templateSettings = (A: new TemplateSettings(), B: new TemplateSettings());
        preset.Apply(model, templateSettings.A, templateSettings.B);

        // 読み込んだ後にノブを操作しても、操作したパラメーター以外による partial の変化が起きないことを確かめる
        foreach (var (settings, spectrum) in new[] { (templateSettings.A, model.OscillatorSpectrumA), (templateSettings.B, model.OscillatorSpectrumB) })
        {
            if (settings.SelectedKind is not { } kind) continue;

            var levels = new double[spectrum.AllLevelParameters.Length];
            PartialTemplateCalculator.Calculate(kind, settings.Ratio1Value, settings.Ratio2Value, settings.Balance.Value, settings.Color.Value, levels);
            for (var i = 0; i < levels.Length; i++)
            {
                var parameter = spectrum.AllLevelParameters[i];
                Assert.Equal(parameter.NormalizedToPlain(levels[i]), parameter.PlainValue);
            }
        }
    }

    [Theory]
    [MemberData(nameof(PresetNames))]
    public static void Export_Compチャンクはチューニング以外の全パラメーターを1回ずつ含む(string name)
    {
        var content = ReadRepositoryFile(FindPreset(name));
        var model = new LighdenModel();
        var tuningIds = GetTuningParameterIds(model);
        var expectedIds = GetParameters(model).Select(parameter => parameter.ParameterInfo.Id).Where(id => !tuningIds.Contains(id)).Order();

        Assert.Equal(expectedIds, ReadStateParameterIds(content.ComponentState).Order());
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
