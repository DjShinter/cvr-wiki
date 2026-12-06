---
title: ビルドパイプライン
description: .NET 10 プレビューの NativeAOT、WASI SDK 25、CCK WASM モジュール 0.0.86 を使い、CCK が C# スクリプトから .wasm モジュールを生成する仕組みを解説します。
tags: [wasm, build]
source: "WasmBuildUtility (Assembly-CSharp-Editor.dll)"
sourceHash: "89994f09ee9f"
---

CCK でアバター、プロップ、ワールドをビルドすると、`WasmBuildProcessor` が毎回、`WasmBehaviour` と `CCKWasmProjectDescriptor.includedScripts` から対象のスクリプトをすべて集めます。集めたスクリプトを基に `WasmModule.csproj` を生成して `dotnet publish` を実行し、出力された `Assets/WasmModule.wasm` をルートの `WasmVMAnchor` に格納します。ビルドに使う .NET 10 プレビュー SDK、WASI SDK 25、CCK WASM モジュール 0.0.86 は、初めて必要になった時点でローカルのアプリケーションデータフォルダー内の `ChilloutVR/CVRBuildTools/` にダウンロードされます。

## ツールの固定バージョン [#pinned-tool-versions]

使用するバージョンは、`WasmBuildUtility` の定数で決まります。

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

## ツールのインストール先 [#tool-install-location]

インストール先は、`Environment.SpecialFolder.LocalApplicationData` が指すフォルダー（Windows では `%LOCALAPPDATA%`）の下にある `ChilloutVR/CVRBuildTools/` です。

```text
CVRBuildTools
  local-dotnet       dotnet SDK 10 preview
  wasi-sdk           clang and sysroot, version pinned in .version
  CCKWasmModule      WasmModule.props and shim assemblies, version pinned in .version
```

`WasmBuildUtility` の `EnsureDotnetInstalled`、`EnsureWasiInstalled`、`EnsureCCKWasmModuleInstalled` は、担当するツールのインストール済みバージョンを確認し、定数で指定したバージョンと異なれば、指定のバージョンをダウンロードします。.NET SDK の x64 版は公式の `dotnet-install.ps1` または `dotnet-install.sh` で、WASI SDK は `github.com/WebAssembly/wasi-sdk` のリリースから取得します。CCK WASM モジュールの取得先は `files.chilloutvr.net/wasm_module/` で、ファイル名は `release-0.0.86.zip` です。エディター設定の `UseDevWasmModule` を有効にすると、CCK はモジュールをダウンロードせず、csproj で `CCKWasmModule-dev` をインポートします。

## 自動生成される csproj [#generated-csproj]

標準のビルドでは `externalProjectPath` を空のままにします。この場合、`WasmBuildUtility.GenerateCsproj` が次のプロジェクトファイルを生成します。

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

ビルド設定の大半は、インポート先の `WasmModule.props` で指定します。ここには、WASI/WASM 向けのターゲットフレームワークと RID、Unity の型と CVR の公開 API に対応するシムアセンブリ、ILC のオプション、出力先の `{WasmOutputPath}WasmModule.wasm` が定義されています。

## スクリプトの収集とビルド処理 [#script-discovery]

`WasmBuildProcessor.BuildScripts` は `OnPreProcess{Avatar|Spawnable|World}` から呼び出されると、次の順序で処理を進めます。

