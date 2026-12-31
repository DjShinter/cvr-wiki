---
title: スクリプトの実行の仕組み
description: "WASM スクリプトの実行環境、スクリプト間で共有するもの、オブジェクト参照がハンドルである理由、呼び出しごとの計算時間の上限、例外を解説します。"
tags: [wasm, architecture]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a2be016b7f87"
---

ワールド、プロップ、アバターをビルドすると、CCK はそのコンテンツのすべてのスクリプトを 1 つの WebAssembly モジュールにコンパイルし、ゲームはコンテンツに対応するサンドボックス内でモジュールを実行します。ここではスクリプト間で共有できるもの、アクセスできる範囲、通常の Unity とは少し異なるオブジェクト参照の動作、呼び出しに使える時間、コードで例外が発生したときのゲームの動作を説明します。

## コンテンツごとのモジュール [#one-module-per-content]

ロードされたワールド、プロップ、アバターの複製ごとに、モジュールの実行環境が個別に割り当てられます。

| コンテンツ | モジュールの実行単位 |
| --- | --- |
| ワールド | 各クライアントで 1 つ。ワールドがロードされている間は実行し続けます。 |
| プロップ | スポーンしたプロップごとに、プロップをロードしてスクリプトの実行を許可している各クライアントで 1 つ。同じプロップを 2 つスポーンしても、何も共有しません。 |
| アバター | アバターを装着しているプレイヤーごとに、そのプレイヤーのアバターをロードしてスクリプトの実行を許可している各クライアントで 1 つ。 |

同じコンテンツ内のすべてのスクリプトはモジュールを共有します。互いの参照をフィールドに保持したり、`GetComponent<T>()` で検索したり、互いの公開メソッドを呼び出したり、`static` フィールドを共有したりできます。これらの呼び出しはモジュール内で完結するため、通常の C# の呼び出しと同じコストで実行できます。異なるコンテンツに属するスクリプトには互いにアクセスできません。プロップからワールドのスクリプトは呼び出せず、スクリプトの型を指定した `GetComponent<T>()` で見つかるのも、スクリプトが属するコンテンツ内のスクリプトに限られます。

