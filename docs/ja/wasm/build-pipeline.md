---
title: ビルド
description: "WASM の Build & Test と Build & Upload、初回ビルドの導入内容、エラーの読み方、Debug と Release を解説します。"
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "6bd203f7a9c0"
---

CCK のコントロールパネルで Build & Test と Build & Upload のどちらを選んでも、ワールド、プロップ、アバターをビルドするたびにスクリプトがコンパイルされます。このページでは、ビルド時のスクリプトの処理、初回ビルドでインストールされるもの、ビルドに失敗したときのエラーの読み方、CCK Wasm Project Descriptor の設定を説明します。

## ビルド時の処理 [#what-happens-when-you-build]

CCK はコンテンツの複製を使って処理を進めるため、シーン内のスクリプトや設定はそのまま残ります。

1. アクティブ、非アクティブを問わず、コンテンツ内のすべてのスクリプトコンポーネントと、プロジェクトディスクリプターの Included Scripts に指定されたスクリプトを収集します。
2. 各スクリプトの Inspector の値を保存し（[シリアライズ](serialization.md)を参照）、スクリプトを呼び出す UnityEvent の参照先を付け替えます（[UnityEvent からのスクリプトの呼び出し](unity-events-rewiring.md)を参照）。
3. ビルドツールが未インストールの場合やバージョンが古い場合はインストールします。
4. 収集したすべてのスクリプトファイルをまとめて 1 つのモジュールにコンパイルします。進行状況バーには「Compiling Wasm」と「Compiling Scripts」が表示されます。
5. 生成したモジュールを `Assets/WasmModule.wasm` としてインポートし（「Importing Compiled Wasm Module」）、コンテンツに同梱します。

スクリプトがないコンテンツではコンパイルを省略します。ビルドに成功すると、Build & Test では ChilloutVR が起動してコンテンツをローカルで読み込み、Build & Upload ではアップロードに進みます。

## 初回ビルド [#the-first-build]

そのコンピューターで初めてビルドするときに、次の 3 つのツールが CVRBuildTools フォルダーにダウンロードされます。以降のビルドでも同じツールを使います。

| フォルダー | 内容 | ダウンロード元 |
| --- | --- | --- |
| `local-dotnet` | .NET SDK 10.0.100-preview.5.25277.114（コンパイラー） | `dot.net` |
| `wasi-sdk` | WASI SDK 25.0（WebAssembly のツールチェーン） | `github.com` |
| `CCKWasmModule` | CCK WASM モジュール 0.0.86（スクリプトのコンパイル時に参照する Unity と CVR の API） | `files.chilloutvr.net` |

保存先は Windows では `%LOCALAPPDATA%\ChilloutVR\CVRBuildTools`、Linux では `~/.local/share/ChilloutVR/CVRBuildTools` です。ダウンロード中は進行状況バーに「Installing .NET SDK」、「Installing WASI SDK」、「Installing CCK Wasm Module」が表示されます。最初のコンパイルでは、WebAssembly コンパイラーを `dotnet-experimental` フィード（Microsoft の `pkgs.dev.azure.com`）から、ほかのコンパイラーパッケージを `nuget.org` からダウンロードします。このため、初回ビルドには数分かかり、両方のホストに接続できるインターネット環境が必要です。CCK の更新で使用するツールのバージョンが新しくなると、次回のビルド時に再度ダウンロードします。CCK がツールをインストールするのは Windows と Linux のエディターだけです。

インストールに失敗すると、Console に `Failed to install .NET SDK 10.0.100-preview.5.25277.114`、`Failed to install WASI SDK 25.0`、または `Failed to install latest CCK Wasm Module` が原因とともに表示されます。エディターから上記のホストに接続できることを確認し、CVRBuildTools 内の正常にインストールできなかったフォルダーを削除して、もう一度ビルドします。最初のコンパイルでパッケージの復元に失敗する場合は、エディターから `pkgs.dev.azure.com` と `nuget.org` にも接続できるか確認します。

## ビルドエラーの表示場所 [#where-build-errors-appear]

