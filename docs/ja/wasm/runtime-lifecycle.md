---
title: ランタイムのライフサイクル
description: CVR の WASM スクリプトが WasmVMAnchor 上のモジュールから起動し、ホストからイベントを受け取り、終了するまでの流れを説明します。
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

スクリプトの実行は、コンテンツのルートにある `WasmVMAnchor` から始まります。ここにはコンパイル済みの `WasmModuleAsset` が格納されています。コンテンツを読み込むと、CVR は `WasmVM` を追加し、モジュールを読み込むかコンパイルして、ワールド用またはプロップ用のリンカーでインスタンス化します。続いて、ビヘイビアーごとに `scripting_create_instance` と `scripting_deserialize_instance` を呼び出します。以降、ホストは `scripting_call_*` エクスポートを呼び出し、Unity、物理、ゲームの各イベントをスクリプトに配信します。

## 実行の流れ

1. ビルド時に、[ビルドパイプライン](build-pipeline.md)が C# を `Assets/WasmModule.wasm` にコンパイルします。各 `WasmBehaviour` を `WasmRuntimeBehaviour` に置き換え、`WasmVMAnchor` に `behaviourInfos`、`moduleAsset`、`definedGameEvents`、`bindingVersion` を設定します。
2. コンテンツの読み込み時は、`WasmScriptingBridge` が 2 つの経路で処理します。プロップとアバターはコンテンツローダーのタスク（`SetupWasmOnGameObject`）を経由し、`WasmManager.PropLinker` を使って `WasmVM.Setup` を実行します。ワールドはシーン読み込みイベントの後で、フィルタリング時に集めたすべての `WasmRuntimeBehaviour` を対象に、`WasmManager.WorldLinker` を使って `SetupWasmInScene` を実行します。
3. VM のセットアップでは、モジュールを読み込み、Store を作成してモジュールをインスタンス化します。初期化用のエクスポートを実行し、すべてのビヘイビアーを作成してデシリアライズします。
4. イベントの配信時は、`WasmVM` と `WasmRuntimeBehaviour` の Unity コールバック、および CVR のゲームイベントからゲストを呼び出します。
5. 終了処理では、`WasmVM.OnDestroy` が Store と Module を破棄します。ゲームを終了するときは、`WasmManager.OnDestroy` がリンカー、Engine、Config を破棄します。

ワールドの処理が遅れた場合（`FilteredInCVRWorldAwake` が false の場合）、ブリッジは「World processing was done late, WASM will not be available for this world.」とログに出力し、セットアップを行いません。

## VM ごとのセットアップ

以下は `WasmVM` の `WasmVM.Setup` を抜粋したものです。

```csharp
LoadCachedWasmModule(assetInfo, moduleAsset, out _module);
_store = new Store(WasmManager.Engine);
FillNonLinkedWithEmptyStubs(linker, _store, _module);
MTJobManager.RunOnMainThread("InitializeVM", () => {
    _accessManager = new WasmAccessManager(rootTransform);
    StartEpochTimer();
    _instance = linker.Instantiate(_store, _module);
    _data = new VMData { VM = this, AccessManager = _accessManager,
        Memory = _instance.GetMemory("memory"),
        GuestAlloc = _instance.GetFunction<int, int>("scripting_alloc"),
        GuestRaiseException = _instance.GetAction<int, int, int>("scripting_raise_exception") };
    _instance.GetAction("_initialize")?.Invoke();
    _instance.GetAction("scripting_initialize")?.Invoke();
    // look up scripting_create_instance / scripting_deserialize_instance
    InitializeEvents();
    WasmNetworkManager.RegisterVM(this);
    // CreateInstance for every behaviour, then DeserializeInstance for every behaviour
    StopEpochTimer();
}, true);
```

プロップとアバターの場合、モジュールの読み込みとスタブの補完はコンテンツローダーのワーカータスクで行います。インスタンス化とゲストへの呼び出しはすべてメインスレッドで実行します。セットアップ中に例外が発生すると、ログに記録され、VM の `IsCrashed` がセットされます。

### モジュールのキャッシュ

`LoadCachedWasmModule` は FNV-1a でモジュールのバイト列をハッシュ化し、コンテンツのキャッシュ先にシリアライズ済みのモジュールがあるかを調べます。キャッシュが見つかると `Module.DeserializeFile` で読み込みます。クライアントが Wine または Proton 上で動いている場合は、バイト配列から `Module.Deserialize` で読み込みます。キャッシュがなければ `Module.FromBytes` でコンパイルし、`module.Serialize()` の結果をキャッシュに書き込みます。キャッシュの読み込みに失敗した場合もコンパイルし直します。

### スタブの補完

`FillNonLinkedWithEmptyStubs` はモジュールがインポートする関数を順に調べ、リンカーに定義のない関数に、戻り値を格納する領域をゼロで埋めるスタブを割り当てます。このため、ワールド専用の関数をインポートするプロップのモジュールも読み込めます。新しい CCK でビルドしたモジュールが古いクライアントでも動くのも、この仕組みによるものです。

