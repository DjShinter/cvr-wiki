---
title: "パラメーターストリーム"
description: "CVRParameterStream が実行時に読み取れるデータソース（CVRParameterStreamEntry.Type）の一覧です。取得した値は、Animator パラメーター、変数バッファー、カスタム浮動小数点値、アバターの Animator パラメーターに書き込めます。"
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

コンテンツで時刻やヘッドセットの状態、Ping、速度、体力などのゲーム内データを参照するには、`CVRParameterStream` を使います。エントリーごとにデータソースを 1 つ読み取り、その結果を Animator パラメーター、`CVRVariableBuffer`、スポーン可能なアイテムのカスタム浮動小数点値、アバターの Animator パラメーターのいずれかに書き込みます。データソースの各表には `CVRParameterStreamEntry.Type` の全列挙値を掲載しています。数値 ID には Unity がシリアライズする番号をそのまま載せているため、欠番があります。

## ストリームエントリーの処理 [#how-a-stream-entry-works]

エントリーでは、次のフィールドで読み取り元や書き込み先、値の適用方法を指定します。

| フィールド | 用途 |
|-------|---------|
| `type` | 読み取るデータソースです。下記の表を参照してください。 |
| `targetType` | `Animator`、`VariableBuffer`、`AvatarAnimator`、`CustomFloat` のいずれかです。 |
| `applicationType` | `Override`、`AddToCurrent`、`MultiplyWithStatic`、`Clamp`、`Remap`、`CompareEquals` などの適用モードです。 |
| `staticValue`（必要に応じて `staticValue4` まで） | 加算、乗算、比較、範囲制限、範囲変換の各モードで使う値です。 |
| `parameterName`、`target` | 書き込み先です。 |

Unity の更新ごとに `CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` が実行されます。書き込み先が `VariableBuffer` の場合は、低頻度の更新に合わせて実行されます。このメソッドはデータソースからローカル変数 `value`（シード値の場合は `intValue`）に値を読み取り、指定された適用モードに従って処理した結果を書き込みます。

書き込み先が `AvatarAnimator` の場合、ストリームがローカルプレイヤーの使用するアバターに属しているときに限って書き込みます。処理は `PlayerSetup.ChangeAnimatorParam` を経由するため、コアパラメーターへの書き込みは無視され、同期対象のパラメーターの値はほかのプレイヤーにも届きます（[パラメーターの書き込み](/avatars/parameter-setters/)を参照）。書き込み先が `Animator` なら Unity の `Animator` に直接、`CustomFloat` ならスポーン可能なアイテムの `syncValues` に値を書き込みます。

## データソース一覧 [#source-catalogue]

### 時刻 [#time]

| ID | データソース | 説明 |
|----|--------|-------------|
| `0` | `TimeSeconds` | ローカル時刻を、その日の 0 時からの秒数で表します。 |
| `10` | `TimeSecondsUtc` | UTC 時刻を、その日の 0 時からの秒数で表します。 |
| `11` | `DateTimeSecondsUtc` | 1970-01-01 からの経過秒数です（UTC、Unix 時刻と同じ形式）。 |

### ヘッドセット、フォーカス、ズーム [#headset-focus-zoom]

| ID | データソース | 説明 |
|----|--------|-------------|
| `20` | `DeviceMode` | VR では `1`、デスクトップでは `0` です。 |
| `30` | `HeadsetOnHead` | 近接センサーが反応している間は `1` です。 |
| `31` | `GameFocused` | ゲームウィンドウにフォーカスがある間は `1` です。 |
| `40` | `ZoomFactor` | 現在のスコープのズーム倍率です。 |
| `50` | `ZoomFactorCurve` | `ZoomFactor` にカーブを適用した値です。 |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` の値です（秒）。 |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` の値です（秒）。 |
| `132` | `TimeSinceAFK` | AFK 中は `Time.time - TimeAFKStarted`、それ以外は `0` です。 |

### 目とビジーム [#vision-eye--viseme]

