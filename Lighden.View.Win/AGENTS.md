# Lighden.View.Win

## プロジェクト概要

VST3 プラグインの Windows 用表示基盤を実装します。
全プラットフォームで共通の実装はここではなく Lighden.View に実装してください。

## シェーダー実装

[shader.hlsl](./shader.hlsl) を実装したら [hlslcompile.json](./hlslcompile.json) に必要な情報を追加し、このディレクトリ上で `dotnet indxgen` を実行してください。
[ShaderSource.g.cs](./ShaderSource.g.cs) が更新され、C# からシェーダーにアクセス可能になります。
