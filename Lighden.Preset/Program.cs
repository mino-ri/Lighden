using Lighden.Preset;

// 使い方: dotnet run --project Lighden.Preset [出力先のディレクトリ]
// 出力先を省略すると、リポジトリの Presets に書き出す
var outputDirectory = args.Length > 0 ? args[0] : PresetExporter.DefaultOutputDirectory;
foreach (var path in PresetExporter.ExportAll(outputDirectory))
{
    Console.WriteLine(Path.GetRelativePath(outputDirectory, path));
}
