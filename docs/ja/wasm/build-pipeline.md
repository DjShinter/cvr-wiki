---
title: ビルドパイプライン
description: CCK が .NET 10 プレビューの NativeAOT、WASI SDK 25、CCK WASM モジュール 0.0.86 を使って C# スクリプトを .wasm モジュールに変換する仕組みです。
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

CCK でアバター、プロップ、ワールドをビルドするたびに、`WasmBuildProcessor` はすべての `WasmBehaviour` と `CCKWasmProjectDescriptor.includedScripts` に含まれる全スクリプトを集め、`WasmModule.csproj` を生成して `dotnet publish` を実行します。生成された `Assets/WasmModule.wasm` はルートの `WasmVMAnchor` に格納されます。ツールチェーン（.NET 10 プレビュー SDK、WASI SDK 25、CCK WASM モジュール 0.0.86）は、初めて必要になったときにローカルのアプリケーションデータフォルダー内の `ChilloutVR/CVRBuildTools/` にダウンロードされます。

## ツールの固定バージョン

各バージョンは `WasmBuildUtility` の定数で指定されています。

```csharp
private const string DotnetVersion          = "10.0.100-preview.5.25277.114";
private const string WasiVersion            = "25.0";
private const string CCKWasmModuleVersion   = "0.0.86";
```

| ツール | 役割 |
|------|------|
| .NET SDK 10.0.100-preview | WASI/WASM を対象とする NativeAOT コンパイラー（ILC）です。 |
| WASI SDK 25.0 | `clang` と `wasm-ld` のツールチェーンです。 |
| CCK WASM モジュール 0.0.86（CCK 4.0.3-Preview.2-WASM） | `WasmModule.props` と、スクリプトのコンパイル時に参照するシムアセンブリです。 |

## ツールのインストール先

ツールは `Environment.SpecialFolder.LocalApplicationData`（Windows では `%LOCALAPPDATA%`）内の `ChilloutVR/CVRBuildTools/` にインストールされます。

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`WasmBuildUtility` の `EnsureDotnetInstalled`、`EnsureWasiInstalled`、`EnsureCCKWasmModuleInstalled` はそれぞれインストール済みのバージョンを確認し、指定と異なれば固定バージョンをダウンロードします。.NET SDK は公式の `dotnet-install.ps1` または `dotnet-install.sh` スクリプト（x64）で取得し、WASI SDK は `github.com/WebAssembly/wasi-sdk` のリリースから取得します。CCK WASM モジュールは `files.chilloutvr.net/wasm_module/` から `release-0.0.86.zip` を取得します。エディター設定の `UseDevWasmModule` が有効なら、モジュールのダウンロードを省略し、csproj は `CCKWasmModule-dev` をインポートします。

## 生成される csproj

通常のビルドでは `externalProjectPath` が空で、`WasmBuildUtility.GenerateCsproj` が次のプロジェクトファイルを生成します。

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <WasmOutputPath>{Unity Application.dataPath}/</WasmOutputPath>
    <DefineConstants>CVR_SCRIPTING_CONTEXT_{AVATAR|PROP|WORLD};{custom defines}</DefineConstants>
    <!-- Added only if enableReflection == false on the descriptor: -->
    <IlcDisableReflection>true</IlcDisableReflection>
  </PropertyGroup>

  <ItemGroup>
    <Compile Include="{absolute path 1}" />
    <Compile Include="{absolute path 2}" />
    <!-- ... one line per script path collected ... -->
  </ItemGroup>

  <Import Project="{CVRBuildTools/CCKWasmModule[-dev]}/WasmModule.props" />
