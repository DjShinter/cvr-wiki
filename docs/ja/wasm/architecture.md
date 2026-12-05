---
title: アーキテクチャ
description: CVR が Wasmtime を組み込み、ホストバインディングをワールド用リンカーとプロップ用リンカーに分け、コンテンツのルートごとに Store を用意する仕組みを説明します。
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

CVR はセッションごとに、共有の Wasmtime `Engine` を 1 つと、ワールド用とプロップ用の 2 つの `Linker` を作ります。ワールドはワールド用リンカーでインスタンス化されます。プロップとアバターには、ワールド専用のインポートを省いたプロップ用リンカーを使います。コンパイル済みモジュールを持つコンテンツには、ルートごとに専用の `Store` と `Instance` が割り当てられます。ミリ秒単位で設定された計算時間の上限を超える呼び出しは、Wasmtime のエポックで中断されます。ここでは、ワールドとプロップで同じ呼び出しの動作が異なる理由や、ハンドルの仕組みを説明します。

## レイヤー

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| レイヤー | 内容 |
| --- | --- |
| 自分の WASM モジュール（ゲスト） | `CVR`、`UnityEngine`、`UnityEngine.UI`、`TMPro`、`env`、`wasi_snapshot_preview1` からインポートします。`_initialize`、`scripting_initialize`、`scripting_create_instance`、`scripting_alloc`、`scripting_raise_exception`、`scripting_call_*` のエントリーポイントをエクスポートします。 |
| Wasmtime ABI | `i32`、`i64`、`f32`、`f64` の値とモジュールのリニアメモリです。 |
| `WasmVM`（ホスト、コンテンツのルートごとに 1 つ） | 1 つのワールド、プロップ、またはアバターに対応する `Store`、`Module`、`Instance`、`VMData` を持ちます。 |
| ワールド用リンカーとプロップ用リンカー | `BindingManager.BindWorld` と `BindingManager.BindProp` がそれぞれバインディングを登録します。ワールドは前者、プロップとアバターは後者にリンクします。 |
| `WasmManager` | 共有の `Config` と `Engine` を、`CVR.Wasmtime` ラッパーを通じて持ちます。 |

## WasmManager が管理する共有オブジェクト

