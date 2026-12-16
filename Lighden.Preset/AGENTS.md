# Lighden.Preset

## プロジェクト概要

同梱プリセット (リポジトリの `Presets/*/*.vstpreset`) を書き出すコンソールアプリです。ホストなしで動きます。

- `LighdenPresets.cs`: プリセットの定義 (パラメーター値)
- `PresetEditor.cs`: UI と同じ単位・計算 (テンプレート、エンベロープの時間など) でパラメーターを設定する補助メソッド
- `PresetExporter.cs`: `LighdenProcessor` の `IComponent.GetState` と `LighdenController` の `IEditController.GetState` を呼び出して状態を取得し、.vstpreset にまとめる
- `VstPresetFile.cs`: VST3 SDK のプリセットファイル形式 (ヘッダー、Comp / Cont チャンク、チャンク一覧) の読み書き
- `MemoryBStream.cs`: ホストのストリームの代わりにメモリー上のバイト列を渡す `IBStream`

## プリセットの更新

定義を変更したら、次のコマンドで `Presets` を書き出し直してください。

```
dotnet run --project Lighden.Preset
```

`Lighden.Test/Preset/PresetExporterTest.cs` が、リポジトリのファイルと定義の一致、および Lighden の状態の読み込み処理で読み戻した値と定義の一致を確認します。
音色の形の画像は `Lighden.View.SnapshotTest/PresetSnapshotTest.cs` で撮影し、`Lighden.View.SnapshotTest/Snapshots/Presets` に置きます。
パラメーターの構成 (ILighdenModel) を変更した場合も、プリセットの書き出しと基準画像の更新が必要です。
