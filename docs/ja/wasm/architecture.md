---
title: アーキテクチャ
description: CVR に組み込まれた Wasmtime で、ホストバインディングをワールド用とプロップ用のリンカーに分け、コンテンツのルートごとに Store を割り当てる仕組みを説明します。
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

CVR はセッションごとに、共有の Wasmtime `Engine` を 1 つと、ワールド用・プロップ用の `Linker` を 1 つずつ作ります。ワールドのモジュールはワールド用リンカーでインスタンス化し、プロップとアバターには、ワールド専用のインポートを省いたプロップ用リンカーを使います。コンパイル済みモジュールがあるコンテンツでは、ルートごとに専用の `Store` と `Instance` を割り当て、呼び出しがミリ秒単位の計算時間の上限を超えると、Wasmtime のエポックを使って中断します。ここでは、同じ呼び出しでもワールドとプロップで動作が異なる理由と、モジュールからホストオブジェクトを参照するためのハンドルの仕組みを説明します。

## レイヤー [#layers]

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

## WasmManager の共有オブジェクト [#shared-objects-wasmmanager]

プロセス全体で使う Wasmtime の共有オブジェクトは、`WasmManager` が管理します。

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

`Awake()` が作成する `Config` では、エポックによる中断、参照型、複数の戻り値、バルクメモリ、デバッグ情報、SIMD、WASM の例外を有効にし、WASM のスレッド機能は常に無効にします。続いて `Engine` と 2 つのリンカーを作り、例外テーブルを登録したあと（`BindingManager.Initialize`）、各リンカーにバインディングを登録して、バックグラウンドで `WasmEpochTimer` スレッドを起動します。Windows では、割り当てられた計算時間を正確に測れるよう、システムタイマーの分解能も 1 ms に上げます。

Wasmtime のラッパーには CVR 独自の `CVR.Wasmtime` アセンブリ（`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`）を使い、`win-x64` と `android-aarch64` 向けのネイティブランタイムは `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/` に置かれています。以前の CCK が同梱していたのは `Wasmtime.Dotnet` 34.0.2 パッケージです。

## ワールド用とプロップ用のリンカー [#two-linkers-world-and-prop]

リンカーにバインディングを登録する `WasmScripting.BindingManager` は、ゲームにも CCK にも含まれています。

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

`BindProp` で行うのは、ワールド用と同じスタブの登録と、`RegisterBindings.RegisterProp`、`BindManualShared` の呼び出しだけです。`BindManualShared` は両方のリンカーに `Debug.Log*`、`Object.Destroy*`、`GameObject.GetComponent*` と共通の CVR API を登録します。共通の CVR API には Player、Avatar、AvatarPoint、LocalPlayer、LocalPlayer.CharacterController、Networking、Portal、Prop、WasmUtils の補助機能が含まれます。

VM が使うリンカーは、コンテンツ種別に応じて `WasmScriptingBridge` が選びます。

| コンテンツ | ロード時の処理 | リンカー |
| --- | --- | --- |
| ワールド | ワールドのシーンをロードした後の `SetupWasmInScene` | `WasmManager.WorldLinker` |
| プロップ | `SetupWasmOnGameObject`（コンテンツのロード処理） | `WasmManager.PropLinker` |
| アバター | `SetupWasmOnGameObject`（コンテンツのロード処理） | `WasmManager.PropLinker` |

ブリッジは、選択したリンカーを `WasmVM.Setup` に渡します。CCK のエディター内テストモードでも、`CVRAssetInfo.type` を基に同じ規則でリンカーを選びます（`WasmScripting.WasmVM`）。

### ワールド用リンカーの専用機能 [#what-only-the-world-linker-has]