## ビヘイビアーごとのインスタンス化

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` は、ビルド内でのビヘイビアーのクラスのインデックスです。`WasmBuildProcessor` がクラス名の FNV-1a ハッシュでクラスを並べ替え、0 から順に ID を振ります。ゲストはその ID から対応する派生クラスを生成します。どちらかの呼び出しでトラップが発生すると、「WasmVM threw a trap exception」とログに出力し、`IsCrashed` をセットして `WasmVM` コンポーネントを無効にします。

実行時に `WasmUtils.AddWasmBehaviour` で追加したビヘイビアーは、`WasmRuntimeBehaviour.LateInitialize` を経由して初期化されます。

## イベントのエクスポート一覧

`WasmVM.InitializeEvents` は、以下のゲストエクスポートを一度だけ検索してキャッシュします。

### Unity のライフサイクル

ビヘイビアーごとのイベント（`Awake`、`Start`、`OnEnable`、`OnDisable`、`OnDestroy`、描画やマウスのイベントなど）はすべて、単一のエクスポート `scripting_call_event(handle, scriptEventId)` を経由します。`scriptEventId` には `WasmScripting.Enums.ScriptEvent` の値を使います。

更新系のイベントは、1 回の呼び出しですべてのアクティブなビヘイビアーに配信されます。

| ゲストエクスポート | 呼び出し元 |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` は、ビヘイビアーのハンドルを並べた `long[count]` を指します。ホストは呼び出しのたびに、この配列をゲストメモリに確保します。

### 物理

| ゲストエクスポート | 対応するイベント |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` は `TypeMap` から取得します。ゲストはこの ID を使い、実際のコライダーの型に合わせてオブジェクトをラップします。

### スクリプトイベント

参照先を付け替えた UnityEvents と `TriggerScriptEvent` は、次のエクスポートを使います。

| ゲストエクスポート | 引数 |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | なし |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool を i32 として渡します。 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | ラップ済みのオブジェクト |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | ホスト側で購読しているイベント |

### ゲームイベント

| ゲストエクスポート | 用途 |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`、`OnPlayerLeft`、`OnPlayerRespawned`、プレイヤーのトリガーイベントと衝突イベント |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`、`OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | プロップのトリガーイベント |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | プロップの衝突イベント |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`、`OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | インスタンスのオーナーが変わったときだけ `OnInstanceOwnerChange` を配信します。現行のゲームビルドでは `Networking.GetInstanceOwner()` が実際のプレイヤーを返さないため、更新権限の判定には使わないでください（[ネットワーク通信](networking.md#authority-patterns)を参照）。 |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | ネットワークメッセージの受信 |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | ワールドの VM のみ |
| `CVR_Input_GetInputPointer() -> i32` | ホストが `CVRInputStruct` を書き込む位置を、初期化時に一度だけ読み取ります。 |

ゲームイベントを購読するのは、モジュール内のいずれかのビヘイビアーがそのイベントを定義している場合だけです（`WasmVMAnchor.definedGameEvents`）。スクリプトで使えるイベントは、[イベント](events.md)で一覧にしています。

## 呼び出しごとの処理

イベントを配信するたびに、次の 4 ステップを実行します。

1. `IsCrashed` がセットされていれば、ここで処理を終えます。更新系イベントとゲームイベントでは、アクティブなビヘイビアーがない場合も処理を終えます。
2. `StartEpochTimer()` を呼び出します。このメソッドは `VMData.Current` を設定し、計算時間バケットを補充して、計算時間の上限を有効にします（[制限](limits.md#compute-budget)を参照）。
3. 引数をゲストメモリにマーシャリングして、エクスポートを呼び出します。
4. `StopEpochTimer()` を呼び出します。このメソッドは消費した時間をバケットから差し引き、タイマースレッドを待機状態にします。

現行ビルドでは、`TrapException` を捕捉するのはセットアップ、インスタンスの作成、デシリアライズの処理だけです。通常のイベント中にトラップが発生した場合は Unity のログに記録され、VM はクラッシュ状態になりません。

## 例外の伝わり方

すべてのバインディングは処理本体を `try`／`catch` で囲み、例外を `WasmBindingUtils.RaiseException` に渡します。

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` は例外をエラーとしてログに記録し、その型の数値 ID を基底型までたどって探します。続いて `scripting_alloc` で確保したゲストメモリに UTF-8 のメッセージを書き込み、`scripting_raise_exception(id, msgPtr, msgLen)` を呼び出します。現行ビルドの `BindingManager.Initialize` は `System.Exception` だけを ID 1 として登録します。そのため、スクリプトが受け取るのは常にホストのメッセージを持つ汎用の例外です。捕捉した例外を判別するときは、メッセージを確認してください。

## 終了処理

ビヘイビアーが `OnDestroy` を定義していれば、`WasmRuntimeBehaviour` がそのイベントをゲストに転送します。その後、`WasmVM.OnDestroy` は `Disposed` をセットし、フレームドライバー、ゲームイベント、入力、ワールド権限の購読を解除します。さらに、ホスト側のイベントハンドラーを取り外し、`VMData.Current` をクリアして Store と Module を破棄し、`WasmNetworkManager.UnregisterVM` を呼び出します。ゲーム終了時は、`WasmManager.OnDestroy` が両方のリンカーと Engine、Config を破棄し、タイマースレッドを停止します。

ワールドのアンロード時には、`WasmGlobalStateGuards.RestoreAll()` がワールドスクリプトによって変更されたグローバル状態を元に戻します（[制限](limits.md#guards)を参照）。

## 参照元

| 参照元 | 内容 |
| --- | --- |
| `WasmVM` | セットアップ、モジュールキャッシュ、イベント、計算時間バケット、終了処理 |
| `WasmRuntimeBehaviour` | ビヘイビアーごとの Unity コールバック |
| `VMData` | バインディングが参照する VM ごとのデータ |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | コンテンツ読み込み時の処理とリンカーの選択 |

## 関連ページ

[イベント](events.md)ではスクリプトで使えるイベントの一覧を、[アーキテクチャ](architecture.md)では各要素の構成を、[権限](permissions.md)ではバインディングがスローする例外を確認できます。
