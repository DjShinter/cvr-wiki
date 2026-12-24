---
title: API リファレンス
description: CVR の WASM スクリプトで利用できる API とインポートの命名規則、ワールドとプロップ・アバターのバインディングの違いを解説します。
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

C# スクリプトから Unity の型や一部の CVR の型（`CVR.Player`、`CVR.Prop`、`WasmScripting.Networking` など）のメンバーを呼び出すと、その呼び出しはコンパイル時に WASM のインポートになります。ゲームは、ワールドスクリプトのインポートをワールド用リンカーで、プロップとアバターのインポートをプロップ用リンカーで解決します。ワールド用リンカーには、プロップ用リンカーの全バインディングに加えて、オブジェクトの作成、レンダリングや物理演算のグローバル状態を扱う機能、コンピュート処理、`Input`、World、WorldSettings、WorldPermissions、FileStorage の各 API が用意されています。

ここで扱うのは、CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）と、ゲームの public-scripting 2026-12-08 版（ビルド 27217775、スクリプティング対応の安定版 2026.4.0）の組み合わせです。

## API の参照先 [#pages-in-this-section]

| ページ | 内容 |
| --- | --- |
| [バインディング一覧](bindings-surface.mdx) | バインドされているすべての Unity の型を名前空間別に掲載し、ワールドとプロップでの利用可否を示します。 |
| [CVR のホスト関数](cvr-bindings.md) | `CVR` モジュールのすべてのインポートを API 別に掲載し、アクセスチェックを示します。 |
| [LocalPlayer.CharacterController](character-controller.md) | ローカルプレイヤーの移動、重力、ジャンプ、テレポートを扱います。 |
| [UnityEngine の公開 API](unity-surface.md) | よく使う Unity の型とその使い方を説明します。 |
| [公開されていない API](not-exposed.md) | サンドボックスで使えない API と代替手段を紹介します。 |
| [利用できる属性](available-attributes.md) | WASM ツールチェーンが認識する属性を紹介します。 |
| [BufferReader と BufferWriter](buffer-reader-writer.md) | ネットワークメッセージやファイルに保存するデータをバイト列にまとめる機能を説明します。 |
| [CVR の入力](cvr-input.md) | `CVR.CVRInput` でローカルプレイヤーの入力を読み取り、上書きする方法を説明します。 |
| [CVR のカメラ](cvr-camera.md) | `CVR.CVRCamera` のスタブと、このビルドでの動作を説明します。 |
| [ワールド設定](world-settings.md) | `CVR.WorldSettings` で、ローカル側でのプロップやプレイヤーの表示を制御します。 |

## ゲーム側での呼び出しの流れ [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

CCK の WASM モジュールに含まれるシムを使ってスクリプトをコンパイルすると、Unity や CVR のメンバーへの呼び出しが、モジュール名 `UnityEngine`、インポート名 `Transform_set_position_1` といった形の WASM インポートになります。ゲーム側でインポートを受け持つのは、ワールド用リンカーまたはプロップ用リンカーに登録されたホストのデリゲートです。デリゲートは `WasmAccessManager.CheckAccess` でオーナーマスク、スコープマスク、対象オブジェクトのスコープを照合してから、対応する Unity や CVR のメンバーを呼び出します。

ゲスト側のシムは、CCK がビルド時にダウンロードする WASM モジュールに含まれています。ホスト側では、型ごとに `WasmScripting.Bindings.<Namespace>.<Type>Links` という形式でクラスを生成します。たとえば `WasmScripting.Bindings.UnityEngine.TransformLinks` が該当し、こうしたクラスは CCK とゲームの両方の `Assembly-CSharp.dll` に含まれます。一部の Unity バインディングは `WasmScripting.Bindings.Manual` に手書きで定義されており、CVR の API は `WasmScripting.PlayerBindings` などのバインダークラスに定義されています。

## インポートの命名規則 [#import-naming]

インポートが属する WASM モジュールの名前は、バインド対象の型が属する C# の名前空間に由来します。Unity の API では `UnityEngine`、`UnityEngine.AI`、`UnityEngine.Animations`、`UnityEngine.EventSystems`、`UnityEngine.Playables`、`UnityEngine.Rendering`、`UnityEngine.UI`、`Unity.AI.Navigation`、`TMPro`、CVR の API では `CVR` を使います。インポート名の形式は、メンバーの種類に応じて次のように決まります。

| 形式 | 例 | 意味 |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | メソッドです。`<n>` はオーバーロードの番号です。 |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | プロパティのゲッターです。 |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | プロパティのセッターです。 |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | コンストラクターです。 |

