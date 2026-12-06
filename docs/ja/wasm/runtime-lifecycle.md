---
title: ランタイムのライフサイクル
description: CVR の WASM スクリプトが WasmVMAnchor のモジュールから起動し、ホストによるイベント配信を経て終了するまでの処理を解説します。
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

WASM スクリプトの実行は、コンテンツのルートにある `WasmVMAnchor` に格納された、コンパイル済みの `WasmModuleAsset` を起点とします。コンテンツを読み込むと、CVR は `WasmVM` を追加し、モジュールを読み込むかコンパイルしたうえで、ワールド用またはプロップ用のリンカーでインスタンス化します。続いて、ビヘイビアーごとに `scripting_create_instance` と `scripting_deserialize_instance` を呼び出します。初期化が済むと、ホストは `scripting_call_*` エクスポートを介して Unity、物理、ゲームのイベントをスクリプトに配信します。

## ビルドから終了までの流れ [#stages]

1. ビルド時は、[ビルドパイプライン](build-pipeline.md)が C# をコンパイルして `Assets/WasmModule.wasm` を生成し、各 `WasmBehaviour` を `WasmRuntimeBehaviour` に差し替えます。さらに、`WasmVMAnchor` の `behaviourInfos`、`moduleAsset`、`definedGameEvents`、`bindingVersion` にビルド結果を設定します。
2. コンテンツの読み込み時は、`WasmScriptingBridge` がコンテンツの種類に応じて処理を分けます。プロップとアバターでは、コンテンツローダーのタスク（`SetupWasmOnGameObject`）が `WasmManager.PropLinker` を使って `WasmVM.Setup` を実行します。ワールドでは、シーン読み込みイベントの後に、ワールドのフィルタリング時に集めたすべての `WasmRuntimeBehaviour` を対象として、`WasmManager.WorldLinker` を使う `SetupWasmInScene` が実行されます。
3. VM のセットアップでは、モジュールを読み込んで Store を作成し、モジュールをインスタンス化します。その後、初期化用のエクスポートを呼び出してすべてのビヘイビアーを作成し、それぞれの状態をデシリアライズします。
4. イベントの配信では、`WasmVM` と `WasmRuntimeBehaviour` の Unity コールバックや、CVR のゲームイベントを受けて、ホストがゲストを呼び出します。
5. VM の終了時には `WasmVM.OnDestroy` が Store と Module を破棄し、ゲームの終了時には `WasmManager.OnDestroy` がリンカーと Engine、Config を破棄します。

ワールドの処理が遅れて `FilteredInCVRWorldAwake` が false の場合、ブリッジは「World processing was done late, WASM will not be available for this world.」とログに記録し、そのワールドのセットアップをすべて省略します。

## VM ごとのセットアップ [#setup-per-vm]

次のコードは、`WasmVM` のセットアップ処理である `WasmVM.Setup` を抜粋したものです。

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

プロップとアバターでは、コンテンツローダーのワーカータスクがモジュールの読み込みとスタブの補完を担当し、インスタンス化とゲストへの呼び出しはすべてメインスレッドで行われます。セットアップの途中で例外が発生すると、ランタイムが例外をログに記録し、VM の `IsCrashed` をセットします。

### モジュールキャッシュ [#module-cache]

`LoadCachedWasmModule` は、モジュールのバイト列から FNV-1a ハッシュを求め、コンテンツのキャッシュ先に対応するシリアライズ済みのモジュールがあるか調べます。キャッシュが見つかれば `Module.DeserializeFile` で読み込みますが、クライアントが Wine または Proton 上で動作している場合は、バイト配列を `Module.Deserialize` に渡して読み込みます。キャッシュがなければ `Module.FromBytes` でコンパイルして `module.Serialize()` の結果をキャッシュに保存し、読み込みに失敗した場合もコンパイルに切り替えます。

### スタブの補完 [#stub-filling]

`FillNonLinkedWithEmptyStubs` はモジュールがインポートする関数を調べ、リンカーに定義が見つからない関数には、戻り値の領域をゼロで埋めるスタブを割り当てます。不足している関数がスタブで補われるため、プロップがワールド専用の関数をインポートしていてもモジュールを読み込め、新しい CCK でビルドしたモジュールも古いクライアントで動作します。

## ビヘイビアーごとのインスタンス化 [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` は、ビルド内のクラス一覧でビヘイビアーのクラスを指すインデックスです。`WasmBuildProcessor` がクラス名の FNV-1a ハッシュ順にクラスを並べて 0 から ID を割り当て、ゲストがその ID に対応する派生クラスをインスタンス化します。インスタンスの作成とデシリアライズのどちらかでトラップが発生すると、ランタイムは「WasmVM threw a trap exception」とログに記録し、`IsCrashed` をセットして `WasmVM` コンポーネントを無効にします。

実行時に `WasmUtils.AddWasmBehaviour` でビヘイビアーを追加した場合は、`WasmRuntimeBehaviour.LateInitialize` を通じて初期化されます。

## イベントのエクスポート一覧 [#event-export-table]