1. ビルド対象の階層にある `WasmBehaviour` コンポーネントをすべて調べ、元の `MonoScript` のパスをコンパイル対象に加えます。`CCKCommonTools.AddComponentInPlace` で元のコンポーネントと同じ位置に `WasmRuntimeBehaviour` を追加し、`enabled` とシリアライズ済みのフィールドデータを引き継ぎます。元のコンポーネントへの参照と UnityEvent の参照先を付け替えてから、元のコンポーネントを削除します。
2. `CCKWasmProjectDescriptor.includedScripts` に指定された各 `MonoScript` のファイルパスをコンパイル対象に加えます。抽象型と `WasmBehaviour` の派生型にあたらない型は対象外です。
3. 対象となった型をすべてリフレクションで調べます。`ScanForUnityEvents` は列挙型 `UnityEvents` のフラグごとに同名のメソッドを探し、見つかったものに対応するビットを立てます。`ScanForGameEvents` も `GameEvents` に対して同じようにビットを立てます。両方の結果は `WasmBehaviourInfo { behaviourId, definedEvents, definedGameEvents }` に格納されます。
4. `WasmBuildUtility.GetHash` が返すクラス名の FNV-1a ハッシュを基準にクラスを並べ、0 から順に番号を割り当てます。割り当てた番号が `behaviourId` になります。
5. `UnityEventSerializationContext` を基に `UnityEventRegister.cs` を生成し、csproj と同じフォルダーに保存します。生成したファイルには、シーン内で見つかった永続リスナーをすべて登録するコードが入ります。
6. `dotnet publish -c Release` を実行します。デバッグ時または Play Mode では `-c Debug` を指定し、自動生成したプロジェクトを使う場合は `--source https://api.nuget.org/v3/index.json` をコマンドに追加します。標準出力と標準エラー出力は 1 行ずつ読み取り、`: warning ` を含む行は `Debug.LogWarning`、`: error ` を含む行は `Debug.LogError` で記録します。詳細ログを有効にしている場合は、残りの行も `Debug.Log` で記録します。エラーを示す行があるか、終了コードが 0 以外の場合は、`WasmCompilationException` をスローしてビルドを中断します。
7. 出力された `Assets/WasmModule.wasm` をインポートします。ファイルが見つからないか、インポートできない場合は `FileNotFoundException` が発生します。ルートに `WasmVMAnchor` がなければ追加し、`moduleAsset`、`behaviourInfos`、全ビヘイビアーの `definedGameEvents` の和集合、`bindingVersion` の値を設定します。バインディングのバージョンには `WasmBuildProcessor.CurrentBindingInterfaceVersion`（現在は `1`）を使います。

スクリプトのパスが 1 件も見つからなければ、ビルドプロセッサーはコンパイルの前に処理を終え、モジュールを含まないコンテンツが出力されます。

## プロジェクトディレクトリ [#project-directory]

外部プロジェクトを指定しない場合、CCK は Unity プロジェクト内の `Library/CCKWasmBuilds/{localEditorIdentifier}/` にプロジェクトを生成します。csproj と `UnityEventRegister.cs` は内容に変更があるときだけ書き直すため、変更がなければ前回のビルド結果を再利用できます。

## プロップとアバターのモジュール [#prop-and-avatar-modules]

