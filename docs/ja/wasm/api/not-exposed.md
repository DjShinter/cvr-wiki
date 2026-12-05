---
title: 公開されていない API
description: CCK 4.0.3-Preview.2-WASM で CVR の WASM スクリプトから使えない API と、呼び出したときの動作、代わりに使える機能を説明します。
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

WASM スクリプトから利用できるのは、バインダーのある Unity の型、`CVR` のホスト関数、一部の WASI スタブに限られます。それ以外の API を使うと、ゲストランタイムを参照したコンパイルが失敗するか、呼び出しがゼロ値を返すだけの空のスタブに解決されます。ここでは、よく遭遇する制限と代替手段を紹介します。

## 利用できない API の動作

API は許可リスト方式で公開されています。コンテンツが使うリンカーにインポートが定義されている場合だけ、呼び出しが機能します。定義は、`WasmScripting.Bindings.*` にある自動生成の Unity バインダー（[バインディング一覧](bindings-surface.mdx)を参照）、`CVR` のホスト関数（[CVR のホスト関数](cvr-bindings.md)を参照）、`WasmStubs` にある WASI とランタイムのスタブにあります。

モジュールが必要とするインポートがリンカーにない場合、インスタンス化の前に空のスタブが補われます（`WasmVM.FillNonLinkedWithEmptyStubs`）。スタブは結果をゼロで初期化するので、呼び出すと `0`、`false`、各フィールドがゼロの構造体、または空文字列が返ります。例外は発生しません。オブジェクトの戻り値はハンドル `0` です。null を表すのは `-1` だけなので、モジュールはそのハンドルを null ではないオブジェクトに包みます。そのため、null チェックではスタブの結果を見分けられません。プロップ用リンカーにはワールド専用の関数が定義されていないため、アバターやプロップのスクリプトから呼び出したときも同じ動作になります。[UnityEngine の公開 API にある 2 つのリンカーの説明](unity-surface.md#two-linkers)を参照してください。

## UnityEngine.Application

バインドされていません。

| メンバー | 代替手段 |
| --- | --- |
| `Application.platform`、`version`、`productName` | 利用できません。`CVR_SCRIPTING_CONTEXT_AVATAR`、`_PROP`、`_WORLD` の定義に基づいてコンパイル時に分岐してください。 |
| `Application.Quit`、`OpenURL` | 利用できません。プロセスは CVR が管理します。 |
| `Application.persistentDataPath`、`streamingAssetsPath` | 利用できません。[ファイルストレージ](../file-storage.md)を使ってください。 |

## UnityEngine.Input（アバターとプロップ）

`Input` はワールド専用です。ワールドスクリプトでは `GetKey`、`GetKeyDown`、`GetAxis`、`GetButton`、`GetMouseButton`、`anyKey`、`inputString` とその関連メンバーを呼び出せます。メニューにフォーカスがあるときなど、CVR が入力を遮断している間は、いずれも `0`、`false`、または空文字列を返します。

アバターとプロップのスクリプトには `Input` のバインディングがありません。代わりに CVR の入力 API（[CVR の入力](cvr-input.md)を参照）か、永続リスナーを設定した UnityEvent を持つインタラクション用コンポーネント（[UnityEvent の接続の書き換え](../unity-events-rewiring.md)を参照）を使ってください。`Input` では VR コントローラーのボタンの状態をうまく取得できないため、ワールドでも CVR の入力 API が向いています。

## UnityEngine.Screen、PlayerPrefs、Resources、AssetBundle

いずれもバインドされていません。

| 型 | 補足 |
| --- | --- |
| `Screen` | ウィンドウは CVR が管理します。 |
| `PlayerPrefs` | ワールドでは[ファイルストレージ](../file-storage.md)を使ってください。アバターとプロップには永続ストレージがありません。 |
| `Resources.Load`、`AssetBundle` | コンテンツは、アップロード時に含めなかったアセットを読み込めません。シリアライズされるフィールドからアセットを参照してください。 |

## UnityEngine.SceneManagement

以前のビルドで公開されていた `Scene` 構造体も含め、バインドされていません。ワールドのシーンは CVR が読み込みます。

## オーディオミキサーと AudioListener

`AudioMixer`、`AudioMixerSnapshot`、`AudioListener` のバインディングはなくなりました。`AudioMixerGroup` は `AudioSource.outputAudioMixerGroup` の値としてのみ使えます。この値を設定するには、AudioSource と AudioMixerGroup の両方が自分のコンテンツに含まれている必要があります。実行時に追加した `AudioSource` や、`AudioSource.PlayClipAtPoint` で再生した音は、自動的にワールドのミキサーグループへ送られます。

## コルーチンと yield 命令

`Coroutine`、`MonoBehaviour.StartCoroutine`、`WaitFor*` 系の型にはバインダーがありません。時間を指定して処理を実行するには、`Update` 内でタイマーを管理するか、小さなステートマシンを作って自分で更新してください。

## UnityEngine.Rendering の大半

バインドされている Rendering の型は、`CommandBuffer`、`RenderTargetIdentifier`、`RenderTargetBinding`、`ShaderTagId`、`GlobalKeyword`、`LocalKeyword`、`LocalKeywordSpace`、`SortingGroup`、`SphericalHarmonicsL2` の 9 種類だけです。以前のビルドにあった `AsyncGPUReadbackRequest`、`GraphicsFence`、`RendererList`、`ScriptableCullingParameters`、`UnityEngine.Experimental.Rendering` のレイトレーシング関連の型などは公開されなくなりました。カメラにコマンドバッファーを追加できるのはワールドだけです。

## ワールド専用 API

これらの API はワールド用リンカーでのみ定義されています。アバターやプロップから呼び出すと、空のスタブに解決されます。

| 分類 | API |
| --- | --- |
| オブジェクトの作成 | `Object.Instantiate`、`GameObject.AddComponent`、`new GameObject()`、`new Material()`、`new Mesh()`、テクスチャとレンダーテクスチャのコンストラクター、`Sprite.Create`、`AudioClip.Create`、`RenderTexture.GetTemporary` |
| グローバル状態のセッター | `RenderSettings.*`、`Shader.SetGlobal*`、`Physics.gravity`、`Time.timeScale`、`Random.InitState`、`QualitySettings` の影の設定、NavMesh のデータとリンク |
| GPU と直接レンダリング | `Graphics.Blit` と `Graphics.DrawMeshInstanced` の全オーバーロード、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` のコンストラクター、`Camera.Render*`、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels` |
| 入力とアバター | `Input`、`AvatarBuilder` |
| CVR のワールド API | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` |

すべてのメンバーは、UnityEngine の公開 API の[ワールド専用メンバー](unity-surface.md#world-only-members)で確認できます。

## モジュールにあるものの呼び出せない API

CCK の WASM モジュールとゲームビルドで定義が一致していないため、コンパイルは通っても、どのコンテンツ種別でも機能しない API がいくつかあります。

| API | 現在のゲームビルドでの動作 |
| --- | --- |
| `CVR.CVRClone`（`Create`、`GetCloneRoot`、`SetPosition` など） | モジュールには宣言されていますが、どちらのリンカーにも `CVRClone_*` のインポートは定義されていません。ワールド、プロップ、アバターのいずれでも、すべての呼び出しはスタブになります。`Create` はハンドル `0` のクローンを返しますが、実際には何も複製されません。 |
| `UnityEngine.PhysicsMaterial` と `PhysicMaterial` | ゲームは `PhysicsMaterial` をバインドしていますが、モジュールには Unity 2022 の名前である `PhysicMaterial` しかありません。`PhysicsMaterial` を使うコードはコンパイルできません。現在のゲームビルドには `PhysicMaterial` のバインディングもないため、`PhysicMaterial` の呼び出しはすべてスタブになります。スクリプトから物理マテリアルを作成、変更することはできません。エディターでコライダーに設定してください。 |
| `Player.SetOriginPosition`、`Player.SetOriginRotation` | バインドされていますが、常に `NotImplementedException` が発生します。`LocalPlayer.CharacterController.SetPosition` と `SetRotation` を使ってください。 |
| `World.GetCurrentWorld`、`World.Name`、`World.ContentId` | ワールド用にバインドされていますが、常に `NotImplementedException` が発生します。プロップとアバターではスタブになります。 |

## バインディングがなくなった Unity 2022 の API

CCK の WASM モジュールは、Unity 2022 を使っていた頃のゲームのバインディングをもとに生成されており、当時の名前が残っています。現在のゲームビルドではそのバインディングが廃止され、該当するホスト関数のうち 125 個が両方のリンカーからなくなりました。これらの関数を使ったスクリプトもコンパイルでき、読み込めます。ただし、ワールド、プロップ、アバターのいずれでも、呼び出しは空のスタブになります。処理は行われず、エラーも出ずに `0`、`false`、ゼロベクトル、またはハンドル `0` のオブジェクトが返ります。一部の名前を置き換えた Unity 6 の `linearVelocity`、`linearDamping`、`angularDamping`、`textWrappingMode` にもバインディングはありません。[型リファレンス](/wasm/api/types/)では、該当するメンバーを呼び出しても処理が行われないことを示しています。[バリデーター](../validator.mdx)でも検出されます。

| 廃止された API | 代替手段 |
| --- | --- |
| `Rigidbody.velocity` | `rb.GetPointVelocity(rb.worldCenterOfMass)` で読み取ります。変更するには `rb.AddForce(target - current, ForceMode.VelocityChange)` を使ってください。`angularVelocity` は引き続き使えます。 |
| `Rigidbody.drag`、`angularDrag`、`SetDensity` | Inspector で減衰と質量を設定するか、引き続きバインドされている `mass` を使ってください。 |
| `Rigidbody2D.velocity`、`drag`、`angularDrag`、`isKinematic` | `AddForce` と `bodyType` を使ってください。減衰は Inspector で設定してください。 |
| `ArticulationBody.velocity` | バインドされている代替 API はありません。 |
| `Object.GetInstanceID`、`ColliderHit.instanceID`、`RaycastHit.colliderInstanceID` | オブジェクトを直接比較するか、`GetHashCode()` を使うか、`RaycastHit.collider` を読み取ってください。 |
| `PhysicMaterial`（すべてのメンバー） | エディターでコライダーに物理マテリアルを設定してください。 |
| `Physics.BakeMesh`、`Physics.autoSyncTransforms`、`Physics2D.autoSyncTransforms`、`Physics2D.velocityThreshold` | バインドされている代替 API はありません。 |
| `Physics2D` の `BoxCastNonAlloc`、`CapsuleCastNonAlloc`、`CircleCastNonAlloc`、`LinecastNonAlloc`、および `RaycastNonAlloc` と `GetRayIntersectionNonAlloc` の一部のオーバーロード | `Physics2D.Raycast` や `Physics2D.BoxCast` など、メモリを割り当てるキャストを使ってください。 |
| `Collider2D.usedByComposite`、`ContactFilter2D.NoFilter`、`AreaEffector2D` と `PointEffector2D` の `drag` と `angularDrag` | バインドされている代替 API はありません。 |
| `Light.shape`、`Light.cookieSize` | Inspector で設定してください。 |
| `ParticleSystem.SetTrails`、`RenderParams.lightProbeProxyVolume`、`Sprite.GetPhysicsShapeCount`、`GetPhysicsShapePointCount` | バインドされている代替 API はありません。 |
| `OffMeshLink`（すべてのメンバー）、`OffMeshLinkData.offMeshLink`、`NavMeshLinkInstance.Remove`、`owner`、`valid` | `Unity.AI.Navigation` の `NavMeshLink` を使ってください。 |
| `TMP_Text.enableWordWrapping`、`enableKerning`、`SetText(string, bool)` | 折り返しとカーニングは Inspector で設定してください。`SetText(string)` と `text` は引き続き使えます。 |
| `TMP_Asset` の `hashCode`、`instanceID`、`materialHashCode`、および `TMP_FontAsset.version`、`TMP_SpriteAsset.version`、`TMP_CharacterInfo` の `spriteAsset` と `spriteIndex`、`TMP_TextInfo.Clear`、`ClearLineInfo` | バインドされている代替 API はありません。 |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`、`TMP_Dropdown.OptionData(string, Sprite)`、`Graphics.DrawMeshInstanced` のうち `LightProbeProxyVolume` を受け取るもの、`BaseMeshEffect.ModifyMesh(Mesh)` | 同じメンバーのほかのオーバーロードを使ってください。 |

## 利用に制限がある API

以下の API はバインドされていますが、スコープのチェックで操作が制限されます。

`GameObject.Find` はどのコンテンツ種別にもバインドされており、他のコンテンツに属するオブジェクトも返すことがあります。その場合、スコープは `ExternalContent` になるため、読み取ることはできますが、変更はできません。`Object.Destroy` と `DestroyImmediate` を使えるのは、対象が自分のコンテンツに含まれている場合だけです。

プレハブアセットのスコープは `None` です。プレハブアセットのハンドルに対する呼び出しは、読み取りも含めてすべて拒否されます。使うには `Instantiate` が必要で、ワールドでのみ呼び出せます。

## ScriptableObject

対応していません。`ScriptableObject` は参照される基底クラスとしてのみ登場し、バインダーはありません。`ScriptableObject` を保持するフィールドも、モジュールには渡されません。共有データは `WasmBehaviour` のフィールドで参照する `[WasmSerialized]` クラスか、設定用のビヘイビアーの通常のフィールドに入れてください。詳しくは[シリアライズ](../serialization.md)を参照してください。

## System.IO

ファイルシステムは利用できません。WASI のインポートは `WasmStubs` のスタブで、次のように動作します。

| インポート | 動作 |
| --- | --- |
| `fd_read`、`fd_write`、`fd_seek`、`fd_close`、`fd_filestat_get`、`fd_fdstat_get`、`fd_prestat_get` など | `8`（`EBADF`）を返します。 |
| `path_open`、`path_filestat_get`、`path_readlink`、`path_unlink_file` | `0` を返しますが、データは出力しません。 |
| `environ_get`、`environ_sizes_get` | `0` を返し、出力は空です。 |
| `clock_time_get` | 実際のクロックの値を返します。 |
| `random_get`、`mono_wasm_browser_entropy` | `System.Random` でバッファーを埋めます。 |
| `sched_yield`、`poll_oneoff` | `0` を返します。 |

ワールドでデータを永続化するには、[ファイルストレージ](../file-storage.md)を使ってください。`random_get` は `System.Random` を使っているため、暗号用途に安全な乱数は得られません。

## System.Net とソケット

TCP、UDP、HTTP で直接通信することはできません。同じインスタンスの他のプレイヤーと通信するには、[ネットワーク通信](../networking.md)を使ってください。`HttpApiAllowed` と `HttpAllowedDomains` のワールド権限はありますが、このビルドには対応する HTTP ホスト関数がありません。詳しくは[ワールド権限](../world-permissions.md)を参照してください。

## プロセス、P/Invoke、Reflection.Emit

| API | 対応状況 |
| --- | --- |
| `System.Diagnostics.Process` | サブプロセスは起動できません。 |
| `[DllImport]` | モジュールがインポートできるのは、CVR のリンカーに定義されている関数だけです。それ以外は空のスタブになります。 |
| `System.Reflection.Emit` | NativeAOT ツールチェーンには対応していません。生成されるプロジェクトでは、`CCKWasmProjectDescriptor` でリフレクションを有効にしない限り、`IlcDisableReflection` が設定されます。リフレクションを有効にすると、モジュールのサイズが大幅に増えます。 |

## スレッドと非同期処理

Wasmtime の設定では WASM のスレッドが有効になっておらず、`System.Threading.Thread` で実際にスレッドを起動することはできません。`Task` と `async` はコンパイルできますが、すべての処理は、起点となったイベントの呼び出し中に VM の単一スレッドで実行されます。また、Unity と CVR のバインディングをメインスレッド以外から呼び出すと、どれも `InvalidOperationException` が発生します。

## 呼び出されないイベント

ホストは `OnGUI`、`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnServerInitialized`、`OnConnectedToServer` を呼び出しません。詳しくは[イベント](../events.md)を参照してください。

## 用途別の代替手段

| やりたいこと | 使う機能 |
| --- | --- |
| ファイルを読み書きする | [ファイルストレージ](../file-storage.md)（ワールド専用、権限が必要） |
| 他のプレイヤーにデータを送る | [ネットワーク通信](../networking.md) |
| キーボードやマウスの入力を読み取る | ワールドでは `Input`、どのコンテンツ種別でも[CVR の入力](cvr-input.md) |
| 実行時にオブジェクトをスポーンする | ワールドでは `Instantiate`。アバターとプロップではできません。 |
| ユーザーの識別情報を取得する | `Player.GetUserId()`（ワールド権限 `AccessUserIdentity` が必要） |
| 実行時にアセットを読み込む | ビルド時にアセットを参照してください。 |
| 別のスレッドで処理を実行する | できません。 |

## 関連ページ

[バインディング一覧](bindings-surface.mdx)には、バインドされているすべての API が載っています。[UnityEngine の公開 API](unity-surface.md)ではワールド専用メンバーと利用制限を、[権限](../permissions.md)ではバインド済みの呼び出しでも例外が発生する理由を説明します。
