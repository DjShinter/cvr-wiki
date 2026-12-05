---
title: API リファレンス
description: CVR の WASM スクリプトから呼び出せる API、インポートの命名規則、ワールド、プロップ、アバターで利用できるバインディングの違いを説明します。
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

C# スクリプトからは、Unity の型と一部の CVR の型（`CVR.Player`、`CVR.Prop`、`WasmScripting.Networking` など）を呼び出せます。それぞれの呼び出しは WASM のインポートにコンパイルされます。ゲームはワールドスクリプトにはワールド用リンカーを、プロップとアバターにはプロップ用リンカーを使ってインポートを解決します。ワールド用リンカーには、プロップ用リンカーのすべての機能に加え、オブジェクトの作成、レンダリングや物理演算のグローバル状態、コンピュート処理、`Input`、World、WorldSettings、WorldPermissions、FileStorage の各 API があります。

このセクションは、CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）とゲームの public-scripting 2026-11-28 版（ビルド 27001621）の組み合わせを対象にしています。

## このセクションのページ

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

## 呼び出しがゲームに届くまで

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

スクリプトは CCK の WASM モジュールにあるシムを使ってコンパイルします。シムは Unity や CVR の各メンバーを WASM のインポートに変換します。たとえば、モジュール名は `UnityEngine`、インポート名は `Transform_set_position_1` です。ゲーム側では、ワールド用またはプロップ用リンカーのホスト側のデリゲートがそのインポートを受け持ちます。デリゲートは `WasmAccessManager.CheckAccess` でオーナー、スコープ、対象のスコープを確認してから、Unity や CVR のメンバーを実際に呼び出します。

ゲスト側のシムは、CCK がビルド時にダウンロードする WASM モジュールに含まれます。ホスト側は型ごとに `WasmScripting.Bindings.<Namespace>.<Type>Links` 形式のクラスとして生成されます。たとえば `WasmScripting.Bindings.UnityEngine.TransformLinks` です。これらのクラスは `Assembly-CSharp.dll` にあり、CCK とゲームの両方に含まれます。一部の Unity バインディングは `WasmScripting.Bindings.Manual` に手書きで定義されています。CVR の API は `WasmScripting.PlayerBindings` などのバインダークラスにあります。

## インポートの命名規則

各インポートは、バインド対象の型の C# 名前空間にちなんだ名前の WASM モジュールに属します。`UnityEngine`、`UnityEngine.AI`、`UnityEngine.Animations`、`UnityEngine.EventSystems`、`UnityEngine.Playables`、`UnityEngine.Rendering`、`UnityEngine.UI`、`Unity.AI.Navigation`、`TMPro` があり、CVR の API には `CVR` を使います。インポート名は次の形式に従います。

| 形式 | 例 | 意味 |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | メソッドです。`<n>` はオーバーロードの番号です。 |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | プロパティのゲッターです。 |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | プロパティのセッターです。 |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | コンストラクターです。 |

入れ子の型では、型名をアンダースコアでつなぎます（`ParticleSystem_MainModule`）。シムが名前を生成するので、これらの名前を目にするのは、ビルドログ、トラップのメッセージ、[バインディングデータ](bindings-surface.mdx)を読むときです。

## ワールド用リンカーとプロップ用リンカー

起動時に `WasmManager` は、1 つの `Engine` を共有する 2 つの `Linker` オブジェクトを作成します。`BindingManager.BindWorld` がワールド用リンカーに、`BindingManager.BindProp` がプロップ用リンカーにバインディングを登録します。コンテンツを読み込むとき、`WasmScriptingBridge` はワールドのモジュールを `WasmManager.WorldLinker` で、アバターとプロップのモジュールを `WasmManager.PropLinker` でインスタンス化します。

| バインディングの分類 | ワールドスクリプト | プロップスクリプト | アバタースクリプト |
| --- | --- | --- | --- |
| 自動生成された Unity バインディング（ほとんどの型） | 可 | アクセスチェックに通れば可 | 例外が発生します（表の後の説明を参照） |
| `Input`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`AvatarBuilder`、`RenderParams` のコンストラクター、`Graphics` のすべての呼び出し | 可 | 不可（スタブ） | 不可（スタブ） |
| 共通の型にあるワールド専用メンバー（オブジェクトのコンストラクター、グローバル状態のセッター、直接レンダリング） | 可 | 不可（スタブ） | 不可（スタブ） |
| `Object.Instantiate`、`GameObject.AddComponent`（手書きのバインディング） | 可 | 不可（スタブ） | 不可（スタブ） |
| `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`（手書きのバインディング、アクセスチェックなし） | 可 | 可 | 可 |
| `Object.Destroy`、`GameObject.GetComponent*`（手書きのバインディング） | 可 | アクセスチェックに通れば可 | 例外が発生します |
| `CVR` の Player、Avatar、AvatarPoint、LocalPlayer、LocalPlayer.CharacterController、Networking、Portal、Prop、WasmUtils | 可 | 可 | 可（表の後の説明を参照） |
| `CVR` の World、WorldSettings、WorldPermissions、FileStorage | 可（`World` の全メンバーで `NotImplementedException` が発生します） | 不可（スタブ） | 不可（スタブ） |

ワールドとプロップに共通する型でも、オブジェクトを作成したりグローバル状態を変更したりする Unity のメンバーはワールド専用です。たとえば `new GameObject()`、`new Material()`、`new Mesh()`、`new Texture2D()`、`new RenderTexture()`、`new AnimationClip()`、`RenderTexture.GetTemporary`、`Sprite.Create`、`RenderSettings` の全セッター、`Shader.SetGlobal*`、`Physics.gravity`、`Time.timeScale`、`Random.InitState`、`QualitySettings` の影に関するセッター、`NavMesh.AddNavMeshData`、`NavMeshSurface.BuildNavMesh`、`Camera.Render`、コマンドバッファーのメソッドが該当します。[バインディング一覧](bindings-surface.mdx)で型ごとに確認できます。

