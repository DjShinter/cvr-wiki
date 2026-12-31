---
title: 公開されていない API
description: CCK 4.0.3-Preview.2-WASM の ChilloutVR 用 WASM スクリプトで利用できない API と、使用した場合にビルドエラーになるか、何も起きないか、例外が発生するかを、代替手段とあわせて説明します。
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "90d3c14866fb"
---

WASM スクリプトで使えるのは、バインドされている Unity の型、ChilloutVR の API、通常の C# に限られます。ここでは、よく遭遇する制限と、該当する API を使った場合の動作、代替手段を紹介します。

## 利用できない API の動作 [#how-a-missing-api-behaves]

Unity では Unity API 全体を参照してスクリプトをコンパイルするため、ゲームにない機能を使うコードもエディターでは受け付けられます。その後の動作は制限の種類によって異なります。

| 状況 | 動作 |
| --- | --- |
| ビルドの API に型やメンバーがない（`Application`, `StartCoroutine`, `FindObjectOfType` など、このページで扱う API） | Unity でのコンパイルが成功していても、CS0103、CS0117、CS0246、CS1061 のいずれかでビルドに失敗します |
| ワールド専用のメンバーをプロップやアバターのスクリプトで使う | コンパイルできますが、呼び出しても何も起きません。0、`false`、ゼロで初期化された構造体、`null`（Unity のメンバーから返る文字列や配列も含む）、または実体のないオブジェクトが返ります |
| メンバーは存在するがゲームではサポートされていない | どのコンテンツ種別でも例外が発生するか、何も起きません。[モジュールに宣言はあるが呼び出せない API](#in-the-module-but-not-callable)を参照します |

各動作とエラーメッセージについては、[API リファレンス](index.md#when-a-call-does-not-work-where-you-are)で確認できます。

## Application、Screen、PlayerPrefs と読み込み [#application-screen-playerprefs-and-loading]

いずれもバインドされていないため、使用したコードはビルドに失敗します。

| API | 代替手段 |
| --- | --- |
| `Application.platform`, `version`, `productName` | `#if CVR_SCRIPTING_CONTEXT_WORLD`, `_PROP`, `_AVATAR` でビルド時に分岐するか、`WasmUtils.GetObjectContext()` を呼び出します |
| `Application.Quit`, `OpenURL` | 利用できません。プロセスはゲームが管理します |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | ワールドでは[ファイルストレージ](../file-storage.md)を使います。プロップとアバターにはストレージがありません |
| `Screen`, `Cursor` | 利用できません。ウィンドウはゲームが管理します |
| `Resources.Load`, `AssetBundle` | スクリプトのフィールドでアセットを参照します。コンテンツは、アップロード時に含まれていなかったアセットを読み込めません |
| `SceneManager`, `Scene` | 利用できません。ワールドのシーンはゲームが読み込みます |

## オブジェクトの検索 [#finding-objects]

`GameObject.Find(string)` はワールドとプロップで使えます。読み込み済みの全シーンにあるアクティブなオブジェクトを検索するため、ほかのコンテンツのオブジェクトが返る場合もあります。その場合は読み取れますが、変更はできません。`GameObject.FindWithTag`, `FindGameObjectsWithTag`, `Object.FindObjectOfType`, `FindObjectsOfType`, `FindFirstObjectByType`, `FindObjectsByType`, `DontDestroyOnLoad` はビルド時の API に存在しません。必要なオブジェクトをフィールドで参照するか、`Transform.Find` と `GetComponentsInChildren<T>()` を使ってスクリプトが属するコンテンツのルート配下を検索します。

## プロップとアバターでの入力 [#input-in-props-and-avatars]

`UnityEngine.Input` はワールド専用です。プロップやアバターでも読み取るコードはコンパイルできますが、戻り値は常に `0`、`false`、または `Input.inputString` の場合は `null` になります。プレイヤーの操作入力を読み取るには、どのコンテンツ種別でも使える [CVR の入力](cvr-input.md) を使用するか、UnityEvent を備えたインタラクション用コンポーネントを使います（[UnityEvent の参照先の付け替え](../unity-events-rewiring.md)を参照）。

## オーディオミキサーと AudioListener [#audio-mixers-and-audiolistener]

`AudioMixer`、`AudioMixerSnapshot`、`AudioListener` はバインドされていません。`AudioMixerGroup` を扱えるのは `AudioSource.outputAudioMixerGroup` の値としてだけで、設定するには音源とグループの両方がスクリプトが属するコンテンツ内にある必要があります。ワールドスクリプトが実行時に追加した `AudioSource` や、`AudioSource.PlayClipAtPoint` が使う音源は、ワールドの効果音出力に送られます。

## コルーチンと Invoke [#coroutines-and-invoke]

`StartCoroutine`、`Invoke`、`InvokeRepeating`、`Coroutine`、`WaitFor*` 系の型はビルド時の API に存在しません。時間に合わせて処理するには、`Update` 内でタイマーを管理するか、小さなステートマシンを用意して更新します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## UnityEngine.Rendering の公開範囲 [#most-of-unityenginerendering]

バインディングがある `UnityEngine.Rendering` の型は次の 9 種類です。`CommandBuffer`, `RenderTargetIdentifier`, `RenderTargetBinding`, `ShaderTagId`, `GlobalKeyword`, `LocalKeyword`, `LocalKeywordSpace`, `SortingGroup`, `SphericalHarmonicsL2`。`AsyncGPUReadbackRequest`, `GraphicsFence`, `RendererList`, `ScriptableCullingParameters` やレイトレーシング関連の型はバインドされていません。カメラにコマンドバッファーを追加できるのはワールドに限られます。

## ワールド専用 API [#world-only-apis]

次の API は存在しますが、使えるのはワールドスクリプトだけです。アバターとプロップではコンパイルできても、呼び出しても何も起きません。

| 分類 | API |
| --- | --- |
| オブジェクトの作成 | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()`, `new Material()`, `new Mesh()`、レンダーテクスチャのコンストラクター、引数が 8 個の `Texture2D` を除くすべてのテクスチャコンストラクター、`Sprite.Create`, `AudioClip.Create`, `RenderTexture.GetTemporary` |
| 共有状態 | `RenderSettings` のセッター、`Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`、`QualitySettings` の影の設定用セッター、NavMesh のデータとリンク |
| GPU と直接レンダリング | `Graphics`（`DrawMeshInstanced` の 1 つのオーバーロードを除く）、`GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`、`RenderParams` のコンストラクター、`Camera.Render*`, `ReflectionProbe.RenderProbe`, `Texture2D.ReadPixels` |
| 音源の設定 | `AudioSource.priority` と `AudioSource.spatialize` のセッター（読み取りはプロップでも可能） |
| 入力とアバター | `Input`, `AvatarBuilder` |
| ChilloutVR | `World`, `WorldSettings`, `WorldPermissions`, `FileStorage` |

全メンバーの一覧は[ワールド専用メンバー](unity-surface.md#world-only-members)で確認できます。

## モジュールに宣言はあるが呼び出せない API [#in-the-module-but-not-callable]

次の名前は、スクリプトをコンパイルする 2 つの環境の一方にしか存在しないか、両方に存在してもゲームで機能しません。

| API | 現行のゲームビルドでの動作 |
| --- | --- |
| `CVR.CVRClone`（`Create`, `GetCloneRoot`, `SetPosition` など） | ビルド時には存在しますが Unity にはないため、使用したスクリプトは Unity でコンパイルできません。ビルドできてもゲームには対応する機能がなく、どの呼び出しも何も処理せず、`Create` は実体のないクローンを返します |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | Unity には存在しますがビルド時にはないため、ビルドに失敗します。[CVR のカメラ](cvr-camera.md)を参照します |
| `CVR.WasmVM`（`GetThisVM`, `SendMessage`, `SubscribeToMessage` など） | ビルド時には存在しますが Unity にはありません。すべてのメンバーは `null` または `0` を返すだけで、処理を行いません |
| `CVR.CVRUtils.CrashVM()` | ビルド時には存在しますが Unity にはないため、`#if CVR_SCRIPTING_ENVIRONMENT` 内で呼び出します。ゲームでは機能し、そのクライアント上で対象のワールド、またはそのプロップやアバターの複製に属するすべてのスクリプトが、コンテンツを再度読み込むまで停止します（[制限](../limits.md#what-a-call-that-runs-over-does)を参照） |
| `catch (WasmAccessDeniedException)` | Unity ではこのクラスが存在しますが、ビルド時にはその名前で定義されていないためビルドに失敗します。`Exception` をキャッチします |
| `UnityEngine.PhysicsMaterial` | ビルドに失敗します。ワールドとプロップで機能する Unity 2022 の名前 `PhysicMaterial` を使います（[Unity 2022 の API 名](#unity-2022-names)を参照） |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | 必ず例外が発生します。ゲームは `NotImplementedException` をログに記録しますが、スクリプトには `The method or operation is not implemented.` というメッセージの例外（アバターではアクセスエラー）が渡されるため、`Exception` をキャッチします。`LocalPlayer.CharacterController.SetPosition` と `SetRotation` を使います |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | ワールド専用ですが、ワールドでも常に同じ未実装エラーが発生するため、`Exception` をキャッチします。プロップやアバターでは `GetCurrentWorld` が実体のないオブジェクトを返し、`Name` と `ContentId` は `ArgumentNullException` をスローします |
| `Networking.GetInstanceOwner()` | 実際のプレイヤーを指さないプレイヤーオブジェクトを返します。[ネットワーク通信](../networking.md)を参照します |
| `AudioSource.SetSpatializerFloat` | どのコンテンツ種別でも何も処理せず `false` を返します。`GetSpatializerFloat` での読み取りは可能です。3D 音響の調整には `spatialBlend`, `spread`, `minDistance`, `maxDistance` を使います |
| `GameObject.AddComponent<T>()` に独自の `WasmBehaviour` クラスを指定する | ワールドとプロップで例外が発生します。Unity の Play Mode では動作するため、ゲーム内でのテストでしか失敗を確認できません。Unity であらかじめオブジェクトにビヘイビアーを配置し、必要になったときに `enabled` で有効にします |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | [WASM スクリプトの C# 属性](available-attributes.md)を参照します |

## Unity 2022 の API 名 [#unity-2022-names]

CCK WASM モジュールは Unity 2022 をもとに作られているため、ゲームが Unity 6 で動作していても、モジュールでは旧来の名前（`Rigidbody.velocity`, `drag`, `angularDrag`, `Object.GetInstanceID`, `TMP_Text.enableWordWrapping`, `PhysicMaterial`, `OffMeshLink` など）を使います。ゲームがこれらの呼び出しを Unity 6 のメンバーに引き渡すため、`velocity`、`drag`、`angularDrag` はそれぞれ `linearVelocity`、`linearDamping`、`angularDamping` に対応します。ワールドとプロップでは、通常どおりスクリプトが属するコンテンツに関する制限に従って使えます。全メンバーの一覧は UnityEngine の公開 API の [Unity 2022 の API 名](unity-surface.md#unity-2022-names)で確認できます。

| 状況 | 動作 |
| --- | --- |
| `Rigidbody.linearVelocity`, `linearDamping`, `angularDamping`, `TMP_Text.textWrappingMode`, `PhysicsMaterial` など Unity 6 の名前を使う | ビルドに失敗します。Unity 2022 の名前を使います |
| `TMP_TextInfo.Clear` または `ClearLineInfo` | 実行されますが、何も消去しません |
| ほかのコンテンツのオブジェクトで `Object.GetInstanceID` を使う | スクリプトが属するコンテンツである必要があるため、例外が発生します。オブジェクトを `==` で比較するか、`GetHashCode()` を使います |
| アバタースクリプトでこれらの名前を使う | アクセスチェックのあるほかのメンバーと同様に例外が発生します |
| プロップで `Rigidbody2D`, `ArticulationBody`, `AreaEffector2D`, `PointEffector2D` を使う | メンバーは存在しますが、ゲームはこれらのコンポーネントをワールド内にしか残さないため、プロップには呼び出しの対象となるコンポーネントがありません |

## バインドされているが制限のある API [#bound-but-restricted]

以下の機能には利用条件があります。`Object.Destroy` と `DestroyImmediate` には、対象がスクリプトの属するコンテンツ内のオブジェクトである必要があります。ほかのコンテンツに属するオブジェクトは読み取れますが、変更はできません。どのシーンにも属していないプレハブアセットは、読み取りも含めあらゆる呼び出しで拒否されます。`Instantiate` も同様です。ワールドで複製をスポーンするには、ワールドのシーン内に非アクティブのテンプレートオブジェクトを配置し、それをインスタンス化します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject と Gizmos [#scriptableobject-and-gizmos]

`ScriptableObject` はコンパイルできますが、バインドされているメンバーがないため、ScriptableObject アセットのデータをスクリプトから読み取れません。共有する設定は `[Serializable]` を付けた `partial` クラスか、設定用のビヘイビアーに保持します（[シリアライズ](../serialization.md#your-own-classes-and-structs)を参照）。`Gizmos` は `OnDrawGizmos` のコードをビルドできるように用意されていますが、ゲーム内ではすべての `Gizmos` の呼び出しが何も処理しません。

## ファイル、ネットワーク、システムへのアクセス [#files-network-and-system-access]

ファイルシステムは利用できません。`System.IO` はコンパイルできますが、ディスクにはアクセスできないため、ワールドでは[ファイルストレージ](../file-storage.md)でデータを保存します。各クライアント上のスクリプトの複製間での[ネットワーク通信](../networking.md)を除き、ネットワークにもアクセスできません。ソケットも HTTP も利用できません。`HttpApiAllowed` と `HttpAllowedDomains` のワールド権限は存在しますが、現行のゲームビルドには対応する HTTP API がありません。

`DateTime.UtcNow` と `Stopwatch` は実際の時計から値を読み取ります。`Guid.NewGuid()` や `RandomNumberGenerator`、既定のシードなど、ランタイムがシステムに要求する乱数は、暗号学的に安全ではない乱数生成器から得られるため、秘密情報の生成には使いません。出力には `Debug.Log` を使うと、ゲームログに記録されます。

| API | 対応状況 |
| --- | --- |
| `System.Diagnostics.Process` | プロセスを起動できません |
| `[DllImport]` | コンパイルできますが、メソッドを呼び出すと `PlatformNotSupportedException`（`Lazy PInvoke resolution is not supported when targeting WebAssembly.`）が発生します。呼び出せるネイティブコードはありません |
| `System.Reflection.Emit` | CCK が使うコンパイラーではサポートされていません。通常のリフレクションも `CCKWasmProjectDescriptor` で有効にしない限り無効です。有効にするとモジュールのサイズが大幅に増えます |
| `System.Threading.Thread`, `Task`, `async` | コンパイルできますが、スクリプトは単一スレッドで動作するため、並列実行はできません。Unity と CVR の呼び出しはすべてメインスレッドから行う必要があります |

## 実行されないイベント [#events-that-never-run]

ゲームは `WasmBehaviour` の `OnGUI`, `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnServerInitialized`, `OnConnectedToServer` を呼び出しません。呼び出されるイベントは[イベント](../events.md)で確認できます。

## 用途別の代替手段 [#summary]

| 用途 | 使う機能 |
| --- | --- |
| ファイルを読み書きする | [ファイルストレージ](../file-storage.md)（ワールド専用、プレイヤーの許可が必要） |
| ほかのプレイヤーにデータを送る | [ネットワーク通信](../networking.md) |
| キーボード、マウス、コントローラーの入力を読み取る | どのコンテンツ種別でも [CVR の入力](cvr-input.md)、ワールドでは `Input` |
| 実行時にオブジェクトをスポーンする | ワールドではシーン内のテンプレートを `Instantiate` します。プロップとアバターではできません |
| 処理を実行するまで一定時間待つ | `Update` 内のタイマー |
| プレイヤーの識別情報を取得する | ワールド権限 `AccessUserIdentity` を取得したうえで `Player.GetUserId()` を使用 |
| 実行時にアセットを読み込む | ビルド前にフィールドでアセットを参照します |
| 別のスレッドで処理を実行する | できません |

## 関連ページ [#related]

バインドされているすべての API は[バインディング一覧](bindings-surface.mdx)で確認できます。ワールド専用のメンバーと制限は [UnityEngine の公開 API](unity-surface.md)、バインドされているメンバーの呼び出しで例外が発生する理由は[権限](../permissions.md)で確認できます。