`WasmManager` はプロセス全体で共有する Wasmtime のオブジェクトを管理します。

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` は、エポックによる中断、参照型、複数戻り値、バルクメモリ、デバッグ情報、SIMD、WASM の例外を有効にした `Config` を作ります。WASM のスレッド機能は常に無効です。その後、`Engine` と 2 つのリンカーを作り、例外テーブルを登録し（`BindingManager.Initialize`）、各リンカーにバインディングを登録して、バックグラウンドで `WasmEpochTimer` スレッドを開始します。Windows では、計算時間を正確に計れるようにシステムタイマーの分解能を 1 ms に上げます。

Wasmtime のラッパーは CVR 独自の `CVR.Wasmtime` アセンブリ（`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`）です。`win-x64` と `android-aarch64` 向けのネイティブランタイムは `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/` にあります。以前の CCK には `Wasmtime.Dotnet` 34.0.2 パッケージが同梱されていました。

## ワールド用とプロップ用のリンカー

`WasmScripting.BindingManager` がリンカーにバインディングを登録します。CCK にも同じクラスが入っています。

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

`BindProp` は、ワールド用と同じスタブの登録、`RegisterBindings.RegisterProp`、`BindManualShared` の処理だけを行います。`BindManualShared` は、`Debug.Log*`、`Object.Destroy*`、`GameObject.GetComponent*` と、両方のリンカーで使える CVR の API を登録します。共通の CVR API は Player、Avatar、AvatarPoint、LocalPlayer、LocalPlayer.CharacterController、Networking、Portal、Prop、および WasmUtils の補助機能です。

`WasmScriptingBridge` が、VM で使うリンカーを選びます。

| コンテンツ | ロード時の処理 | リンカー |
| --- | --- | --- |
| ワールド | ワールドのシーンをロードした後の `SetupWasmInScene` | `WasmManager.WorldLinker` |
| プロップ | `SetupWasmOnGameObject`（コンテンツのロード処理） | `WasmManager.PropLinker` |
| アバター | `SetupWasmOnGameObject`（コンテンツのロード処理） | `WasmManager.PropLinker` |

CCK のエディター内テストモードでも、`CVRAssetInfo.type` に応じて同じように選びます（`WasmScripting.WasmVM`）。

### ワールド用リンカー専用の機能

| 分類 | メンバー |
| --- | --- |
| バインダー全体 | `Input`、`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`。 |
| オブジェクトの生成 | `Object.Instantiate*`、`GameObject.AddComponent`、`new GameObject`、`new Material`、`new Mesh`、`new Texture2D`、`new RenderTexture` などのコンストラクター、`RenderTexture.GetTemporary`、`Sprite.Create`、`AudioClip.Create`。 |
| グローバル状態のセッター | `RenderSettings.*` のセッター、`Shader.SetGlobal*`、`Physics.gravity`、`Physics2D.gravity`、`Time.timeScale`、`QualitySettings` のシャドウ設定、`Random.InitState`、`NavMesh` データとリンクの登録、`NavMeshSurface.BuildNavMesh`。 |
| 直接レンダリング | `Camera.Render*`、カメラのコマンドバッファー、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels`、`GraphicsBuffer.SetData` と `GetData`。 |
| CVR API | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage`。 |

型ごとの一覧は、[バインディング一覧](api/bindings-surface.mdx)と [UnityEngine の公開 API](api/unity-surface.md)を参照してください。

プロップやアバターのモジュールがワールド専用の関数をインポートしても、リンクは成功します。`WasmVM.FillNonLinkedWithEmptyStubs` が、未解決の関数インポートをすべてゼロ値を返すスタブとして定義するためです。呼び出しても何も起きず、`0`、`false`、`default` のいずれかが返ります。戻り値がオブジェクトの場合はハンドル `0` が返ります。null を表すのは `-1` だけなので、モジュールはこれを null ではないオブジェクトとしてラップします。そのため、プロップからワールド専用関数を呼び出すと、受け取った時点では問題が見えず、後からそのオブジェクトを使ったときに失敗することがあります。

## 自動生成と手書きのバインディング

Unity の自動生成バインディングは、`WasmScripting.Bindings.<Namespace>` に型ごとに 1 つのクラスとして定義され、ゲームと CCK の両方の `Assembly-CSharp.dll` に含まれます。たとえば、`WasmScripting.Bindings.UnityEngine.TransformLinks`、`WasmScripting.Bindings.UnityEngine.UI.ImageLinks`、`WasmScripting.Bindings.TMPro.TMP_TextLinks`、`WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks` です。それぞれに `BindWorld` と `BindProp` があり、`WasmScripting.Bindings.RegisterBindings` が型ごとにどちらかを呼び出します。

特別なマーシャリングや制限が必要な呼び出しには、`WasmScripting.Bindings.Manual` のクラス（`DebugLinks`、`ObjectLinks`、`GameObjectLinks`、`GraphicsBufferLinks`）で手書きのバインディングが用意されています。CVR のバインディング（`WasmScripting.PlayerBindings`、`PropBindings`、`WorldBindings` など）はすべて手書きで、CCK にも対応するクラスがあります。

制限が必要な Unity の呼び出しは、ガード（`WasmEngineGuards`、`WasmGlobalStateGuards`、`WasmShaderGuards`、`WasmTextureGuards`、`WasmInputGate`）を経由します。ガードは引数を検証し、値を許容範囲内に収めます。一覧は[制限のガードの節](limits.md#guards)を参照してください。

以前のビルドでは、Unity 2022 の互換バインダー `Legacy2022Links` も両方のリンカーに登録していました。現在のゲームビルドでは登録されないため、該当する古いインポート名は空のスタブに解決されます。一覧は[公開されていない API](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds)を参照してください。

インポート名は `<Type>_<kind>_<Member>_<overload>` の形式です。たとえば、`Transform_get_position_1`、`Transform_set_position_1`、`Transform_fn_Find_1`、`GameObject_ctor_2` です。CVR の API はインポートモジュール `CVR` を使います（`Player_fn_GetUserId_1` など）。Unity の API は名前空間と同じ名前のモジュールを使います（`UnityEngine`、`TMPro` など）。

## ルートごとのランタイム WasmVM

`WasmVMAnchor` が付いたルートには、`WasmVM` コンポーネントが 1 つ割り当てられます（`WasmVM`）。VM は `Module` を保持し、モジュールのバイト列のハッシュが一致する場合はディスク上のキャッシュからロードします。また、`Store` を共有の `Engine` で作成し、`Instance` を `linker.Instantiate(store, module)` で生成して保持します。VM が保持する `VMData` には、`WasmAccessManager`、ゲストの `memory`、ゲストのエクスポート `scripting_alloc` と `scripting_raise_exception`、VM への逆参照が入ります。

`VMData.Current` はスレッドごとに値を持つ静的フィールドです。VM がゲストを呼び出す前に毎回設定し、すべてのバインディングがこれを読み取ります。メインスレッド以外でバインディングを実行すると、`InvalidOperationException` がスローされます（`WasmBindingUtils.ThrowIfNotMainThread`）。

## 計算時間を超えた処理の中断

`WasmVM.StartEpochTimer` は、VM ごとに残っている計算時間から今回使える時間をミリ秒単位で算出し、`WasmManager.StartEpochTimer(store, budgetMs)` を呼び出します。この呼び出しはストアのエポック期限を 1 に設定し、タイマースレッドを起こします。制限時間を過ぎてもゲストの呼び出しが続いていると、スレッドが `Engine.IncrementEpoch()` を呼び出し、ゲストでトラップが発生します。ワールドに割り当てられる計算時間はプロップやアバターより長く、具体的な値は[制限の計算時間の節](limits.md#compute-budget)に載っています。

## オブジェクトハンドル

ホストオブジェクトは、`WasmAccessManager` が作る 64 ビットのハンドルとして ABI を越えて渡されます。下位 32 ビットはスロットのインデックス、上位 32 ビットはバージョンで、`-1` は null ハンドルです。各スロットには、オブジェクトをラップした時点のスコープ（`Self`、`ExternalContent` など）も記録されます。破棄または置き換えられたオブジェクトのハンドルを使うと、`WasmInvalidHandleException` が発生します（"Handle ... is stale"）。

## ビルド時の処理

CCK でビルドすると、`WasmBuildProcessor` がすべての `WasmBehaviour` と `CCKWasmProjectDescriptor` に列挙されたスクリプトを集め、`WasmModule.csproj` を生成します。その後、`dotnet publish` を実行し、`Assets/WasmModule.wasm` をルートの `WasmVMAnchor` に保持します。各段階の詳細は[ビルドパイプライン](build-pipeline.md)を参照してください。

## 参照元

| 型 | 担当する処理 |
| --- | --- |
| `WasmManager` | `Config`、`Engine`、両方のリンカー、エポックタイマースレッドを管理します。 |
| `BindingManager` | `BindWorld`、`BindProp`、`BindManualShared` でバインディングを登録します。 |
| `RegisterBindings` | 型ごとに `BindWorld` または `BindProp` を呼び出して登録します。 |
| `WasmVM` | Store、モジュールキャッシュ、計算時間の割り当て、スタブの補完を管理します。 |
| `WasmAccessManager` | ハンドルのテーブル管理とスコープの解決を行います。 |
| `WasmScriptingBridge` | コンテンツ種別ごとに使うリンカーを選びます。 |

## 関連ページ

[ランタイムのライフサイクル](runtime-lifecycle.md)ではモジュールのロードから破棄までを、[権限](permissions.md)では各バインディングのオーナーとスコープのチェックを説明します。計算時間の上限、ガード、割り当て上限は[制限](limits.md)を参照してください。