プロップやアバターのモジュールがワールド専用の関数をインポートしていても、読み込みは成功します。インスタンス化の前に、`WasmVM.FillNonLinkedWithEmptyStubs` が、解決できなかったインポートを戻り値をゼロで埋めるスタブとして定義します。呼び出しても何も実行されず、`0`、`false`、各フィールドがゼロの構造体、または空文字列が返ります。例外は発生しません。オブジェクトを返す呼び出しには注意が必要です。スタブが返したハンドル `0` は、モジュール内で null ではないオブジェクトに包まれます（null を表すのは `-1` のみです）。そのため、null チェックでは目的のオブジェクトを取得できなかったことを検出できません。

このゲームビルドで `CVRScriptContext` が認識するルートは、`CVRSpawnable`（Prop）と `CVRWorld`（World）だけです。アバターのルートから解決されるオブジェクトコンテキストとオーナーコンテキストは、どちらも `None` になります。`CheckAccess` は、オーナーマスクとスクリプトのオーナーコンテキストに共通するビットがあることを要求します。`None` には該当するビットがないので、対象を問わないチェックでも、アバタースクリプトではアクセスチェックを行うすべてのバインディングで `WasmAccessDeniedException` が発生します。これには `Debug.Log`、`Debug.LogWarning`、`Debug.LogError`、`Object.GetHashCode`、`Object.ToString` を除くすべての Unity メンバーと、CVR の状態を変更するすべての関数が該当します。チェックのないメンバーは動作します。`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal` のゲッター、`LocalPlayer.CharacterController` のゲッター、`Networking.SendMessage` を含む `Networking` の呼び出し、`WasmUtils.GetOwnerContext` などです。バインドされているメンバーのうち約 137 個がアバターで動作し、[型リファレンス](types/)で個別に確認できます。`Vector3`、`Quaternion`、`Mathf` の演算のようにホストを一切呼び出さないコードは、モジュール内で実行されるため、どのコンテンツ種別でも動作します。

## アクセスチェック

`CheckAccess` は、必要なオーナーマスク、必要なスコープマスク、対象オブジェクトのスコープの 3 つを引数に取ります。オブジェクトコンテキストによる区別は、前述のリンカーの使い分けで行います。

| 判定項目 | 値 | 値の決まり方 |
| --- | --- | --- |
| オーナー | `Self`、`Other`、`Any` | プロップは、スポーンしたプレイヤーのクライアントでは `Self`、それ以外では `Other` です。ワールドは `Any`、アバターは `None` です。 |
| スコープ | `Self`、`ExternalContent`、`GameInternal`、`Any` | ハンドルごとに決まります。自分のコンテンツ内なら `Self`、コンテンツ外なら `ExternalContent`、プレハブアセットなら `None` です。 |

一般的な Unity のゲッターはスコープ `Self | ExternalContent` を、セッターは `Self` を要求します。他のコンテンツからも値を読み取れますが、変更できるのは自分のコンテンツだけです。静的メンバーや値型のメンバーには、通常、対象オブジェクトがありません。アクセスチェックはオーナーコンテキストだけを確認するので、ワールドやプロップのスクリプトでは通りますが、アバタースクリプトでは例外が発生します。型ごとのページでは、これを「対象を問わない」と表記します。詳しくは[権限](../permissions.md)を参照してください。

## 表の読み方

| 列 | 意味 |
| --- | --- |
| インポート | `CVR` モジュール内の名前です。モジュールの接頭辞は含みません。 |
| オーナー／スコープ | `CheckAccess` に渡すマスクです。`none` は、そのバインディングが `CheckAccess` を呼び出さないことを示します。 |

シグネチャには WASM の型を使います。`i32` は 32 ビット値で、ゲストメモリのポインターや長さにも使います。`i64` は 64 ビット値で、オブジェクトのハンドルに使います。`f32` と `f64` は浮動小数点型です。

## ハンドルとメモリ

ホストのオブジェクトは、64 ビットのハンドルとしてゲストとの境界を越えます。ハンドルの下位 32 ビットにはスロットのインデックス、上位 32 ビットにはバージョンが入ります。対応表は `WasmAccessManager` にあります。

ハンドルを使ったポインター演算や、ハンドルの永続化は避けてください。スロットが解放されるとバージョンが変わり、古いハンドルを使うと `WasmInvalidHandleException`（「Handle ... is stale」）が発生します。`-1` は null ハンドルです。

文字列や配列など長さが変わる結果を返すときは、ホストがゲストのエクスポート `scripting_alloc(size)` を呼び出し、受け取ったバッファーに書き込んでからポインターと長さを返します。ホスト側の例外は `scripting_raise_exception` を通じてゲスト側で発生するため、C# の `try`／`catch` で処理できます。

## 参照元

| 型 | 関連メンバー |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`、`BindProp`、`BindManualShared`。 |
| `WasmManager` | `WorldLinker`、`PropLinker`。 |
| `WasmScriptingBridge` | コンテンツ種別ごとに使用するリンカーを決めます。 |
| `CVRScriptContext` | オブジェクトコンテキストとオーナーコンテキストを解決します。 |
| `WasmAccessManager` | ハンドルの管理、スコープの解決、`CheckAccess`。 |
| `RegisterBindings` | `RegisterWorld` と `RegisterProp`。 |

## 関連ページ

[アーキテクチャ](../architecture.md)、[権限](../permissions.md)、[制限](../limits.md)を参照してください。