ビルド手順は、プリプロセッサー定義の `CVR_SCRIPTING_CONTEXT_*` 以外はどのコンテンツ種別でも同じです。読み込み時には、ワールドのモジュールをワールド用リンカーで、プロップとアバターのモジュールをプロップ用リンカーでリンクします。このため、ワールド専用 API を呼ぶプロップやアバターのモジュールもビルドと読み込みは成功しますが、その API を呼び出しても何も起きません。この動作の理由は、アーキテクチャの[ワールド用とプロップ用のリンカー](architecture.md#two-linkers-world-and-prop)で説明しています。

## 外部プロジェクトのパス [#external-project-path]

`CCKWasmProjectDescriptor.externalProjectPath` に外部プロジェクトを指定すると、CCK は csproj を生成せず、指定先で `dotnet publish` を実行します。NuGet パッケージを使う場合は、外部プロジェクトを指定して `<PackageReference>` の行を手動で追加します。独自のフォルダー構成を使う場合や、Unity 以外のツールでも同じ WASM モジュールのプロジェクトを扱う場合にも、この設定を使います。外部プロジェクトの発行コマンドには `--source` 引数が付かないため、NuGet の設定で指定されたソースからパッケージを復元します。自動生成したプロジェクトでは、常に nuget.org から復元します。

CCK は `dotnet` を起動する前に、Unity エディターからプロセスに渡す環境変数から `MSBuildSDKsPath` を除き、マシン上で別途設定された SDK パスを使ってビルドすることのないようにします。

## ビルド構成（Debug と Release） [#debug-vs-release]

| ビルド構成 | 条件 | コマンド | 出力 |
|---------------|------|---------|--------|
| Release | `enableDebugging == false` で Play Mode ではない場合 | `dotnet publish -c Release` | デバッグ情報を含まず、サイズも小さく実行も速い `.wasm` です。 |
| Debug | `enableDebugging == true` または Play Mode | `dotnet publish -c Debug` | DWARF セクションを含む分、`.wasm` は大きくなります。`WasmManager` の設定で Wasmtime の `WithDebugInfo(true)` を使うことで、スタックトレースにデバッグ情報が反映されます。 |

`CCKEditorPrefs.WasmVerboseBuild` を有効にすると、CCK は発行コマンドにバイナリログ用の `-bl` を追加し、出力を全行 `Debug.Log` で記録します。

## リフレクション [#reflection]

既定の csproj には `<IlcDisableReflection>true</IlcDisableReflection>` が設定されています。ILC がリフレクション用のメタデータテーブルを取り除くため、モジュールは小さくなりますが、リフレクションで型を調べるコードは動作しません。`CCKWasmProjectDescriptor.enableReflection` を有効にすると、この設定が外れてリフレクションに完全対応したモジュールが発行される一方、ファイルサイズは大幅に増えます。

## UnityEvent の参照先の付け替え [#unity-event-rewiring]

`BuildScripts` では、ビルドプロセッサーが `PersistentCall` 型の `SerializedProperty` もすべて調べます。これは、Unity がシリアライズしたイベントハンドラーのデータです。参照先が `WasmBehaviour` インスタンスであれば、置き換え後の `WasmRuntimeBehaviour` に参照を付け替え、呼び出すメソッドの名前を文字列として渡すように書き換えます。書き換えの詳細は [UnityEvent の参照先の付け替え](unity-events-rewiring.md)で確認できます。

## 出力 [#output]

| 出力 | 説明 |
|--------|-------------|
| `Assets/WasmModule.wasm` | モジュールのバイナリです。ビルドのたびに生成されるので、コミットしたり手作業で編集したりしないでください。 |
| ルートの GameObject にある `WasmVMAnchor` | 実行時にモジュールを参照し、ビヘイビアーのメタデータを保持します。 |
| `{projectDirectory}/UnityEventRegister.cs` | 内容が変わったときに書き直されます。UnityEvent の永続リスナーを登録します。 |
| `{projectDirectory}/WasmModule.csproj` | 内容が変わったときに書き直されます。 |

## ビルド時と実行時によくある問題 [#common-issues]

ビルドの進行状況が 50% のまま変わらない場合は、通常、.NET SDK または WASI SDK の初回インストールが進行中です。進行状況バーの文言を確認し、「Installing .NET SDK」と表示されていれば、ダウンロードはまだ終わっていません。

`WasmModule` のクラスで `error CS0103` が出る場合は、コードが参照する名前空間とシムが公開する名前空間が一致していません。この csproj のビルドを担うのは Unity のコンパイラーではなく `Microsoft.NET.Sdk` で、`UnityEngine.Object` などの型は `WasmModule.props` が指定するシムアセンブリから解決されるため、Unity エディターでコンパイルが通るコードでも、この段階で失敗することがあります。

`Player.SetOriginPosition` など、現在も `NotImplementedException` をスローするバインディングがあります。該当する関数は [CVR のホスト関数](api/cvr-bindings.md)に掲載しています。コンパイルは通ってもプロップやアバターで呼び出したときに何も起きない API はワールド専用で、対応するコンテンツ種別は[バインディング一覧](api/bindings-surface.mdx)で確認できます。

## 関連ページ [#related]

[WASM スクリプトの作成](authoring.md)ではスクリプトの書き方を、[ランタイムのライフサイクル](runtime-lifecycle.md)ではビルド後のモジュールの動作を説明しています。呼び出しに時間がかかりすぎた場合に何が起こるかは、[制限](limits.md)で確認できます。