| ID | データソース | 説明 |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | 左目の `EyeAngleInOut` と `EyeAngleDownUp` です。 |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | 左目の項目と同じく、右目の角度を返します。 |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` と `blinkProgressRight` です。 |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness` の値です。 |

### アバターの計測値 [#avatar-metrics]

| ID | データソース | 説明 |
|----|--------|-------------|
| `400` | `AvatarHeight` | 自動キャリブレーションで求めたアバターの身長です。 |
| `401` | `AvatarUpright` | アバターの上方向ベクトルとワールド座標系の上方向ベクトルの内積です。 |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded` の値です。 |

### ローカルプレイヤーの状態 [#local-player-state]

| ID | データソース | 説明 |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | ワールドの読み込み中に、ダウンロードの進捗を `0..1` の値で表します。 |
| `160` | `LocalFPS` | `1f / Time.deltaTime` の値です。 |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing` の値です。 |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` です（自分を含みます）。 |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | セッションで最初にワールドに入ってからの秒数と、現在のワールドに入ってからの秒数です。 |
| `210` | `LocalPlayerMuted` | マイクのミュート状態です。テキスト読み上げの再生中かどうかも考慮されます。 |
| `220` | `LocalPlayerHudEnabled` | 設定 `GeneralShowHud` の値です。 |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()` の結果です。 |
| `240` | `LocalPlayerHeight` | `playerHeight` の値です。 |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | `eXRControllerType` の列挙値です。 |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive` の値です。 |

### トリガー、グリップ、つかんだオブジェクト [#trigger-grip-grabbed-object]

| ID | データソース | 説明 |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` と `interactRightValue` です（左側の値は VR 専用です）。 |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` と `gripRightValue` です（左側の値は VR 専用です）。 |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | オブジェクトをつかんでいる間は `1` です。 |

### Transform [#transform]

このグループのデータソースは、`target` に設定したゲームオブジェクトの Transform から値を取得します。

| ID | データソース | 説明 |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | ワールド座標での位置です。 |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | ワールド座標でのオイラー角です。 |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | ローカル座標での位置です。 |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | ローカル座標でのオイラー角です。 |

### 流体領域 [#fluid-volume]

流体領域に関する値の読み取り元は、参照が `Avatar` なら `BetterBetterCharacterController`、`Spawnable` ならバインド先の `FluidInfluencer` です。

| ID | データソース | 説明 |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | アバターが肩まで浸かっている場合、または FluidInfluencer が流体内にある場合は `1` です。 |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` または `GetDepth()` の結果です。 |
| `602` | `FluidVolumeTimeSinceEntered` | 流体に入ったときのイベントからの経過秒数です。 |
| `603` | `FluidVolumeTimeSinceExit` | 流体から出たときのイベントからの経過秒数です。 |

### 入力 [#input]

| ID | データソース | 説明 |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | 乗り物の操作入力です。 |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | `movementVector.x` と `.z` の生の値です。 |
| `1110` / `1111` | `InputLookX` / `InputLookY` | 視点操作の軸の生の入力値です。 |
| `1120` | `InputJump` | ジャンプ入力を押している間は `1` です。 |

### インスタンス [#instance]

| ID | データソース | 説明 |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | `InstancePrivacyType` の列挙値です。 |
| `1401` | `IsPrivateInstance` | 非公開インスタンスでは `1` です。 |
| `1402` | `IsPublicInstance` | 非公開以外のインスタンスでは `1` です。 |
| `1403` | `IsGroupInstance` | グループインスタンスでは `1` です。 |

### Rigidbody [#rigidbody]

Rigidbody に関する値は、`stream.rigidBody` のバインド先から取得します。

| ID | データソース | 説明 |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude` の値です。 |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | ワールド座標での速度の各成分です。 |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | ローカル座標での速度です（`InverseTransformDirection`）。 |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude` の値です。 |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | ワールド座標での加速度の各成分です。 |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | ローカル座標での加速度です。 |

