# Lighden.View.SnapshotTest

## プロジェクト概要

Lighden.View の UI を、ウィンドウを作らずに画像へ描画して検証するテストです。Windows 以外でも実行できます。

- `Rendering/SoftwareRenderer.cs`: Lighden.View.Win の `Renderer` と `shader.hlsl` の描画を CPU で再現する `IDrawingContext`
- `Rendering/HeadlessCanvas.cs`: `LighdenCanvas` と `Renderer.Frame` の振る舞い (入力座標の正規化と差分描画) を再現する `ILighdenCanvas`
- `Rendering/Snapshot.cs`: 基準画像 (`Snapshots/*.png`) との比較
- `LighdenPageFixture.cs`: ページの組み立てと、デザイン上のピクセル座標 (2048 x 1280) での入力

## スナップショットの更新

表示を意図して変更した場合は、環境変数 `LIGHDEN_UPDATE_SNAPSHOTS=1` を設定してテストを実行すると基準画像が書き換わります。
書き換わった画像を目視で確認してからコミットしてください。

`Snapshots/Guide` の画像は、使い方ガイド (`GUIDE.md`, `GUIDE-ja.md`) から参照されています (`GuideSnapshotTest.cs`)。
画面の構成が変わった場合は、撮影範囲や撮影する状態がガイドの説明と合っているかも確認してください。

`Snapshots/Presets` の画像は、同梱プリセット (Lighden.Preset) の音色の形を確認するためのものです (`PresetSnapshotTest.cs`)。
プリセットの定義を変更した場合は、この画像も更新してください。

テストが失敗すると、実際の画像と差分画像が `TestResults/Snapshots` に書き出されます。

## 描画処理の追従

Lighden.View.Win の `Renderer` や `shader.hlsl` の描画内容を変更した場合は、`SoftwareRenderer` も同じ結果になるように変更してください。
基準画像は `SoftwareRenderer` の出力であり、実機 (GPU) の描画結果とピクセル単位で一致するわけではありません。
