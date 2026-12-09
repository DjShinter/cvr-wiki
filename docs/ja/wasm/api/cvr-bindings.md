---
title: CVR のホスト関数
description: "CVR の WASM モジュールが提供する全インポート（Player、Avatar、AvatarPoint、LocalPlayer、Networking、Portal、Prop、WasmUtils、World、WorldSettings、WorldPermissions、FileStorage）について、対応リンカーとアクセスチェックの条件を示します。"
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

プレイヤーやプロップを扱う API からネットワーク通信やファイルストレージまで、スクリプトから呼び出せる CVR 固有の機能はすべてインポートモジュール `CVR` を経由します。`Player_fn_GetUserId_1` など、手書きのホスト関数が 226 個あり、World、WorldSettings、WorldPermissions、FileStorage はワールド専用、それ以外はワールド、プロップ、アバター向けにバインドされています。大半のゲッターは `CheckAccess` を呼び出しませんが、状態を変更する関数ではオーナーとスコープをチェックします。

以下の表は、CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）とゲームの public-scripting 2026-12-08 版（ビルド 27217775、スクリプティング対応の安定版 2026.4.0）を組み合わせた場合のリファレンスです。CCK のモジュールはゲーム側の 226 個の関数をすべて同名でインポートし、ゲーム側に定義のない `CVRClone_*` のインポートも 12 個宣言しています。このため、`CVR.CVRClone` を使うコードはコンパイルできますが、実行時にはどのコンテンツ種別でもスタブになります。スタブの扱いは[公開されていない API](not-exposed.md#in-the-module-but-not-callable)で説明しています。

## 表の読み方 [#conventions]

すべてのインポートは `CVR` モジュールに属し、名前は `<Type>_fn_<Method>_<n>` または `<Type>_get_<Property>_<n>` の形式に従います。命名規則の詳細は [API リファレンス](index.md#import-naming)で確認できます。

表の「C# API」列は、CCK の `CVR` と `WasmScripting` 名前空間にあるスタブ（`Assembly-CSharp.dll`）のうち、スクリプトで使うメンバーを示します。「オーナー」と「スコープ」の列には `CheckAccess(owner, scope, targetScope)` に渡すマスクを記載し、「なし」（`none`）は関数が `CheckAccess` を呼び出さないことを示します。引数として渡したハンドルのスコープをチェックする場合は、`Self (target)` のように対象の引数名も記載しています。各節の冒頭にある対応リンカーの記述で、ワールド用とプロップ用の両方に対応する API（ワールド、プロップ、アバター向け）と、ワールド用リンカーにのみ対応する API（ワールドスクリプト専用）を区別できます。プロップやアバターのスクリプトでワールド専用のインポートを使うと、スタブが既定値を返します。

Unity のメインスレッド以外で呼び出すと、どの関数でも `InvalidOperationException` が発生します。

[API リファレンス](index.md#world-linker-versus-prop-linker)にあるとおり、このビルドではアバタースクリプトのオーナーコンテキストが `None` です。そのため、アバタースクリプトからオーナーマスクのある関数を呼び出すと、マスクが `Any` でも `WasmAccessDeniedException` が発生します。利用できるのは、表の「オーナー」列が「なし」（`none`）の関数に限ります。

## Player [#player]

C# の型 `CVR.Player` は、ワールド用とプロップ用の両方のリンカーに対応します。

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

ローカルプレイヤーの移動には、[LocalPlayer.CharacterController](character-controller.md) の `TeleportTo` や `SetPosition` などを使います。表にある `SetOrigin*` は未実装です。

## LocalPlayer [#localplayer]

C# の型 `CVR.LocalPlayer` は、ワールド用とプロップ用の両方のリンカーに対応します。ローカルプレイヤーの移動と物理演算を扱う入れ子クラス `LocalPlayer.CharacterController` については、[LocalPlayer.CharacterController](character-controller.md) で操作と設定を説明しています。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | なし | なし | 自分自身を表す `Player` のハンドルです。 |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | なし | なし | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | なし | なし | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | 指定したカメラにローカルアバターの頭が映らないようにします。カメラは自分のコンテンツ内にある必要があります。 |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

旧 API の `LocalPlayer.SetPosition`、`SetVelocity`、`SetRotation`、`SetImmobilized`、`IgnoreCollision` などは、現在の `LocalPlayer` にはありません。古いスクリプトを移植する際は、`LocalPlayer.CharacterController` の対応する関数に置き換えます。

## Avatar [#avatar]

C# の型 `CVR.Avatar` は、ワールド用とプロップ用の両方のリンカーに対応します。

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

## AvatarPoint [#avatarpoint]

C# の型 `CVR.AvatarPoint` は両方のリンカーに対応し、`Player.GetViewPoint()` と `GetVoicePoint()` の戻り値に使われます。この型の以下の関数はいずれも `CheckAccess` を呼び出しません。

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

次の表に、CCK モジュールで宣言されているシグネチャを示します。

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

視点と音声の位置を定める処理は、`Assembly-CSharp.dll` の `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` と `AvatarHeadPoint` にあります。アバターを読み込むと、ゲームは視点の基準となる Transform を頭のボーンの子に、音声の位置の基準となる Transform を Voice Parent で指定したボーンの子に作成します。それぞれをアバターの視点と音声の位置に置き、静止時のアバターと同じ方向を向くように回転を設定します。このため、視点は頭のボーンの移動と回転に追従し、ボーンが上下に傾けば視点の向きもその分だけ変わります。照準をクロスヘアに正確に合わせるには、頭のボーンを基準とする視点の代わりに `Camera.main` を使います。カメラの取得方法は [CVR のカメラ](cvr-camera.md#the-players-view-cameramain)で確認できます。

アバターがヒューマノイドでない場合や、視点または音声の位置に非表示フラグが付いている間は、どのゲッターもプレイヤーオブジェクトの 1.6 m 上にある代替点を参照します。現在のビルドには、このフラグを設定する処理はありません。代替点の向きはプレイヤーオブジェクトと同じなので、正面方向のベクトルは上下に傾きません。基準の Transform と代替点の Transform は、いずれも `ABI_INTERNAL_OBJECT` タグを付けたゲームオブジェクトです。ハンドルのスコープは `ExternalContent` で、値は読み取れますが、Transform を動かすことはできません。

## Prop [#prop]

C# の型 `CVR.Prop` は `CVRSpawnable` のラッパーで、両方のリンカーに対応します。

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

スコープの条件が「Any (target)」の場合も、プレハブアセットのようにスコープが `None` のハンドルはチェックを通りません。

## Portal [#portal]

C# の型 `CVR.Portal` は、ワールド用とプロップ用の両方のリンカーに対応します。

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

## Networking [#networking]

C# の型 `WasmScripting.Networking` は両方のリンカーに対応し、以下の関数はいずれも `CheckAccess` を呼び出しません。メッセージの送受信の仕組みと通信上限は、[ネットワーク通信](../networking.md)で説明しています。

| インポート | C# API | 備考 |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` または `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | ホストは `(msgPtr, msgLen, idsPtr, idsLen, sendType)` を受け取ります。ループバックはゲスト側で処理され、ホストはローカルクライアント宛てのメッセージをキューに追加しません。 |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | 追加後のキューが 262144 バイトを超える場合、またはメッセージ 1 件だけで 15 バイトのヘッダー込みで 8128 バイトのバッチ上限を超える場合に真を返します。 |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | 現在のバースト使用量を 32768 で割った値です。上限や下限による切り詰めは行いません。 |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | 現在のゲームビルドではプレースホルダーです。オーナーを検索せずに生のハンドル `0` を返すため、ゲストが受け取る `Player` ラッパーは実在のプレイヤーを参照せず、`GetInstanceOwner() == LocalPlayer.PlayerObject` が真になることはありません。[ネットワーク通信](../networking.md#authority-patterns)にある、ネットワーク ID が最小のプレイヤーを選ぶ方法を使ってください。 |
| `Networking_get_Ping_1` | `Ping` | 単位はミリ秒です。 |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | このゲームビルドでは `0` を返します。 |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | 現在の Unix 時刻（ミリ秒）から開始時刻を引いた値です。このビルドでは実質的に現在の Unix 時刻を返します。 |

メッセージを受信すると、ゲスト側のエクスポート `CVR_Networking_OnReceiveMessage` を経由して、スクリプトに `Networking.OnReceiveMessage(Player sender, Span<byte> message)` デリゲートで通知されます。

## WasmUtils [#wasmutils]

C# の型 `WasmScripting.WasmUtils` は、ワールド用とプロップ用の両方のリンカーに対応します。`WasmUtils_fn_IsDestroyed_1`、`WasmUtils_fn_AddWasmBehaviour_1`、`WasmUtils_fn_CrashVM_1` は、`CVR.CCK.Wasm` に公開スタブがなく、CCK の WASM モジュールが内部で呼び出す関数です。スクリプトから直接呼び出すことはありません。ホスト側の実装は `WasmScripting.UtilBindings` と `WasmScripting.WasmUtilsBindings` に分かれています。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | なし | なし | ホストから見たハンドルのスコープを返します。 |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | なし | なし | この VM のオーナーコンテキストを返します。 |
| `WasmUtils_fn_IsDestroyed_1` | ランタイム内部 | なし | なし | ラッパーが参照するオブジェクトがすでに存在しなければ真を返します。エディター側の `ProxyExtensions.IsDestroyed()` も、同じチェックを C# で実行します。 |
| `WasmUtils_fn_AddWasmBehaviour_1` | ランタイム内部 | Any | Self (GameObject) | `WasmRuntimeBehaviour` を追加し、そのビヘイビアーの ID を渡して `LateInitialize` を呼び出します。 |
| `WasmUtils_fn_CrashVM_1` | ランタイム内部 | なし | なし | VM をクラッシュ状態にして、例外を発生させます。 |

`WasmUtils.GetObjectContext()` はゲスト側だけで結果を求められるため、対応するホスト関数をインポートしません。

## World [#world]

C# の型 `CVR.World` は、ワールド用リンカーにのみ対応します。

| インポート | C# API | 備考 |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | このゲームビルドでは `NotImplementedException` が発生します。 |
| `World_get_Name_1` | `Name` | `NotImplementedException` が発生します。 |
| `World_get_ContentId_1` | `ContentId` | `NotImplementedException` が発生します。 |

## WorldSettings [#worldsettings]

C# の型 `CVR.WorldSettings` は、ワールド用リンカーにのみ対応します。各設定の詳細は[ワールド設定](world-settings.md)で確認できます。

| インポート | C# API | オーナー | スコープ | 呼び出し先 |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

C# の型 `WasmScripting.WorldPermissions` はワールド用リンカーにのみ対応し、CCK とゲームのどちらでも、ホストバインディングは `WasmScripting.WorldPermissionsBindings` が担います。権限の詳細は[ワールド権限](../world-permissions.md)で説明しています。

| インポート | C# API | オーナー | スコープ | 備考 |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | リクエストされた権限の組み合わせをゲストメモリから読み取り、必要に応じて権限の確認ダイアログを開きます。 |

付与された権限の一覧は、ゲスト側のエクスポート `CVR_WorldPermissions_OnWorldPermissionsChanged` を通じて返されます。スクリプトでは `WorldPermissions.CurrentPermissions` から読み取れます。

## FileStorage [#filestorage]

C# の型 `WasmScripting.FileStorage` は、ワールド用リンカーにのみ対応します。どの関数もまず `(Any, Any)` でアクセスチェックを行います。その後、ワールドに `FileStorageApiAllowed` が付与されていなければ `FileStorageManager` が例外をスローします。権限と API の詳細は[ファイルストレージ](../file-storage.md)で確認できます。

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

## CVR モジュール外の関連 API [#not-in-the-cvr-module]

CVR に関連する API でも、このモジュールを経由しないものがあります。`CVR.CVRInput` はホストがゲストメモリに書き込んだ構造体を直接読むため、ホスト関数を持ちません（[CVR の入力](cvr-input.md)を参照）。`CVR.CVRCamera` には CCK のスタブはありますが、このビルドには対応するホスト関数がありません（[CVR のカメラ](cvr-camera.md)を参照）。`Debug.Log*`、`Object.Destroy`、`Object.Instantiate`、`GameObject.GetComponent*`、`AddComponent` は、インポートモジュール `UnityEngine` の手書きのバインディングです。実装は `Assembly-CSharp.dll` の `WasmScripting.Bindings.Manual` 名前空間にあります。これらのバインディングの詳細は[バインディング一覧](bindings-surface.mdx)で確認できます。

## 実装の参照先 [#source]

| コード | 役割 |
| --- | --- |
| `Assembly-CSharp.dll` の `WasmScripting` 名前空間 | CCK 側のホストバインディングの実装です。 |
| `CVR` と `WasmScripting` 名前空間の CCK スタブ（`Assembly-CSharp.dll`） | コンパイル時に参照する C# API です。 |
| `PlayerBindings`、`WasmScripting.LocalPlayerBindings`、`WasmScripting.AvatarBindings`、`WasmScripting.PropBindings`、`WasmScripting.PortalBindings`、`WasmScripting.NetworkingBindings`、`WasmScripting.UtilBindings`、`WasmScripting.WasmUtilsBindings`、`WasmScripting.WorldBindings`、`WasmScripting.WorldSettingsBindings`、`WasmScripting.WorldPermissionsBindings`、`WasmScripting.FileStorageBindings` | ゲーム側のホストバインディングの実装です。 |
| `BindingManager` | 各リンカーに割り当てるバインディングのグループを決めます。 |
| `WasmNetworkManager` | ネットワークのキューとその上限を管理します。 |

## 関連ページ [#related]

リンカーの違いとアクセスチェックの仕組みは [API リファレンス](index.md)で確認できます。ローカルプレイヤーの移動は [LocalPlayer.CharacterController](character-controller.md)、アクセス条件の詳細は[権限](../permissions.md)で説明しています。