`WasmVM.InitializeEvents` が次のゲストエクスポートを検索するのは初期化時の一度だけで、以降の呼び出しにはキャッシュした結果を使います。

### Unity のライフサイクル [#unity-lifecycle]

ビヘイビアーごとの `Awake`、`Start`、`OnEnable`、`OnDisable`、`OnDestroy` や、描画、マウスなどのイベントは、共通のエクスポート `scripting_call_event(handle, scriptEventId)` で配信します。イベントの種類を示す `scriptEventId` には、`WasmScripting.Enums.ScriptEvent` の値を渡します。

更新系のイベントでは、ホストがエクスポートを 1 回呼び出すと、すべてのアクティブなビヘイビアーにまとめて配信されます。

| ゲストエクスポート | 呼び出し元 |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` が指すのはビヘイビアーのハンドルを並べた `long[count]` で、この配列はホストが呼び出しのたびにゲストメモリに確保します。

### 物理イベント [#physics]

| ゲストエクスポート | 対応するイベント |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

ホストが `colliderTypeId` を `TypeMap` から取得して渡すため、ゲストは個々のコライダーを実際の型に対応するラッパーで扱えます。

### スクリプトイベント [#script-events]

UnityEvent の参照先を付け替えた場合や `TriggerScriptEvent` を呼び出した場合は、次のエクスポートを介してイベントが配信されます。

| ゲストエクスポート | 引数 |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | なし |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool を i32 として渡します。 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | ラップ済みのオブジェクト |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | ホスト側で購読しているイベント |

### ゲームイベント [#game-events]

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

ホストは、モジュール内のビヘイビアーが一つでも定義しているゲームイベントだけを購読します（`WasmVMAnchor.definedGameEvents`）。スクリプトから扱えるイベントの全一覧は、[イベント](events.md)で確認できます。

## 呼び出しごとの処理 [#per-call-sequence]

ホストはイベントを配信するたびに、次の順序で処理します。

1. `IsCrashed` がセットされていれば配信を打ち切ります。更新系イベントとゲームイベントでは、アクティブなビヘイビアーが一つもない場合もここで終了します。
2. `StartEpochTimer()` を呼び出します。これにより `VMData.Current` が設定され、計算時間バケットが補充されて、計算時間の上限が有効になります（[制限](limits.md#compute-budget)を参照）。
3. 引数をゲストメモリにマーシャリングしたうえで、対応するエクスポートを呼び出します。
4. `StopEpochTimer()` を呼び出し、処理にかかった時間をバケットから差し引いて、タイマースレッドを待機状態に戻します。

現行ビルドで `TrapException` を捕捉するのは、セットアップ、インスタンスの作成、デシリアライズのときに限られます。通常のイベント処理でトラップが発生しても、エラーは Unity のログに記録されるだけで、VM はクラッシュ状態になりません。

## 例外の伝達 [#exception-flow]

どのバインディングでも、処理本体を `try` と `catch` で囲み、捕捉した例外を `WasmBindingUtils.RaiseException` に渡します。

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` は例外をエラーとしてログに記録した後、例外の型を起点に、基底型をたどりながら登録済みの数値 ID を探します。次に、`scripting_alloc` で確保したゲストメモリにメッセージを UTF-8 で書き込み、`scripting_raise_exception(id, msgPtr, msgLen)` を呼び出します。現行ビルドの `BindingManager.Initialize` が例外の型として登録するのは ID 1 の `System.Exception` だけなので、スクリプトには常にホストのメッセージを含んだ汎用の例外が届きます。型は共通のため、スクリプト側で例外を捕捉して処理を分ける場合は、メッセージで判別します。

## 終了処理 [#teardown]

ビヘイビアーに `OnDestroy` が定義されている場合は、`WasmRuntimeBehaviour` がそのイベントをゲストに配信します。続く `WasmVM.OnDestroy` は `Disposed` をセットしてから、フレームドライバー、ゲームイベント、入力、ワールド権限の購読を解除し、ホスト側のイベントハンドラーを取り外します。その後、`VMData.Current` をクリアし、Store と Module を破棄してから `WasmNetworkManager.UnregisterVM` を呼び出します。ゲームが終了すると、`WasmManager.OnDestroy` が両方のリンカーと Engine、Config を破棄し、タイマースレッドを停止します。

ワールドをアンロードする際には、ワールドスクリプトが変更したグローバル状態も `WasmGlobalStateGuards.RestoreAll()` によって復元されます（[制限](limits.md#guards)を参照）。

## 実装の参照先 [#source]

| 参照元 | 内容 |
| --- | --- |
| `WasmVM` | セットアップ、モジュールキャッシュ、イベント、計算時間バケット、終了処理 |
| `WasmRuntimeBehaviour` | ビヘイビアーごとの Unity コールバック |
| `VMData` | バインディングが参照する VM ごとのデータ |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | コンテンツ読み込み時の処理とリンカーの選択 |

## 関連ページ [#related]

[イベント](events.md)にはスクリプトで使えるイベントの一覧、[アーキテクチャ](architecture.md)には各要素の構成と接続関係、[権限](permissions.md)にはバインディングがスローすることのある例外がまとまっています。
