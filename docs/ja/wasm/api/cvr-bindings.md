---
title: CVR のホスト関数
description: "CVR の WASM モジュールにあるすべてのインポート（Player、Avatar、AvatarPoint、LocalPlayer、Networking、Portal、Prop、WasmUtils、World、WorldSettings、WorldPermissions、FileStorage）を、リンカーごとの利用可否とアクセスチェックとともに確認できます。"
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

プレイヤーやプロップの操作からネットワーク通信、ファイルストレージまで、スクリプトから呼び出せる CVR 固有の機能はすべて、インポートモジュール `CVR` を経由します。このモジュールには、`Player_fn_GetUserId_1` のような手書きのホスト関数が 226 個あります。World、WorldSettings、WorldPermissions、FileStorage はワールド専用で、それ以外はワールド、プロップ、アバター向けにバインドされています。大半のゲッターは `CheckAccess` を呼ばず、状態を変更する関数はオーナーとスコープをチェックします。

以下の表は、CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）とゲームの public-scripting 2026-11-28 版（ビルド 27001621）の組み合わせに対応しています。CCK のモジュールは、ゲーム側の 226 個の関数をすべて同じ名前でインポートします。ゲーム側に定義がない `CVRClone_*` のインポートも 12 個宣言しているため、`CVR.CVRClone` を使うコードはコンパイルできますが、どのコンテンツ種別でもスタブとしてしか動作しません。詳しくは[公開されていない API](not-exposed.md#in-the-module-but-not-callable)を参照してください。

## 表の読み方

インポートはすべて `CVR` モジュールにあり、名前は `<Type>_fn_<Method>_<n>` または `<Type>_get_<Property>_<n>` の形式です。詳しくは [API リファレンス](index.md#import-naming)を参照してください。

表の「C# API」列には、スクリプトで使うメンバーを示します。これらは CCK の `CVR` と `WasmScripting` 名前空間のスタブ（`Assembly-CSharp.dll`）にあります。「オーナー」と「スコープ」は `CheckAccess(owner, scope, targetScope)` に渡されるマスクです。「なし」（`none`）は、その関数が `CheckAccess` を呼び出さないことを示します。スコープのマスクを引数のハンドルと照合する場合は、`Self (target)` のように引数名も示します。各節のリンカーが「両方」の場合はワールド用とプロップ用（プロップとアバター）の両方で使えます。「ワールド用」の場合はワールドのスクリプトでのみ使えます。プロップやアバターからワールド専用のインポートを呼び出すと、スタブが既定値を返します。

どの関数も、Unity のメインスレッド以外から呼び出すと `InvalidOperationException` が発生します。

アバターで使う場合は、[API リファレンス](index.md#world-linker-versus-prop-linker)の注意事項も確認してください。このゲームビルドではアバターのスクリプトのオーナーコンテキストが `None` なので、オーナーマスクがある行の API は、マスクが `Any` でも `WasmAccessDeniedException` が発生します。アバターのスクリプトで動くのは、オーナーが「なし」（`none`）の行だけです。

## Player

リンカーは両方です。C# 型は `CVR.Player` です。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | なし | なし | ローカルプレイヤーも含みます。 |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | なし | なし | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | ワールドに `AccessUserIdentity` が許可されていなければ `Guid.Empty` を返します。 |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | ワールド権限による制限はありません。 |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | なし | なし | ネットワークメッセージの宛先指定に使う `short` 型の ID です。 |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | なし | なし | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | なし | なし | `AvatarPoint` を返します。 |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | なし | なし | `AvatarPoint` を返します。 |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | なし | なし | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | なし | なし | |
| `Player_fn_GetGravity_1` | `GetGravity()` | なし | なし | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | `NotImplementedException` が発生します。 |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | `NotImplementedException` が発生します。 |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | なし | なし | `CVR.Avatar` を返します。 |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | なし | なし | `CVR.Prop[]` を返します。 |

ローカルプレイヤーを移動するには、[LocalPlayer.CharacterController](character-controller.md) の `TeleportTo` や `SetPosition` などを使ってください。上の `SetOrigin*` 関数は未実装です。

## LocalPlayer

リンカーは両方です。C# 型は `CVR.LocalPlayer` です。ローカルプレイヤーの移動と物理演算は、入れ子になった `LocalPlayer.CharacterController` クラスが扱います。詳しくは [LocalPlayer.CharacterController](character-controller.md) を参照してください。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | なし | なし | 自分自身を表す `Player` のハンドルです。 |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | なし | なし | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | なし | なし | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | 指定したカメラにローカルアバターの頭が映らないようにします。カメラは自分のコンテンツ内にある必要があります。 |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

古いスクリプトを移行する場合は、`LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation`、`SetImmobilized`、`IgnoreCollision` などを `LocalPlayer` から呼び出している箇所を、`LocalPlayer.CharacterController` の対応する関数に置き換えてください。

## Avatar

リンカーは両方です。C# 型は `CVR.Avatar` です。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | なし | なし | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | なし | なし | このスクリプトが実行されているアバターです。アバター以外では `null` を返します。 |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | なし | なし | |
| `Avatar_fn_GetName_1` | `GetName()` | なし | なし | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | なし | なし | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | なし | なし | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | なし | なし | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | スコープの制限はなく、ワールドやプロップのスクリプトから任意のアバターに設定できます。 |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | なし | なし | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

リンカーは両方です。C# 型は `CVR.AvatarPoint` で、`Player.GetViewPoint()` と `GetVoicePoint()` が返します。以下の関数はどれも `CheckAccess` を呼び出しません。

| インポート | C# API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()`（ワールド座標系） |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()`（ワールド座標系） |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

CCK モジュールでのシグネチャは次のとおりです。

| C# API | 戻り値 | ゲームが返す内容 |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | 基準の Transform。アバターに基準の Transform がなければ `null` です（下記参照）。 |
| `Vector3 GetPointPosition()` | ワールド座標系での位置 | 基準の Transform の位置。なければ代替点の位置です。 |
| `Vector3 GetLocalPointPosition()` | ローカル座標系での位置 | 視点は頭のボーン、音声の位置は親に指定したボーンを基準にした位置です。 |
| `Vector3 GetRelativePointPosition()` | `Vector3` | 点の位置からアバターのルートの位置を引いた値です。 |
| `Quaternion GetPointRotation()` | ワールド座標系での回転 | |
| `Quaternion GetLocalPointRotation()` | ローカル座標系での回転 | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | アバターのルートの回転を基準にした、点の回転です。 |
| `Vector3 GetPointForward()`、`GetPointRight()`、`GetPointUp()` | ワールド座標系での方向 | 基準の Transform の各軸の向き。なければ代替点の各軸の向きです。 |

これらの点は、`Assembly-CSharp.dll` の `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` と `AvatarHeadPoint` が作成します。アバターの読み込み時に、ゲームは視点の基準となる Transform を頭のボーンの子として作成します。音声の位置については、アバターの Voice Parent で指定したボーンを使います。Transform はアバターの視点または音声の位置に置かれ、静止時にアバターと同じ正面を向くように回転が設定されます。そのため、視点は頭のボーンと一緒に移動・回転し、頭のボーンが上下を向けば視点もそれに従います。照準をクロスヘアに正確に合わせるには、`Camera.main` を使ってください。詳しくは [CVR のカメラ](cvr-camera.md#the-players-view-cameramain)を参照してください。

アバターがヒューマノイドでない場合、または点に非表示フラグが付いている間は、すべてのゲッターがプレイヤーオブジェクトの 1.6 m 上にある代替点を使います。現在のゲームビルドでは、このフラグを設定する処理はありません。代替点の回転はプレイヤーオブジェクトと同じで、正面ベクトルは上下に傾きません。基準と代替点の Transform は、`ABI_INTERNAL_OBJECT` タグが付いたゲームオブジェクトです。ハンドルのスコープは `ExternalContent` なので、値は読み取れますが、位置は変更できません。

## Prop

リンカーは両方です。C# 型は `CVR.Prop` で、`CVRSpawnable` のラッパーです。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | なし | なし | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | なし | なし | このスクリプトが実行されているプロップです。プロップ以外では `null` を返します。 |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | なし | なし | |
| `Prop_fn_GetName_1` | `GetName()` | なし | なし | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | なし | なし | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | なし | なし | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | なし | なし | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | `CVRSpawnable.Delete()` を呼び出します。ワールドのスクリプトと、そのプロップをスポーンしたプレイヤーのクライアントで動くプロップのスクリプトから使えます。 |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | なし | なし | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

「Any (target)」でも、スコープが `None` のハンドル（プレハブアセット）は拒否されます。

## Portal

リンカーは両方です。C# 型は `CVR.Portal` です。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | なし | なし | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | なし | なし | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | ポータルが無効になっている場合は無視されます。 |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | なし | なし | |
| `Portal_get_Spawner_1` | `Spawner` | なし | なし | |
| `Portal_get_RootObject_1` | `RootObject` | なし | なし | |
| `Portal_get_RootTransform_1` | `RootTransform` | なし | なし | |

## Networking

リンカーは両方です。C# 型は `WasmScripting.Networking` です。以下の関数はどれも `CheckAccess` を呼び出しません。メッセージの送受信の仕組みや容量制限は、[ネットワーク通信](../networking.md)を参照してください。

| インポート | C# API | 備考 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` または `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | ホストは `(msgPtr, msgLen, idsPtr, idsLen, sendType)` を受け取ります。ループバックはゲスト側で処理され、ホストはローカルクライアント宛てのメッセージをキューに追加しません。 |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | 追加後のキューが 262144 バイトを超える場合、またはメッセージ 1 件だけで 15 バイトのヘッダー込みで 8128 バイトのバッチ上限を超える場合に真を返します。 |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | 現在のバースト使用量を 32768 で割った値です。上限や下限による切り詰めは行いません。 |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | 現在のゲームビルドではプレースホルダーです。オーナーを検索せずに生のハンドル `0` を返すため、ゲストが受け取る `Player` ラッパーは実在のプレイヤーを参照せず、`GetInstanceOwner() == LocalPlayer.PlayerObject` が真になることはありません。[ネットワーク通信](../networking.md#authority-patterns)にある、ネットワーク ID が最小のプレイヤーを選ぶ方法を使ってください。 |
| `Networking_get_Ping_1` | `Ping` | 単位はミリ秒です。 |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | このゲームビルドでは `0` を返します。 |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | 現在の Unix 時刻（ミリ秒）から開始時刻を引いた値です。このビルドでは実質的に現在の Unix 時刻を返します。 |

受信メッセージはゲスト側のエクスポート `CVR_Networking_OnReceiveMessage` を経由して届きます。スクリプトでは `Networking.OnReceiveMessage(Player sender, Span<byte> message)` デリゲートとして受け取ります。

## WasmUtils

リンカーは両方です。C# 型は `WasmScripting.WasmUtils` です。`WasmUtils_fn_IsDestroyed_1`、`WasmUtils_fn_AddWasmBehaviour_1`、`WasmUtils_fn_CrashVM_1` には、`CVR.CCK.Wasm` 内に公開された CCK スタブがありません。CCK の WASM モジュールが内部で呼び出すため、自分のコードからは呼び出しません。ホスト側では、これらの関数は `WasmScripting.UtilBindings` と `WasmScripting.WasmUtilsBindings` に分かれています。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | なし | なし | ホストから見たハンドルのスコープを返します。 |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | なし | なし | この VM のオーナーコンテキストを返します。 |
| `WasmUtils_fn_IsDestroyed_1` | ランタイム内部 | なし | なし | ラッパーが参照するオブジェクトがすでに存在しなければ真を返します。エディター側の `ProxyExtensions.IsDestroyed()` も、同じチェックを C# で実行します。 |
| `WasmUtils_fn_AddWasmBehaviour_1` | ランタイム内部 | Any | Self (GameObject) | `WasmRuntimeBehaviour` を追加し、そのビヘイビアーの ID を渡して `LateInitialize` を呼び出します。 |
| `WasmUtils_fn_CrashVM_1` | ランタイム内部 | なし | なし | VM をクラッシュ状態にして、例外を発生させます。 |

`WasmUtils.GetObjectContext()` はゲスト側で結果を返すため、ホストからのインポートはありません。

## World

リンカーはワールド用です。C# 型は `CVR.World` です。

| インポート | C# API | 備考 |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | このゲームビルドでは `NotImplementedException` が発生します。 |
| `World_get_Name_1` | `Name` | `NotImplementedException` が発生します。 |
| `World_get_ContentId_1` | `ContentId` | `NotImplementedException` が発生します。 |

## WorldSettings

リンカーはワールド用です。C# 型は `CVR.WorldSettings` です。詳しくは[ワールド設定](world-settings.md)を参照してください。

| インポート | C# API | オーナー | スコープ | 呼び出し先 |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

リンカーはワールド用です。C# 型は `WasmScripting.WorldPermissions` です。ホストバインディングは、CCK とゲームのどちらでも `WasmScripting.WorldPermissionsBindings` です。詳しくは[ワールド権限](../world-permissions.md)を参照してください。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | リクエストされた権限の組み合わせをゲストメモリから読み取り、必要に応じて権限の確認ダイアログを開きます。 |

許可された権限はゲスト側のエクスポート `CVR_WorldPermissions_OnWorldPermissionsChanged` を経由して返され、`WorldPermissions.CurrentPermissions` で確認できます。

## FileStorage

リンカーはワールド用です。C# 型は `WasmScripting.FileStorage` です。どの関数も `(Any, Any)` でアクセスチェックを行い、その後、ワールドに `FileStorageApiAllowed` が許可されていなければ `FileStorageManager` が例外を発生させます。詳しくは[ファイルストレージ](../file-storage.md)を参照してください。

| インポート | C# API |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## CVR モジュールに含まれない API

CVR 関連の API の一部は、このモジュールに含まれていません。`CVR.CVRInput` は、ホストがゲストメモリに書き込んだ構造体を読み取るため、ホスト関数がありません（[CVR Input](cvr-input.md)を参照）。`CVR.CVRCamera` は CCK にスタブがありますが、このビルドにはホスト関数がありません（[CVR のカメラ](cvr-camera.md)を参照）。`Debug.Log*`、`Object.Destroy`、`Object.Instantiate`、`GameObject.GetComponent*`、`AddComponent` は、`UnityEngine` インポートモジュールの手書きのバインディングで、`Assembly-CSharp.dll` の `WasmScripting.Bindings.Manual` 名前空間に実装されています。詳しくは[バインディング一覧](bindings-surface.mdx)を参照してください。

## 参照元

| コード | 役割 |
| --- | --- |
| `Assembly-CSharp.dll` の `WasmScripting` 名前空間 | CCK 側のホストバインディングの実装です。 |
| `CVR` と `WasmScripting` 名前空間の CCK スタブ（`Assembly-CSharp.dll`） | コンパイル時に参照する C# API です。 |
| `PlayerBindings`、`WasmScripting.LocalPlayerBindings`、`WasmScripting.AvatarBindings`、`WasmScripting.PropBindings`、`WasmScripting.PortalBindings`、`WasmScripting.NetworkingBindings`、`WasmScripting.UtilBindings`、`WasmScripting.WasmUtilsBindings`、`WasmScripting.WorldBindings`、`WasmScripting.WorldSettingsBindings`、`WasmScripting.WorldPermissionsBindings`、`WasmScripting.FileStorageBindings` | ゲーム側のホストバインディングの実装です。 |
| `BindingManager` | 各リンカーに割り当てるバインディングのグループを決めます。 |
| `WasmNetworkManager` | ネットワークのキューとその上限を管理します。 |

## 関連項目

[API リファレンス](index.md)では、リンカーの使い分けとアクセスチェックの仕組みを説明します。[LocalPlayer.CharacterController](character-controller.md) と[権限](../permissions.md)も参照してください。
