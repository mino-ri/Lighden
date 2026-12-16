using System.Reflection;
using VpBridge;

namespace Lighden.Preset;

/// <summary>
/// プリセットの定義から、ホストと同じ手順で .vstpreset のバイト列を作成します。
/// プロセッサーの状態は <see cref="IComponent.GetState"/>、コントローラーの状態は <see cref="IEditController.GetState"/> で取得します。
/// </summary>
internal static class PresetExporter
{
    private static readonly Lazy<string> RepositoryDirectory = new(() =>
        typeof(PresetExporter).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(attribute => attribute.Key == "RepositoryDirectory").Value!);

    /// <summary>リポジトリ内の、プリセットの出力先。</summary>
    public static string DefaultOutputDirectory => Path.Combine(RepositoryDirectory.Value, "Presets");

    public static Guid ProcessorClassId => LighdenProcessor.ClassInfo.ClassId;

    public static byte[] Export(LighdenPreset preset)
    {
        var processor = new LighdenProcessor();
        preset.Configure(processor.Model);
        var componentState = GetComponentState(processor);

        // ホストはプロセッサーの状態をコントローラーへ渡してから、コントローラーの状態を取得する
        var controller = new LighdenController();
        ((IEditController)controller).SetComponentState(new MemoryBStream(componentState)).ThrowIfFailed();
        var controllerStream = new MemoryBStream();
        ((IEditController)controller).GetState(controllerStream).ThrowIfFailed();

        return VstPresetFile.Create(ProcessorClassId, componentState, controllerStream.ToArray());
    }

    private static byte[] GetComponentState(IComponent component)
    {
        var stream = new MemoryBStream();
        component.GetState(stream).ThrowIfFailed();
        return stream.ToArray();
    }

    /// <summary>すべてのプリセットを書き出します。</summary>
    /// <returns>書き出したファイルのパス。</returns>
    public static IReadOnlyList<string> ExportAll(string outputDirectory)
    {
        var paths = new List<string>();
        foreach (var preset in LighdenPresets.All)
        {
            var path = Path.Combine(outputDirectory, preset.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, Export(preset));
            paths.Add(path);
        }

        return paths;
    }
}