| 分類 | メンバー |
| --- | --- |
| バインダー全体 | `Input`、`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`。互換インポートによって、`Graphics.DrawMeshInstanced` のオーバーロード 1 つと `RenderParams.lightProbeProxyVolume` はプロップ用リンカーにも登録されます。 |
| オブジェクトの生成 | `Object.Instantiate*`、`GameObject.AddComponent`、`new GameObject`、`new Material`、`new Mesh`、`new Texture2D`（1 つのオーバーロードを除く）、`new RenderTexture` などのコンストラクター、`RenderTexture.GetTemporary`、`Sprite.Create`、`AudioClip.Create`。 |
| グローバル状態のセッター | `RenderSettings.*` のセッター、`Shader.SetGlobal*`、`Physics.gravity`、`Physics2D.gravity`、`Time.timeScale`、`QualitySettings` のシャドウ設定、`Random.InitState`、`NavMesh` データとリンクの登録、`NavMeshSurface.BuildNavMesh`。 |
| 直接レンダリング | `Camera.Render*`、カメラのコマンドバッファー、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels`、`GraphicsBuffer.SetData` と `GetData`。 |
| CVR API | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage`。 |

型ごとの内訳は[バインディング一覧](api/bindings-surface.mdx)と [UnityEngine の公開 API](api/unity-surface.md)に記載しています。

プロップやアバターのモジュールがワールド専用の関数をインポートしても、`WasmVM.FillNonLinkedWithEmptyStubs` が未解決の関数インポートをすべてゼロ値を返すスタブで補うため、リンクは成功します。呼び出しても関数の処理は行われず、戻り値の型に応じて `0`、`false`、`default` のいずれかが返ります。オブジェクトを返す関数ではハンドル `0` が返り、null を表すのは `-1` だけなので、モジュールはそのハンドルを null でないオブジェクトとしてラップします。このため、プロップからワールド専用の関数を呼び出すと、戻り値を受け取れても、そのオブジェクトを後で使う段階で失敗することがあります。

## 自動生成と手書きのバインディング [#generated-and-hand-written-bindings]

Unity へのバインディングは、型ごとに 1 つのクラスとして `WasmScripting.Bindings.<Namespace>` に自動生成され、ゲームと CCK の両方の `Assembly-CSharp.dll` に含まれます。該当するクラスには、たとえば `WasmScripting.Bindings.UnityEngine.TransformLinks`、`WasmScripting.Bindings.UnityEngine.UI.ImageLinks`、`WasmScripting.Bindings.TMPro.TMP_TextLinks`、`WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks` があります。どのクラスにも `BindWorld` と `BindProp` が用意されており、`WasmScripting.Bindings.RegisterBindings` がリンカーに応じて、各型でどちらか一方を呼び出します。

特別なマーシャリングやアクセス制御が必要な呼び出しには、`WasmScripting.Bindings.Manual` にある `DebugLinks`、`ObjectLinks`、`GameObjectLinks`、`GraphicsBufferLinks` の手書きのバインディングを使います。CVR のバインディングも `WasmScripting.PlayerBindings`、`PropBindings`、`WorldBindings` などすべて手書きで、CCK にも対応するクラスが含まれています。