### ホイールコントローラー [#wheel-controllers]

| ID | データソース | 説明 |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()` の結果です。 |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()` の結果です。 |
| `1710` | `WheelHubControllerGrounded` | いずれかの車輪が接地していれば `1` です。 |
| `1720` | `WheelControllerGrounded` | 車輪ごとの接地状態です。 |
| `1721` | `WheelControllerRPM` | 車輪ごとの毎分回転数です。 |

### 戦闘 [#combat]

| ID | データソース | 説明 |
|----|--------|-------------|
| `1800` | `CurrentHealth` | アバターでは `CombatSystem.currentHealth`、スポーン可能なアイテムでは `objectHealth.currentHealth` です。 |
| `1801` | `CurrentArmor` | 体力と同じ仕組みで取得する、現在のアーマー値です。 |
| `1802` | `CurrentShield` | 体力と同じ仕組みで取得する、現在のシールド値です。 |

### NavMesh Agent [#navmesh-agent]

| ID | データソース | 説明 |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude` の値です。 |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance` の値です。 |
| `1902` | `NavMeshAgentHasPath` | `hasPath` が真なら `1` です。 |
| `1903` | `NavMeshAgentOnOffMeshLink` | Off-Mesh Link 上にいる場合は `1` です。 |
| `1904` | `NavMeshAgentOffMeshLinkType` | 現在のリンクが有効であれば、その種類を返します。 |

### その他 [#misc]

| ID | データソース | 説明 |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | `CVRLeg.IsFootOnGround()` で取得する、足ごとの接地状態です。 |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen` の値です。 |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown` の値です。 |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown` の値です。 |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive` の値です。 |

### 固定シード値とオーナーの判定 [#stable-seeds--ownership]

| ID | データソース | 説明 |
|----|--------|-------------|
| `90000` | `SeedOwner` | オーナーのユーザー ID の CRC32 です。リモートアバターでは `PlayerDescriptor.ownerId`、ローカルアバターではローカルの `ownerId`、スポーン可能なアイテムではアイテムの `ownerId` を使います。`intValue` に格納されるため、`Mod` は整数として処理します。 |
| `90001` | `SeedInstance` | スポーン可能なアイテムの `instanceId` の CRC32 です。この種類のアイテムだけが対象です。 |
| `90010` | `IsOwner` | 表示しているプレイヤーがアバターやスポーン可能なアイテムのオーナーなら `1` です。 |

### オーナーのプレイヤーカラー [#owner-player-colors]

この 9 種類のソースは、オーナーのプレイヤーカラーの各チャンネルを `0` から `1` の値で読み取ります。オーナーは、アバターの `PlayerDescriptor.ownerId`（指定がなければローカルの `ownerId`）、またはスポーン可能なアイテムの `ownerId` で決まります。参照先が `World` の場合は常に `0` になり、オーナーがインスタンス内にいない場合は ChilloutVR の既定色を読み取ります。

| ID | ソース | 説明 |
|----|--------|-------------|
| `90100` から `90102` | `OwnerPrimaryColorR`、`G`、`B` | プライマリカラーの各チャンネルです。 |
| `90103` から `90105` | `OwnerSecondaryColorR`、`G`、`B` | セカンダリカラーの各チャンネルです。 |
| `90106` から `90108` | `OwnerEmissionColorR`、`G`、`B` | エミッションカラーの各チャンネルです。オーナーがプライマリカラーを発光色として使う設定にしている場合はプライマリカラー、それ以外の場合はセカンダリカラーを読み取ります。 |

## 適用モード [#application-modes]

| ID | モード | 処理 |
|----|------|--------|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91` / `101` / `111` / `121` / `131` | `CompareLessThen` / `CompareLessThenEquals` / `CompareEquals` / `CompareMoreThenEquals` / `CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)`（シード値は整数として処理します） |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | `staticValue*` の 4 つの値を使い、範囲を制限してから別の範囲に変換します。 |
