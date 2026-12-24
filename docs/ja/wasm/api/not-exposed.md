---
title: 公開されていない API
description: CCK 4.0.3-Preview.2-WASM の CVR 用 WASM スクリプトで利用できない API を、呼び出した場合の動作や代替手段とあわせて解説します。
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "44e37b56b9ce"
---

WASM スクリプトから利用できる API は、バインダーが用意されている Unity の型、`CVR` のホスト関数、一部の WASI スタブに限られます。この範囲に含まれない API を使うと、ゲストランタイムを参照してコンパイルする段階で失敗するか、呼び出し先がゼロ値を返すだけの空のスタブになります。ここでは、よく遭遇する制限と、それぞれの代替手段を取り上げます。

## 未公開 API の呼び出し時の動作 [#how-a-missing-api-behaves]

公開 API は許可リスト方式で、コンテンツに割り当てられたリンカーに対応するインポートが定義されている場合に限り、呼び出しが機能します。インポートを定義するのは、`WasmScripting.Bindings.*` にある自動生成の Unity バインダー（[バインディング一覧](bindings-surface.mdx)）、`CVR` のホスト関数（[CVR のホスト関数](cvr-bindings.md)）、`WasmStubs` にある WASI とランタイムのスタブです。

モジュールが必要とするインポートがリンカーにない場合は、インスタンス化の前に `WasmVM.FillNonLinkedWithEmptyStubs` が空のスタブで補います。スタブは戻り値をゼロで初期化するため、呼び出しても例外は発生せず、`0`、`false`、各フィールドがゼロの構造体、または空文字列が返ります。オブジェクトを返す呼び出しではハンドル `0` が返りますが、null を表すハンドルは `-1` だけなので、モジュールはこの戻り値を非 null のオブジェクトとしてラップします。そのため、null チェックではスタブの戻り値を検出できません。ワールド専用の関数はプロップ用リンカーに定義されていないので、アバターやプロップのスクリプトから呼び出した場合も同様です。リンカーの違いは、[UnityEngine の公開 API の「2 つのリンカー」](unity-surface.md#two-linkers)で確認できます。

## UnityEngine.Application [#unityengineapplication]

この型のバインディングはありません。

| メンバー | 代替手段 |
| --- | --- |
| `Application.platform`、`version`、`productName` | 利用できません。`CVR_SCRIPTING_CONTEXT_AVATAR`、`_PROP`、`_WORLD` の定義に基づいてコンパイル時に分岐してください。 |
| `Application.Quit`、`OpenURL` | 利用できません。プロセスは CVR が管理します。 |
| `Application.persistentDataPath`、`streamingAssetsPath` | 利用できません。[ファイルストレージ](../file-storage.md)を使ってください。 |

## UnityEngine.Input（アバターとプロップ） [#unityengineinput-avatars-and-props]

`Input` がバインドされているのはワールドだけです。ワールドスクリプトからは `GetKey`、`GetKeyDown`、`GetAxis`、`GetButton`、`GetMouseButton`、`anyKey`、`inputString` とその関連メンバーを利用できますが、メニューにフォーカスがあるときなど、CVR が入力を遮断している間は、いずれも `0`、`false`、または空文字列を返します。

アバターとプロップでは `Input` がバインドされていないため、[CVR の入力 API](cvr-input.md) か、永続リスナーを設定した UnityEvent を備えるインタラクション用コンポーネントを使います。後者の設定方法は、[UnityEvent の参照先の付け替え](../unity-events-rewiring.md)で確認できます。また、`Input` では VR コントローラーのボタンの状態を適切に取得できないため、ワールドでも CVR の入力 API のほうが適しています。

## UnityEngine.Screen、PlayerPrefs、Resources、AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

これらの型のバインディングはありません。

| 型 | 補足 |
| --- | --- |
| `Screen` | ウィンドウは CVR が管理します。 |
| `PlayerPrefs` | ワールドでは[ファイルストレージ](../file-storage.md)を使ってください。アバターとプロップには永続ストレージがありません。 |
| `Resources.Load`、`AssetBundle` | コンテンツは、アップロード時に含めなかったアセットを読み込めません。シリアライズされるフィールドからアセットを参照してください。 |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

この名前空間にはバインディングがなく、以前のビルドで公開されていた `Scene` 構造体も利用できません。ワールドのシーンは CVR が読み込みます。

## オーディオミキサーと AudioListener [#audio-mixers-and-audiolistener]

現在のビルドでは、`AudioMixer`、`AudioMixerSnapshot`、`AudioListener` のバインディングが削除されています。`AudioMixerGroup` を使えるのは `AudioSource.outputAudioMixerGroup` の値としてだけで、値を設定できるのは、音源とミキサーグループの両方がスクリプトの属するコンテンツに含まれている場合に限ります。実行時に追加した `AudioSource` の音声や、`AudioSource.PlayClipAtPoint` で再生する音声は、自動的にワールドのミキサーグループに送られます。

## コルーチンと yield 命令 [#coroutines-and-yield-instructions]

`Coroutine`、`MonoBehaviour.StartCoroutine`、`WaitFor*` 系の型に対応するバインダーはありません。タイミングを指定して処理を実行するには、`Update` でタイマーを管理するか、簡単なステートマシンを用意し、スクリプトで更新します。

## UnityEngine.Rendering の公開範囲 [#most-of-unityenginerendering]

バインディングがある Rendering の型は、`CommandBuffer`、`RenderTargetIdentifier`、`RenderTargetBinding`、`ShaderTagId`、`GlobalKeyword`、`LocalKeyword`、`LocalKeywordSpace`、`SortingGroup`、`SphericalHarmonicsL2` の 9 種類に限られます。以前のビルドで利用できた `AsyncGPUReadbackRequest`、`GraphicsFence`、`RendererList`、`ScriptableCullingParameters` や、`UnityEngine.Experimental.Rendering` のレイトレーシング関連の型などは、公開対象から外れています。カメラにコマンドバッファーを追加できるのはワールドに限られます。

## ワールド専用 API [#world-only-apis]

次の API はワールド用リンカーにしか定義されていないため、アバターやプロップからの呼び出しは、空のスタブに解決されます。

| 分類 | API |
| --- | --- |
| オブジェクトの作成 | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()`、`new Material()`、`new Mesh()`、レンダーテクスチャのコンストラクターと、引数が 8 個の `Texture2D` を除くすべてのテクスチャコンストラクター、`Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` |
| グローバル状態のセッター | `RenderSettings.*`、`Shader.SetGlobal*`、`Physics.gravity`、`Time.timeScale`、`Random.InitState`、`QualitySettings` の影の設定、NavMesh のデータとリンク |
| GPU と直接レンダリング | `Graphics.Blit` と `Graphics.DrawMeshInstanced` のオーバーロード（引数が 12 個で最後の引数が `LightProbeProxyVolume` のものを除く）、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` のコンストラクター、`Camera.Render*`、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels` |
| 入力とアバター | `Input`、`AvatarBuilder` |
| CVR のワールド API | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` |

該当するメンバーの一覧は、UnityEngine の公開 API の[ワールド専用メンバー](unity-surface.md#world-only-members)にあります。

## モジュールに宣言がある API が動作しないのはなぜですか？ [#in-the-module-but-not-callable]

CCK の WASM モジュールとゲームビルドで API の定義が食い違っているため、一部の API はワールド、プロップ、アバターのいずれでも機能しません。

| API | 現在のゲームビルドでの動作 |
| --- | --- |
| `CVR.CVRClone`（`Create`、`GetCloneRoot`、`SetPosition` など） | モジュールには宣言されていますが、どちらのリンカーにも `CVRClone_*` のインポートは定義されていません。ワールド、プロップ、アバターのいずれでも、すべての呼び出しはスタブになります。`Create` はハンドル `0` のクローンを返しますが、実際には何も複製されません。 |
| `UnityEngine.PhysicsMaterial` | ゲームは Unity 6 の名前である `PhysicsMaterial` をバインドしていますが、モジュールには Unity 2022 の名前である `PhysicMaterial` しかないため、`PhysicsMaterial` を使うコードはコンパイルできません。コードでは `PhysicMaterial` を使います。ゲーム側の互換インポートが呼び出しを `PhysicsMaterial` に渡すため、ワールドとプロップでは `new PhysicMaterial()` で物理マテリアルを作成し、摩擦や反発のプロパティを読み書きしたり、そのマテリアルをスクリプトが属するコンテンツ内のコライダーに割り当てたりできます。[Unity 2022 の API 名](#unity-2022-names)を参照してください。 |
| `Player.SetOriginPosition`、`Player.SetOriginRotation` | バインドされていますが、常に `NotImplementedException` が発生します。`LocalPlayer.CharacterController.SetPosition` と `SetRotation` を使ってください。 |
| `World.GetCurrentWorld`、`World.Name`、`World.ContentId` | ワールド用にバインドされていますが、常に `NotImplementedException` が発生します。プロップとアバターではスタブになります。 |

## Unity 2022 の API 名 [#unity-2022-names]

CCK の WASM モジュールは Unity 2022 を対象に生成されているため、`Rigidbody.velocity`、`drag`、`angularDrag`、`Object.GetInstanceID`、`TMP_Text.enableWordWrapping`、`PhysicMaterial`、`OffMeshLink` など、旧来の名前を提供しています。ゲームは Unity 6 で動作しており、`Assembly-CSharp.dll` にある `WasmScripting.Bindings.Legacy2022.Legacy2022Links` の互換インポートをワールド用とプロップ用の両方のリンカーに登録しています。このため、ワールドとプロップでは通常のアクセスチェックのもとで旧来の名前を使うことができ、`velocity`、`drag`、`angularDrag` は Unity 6 の `linearVelocity`、`linearDamping`、`angularDamping` にそれぞれ対応します。対象のメンバーと対応関係の一覧は、UnityEngine の公開 API の[互換インポート](unity-surface.md#compatibility-imports)にあります。

一部の呼び出しには、コンパイルや実行時の制約があります。

| 状況 | 動作 |
| --- | --- |
| `Rigidbody.linearVelocity`、`Rigidbody.linearDamping`、`Rigidbody.angularDamping`、`TMP_Text.textWrappingMode`、`PhysicsMaterial` など、Unity 6 の名前を使う場合 | モジュールに該当するメンバーがないため、コンパイルできません。Unity 2022 の名前を使います。 |
| `TMP_TextInfo.Clear` または `ClearLineInfo` | バインドされていますが、ゲームはアクセスチェックだけを行い、データは消去しません。 |
| 別のコンテンツに属するオブジェクトに対する `Object.GetInstanceID` | スコープ `Self` が必要なため、`WasmAccessDeniedException` が発生します。別のコンテンツのオブジェクトは、直接比較するか、`GetHashCode()` を使います。 |
| アバタースクリプトでこれらの名前を使う場合 | アクセスチェックのある他のメンバーと同様に、例外が発生します。[権限](../permissions.md)を参照してください。 |
| プロップでの `Rigidbody2D`、`ArticulationBody`、`AreaEffector2D`、`PointEffector2D` のメンバー | 呼び出しはバインドされていますが、ゲームはこれらのコンポーネントをワールドにしか残さないため、プロップ内には呼び出しの対象となるコンポーネントがありません。 |

## スコープによって制限される API [#things-that-exist-but-are-restricted]

次の API はバインドされていますが、操作できる範囲はスコープのチェックで決まります。

`GameObject.Find` はどのコンテンツ種別でも利用でき、ほかのコンテンツのオブジェクトを返すこともあります。その場合、対象のスコープは `ExternalContent` となり、読み取りはできますが変更はできません。`Object.Destroy` と `DestroyImmediate` で削除できるのは、スクリプトが属するコンテンツ内のオブジェクトに限られます。

プレハブアセットのスコープは `None` なので、そのハンドルを使った呼び出しは読み取りも含めてすべて拒否されます。プレハブアセットを利用するには `Instantiate` が必要で、この呼び出しができるのはワールドだけです。

## ScriptableObject [#scriptableobject]

`ScriptableObject` は基底型として参照されるだけで、専用のバインダーはなく、WASM ではサポートされていません。`ScriptableObject` を保持するフィールドもモジュールには渡らないため、共有データは `WasmBehaviour` のフィールドから参照する `[WasmSerialized]` 付きのクラスか、設定用ビヘイビアーの通常のフィールドに格納します。フィールドの扱いは[シリアライズ](../serialization.md)で確認できます。

## System.IO [#systemio]

ファイルシステムは利用できず、WASI のインポートは `WasmStubs` にあるスタブに解決されます。それぞれの動作は次のとおりです。

| インポート | 動作 |
| --- | --- |
| `fd_read`、`fd_write`、`fd_seek`、`fd_close`、`fd_filestat_get`、`fd_fdstat_get`、`fd_prestat_get` など | `8`（`EBADF`）を返します。 |
| `path_open`、`path_filestat_get`、`path_readlink`、`path_unlink_file` | `0` を返しますが、データは出力しません。 |
| `environ_get`、`environ_sizes_get` | `0` を返し、出力は空です。 |
| `clock_time_get` | 実際のクロックの値を返します。 |
| `random_get`、`mono_wasm_browser_entropy` | `System.Random` でバッファーを埋めます。 |
| `sched_yield`、`poll_oneoff` | `0` を返します。 |

ワールドでデータを永続化する場合は、[ファイルストレージ](../file-storage.md)を使います。なお、`random_get` の乱数は `System.Random` で生成するため、暗号用途に必要な安全性はありません。

## System.Net とソケット [#systemnet-and-sockets]

TCP、UDP、HTTP による直接通信はできないため、同じインスタンスのほかのプレイヤーとデータをやり取りするには、[ネットワーク通信](../networking.md)を使います。`HttpApiAllowed` と `HttpAllowedDomains` のワールド権限は定義されていますが、このビルドには対応する HTTP ホスト関数がありません。各権限の詳細は[ワールド権限](../world-permissions.md)で確認できます。

## プロセス、P/Invoke、Reflection.Emit [#processes-pinvoke-and-reflectionemit]

| API | 対応状況 |
| --- | --- |
| `System.Diagnostics.Process` | サブプロセスは起動できません。 |
| `[DllImport]` | モジュールがインポートできるのは、CVR のリンカーに定義されている関数だけです。それ以外は空のスタブになります。 |
| `System.Reflection.Emit` | NativeAOT ツールチェーンには対応していません。生成されるプロジェクトでは、`CCKWasmProjectDescriptor` でリフレクションを有効にしない限り、`IlcDisableReflection` が設定されます。リフレクションを有効にすると、モジュールのサイズが大幅に増えます。 |

## スレッドと非同期処理 [#threads-and-async]

Wasmtime の設定で WASM のスレッドが無効になっているため、`System.Threading.Thread` で実際にスレッドを起動することはできません。`Task` と `async` を使うコードはコンパイルできますが、処理はすべて、起点となったイベントの呼び出し中に、VM の単一スレッドで実行されます。Unity と CVR のバインディングは、メインスレッド以外から呼び出すと、どれも `InvalidOperationException` をスローします。

## ホストが配信しないイベント [#disallowed-events]

ホストが配信しないのは、`OnGUI`、`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnServerInitialized`、`OnConnectedToServer` です。イベントの扱いは[イベント](../events.md)で確認できます。

## 用途別の代替手段 [#summary]

| やりたいこと | 使う機能 |
| --- | --- |
| ファイルを読み書きする | [ファイルストレージ](../file-storage.md)（ワールド専用、権限が必要） |
| 他のプレイヤーにデータを送る | [ネットワーク通信](../networking.md) |
| キーボードやマウスの入力を読み取る | ワールドでは `Input`、どのコンテンツ種別でも[CVR の入力](cvr-input.md) |
| 実行時にオブジェクトをスポーンする | ワールドでは `Instantiate`。アバターとプロップではできません。 |
| ユーザーの識別情報を取得する | `Player.GetUserId()`（ワールド権限 `AccessUserIdentity` が必要） |
| 実行時にアセットを読み込む | ビルド時にアセットを参照してください。 |
| 別のスレッドで処理を実行する | できません。 |

## 関連ページ [#related]

バインドされている API は、[バインディング一覧](bindings-surface.mdx)でまとめて確認できます。ワールド専用のメンバーとアクセス制限を確認するには [UnityEngine の公開 API](unity-surface.md)を、バインドされている API の呼び出しで例外が発生する理由を確認するには[権限](../permissions.md)を参照します。