入れ子になった型の名前は、`ParticleSystem_MainModule` のように、外側と内側の型名をアンダースコアでつなぎます。インポート名はシムが生成するため、直接確認するのは、ビルドログやトラップのメッセージ、[バインディングデータ](bindings-surface.mdx)を読むときに限られます。

## ワールド用リンカーとプロップ用リンカー [#world-linker-versus-prop-linker]

起動時に `WasmManager` が作成する 2 つのリンカーは、1 つの `Engine` を共有する `Linker` オブジェクトです。バインディングは、`BindingManager.BindWorld` がワールド用リンカーに、`BindingManager.BindProp` がプロップ用リンカーに登録します。コンテンツの読み込み時には、`WasmScriptingBridge` がワールドのモジュールを `WasmManager.WorldLinker` で、アバターやプロップのモジュールを `WasmManager.PropLinker` でインスタンス化します。

| バインディングの分類 | ワールドスクリプト | プロップスクリプト | アバタースクリプト |
| --- | --- | --- | --- |
| 自動生成された Unity バインディング（ほとんどの型） | 可 | アクセスチェックに通れば可 | 例外が発生します（表の後の説明を参照） |
| `Input`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`AvatarBuilder`、`RenderParams` のコンストラクター、`Graphics` の呼び出し（引数が 12 個の `DrawMeshInstanced` オーバーロードを除く） | 可 | 不可（スタブ） | 不可（スタブ） |
| 共通の型にあるワールド専用メンバー（オブジェクトのコンストラクター、グローバル状態のセッター、直接レンダリング） | 可 | 不可（スタブ） | 不可（スタブ） |
| `Object.Instantiate`、`GameObject.AddComponent`（手書きのバインディング） | 可 | 不可（スタブ） | 不可（スタブ） |
| Unity 2022 の互換インポート（`Rigidbody.velocity`、`drag`、`PhysicMaterial`、`Object.GetInstanceID` など。[互換インポート](unity-surface.md#compatibility-imports)を参照） | 可 | アクセスチェックに通れば可 | 例外が発生します |
| `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`（手書きのバインディング、アクセスチェックなし） | 可 | 可 | 可 |
| `Object.Destroy`、`GameObject.GetComponent*`（手書きのバインディング） | 可 | アクセスチェックに通れば可 | 例外が発生します |
| `CVR` の Player、Avatar、AvatarPoint、LocalPlayer、LocalPlayer.CharacterController、Networking、Portal、Prop、WasmUtils | 可 | 可 | 可（表の後の説明を参照） |
| `CVR` の World、WorldSettings、WorldPermissions、FileStorage | 可（`World` の全メンバーで `NotImplementedException` が発生します） | 不可（スタブ） | 不可（スタブ） |

ワールド用とプロップ用の両方のリンカーで扱う型でも、オブジェクトの作成やグローバル状態の変更を行う Unity のメンバーは、ワールド専用です。該当するメンバーには、`new GameObject()`、`new Material()`、`new Mesh()`、`new Texture2D()`（1 つのオーバーロードを除く）、`new RenderTexture()`、`new AnimationClip()`、`RenderTexture.GetTemporary`、`Sprite.Create`、`RenderSettings` の全セッター、`Shader.SetGlobal*`、`Physics.gravity`、`Time.timeScale`、`Random.InitState`、`QualitySettings` のシャドウ設定のセッター、`NavMesh.AddNavMeshData`、`NavMeshSurface.BuildNavMesh`、`Camera.Render`、コマンドバッファーのメソッドなどがあります。該当するメンバーは、[バインディング一覧](bindings-surface.mdx)で型ごとに確認できます。

ワールド専用の関数をインポートしていても、プロップやアバターのモジュールは読み込めます。インスタンス化の前に `WasmVM.FillNonLinkedWithEmptyStubs` が、リンカーで解決できなかったすべてのインポートを、戻り値をゼロで初期化する空のスタブで補うためです。その呼び出しでは処理が行われず、例外も発生せずに、`0`、`false`、各フィールドがゼロの構造体、または空文字列が返ります。オブジェクトを返す呼び出しではハンドル `0` が返りますが、null を表すハンドルは `-1` だけです。モジュールはスタブの戻り値を非 null のオブジェクトとしてラップするため、目的のオブジェクトが取得できていなくても null チェックでは検出できません。

このゲームビルドで `CVRScriptContext` がルートとして認識するのは、`CVRSpawnable`（プロップ）と `CVRWorld`（ワールド）だけなので、アバターのルートではオブジェクトコンテキストもオーナーコンテキストも `None` になります。`CheckAccess` が通るには、オーナーマスクとスクリプトのオーナーコンテキストに共通するビットが必要ですが、`None` には共通するビットがありません。このため、アバタースクリプトでは、対象を問わない場合も含め、アクセスチェックを行うバインディングを呼び出すと必ず `WasmAccessDeniedException` が発生します。該当するのは、`Debug.Log`、`Debug.LogWarning`、`Debug.LogError`、`Object.GetHashCode`、`Object.ToString` を除くすべての Unity メンバーと、CVR の状態を変更するすべての関数です。一方、アクセスチェックを行わない `Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` のゲッターや、`LocalPlayer.CharacterController` のゲッター、`Networking.SendMessage` をはじめとする `Networking` の関数、`WasmUtils.GetOwnerContext` は動作します。アバターで動作するメンバーは、バインドされているもののうち約 137 個で、[型リファレンス](types/)で個別に確認できます。`Vector3`、`Quaternion`、`Mathf` での計算のようにホストを一切呼び出さないコードは、モジュール内で処理が完結するため、どのコンテンツ種別でも動作します。

## アクセスチェック [#access-checks]

アクセスの可否を判定する `CheckAccess` には、必要なオーナーマスクとスコープマスク、それに対象オブジェクトのスコープを渡します。コンテンツ種別による区別はリンカーの使い分けで済んでいるため、オブジェクトコンテキストはここでの判定に使いません。

| 判定項目 | 値 | 値の決まり方 |
| --- | --- | --- |
| オーナー | `Self`、`Other`、`Any` | プロップは、スポーンしたプレイヤーのクライアントでは `Self`、それ以外では `Other` です。ワールドは `Any`、アバターは `None` です。 |
| スコープ | `Self`、`ExternalContent`、`GameInternal`、`Any` | ハンドルごとに決まります。自分のコンテンツ内なら `Self`、コンテンツ外なら `ExternalContent`、プレハブアセットなら `None` です。 |

Unity のゲッターは通常、スコープとして `Self | ExternalContent` を、セッターは `Self` を要求するため、ほかのコンテンツからも値を読み取れますが、変更できるのはスクリプトが属するコンテンツだけです。静的メンバーや値型のメンバーには通常、操作対象となるオブジェクトがなく、アクセスチェックで確認するのはオーナーコンテキストだけです。このため、ワールドとプロップのスクリプトでは常にチェックを通過し、アバターではこの場合も例外が発生します。型ごとのページでは、このチェックを「対象を問わない」と表記します。判定の詳細は[権限](../permissions.md)で確認できます。

## 表の各列 [#reading-the-tables]

| 列 | 意味 |
| --- | --- |
| インポート | `CVR` モジュール内の名前です。モジュールの接頭辞は含みません。 |
| オーナー／スコープ | `CheckAccess` に渡すマスクです。`none` は、そのバインディングが `CheckAccess` を呼び出さないことを示します。 |

シグネチャの表記には WASM の型を使います。`i32` は 32 ビット値で、ゲストメモリ内のアドレスを指すポインターやデータの長さにも使われます。オブジェクトのハンドルには 64 ビット値の `i64` を使い、浮動小数点数には `f32` または `f64` を使います。

## ハンドルとメモリ [#handles-and-memory]

ゲストとホストの間では、ホスト側のオブジェクトを 64 ビットのハンドルでやり取りします。ハンドルの下位 32 ビットがスロットのインデックス、上位 32 ビットがバージョンで、オブジェクトとの対応表は `WasmAccessManager` が管理します。

ハンドルはポインターではないため、演算に使ったり永続化したりしてはいけません。スロットが解放されるとバージョンが変わるため、解放前のハンドルを使うと `WasmInvalidHandleException`（「Handle ... is stale」）が発生します。null を表すハンドルは `-1` です。

文字列や配列など長さが一定でない結果を返す際、ホストはゲストのエクスポート `scripting_alloc(size)` を呼び出してバッファーを確保し、結果を書き込んだうえで、ポインターと長さを返します。ホストで発生した例外は `scripting_raise_exception` を介してゲスト側でスローされるため、C# の `try` と `catch` で処理できます。

## 実装の参照先 [#source]

| 型 | 関連メンバー |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`、`BindProp`、`BindManualShared`。 |
| `WasmManager` | `WorldLinker`、`PropLinker`。 |
| `WasmScriptingBridge` | コンテンツ種別ごとに使用するリンカーを決めます。 |
| `CVRScriptContext` | オブジェクトコンテキストとオーナーコンテキストを解決します。 |
| `WasmAccessManager` | ハンドルの管理、スコープの解決、`CheckAccess`。 |
| `RegisterBindings` | `RegisterWorld` と `RegisterProp`。 |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | Unity 2022 の互換インポートを両方のリンカーに登録します。 |

## 関連ページ [#related]

実行環境の構成は[アーキテクチャ](../architecture.md)、呼び出しの可否を決める条件は[権限](../permissions.md)、実行時の上限は[制限](../limits.md)で確認できます。