</Project>
```

実際の設定の大半は、インポートした `WasmModule.props` にあります。WASI/WASM のターゲットフレームワークと RID、Unity の型と CVR の公開 API に対応するシムアセンブリ、ILC のオプション、出力先の `{WasmOutputPath}WasmModule.wasm` が定義されています。

## スクリプトの収集

`WasmBuildProcessor.BuildScripts` は `OnPreProcess{Avatar|Spawnable|World}` で呼ばれ、次の順に処理します。

1. 現在の階層にあるすべての `WasmBehaviour` コンポーネントを調べます。元の `MonoScript` のパスをコンパイル対象に加え、`CCKCommonTools.AddComponentInPlace` で同じ位置に `WasmRuntimeBehaviour` を追加します。このとき `enabled` とシリアライズ済みのフィールドデータをコピーします。参照と UnityEvent の参照先を付け替えたあとで、元のコンポーネントを削除します。
2. `CCKWasmProjectDescriptor.includedScripts` を調べ、各 `MonoScript` のファイルパスを追加します。抽象型と、`WasmBehaviour` を継承していない型はスキップします。
3. 集めた型をリフレクションで調べます。`ScanForUnityEvents` は列挙型 `UnityEvents` の各フラグと同名のメソッドを探し、見つかれば対応するビットを立てます。`ScanForGameEvents` も `GameEvents` に対して同じ処理を行います。結果は `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }` に格納されます。
4. `WasmBuildUtility.GetHash`（クラス名の FNV-1a ハッシュ）でクラスを並べ替え、0 から順に番号を振ります。このインデックスが `behaviourId` です。
5. `UnityEventSerializationContext` から `UnityEventRegister.cs` を生成し、csproj と同じフォルダーに置きます。このファイルで、シーン内に見つかった永続リスナーをすべて登録します。
6. `dotnet publish -c Release` を実行します。デバッグ時や Play Mode では `-c Debug` を使い、生成されたプロジェクトには `--source https://api.nuget.org/v3/index.json` を追加します。標準出力と標準エラー出力を1行ずつ読み、`: warning ` を含む行は `Debug.LogWarning`、`: error ` を含む行は `Debug.LogError` で記録します。詳細ログが有効なら、それ以外の行も `Debug.Log` で記録します。エラー行があるか終了コードが 0 以外なら、`WasmCompilationException` でビルドが失敗します。
7. 生成された `Assets/WasmModule.wasm` をインポートします。ファイルが見つからないかインポートに失敗した場合、ビルドは `FileNotFoundException` をスローします。ルートに `WasmVMAnchor` がなければ追加し、`moduleAsset`、`behaviourInfos`、すべての `definedGameEvents` を合わせた集合、`bindingVersion`（`WasmBuildProcessor.CurrentBindingInterfaceVersion`、現在は `1`）を設定します。

スクリプトのパスが1件も集まらなければ、コンパイルに進まず、コンテンツにモジュールは含まれません。

## プロジェクトディレクトリ

外部プロジェクトを指定していない場合、生成されたプロジェクトは Unity プロジェクト内の `Library/CCKWasmBuilds/{localEditorIdentifier}/` に置かれます。csproj と `UnityEventRegister.cs` は内容が変わったときだけ書き直されるため、変更がないビルドでは前回の結果を再利用できます。

## プロップとアバターのモジュール