影響が大きい Unity の呼び出しでは、`WasmEngineGuards`、`WasmGlobalStateGuards`、`WasmShaderGuards`、`WasmTextureGuards`、`WasmInputGate` といったガードクラスが引数を検証し、値を許容範囲に収めます。各ガードの制限は[ガードの一覧](limits.md#guards)で確認できます。

ゲームには Unity 2022 の互換バインダー `WasmScripting.Bindings.Legacy2022.Legacy2022Links` もあります。`RegisterWorld` と `RegisterProp` はどちらも、リンカーで同名の定義の上書きを許可したうえで、最後にこのバインダーを呼び出します。両方のリンカーに同じバインディングが登録され、CCK のモジュールが引き続き使う旧来のインポート名（`Rigidbody_get_velocity_1`、`PhysicMaterial_*`、`Object_fn_GetInstanceID_1` と、ほかに約 130 個）に対して、対応する Unity 6 のメンバーが呼び出されます。対象の名前は[互換インポート](api/unity-surface.md#compatibility-imports)で確認できます。

インポート名は `<Type>_<kind>_<Member>_<overload>` の形式で、`Transform_get_position_1`、`Transform_set_position_1`、`Transform_fn_Find_1`、`GameObject_ctor_2` などがその例です。CVR の API はインポートモジュール `CVR`（関数名の例は `Player_fn_GetUserId_1`）を使い、Unity の API は `UnityEngine` や `TMPro` のように、名前空間と同名のモジュールを使います。

## コンテンツのルートごとの WasmVM [#per-root-runtime-wasmvm]

`WasmVMAnchor` が付いたルートには、`WasmVM` コンポーネントが 1 つ割り当てられます。`WasmVM` が保持する `Module` は、モジュールのバイト列のハッシュが一致すればディスク上のキャッシュからロードします。VM はさらに、`Store` を共有の `Engine` 上に作成し、`Instance` を `linker.Instantiate(store, module)` で生成して保持します。VM が持つ `VMData` には、`WasmAccessManager`、ゲストの `memory` と 2 つのエクスポート（`scripting_alloc` と `scripting_raise_exception`）、VM への逆参照が入ります。

`VMData.Current` はスレッドごとに値が分かれる静的フィールドで、VM がゲストを呼び出すたびに直前に設定し、すべてのバインディングがその値を読み取ります。バインディングをメインスレッド以外で実行すると、`InvalidOperationException` が発生します（`WasmBindingUtils.ThrowIfNotMainThread`）。

## 計算時間の上限による中断 [#preemption]

`WasmVM.StartEpochTimer` は、その VM の計算時間バケットから今回の呼び出しに使える時間をミリ秒単位で求め、`WasmManager.StartEpochTimer(store, budgetMs)` を呼び出して、ストアのエポック期限を 1 に設定し、タイマースレッドを起こします。割り当てた時間が過ぎてもゲスト側で処理が続いていれば、タイマースレッドが `Engine.IncrementEpoch()` を呼び出し、ゲストでトラップが発生します。計算時間バケットの容量はワールドのほうがプロップやアバターより大きく、具体的な値は[計算時間の上限](limits.md#compute-budget)で確認できます。

## オブジェクトハンドル [#object-handles]

ABI を介してホストオブジェクトをやり取りするときは、`WasmAccessManager` が作る 64 ビットのハンドルを渡します。下位 32 ビットでスロットのインデックス、上位 32 ビットでバージョンを表し、`-1` は null ハンドルとして扱います。各スロットには、オブジェクトをラップした時点でのスコープ（`Self`、`ExternalContent` など）も記録します。参照先のオブジェクトが破棄されたり置き換えられたりしたあとにそのハンドルを使うと、`WasmInvalidHandleException` が発生します（「Handle ... is stale」）。

## ビルド時の処理 [#build-time-summary]

CCK のビルドでは、`WasmBuildProcessor` がすべての `WasmBehaviour` と `CCKWasmProjectDescriptor` に登録されたスクリプトを収集し、`WasmModule.csproj` を生成します。続いて `dotnet publish` を実行し、生成された `Assets/WasmModule.wasm` をルートの `WasmVMAnchor` に保持します。各工程の詳細は[ビルドパイプライン](build-pipeline.md)に記載しています。

## 実装の参照先 [#source]

| 型 | 担当する処理 |
| --- | --- |
| `WasmManager` | `Config`、`Engine`、両方のリンカー、エポックタイマースレッドを管理します。 |
| `BindingManager` | `BindWorld`、`BindProp`、`BindManualShared` でバインディングを登録します。 |
| `RegisterBindings` | 型ごとに `BindWorld` または `BindProp` を呼び出して登録します。 |
| `WasmVM` | Store、モジュールキャッシュ、計算時間の割り当て、スタブの補完を管理します。 |
| `WasmAccessManager` | ハンドルのテーブル管理とスコープの解決を行います。 |
| `WasmScriptingBridge` | コンテンツ種別ごとに使うリンカーを選びます。 |

## 関連ページ [#related]

モジュールのロードから終了処理までの流れは[ランタイムのライフサイクル](runtime-lifecycle.md)、各バインディングでのオーナーとスコープの判定は[権限](permissions.md)で説明しています。計算時間の上限、ガード、割り当て上限は[制限](limits.md)にまとまっています。