アバターやプロップのスクリプトを実行するかどうかは、各プレイヤーのコンテンツフィルターの Scripts 設定によって決まります。既定ではプレイヤー自身とフレンドのアバターやプロップのスクリプトだけを実行します（[コードの実行対象](runtime-lifecycle.md#who-runs-your-code)を参照）。ワールドスクリプトは常に実行されます。

クライアントごとにモジュールが実行されるため、`Start` は各クライアントで 1 回ずつ実行され、乱数もクライアントごとに異なります。フィールドの値を変更しても、変わるのはコードを実行したクライアントだけです。どのクライアントが更新を担当するかを決め（[ランタイムのライフサイクル](runtime-lifecycle.md#who-runs-your-code)を参照）、[ネットワーク通信](networking.md)でほかのクライアントに伝えます。

## スクリプトからアクセスできる範囲 [#what-a-script-can-reach]

呼び出しが機能するかどうかは 3 つの条件で決まります。

利用できる API はコンテンツ種別によって決まります。ワールドスクリプトではすべての API を利用できます。プロップやアバターのスクリプトでは、後述するオブジェクトの生成、グローバル設定、入力、ワールド向けの機能などが使えません。これらをプロップやアバターから呼び出してもコンパイルとロードはできますが、何も起きません。

変更できるオブジェクトは所属に関する規則によって決まります。ほとんどのゲッターは参照を取得できるどのオブジェクトにも使えますが、セッターや何らかの変更を加えるメソッドは、スクリプトが属するコンテンツ内のオブジェクトにしか使えません。この規則と、違反したときに発生する例外については[スクリプトからアクセスできるもの](permissions.md)で説明しています。

現在のゲームビルドではアバタースクリプトが例外的な扱いになっており、オブジェクトの所属を確認するメンバー（Unity のほぼすべてのメンバー）で例外が発生します。詳細は[アバタースクリプト](permissions.md#avatar-scripts)を参照してください。

### ワールドスクリプト専用の呼び出し [#what-only-world-scripts-can-call]

| 分類 | メンバー |
| --- | --- |
| 入力と GPU 処理 | `Input`、`Graphics`（プロップでも、12 引数の `Graphics.DrawMeshInstanced` オーバーロードのうち、末尾の 3 引数が `Camera`、`LightProbeUsage`、`LightProbeProxyVolume` のものは使えます）、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams`、`AvatarBuilder`。 |
| オブジェクトの生成 | `Object.Instantiate`、Unity コンポーネント用の `GameObject.AddComponent`、`new GameObject`、`new Material`、`new Mesh`、`new RenderTexture`、ほとんどの `new Texture2D` オーバーロードなどのコンストラクター、`RenderTexture.GetTemporary`、`Sprite.Create`、`AudioClip.Create`。 |
| グローバル設定 | `RenderSettings` のセッター、`Shader.SetGlobal*`、`Physics.gravity`、`Physics2D.gravity`、`Time.timeScale`、`QualitySettings` のシャドウ設定、`Random.InitState`、NavMesh のデータとリンク、`NavMeshSurface.BuildNavMesh`。 |
| 任意のタイミングでのレンダリング | `Camera.Render` とその派生メソッド、カメラのコマンドバッファー、`ReflectionProbe.RenderProbe`、`Texture2D.ReadPixels`、`GraphicsBuffer.SetData` と `GetData`。 |
| CVR の機能 | `World`、`WorldSettings`、`WorldPermissions`、`FileStorage`。 |

現在のゲームビルドでは、`gameObject.AddComponent<MyScript>()` で作成したスクリプトを追加しようとすると、ワールドとプロップのどちらのスクリプトでも例外が発生し、ログに `WasmUtils_fn_AddWasmBehaviour_1 threw NullReferenceException, dispatching to the wasm module to handle.` と表示されます。Unity であらかじめオブジェクトにスクリプトを追加し、必要に応じて無効にしておき、コードから有効にします。型ごとの詳細は[バインディング一覧](api/bindings-surface.mdx)で確認できます。

プロップやアバターからワールド専用の呼び出しを行うと、`0`、`false`、ゼロベクトル、`null` などの既定値が返ります。戻り値がオブジェクトの場合は、`null` ではないものの有効な参照先を持たないオブジェクト参照が返るため、その参照に対する最初の呼び出しが失敗するか、別のオブジェクトに作用します。戻り値を確認する方法ではなく、`#if CVR_SCRIPTING_CONTEXT_WORLD` を使ってプロップやアバターのビルドからその呼び出しを除外します（[WASM スクリプトの作成](authoring.md#compile-defines)を参照）。

## オブジェクト参照とハンドル [#object-references-are-handles]

スクリプト内の `GameObject`、`Transform`、`Player` などのゲームオブジェクトは小さなハンドルで表され、呼び出すたびにゲームが参照先を検索します。このため、次の 3 つの特徴があります。

`obj == null` と `if (obj)` はオブジェクトがまだ存在しているかゲームに問い合わせます。通常の Unity と同様、オブジェクトが破棄されると `obj == null` は真、`if (obj)` は偽になります。`obj is null`、`obj?.Member`、`obj ?? other` は C# 側の参照しか確認しないため、オブジェクトの破棄は検出できません。ゲームオブジェクトに対する `== null` は毎回ゲームへの呼び出しが発生するので、1 フレームに何千回も実行しないようにします。

同じオブジェクトを指す 2 つの参照は、別々の呼び出しで取得したものでも `==` で比較すれば等しいと判定されます。`ReferenceEquals` ではこの判定はできません。

ハンドルが意味を持つのは、受け取ったモジュールが実行されている間だけです。別のクライアントや、コンテンツの再ロード後の同じクライアントではハンドルが異なるため、`FileStorage` で保存したり、ネットワークメッセージでその値を送信したりしてはいけません。代わりに `player.GetNetworkId()`、子のインデックス、配列フィールドのインデックスなど、変わらない値を送ります。

次のプロップまたはワールドスクリプトは、実行中は `Player` の参照を保持し、プレイヤーのネットワーク ID だけを送信します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LastPresser : WasmBehaviour
{
    public GameObject marker;    // a child of this prop or world
    private Player lastPresser;  // fine to keep while the module runs

    [ExternallyVisible]
    public void Press()
    {
        lastPresser = LocalPlayer.PlayerObject;

        // Send a stable id, never the Player or GameObject reference itself.
        BufferWriter writer = new BufferWriter();
        writer.Write(lastPresser.GetNetworkId());
        Networking.SendMessage(writer, null, SendType.Reliable);
    }

    void Update()
    {
        // == null asks the game, so it is also true once the object is destroyed.
        if (marker == null) return;
        marker.SetActive(lastPresser != null);
    }
}
```

## スレッドと呼び出しの実行順 [#one-thread-one-call-at-a-time]

ゲームは Unity のメインスレッドからモジュールを 1 回ずつ呼び出し、モジュール自体にはスレッドがありません。ロックは不要ですが、呼び出しの途中で待機することもできません。`StartCoroutine`、`Invoke`、`InvokeRepeating` は存在せず、コンパイルエラーになります。また、`async` メソッドが `await` で待機しなければならない場合、後で処理を再開する仕組みがありません。ゲームがモジュールを実行するのはイベントを配信したときだけです。独自のタイマーを用意して、`Update` で複数のフレームに処理を分けます。

バインディングが用意されている呼び出しはすべてメインスレッドで実行されていることを確認し、それ以外のスレッドからの呼び出しでは `InvalidOperationException` をスローします。メッセージは `<member> must be called from the main thread.` です。通常のイベント処理ではこの例外は発生しません。

## 計算時間の上限 [#the-time-budget]

すべてのスクリプトに対する 1 回の `Update` や、1 回のトリガーイベントなど、モジュールへの呼び出しごとに時間制限があります。制限時間は、時間の経過とともに回復する計算時間バケットの残量によって決まります。

| | ワールド | プロップまたはアバター |
| --- | --- | --- |
| 1 回の呼び出しの最大時間 | 200 ms | 50 ms |
| 残量を使い切ったときの最短制限時間 | 10 ms | 2 ms |
| 計算時間の回復量 | 1 秒あたり 200 ms | 1 秒あたり 50 ms |
| 計算時間バケットの容量 | 10 s | 0.5 s |

したがって、平均するとワールドスクリプトは実経過時間の 20 %、プロップやアバターのスクリプトは 5 % を使用できます。コンテンツの最初のフレームが実行されるまでは、1 回の呼び出しで計算時間の残量をすべて使えるため、ロード処理や最初の `Start` の呼び出しには余裕があります。時間はゲームがモジュールの処理を開始してから制御が戻るまで計測されるため、ゲーム側の呼び出しにかかった時間も含まれます。詳細は[制限](limits.md#compute-budget)を参照してください。

呼び出しが制限時間を超えると、ゲームはその場で処理を中断します。それ以降のコードは実行されず、`catch` や `finally` も実行されません。その呼び出しでまだ実行順が回ってきていないスクリプトも処理されません。ゲームは `TrapException` をログに記録し、その後もイベントを配信しますが、コードの途中で中断されたモジュールは復旧しません。以降、そのコンテンツへの呼び出しは毎回すぐに別の `TrapException` で失敗するため、コンテンツをロードし直すまでどのスクリプトも実行されません。単に 1 フレーム分の処理が抜けるのではなく、超えてはいけない上限として扱います。ゲームがスクリプトを生成して Inspector の値を適用する途中で上限に達した場合は、イベントの配信も停止します（後述）。

## スクリプトで例外が発生した場合の動作 [#when-your-script-throws]

捕捉されなかった例外の扱いは、発生した場所によって異なります。

| 例外の発生箇所 | 動作 |
| --- | --- |
| `Start`、`OnTriggerEnter` などの個別のイベント、またはボタンから呼び出されるメソッド | 呼び出しが終了し、モジュールは例外をエラーとしてログに記録します。スクリプトは引き続き実行されます。 |
| `Update`、`LateUpdate`、`FixedUpdate`、`Post` イベントなどのフレームイベント、または `OnPlayerJoined`、`OnPropSpawned`、`OnInputReady` などすべてのスクリプトに一度に配信されるイベント | すべてのスクリプトに対する呼び出しが一斉に終了します。まだ順番が回ってきていないスクリプトは、そのフレームのイベントを受け取り損ねます（[実行順序](events.md#execution-order)を参照）。次の呼び出しではすべて通常どおり実行されます。 |
| コンストラクター、フィールド初期化子、`OnAfterDeserialize` | モジュール全体が停止します。ログに `WasmVM threw a trap exception:` と表示され、コンテンツをロードし直すまで、そのコンテンツ内のどのスクリプトにもイベントが配信されなくなります。 |

いずれの場合もコンポーネントは有効なままで、プレイヤーには何も表示されません。失敗する可能性のある処理は `try` と `catch` で囲み、コンストラクターやフィールド初期化子には簡単な処理だけを記述します。初期設定は `Awake` や `Start` で行います。

スクリプトが属するコンテンツ以外のオブジェクトへの書き込みなど、ゲームへの呼び出しが失敗すると、ゲームは `<member> threw <ExceptionType>, dispatching to the wasm module to handle.` をログに記録し、スクリプトに例外をスローします。現在のゲームビルドではゲーム側の例外の種類にかかわらず、スクリプトに届く例外は常に `WasmScripting.WasmRemoteException` です。このため `catch (WasmAccessDeniedException)` では捕捉できず、そもそもコンパイルも通りません。WASM ビルド時にはそのクラスが `WasmScripting` 名前空間にないため、CCK のビルドは `CS0246` で失敗します。`WasmRemoteException` はモジュール内にしか存在しないため、その名前を記述すると Unity 側のコンパイルが失敗します。`Exception` を捕捉し、`Transform_set_position_1 requires Self scope, the target object is ExternalContent.` など、ゲームから渡されたメッセージを読み取ります。Debug ビルドでは `try` ブロック内のすべての例外が別の例外に包まれて `catch` に届くため（[ビルドパイプライン](build-pipeline.md#debug-and-release-builds)を参照）、どちらのビルドでも同じ例外を取得できる `e.GetBaseException()` を使います。

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class SafeCall : WasmBehaviour
{
    public Transform target;

    void Start()
    {
        try
        {
            target.position += Vector3.up;
        }
        catch (Exception e)
        {
            // The same exception in Debug and Release builds.
            Exception cause = e.GetBaseException();
            Debug.LogWarning("[SafeCall] could not move " + target.name + ": " + cause.Message);
        }
    }
}
```

モジュールを意図的に停止するには `CVR.CVRUtils.CrashVM()` を呼び出します。ゲームは `Purposely crashing the WasmVM.` をログに記録し、そのコンテンツにはイベントを配信しなくなります。このクラスはモジュール内にしか存在せず、Unity エディターには存在しないため、呼び出しは `#if CVR_SCRIPTING_ENVIRONMENT` の中に記述します。

## リフレクションの無効化 [#reflection-is-off]

CCK はリフレクション用のメタデータを除去してモジュールをビルドするため、モジュールのサイズを小さくできます。`Type.GetType`、`GetMethod`、`Activator.CreateInstance` など、実行時に名前から型やメンバーを検索するコードは動作しません。代わりに `switch` やデリゲートのテーブルを使います。モジュールのサイズが大幅に増えてもよければ、プロジェクトディスクリプターの Enable Reflection を有効にする方法もあります（[ビルドパイプライン](build-pipeline.md#project-descriptor)を参照）。

## 関連ページ [#related]

スクリプトの各処理が実行されるタイミングは[ランタイムのライフサイクル](runtime-lifecycle.md)、オブジェクトの所属に関する規則は[スクリプトからアクセスできるもの](permissions.md)、受け取れるすべてのイベントは[イベント](events.md)、計算時間、ストレージ、ネットワーク通信の上限値は[制限](limits.md)で確認できます。