プリプロセッサー定義の `CVR_SCRIPTING_CONTEXT_*` を除き、どのコンテンツ種別でもビルド手順は同じです。違いは読み込み時にあり、ワールドのモジュールはワールド用リンカーに、プロップとアバターのモジュールはプロップ用リンカーにリンクされます。プロップやアバターのモジュールでワールド専用 API を呼んでもビルドと読み込みは通りますが、その呼び出しは何も行いません。理由は[アーキテクチャの2種類のリンカーの節](architecture.md#two-linkers-world-and-prop)を参照してください。

## 外部プロジェクトのパス

`CCKWasmProjectDescriptor.externalProjectPath` を設定すると、ビルドパイプラインは csproj を生成せず、指定したプロジェクトで `dotnet publish` を実行します。NuGet パッケージを使いたい場合（`<PackageReference>` の行は自分で追加します）、独自のフォルダー構成にしたい場合、Unity 以外のツールからも WASM モジュールのプロジェクトを使いたい場合は、この方法を使ってください。外部プロジェクトの発行時には `--source` 引数が付かないため、パッケージの復元には NuGet の設定に従ったソースが使われます。生成されたプロジェクトは常に nuget.org から復元します。

CCK は `dotnet` を起動する前に、プロセスがエディターから引き継ぐ環境変数のうち `MSBuildSDKsPath` を取り除きます。これにより、マシン上で別途設定した SDK パスがビルドに使われるのを防ぎます。

## Debug と Release

| ビルド構成 | 条件 | コマンド | 出力 |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` で Play Mode ではない場合 | `dotnet publish -c Release` | デバッグ情報を含まず、サイズも小さく実行も速い `.wasm` です。 |
| Debug | `enableDebugging == true` または Play Mode | `dotnet publish -c Debug` | DWARF セクションを含む分、`.wasm` は大きくなります。`WasmManager` の設定で Wasmtime の `WithDebugInfo(true)` を使うことで、スタックトレースにデバッグ情報が反映されます。 |

`CCKEditorPrefs.WasmVerboseBuild` を有効にすると、発行コマンドに `-bl`（バイナリログ）が追加され、出力の全行が `Debug.Log` で記録されます。

## リフレクション

既定では csproj に `<IlcDisableReflection>true</IlcDisableReflection>` が設定され、ILC はリフレクション用のメタデータテーブルを取り除きます。モジュールは小さくなりますが、リフレクションで型を調べる処理は動かなくなります。`CCKWasmProjectDescriptor.enableReflection` を有効にすると、このプロパティが外れ、リフレクションに完全対応したモジュールを発行できます。その分、ファイルサイズは大幅に増えます。

## UnityEvent の接続の書き換え

`BuildScripts` の処理中に、プロセッサーは `PersistentCall` 型の `SerializedProperty`（Unity がシリアライズしたイベントハンドラーのデータ）もすべて調べます。`WasmBehaviour` インスタンスを対象とするものは、置き換え後の `WasmRuntimeBehaviour` を参照し、メソッド名を文字列で渡すように書き換えます。詳しくは [UnityEvent の接続の書き換え](unity-events-rewiring.md)を参照してください。

## 出力

| 出力 | 説明 |
|--------|-------------|
| `Assets/WasmModule.wasm` | モジュールのバイナリです。ビルドのたびに生成されるので、コミットしたり手作業で編集したりしないでください。 |
| ルートの GameObject にある `WasmVMAnchor` | 実行時にモジュールを参照し、ビヘイビアーのメタデータを保持します。 |
| `{projectDirectory}/UnityEventRegister.cs` | 内容が変わったときに書き直されます。UnityEvent の永続リスナーを登録します。 |
| `{projectDirectory}/WasmModule.csproj` | 内容が変わったときに書き直されます。 |

## よくある問題

ビルドが 50％ で止まっている場合、たいていは .NET SDK または WASI SDK の初回インストール中です。進行状況バーの表示を確認してください。「Installing .NET SDK」と表示されていれば、まだダウンロード中です。

`WasmModule` のクラスで `error CS0103` が出るのは、csproj のビルドに `Microsoft.NET.Sdk` を使い、`UnityEngine.Object` などの型を `WasmModule.props` のシムアセンブリから参照するためです。コードで使う名前空間がシムの公開する名前空間と合わないと、Unity エディターでコンパイルできてもここで失敗します。

`Player.SetOriginPosition` など、一部のバインディングは引き続き `NotImplementedException` をスローします。該当するバインディングは [CVR のホスト関数](api/cvr-bindings.md)で確認できます。コンパイルが通ってもプロップやアバターで何も起きない呼び出しは、ワールド専用です。[バインディング一覧](api/bindings-surface.mdx)で利用可否を確認できます。

## 関連ページ

スクリプトの書き方は [WASM スクリプトの作成](authoring.md)、ビルド後のモジュールの動作は[ランタイムのライフサイクル](runtime-lifecycle.md)、呼び出しに時間がかかりすぎたときの動作は[制限](limits.md)を参照してください。
