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
/// 各ユニットの SaveState は、組の数 (int32) のヘッダーに続けて自身と子孫のパラメーターを (値, ID) の組の列として書き込みます。
/// 読み込み側の <see cref="AudioUnit.LoadState"/> (モデル全体) はヘッダーの数だけ組を読んで ID で適用するため、
/// 各ユニットの結果からヘッダーを除いて組の列を結合し、全体の組の数を 1 つのヘッダーとして先頭に書き込みます。
/// 含まれないチューニングのパラメーターは読み込みで変更されず、プリセットを読み込んでも設定済みのチューニングが保たれます。
/// </para>
/// <para>
/// コントローラーの状態 (Cont チャンク) は <see cref="IEditController.GetState"/> で取得します。
/// 内容はオシレーター A と B のテンプレートの種類と共通パラメーターです。
/// </para>
/// </remarks>
internal static class PresetExporter
{
    private static readonly Lazy<string> RepositoryDirectory = new(() =>
        typeof(PresetExporter).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .First(attribute => attribute.Key == "RepositoryDirectory").Value!);

    /// <summary>リポジトリ内の、プリセットの出力先。</summary>
    public static string DefaultOutputDirectory => Path.Combine(RepositoryDirectory.Value, "Pub", "Lighden", "app", "Lighden");

    public static Guid ProcessorClassId => LighdenProcessor.ClassInfo.ClassId;

    public static byte[] Export(LighdenPreset preset)
    {
        var processor = new LighdenProcessor();
        var controller = new LighdenController();
        // テンプレートの設定はコントローラーだけが持つため、partial と同時にコントローラーへ設定する
        preset.Apply(processor.Model, controller.TemplateSettingsA, controller.TemplateSettingsB);
        var componentState = GetComponentStateWithoutTuning(processor.Model);

        // ホストはプロセッサーの状態をコントローラーへ渡してから、コントローラーの状態を取得する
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

    /// <summary><see cref="AudioUnit.SaveState"/> が先頭に書き込む、組の数のヘッダーの大きさ。</summary>
    public const int StateHeaderSize = sizeof(int);

    /// <summary><see cref="AudioUnit.SaveState"/> が書き込む、(値: double, ID: uint32) の組 1 つの大きさ。</summary>
    public const int StateEntrySize = sizeof(double) + sizeof(uint);

    private static byte[] GetComponentStateWithoutTuning(LighdenModel model)
    {
        var entries = new MemoryStream();
        var entryCount = 0;
        foreach (var unit in GetSavedUnits(model))
        {
            var stream = new MemoryBStream();
            unit.SaveState(stream);
            var state = stream.ToArray();
            var count = BitConverter.ToInt32(state);
            if (state.Length != StateHeaderSize + count * StateEntrySize)
            {
                throw new InvalidDataException($"ユニット {unit.UnitInfo.Name} の状態の大きさが、想定する形式と一致しません: {state.Length} バイト, {count} 組");
            }

            entries.Write(state.AsSpan(StateHeaderSize));
            entryCount += count;
        }

        var result = new byte[StateHeaderSize + entries.Length];
        BitConverter.TryWriteBytes(result, entryCount);
        entries.ToArray().CopyTo(result, StateHeaderSize);
        return result;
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
