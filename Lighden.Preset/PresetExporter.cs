using System.Reflection;
using Lighden.Core;
using VpBridge;

namespace Lighden.Preset;

/// <summary>
/// プリセットの定義から .vstpreset のバイト列を作成します。
/// </summary>
/// <remarks>
/// <para>
/// プロセッサーの状態 (Comp チャンク) は、チューニングを除くユニットの <see cref="AudioUnit.SaveState"/> の結果を結合したものです。
/// 各ユニットの SaveState は自身と子孫のパラメーターを (値, ID) の組の列として書き込み、
/// 読み込み側の <see cref="AudioUnit.LoadState"/> (モデル全体) はストリームの終わりまでの組を ID で適用するため、結合したものをそのまま読み込めます。
/// 含まれないチューニングのパラメーターは読み込みで変更されず、プリセットを読み込んでも設定済みのチューニングが保たれます。
/// </para>
/// <para>コントローラーの状態 (Cont チャンク) は <see cref="IEditController.GetState"/> で取得します。</para>
/// </remarks>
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
        var componentState = GetComponentStateWithoutTuning(processor.Model);

        // ホストはプロセッサーの状態をコントローラーへ渡してから、コントローラーの状態を取得する
        var controller = new LighdenController();
        ((IEditController)controller).SetComponentState(new MemoryBStream(componentState)).ThrowIfFailed();
        var controllerStream = new MemoryBStream();
        ((IEditController)controller).GetState(controllerStream).ThrowIfFailed();

        return VstPresetFile.Create(ProcessorClassId, componentState, controllerStream.ToArray());
    }

    /// <summary>プリセットに保存するユニット。モデル直下のユニットのうち、チューニング以外のものです。</summary>
    public static IReadOnlyList<AudioUnit> GetSavedUnits(LighdenModel model)
    {
        var units = new List<AudioUnit>();
        foreach (var unit in ((IContainer<int, IAudioUnit>)model).GetAll())
        {
            if (unit is AudioUnit audioUnit && audioUnit.Parent == model && audioUnit != model.Tuning)
            {
                units.Add(audioUnit);
            }
        }

        return units;
    }

    private static byte[] GetComponentStateWithoutTuning(LighdenModel model)
    {
        var stream = new MemoryBStream();
        foreach (var unit in GetSavedUnits(model))
        {
            unit.SaveState(stream);
        }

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