コンパイルエラーは Unity の Console に、問題ごとに赤い行で次のように表示されます。

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code 1.
```

`: error` より前の部分にはファイル名と行番号、列番号があり、その後にエラー ID とメッセージが続きます。ビルドは `WasmCompilationException` で停止し、コンパイラーの出力が再掲されます。「Script Compilation Failed」というダイアログには「Check logs for more info」としか表示されないため、Console を上にスクロールして赤い行を確認します。黄色の警告行ではビルドは停止しません。

Unity でもスクリプトをコンパイルしますが、こちらでは Unity の API 全体を参照できます。WASM のコンパイルではより小規模な CCK WASM モジュールを参照するため、Unity でコンパイルできるコードでも失敗することがあります。特に多いのは、サンドボックスに存在しない型やメンバーを使った場合の `CS0103` や `CS0246` です。`Door.WasmBehaviour.g.cs` などビルド時に生成されたファイルを指すエラーは、スクリプト内の宣言が原因です。例えば、`public readonly` フィールド（`CS0192`）や基底クラスの `private` イベントメソッド（`CS0122`）が該当します。[コンパイルエラーとデバッグ](errors-and-debugging.md)ではよくあるエラー ID を解説しています。[スクリプトバリデーター](validator.mdx)でも Unity でビルドせずに同じエラーを確認できます。

コンパイルに成功してもモジュールをインポートできなければ、`FileNotFoundException: Compiled wasm module Assets/WasmModule.wasm was not found or failed to import.` でビルドが停止します。

## Debug と Release のビルド [#debug-and-release-builds]

| ビルド | 使用条件 | 特徴 |
| --- | --- | --- |
| Release | Build & Test と Build & Upload（Enable Debugging が有効な場合を除く） | モジュールのサイズが小さく、実行も高速です。例外の出力にスタックトレースは含まれません。 |
| Debug | プロジェクトディスクリプターの Enable Debugging が有効な場合、および CCK のエディター内テストモードでは常時 | モジュールのサイズが大きく、実行も遅くなります。スクリプトがログに記録した例外には、例外の発生までに通過した各メソッドのファイル名、行番号と、その箇所で実行中だった文が示されます。 |

Debug ビルドでは例外処理の動作が 1 つ変わります。`try` ブロック内でスローされた例外は、別の例外にラップされて `catch` 節に届きます。元の例外は `InnerException` に保持されます。そのため、`catch (FormatException)` のように型を指定した節には Debug ビルドでは一致せず、ラップした例外の `Message` も元のメッセージとは異なります。`Exception` を捕捉して `e.GetBaseException()` を読み取ると、どちらのビルドでも同じ例外を取得できます（[スクリプトの実行の仕組み](architecture.md#when-your-script-throws)を参照）。

例外の原因を調べる間は Enable Debugging を有効にし、アップロード前に無効に戻します。

## リフレクション [#reflection]

モジュールのサイズを抑えるため、ビルド時にリフレクション用のメタデータが除去されます。そのため `Type.GetType`、`GetMethod`、`Activator.CreateInstance` などの呼び出しは動作しません。プロジェクトディスクリプターで Enable Reflection を有効にするとメタデータが残りますが、モジュールのサイズは大幅に増えます。

## プロジェクトディスクリプター [#project-descriptor]

CCK Wasm Project Descriptor は必要に応じて追加するコンポーネントです。設定を使う場合は、CVR World、CVR Spawnable、CVR Avatar のいずれかが付いたコンテンツのルートに、Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor から追加します。ディスクリプターはエディター内に残り、アップロードされません。

| フィールド | 動作 |
| --- | --- |
| Enable Debugging | Debug モジュールをビルドします（前述の説明を参照）。 |
| Enable Reflection | モジュールにリフレクション用のメタデータを残します。 |
| Included Scripts | コンテンツ内のどのオブジェクトにも付いていなくてもモジュールへのコンパイル対象となるスクリプトファイルです。各項目はチェックボックスで無効にできます。 |
| Project Defines | `#if` に使う追加のプリプロセッサー定義です。各項目にチェックボックスがあります。 |
| External Project Path | 自動生成されるプロジェクトの代わりにビルドする独自の C# プロジェクトのフォルダーです（後述）。 |

コンポーネントとして使わない補助クラスは Included Scripts に指定します。現在のゲームビルドでは `AddComponent<T>()` で独自のスクリプトクラスを実行時に追加すると例外が発生するため、そのようなスクリプトはあらかじめオブジェクトに追加します。Project ウィンドウでスクリプトを選択して Assets > ChilloutVR > Add To Wasm Project Descriptor を実行し、対象のコンテンツを選ぶと、スクリプトをすぐにリストへ追加できます。ディスクリプターがなければ CCK が追加します。

Project Defines では英字、数字、アンダースコア以外の文字が取り除かれます。各定義の先頭は英字かアンダースコアにします。現在の CCK は先頭の文字を取り除く必要がある場合、末尾からも同じ文字数を削除します。ビルド時に自動で追加されるコンテンツ種別の定義は[プリプロセッサー定義](authoring.md#compile-defines)で確認できます。

## 外部プロジェクトのパス [#external-project-path]

NuGet パッケージや独自のプロジェクト構成を使う場合は External Project Path を設定します。CCK はプロジェクトを生成せず、指定したフォルダーで `dotnet publish` を実行します。シーン内のスクリプトはそのプロジェクトに自動で追加されません。パッケージの復元には独自の NuGet の設定に加え、`WasmModule.props` が追加する 2 つのフィード（`nuget.org` と、Microsoft の `dotnet-experimental` フィードを提供する `pkgs.dev.azure.com`）を使います。CCK はビルドのたびにフォルダー内へ `UnityEventRegister.cs` を書き込み、ビルド後は Unity プロジェクトの `Assets/WasmModule.wasm` からモジュールを読み込みます。

独自のプロジェクトでは、CCK WASM モジュールの `WasmModule.props` をインポートし、アセンブリ名を `WasmModule` のままにします。`WasmOutputPath` を Unity プロジェクトの `Assets` フォルダーに設定し、コンテンツ種別のプリプロセッサー定義を指定したうえで、`UnityEventRegister.cs` とコンテンツで実際に使うスクリプトクラスだけをコンパイルする必要があります。ビルドではスクリプトクラスに名前を基準として番号を割り当てるため、コンテンツで使わない `WasmBehaviour` クラスがプロジェクトにあると、ゲームが別のスクリプトを生成します。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{your Unity project}/Assets/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_WORLD</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="{your Unity project}/Assets/Scripts/World/*.cs" />
    <PackageReference Include="{package}" Version="{version}" />
  </ItemGroup>
  <Import Project="{CVRBuildTools}/CCKWasmModule/WasmModule.props" />
</Project>
```

Generate Project ボタンを押してフォルダーを選ぶと、その場所にひな形となる `WasmModule.csproj` が作成されます。出力パスとインポートの設定が済んでおり、リフレクションは有効のままです。コンテンツ種別の定義とスクリプトのリストは含まれません。リストがないプロジェクトでは、フォルダー内のすべての `.cs` ファイルがコンパイルされます。`UnityEventRegister.cs` も対象です。

## Verbose Wasm Build [#verbose-wasm-build]

CCK のコントロールパネルの Settings タブに Verbose Wasm Build というトグルがあります。有効にすると、コンパイラーの出力が全行 Console に表示され、プロジェクトのフォルダーにバイナリ形式のビルドログ（`msbuild.binlog`）が書き込まれます。自動生成されたプロジェクトは Unity プロジェクト内の `Library/CCKWasmBuilds/` にあり、CCK がコンテンツごとに割り当てる ID がフォルダー名になります。

## ビルド出力 [#build-output]

| 出力 | 説明 |
| --- | --- |
| `Assets/WasmModule.wasm` | 最後にビルドしたコンテンツのモジュールです。ビルドのたびに上書きされるため、手動で編集したりバージョン管理の対象にしたりしてはいけません。 |
| `Library/CCKWasmBuilds/<id>/WasmModule.csproj` | 自動生成されたプロジェクトです。内容に変更があったときだけ書き直されます。 |
| `Library/CCKWasmBuilds/<id>/UnityEventRegister.cs` | スクリプトの UnityEvent フィールドから生成されます。内容に変更があったときだけ書き直されます。 |

## 関連ページ [#related]

[WASM スクリプトの作成](authoring.md)ではスクリプトの書き方を、[コンパイルエラーとデバッグ](errors-and-debugging.md)では各エラー ID とゲームログを、[トラブルシューティング](troubleshooting.md)では初回ビルドでよく起きる問題を解説しています。
