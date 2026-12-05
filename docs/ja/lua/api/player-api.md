---
title: "PlayerAPI"
description: "グローバル変数 PlayerAPI と Player オブジェクトを使って、プレイヤー一覧や Animator のコアパラメーター、位置を取得し、ローカルプレイヤーの移動、テレポート、IK を制御する方法です。"
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` では、インスタンス内のプレイヤー一覧を [Player](#player) オブジェクトとして取得できます。どのプレイヤーからも識別情報、Animator のコアパラメーター、位置を取得できます。ローカルプレイヤーでは、移動、テレポート、飛行、アバターの切り替え、IK のウェイトも制御できます。その多くは、スクリプトのオーナーやプレイヤー自身の移動設定によって利用可否が決まります。参加時と退出時のコールバックについては、[プレイヤーのイベント](./events#player-events)を参照してください。

## 静的関数

| 名前 | 説明 |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | 指定したユーザー名のプレイヤーです。見つからなければ `nil` です。 |
| `FindPlayerByUserId(string userId) : Player` | 指定したユーザー ID のプレイヤーです。見つからなければ `nil` です。 |
| `GetClosestPlayer(Vector3 position) : Player` | `position` に最も近いプレイヤーです。ローカルとリモートの両方が対象です。 |
| `IsFriendsWith(string userId) : bool` | ローカルプレイヤーが指定したユーザーとフレンドかどうかです。 |

## 静的プロパティ

| 名前 | 説明 |
| --- | --- |
| `LocalPlayer : Player` | ローカルプレイヤーです。 |
| `AllPlayers : List<Player>` | ローカルプレイヤーを含む全プレイヤーです。 |
| `RemotePlayers : List<Player>` | すべてのリモートプレイヤーです。 |
| `PlayerCount : int` | ローカルプレイヤーを含むプレイヤー数です。 |

## Player

`Player` はローカルプレイヤーまたはリモートプレイヤーを表します。この節のメンバーはどちらにも使えます。プレイヤーへの参照を保持している場合は、使う前に `IsValid(player)` で確認してください。プレイヤーが退出すると、その参照は無効になります。

### プロパティ

| 名前 | 説明 |
| --- | --- |
| `IsLocal : bool` | ローカルプレイヤーかどうかです。 |
| `IsRemote : bool` | リモートプレイヤーかどうかです。 |
| `Username : string` | プレイヤーのユーザー名です。 |
| `UserID : string` | プレイヤーのユーザー ID です。プレイヤーの識別にはこの ID を使ってください。 |
| `Avatar : Avatar` | プレイヤーの [Avatar](./avatar-api#avatar) です。 |
| `Spawnables : List<Spawnable>` | プレイヤーがスポーンしたプロップです。詳しくは [Spawnable](./spawnable-api#spawnable) を参照してください。 |
| `Core` | プレイヤーの[コアパラメーター](#core-parameters)です。 |
| `IsNameplateActive : bool` | このプレイヤーのネームプレートが表示されるかどうかです。ローカルまたはリモートのネームプレート設定に従います。 |

### コアパラメーター

`Player.Core` から、アバターの Animator のコアパラメーターを読み取れます。アバターを動かすためにゲームが設定する値なので、プレイヤーの生の入力とは異なる場合があります。各値がどのように決まるかは、[Animator パラメーター](/avatars/animator-parameters/)を参照してください。

| 名前 | 説明 |
| --- | --- |
| `Core.MovementX : float` | 左右方向の移動値です。範囲は `-1.0` から `1.0` です。 |
| `Core.MovementY : float` | 前後方向の移動値です。範囲は `-1.0` から `1.0` です。 |
| `Core.GestureLeft : float` | 左手のハンドジェスチャーです。範囲は `-1.0` から `6.0` で、`0.0` から `1.0` は拳の握り具合を表す連続値です。[ハンドジェスチャーの値](#gesture-values)を参照してください。 |
| `Core.GestureLeftIdx : float` | 左手のハンドジェスチャーを最も近い整数に丸めた値です。 |
| `Core.GestureRight : float` | 右手のハンドジェスチャーです。値の範囲は左手と同じです。 |
| `Core.GestureRightIdx : float` | 右手のハンドジェスチャーを最も近い整数に丸めた値です。 |
| `Core.Crouching : bool` | プレイヤーがしゃがんでいるかどうかです。 |
| `Core.Prone : bool` | プレイヤーが伏せているかどうかです。 |
| `Core.Flying : bool` | プレイヤーが飛行中か、無重力操作中かどうかです。 |
| `Core.Sitting : bool` | プレイヤーが座っているかどうかです。 |
| `Core.Swimming : bool` | プレイヤーが泳いでいるかどうかです。 |
| `Core.Grounded : bool` | プレイヤーが接地しているかどうかです。遊泳中、着席中、一時停止中も真になります。 |
| `Core.AFK : bool` | プレイヤーが離席中かどうかです。AFK 検出が有効な状態で VR ヘッドセットを外すか、AFK トグルをオンにすると真になります。 |
| `Core.Toggle : int` | 選択中のトグル状態です。範囲は `0` から `7` です。 |
| `Core.Emote : int` | 再生するエモートです。範囲は `0`（なし）から `8` です。ローカルプレイヤーでは、設定から 0.1 秒以内に `0` に戻ります。 |
| `Core.CancelEmote : bool` | プレイヤーが移動したときなど、エモートを止める必要がある間は真になります。 |
| `Core.VisemeIdx : int` | 現在のビジームのインデックスです。範囲は `0` から `14` です。[ビジームの値](#viseme-values)を参照してください。 |
| `Core.VisemeLoudness : float` | ビジームの音量です。範囲は `0.0` から `1.0` です。 |
| `Core.DistanceTo : float` | ローカルプレイヤーまでの距離です。単位はメートルで、ローカルプレイヤー自身では常に `0.0` です。 |

:::note[Coming in public-nightly]
ビルド 27075534（2026-12-02）以降、`Core.GestureLeftIdx` と `Core.GestureRightIdx` は、アバターのコントローラーに同名のパラメーターがなくても、ハンドジェスチャーを丸めた値に更新されます。以前は、同名のパラメーターがある場合にだけ更新されていました。リモートプレイヤーの `Core.CancelEmote` は通常、エモートを再生しながら移動している間だけ `true` になり、それ以外では `false` です。ただし、ゲームが次の通常更新まで `true` にすることもあります。たとえば、アバターが再表示されたときや、戦闘での死亡アニメーションの前後です。
:::

#### ハンドジェスチャーの値

これらの値は、CCK の列挙型 `ABI.CCK.Scripts.CVRCommon.GestureIndex`（`Assembly-CSharp.dll`）に対応します。

| 値 | ハンドジェスチャー |
| --- | --- |
| `-1` | 手を開く |
| `0` | ニュートラル |
| `0` から `1` | 握り拳（握り具合を表す連続値。完全に握ると `1`） |
| `2` | 親指を立てる |
| `3` | 指でピストルの形を作る |
| `4` | 指差し |
| `5` | ピースサイン |
| `6` | ロックサイン |

入力デバイスごとにこれらの値がどのように決まるかは、[ハンドジェスチャー](/avatars/hand-gestures/)を参照してください。

#### ビジームの値

| インデックス | ビジーム | インデックス | ビジーム | インデックス | ビジーム |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### 位置と向き

| 名前 | 説明 |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | ワールド座標系でのプレイヤーの現在位置です。 |
| `GetRotation() : Quaternion` | ワールド座標系でのプレイヤーの現在の回転です。 |
| `GetForward(): Vector3` | プレイヤーの前方を指す方向ベクトルです。 |

### 視点と音声の発信点

| 名前 | 説明 |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | ワールド座標系での視点の位置です。 |
| `GetViewPointRotation() : Quaternion` | ワールド座標系での視点の回転です。 |
| `GetVoicePointPosition() : Vector3` | ワールド座標系での音声の発信点の位置です。 |
| `GetVoicePointRotation() : Quaternion` | ワールド座標系での音声の発信点の回転です。 |

### 重力

| 名前 | 説明 |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | 現在プレイヤーにかかっている重力のベクトルです。 |
| `GetGravityDirection() : Vector3` | プレイヤーにかかっている重力の方向です。 |

### プロフィール画像

画像は先にダウンロードする必要があります。`RequestProfileImage` に戻り値はなく、リクエストが完了すると指定した関数が呼ばれます。一連の流れは、[プレイヤーのプロフィール画像とアバター画像のサンプル](../examples/player-profile-picture)を参照してください。

| 名前 | 説明 |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | プレイヤーのプロフィール画像をリクエストします。第 2 引数に `true` を渡すと `Texture`、既定では `Texture2D` を受け取れます。`Material.SetTexture` に渡すときは、この指定が必要です。 |
| `callback(texture, userId)` | テクスチャとプレイヤーのユーザー ID を受け取ります。ダウンロードに失敗した場合、テクスチャの引数は `nil` です。 |

### ネームプレート

| 名前 | 説明 |
| --- | --- |
| `GetNameplatePosition() : Vector3` | プレイヤーの頭上にあるネームプレートのワールド座標です。 |

## ローカルプレイヤー

以下のメンバーが機能するのはローカルプレイヤーに対してだけです。リモートプレイヤーに使うと、ゲッターは `nil` を返し、メソッドは何も実行しません。

### 呼び出し条件

[実行コンテキストのルール](./context-and-permissions)に加え、次の 2 つの条件があります。

オーナー限定のメソッド（`Respawn`、`SetFlight`、`SetImmobilized`、`SwitchAvatar`、`SetBodyControl*`）は、スクリプトのオーナーがローカルの場合に使えます。対象は、すべてのワールドスクリプト、アバターを装着した本人が実行するスクリプト（`IsWornByMe`）、スポーンしたプレイヤー本人が実行するプロップのスクリプト（`IsSpawnedByMe`）です。ほかのスクリプトから呼ぶと、アクセスエラーになります。

移動用メソッド（`SetPosition`、`SetRotation`、`SetControllerVelocity`、`AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint`、`TeleportPlayerTo`）はどのスクリプトからでも呼び出せます。ゲームが移動を反映するのは、プレイヤーの「ユーザー入力なしでの移動」の設定で、そのスクリプトの出所が許可されている場合だけです。ワールドスクリプトと、ワールドがスポーンしたプロップは常に許可されます。アバターやプロップのスクリプトは設定に従います。既定では、ローカルプレイヤーまたはフレンドが装着したアバターや、スポーンしたプロップが許可されます。さらに、アバターやプロップから `AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint`、および `TeleportPlayerTo` の大半のオーバーロードが機能するのは、ワールドが飛行を許可している場合だけです。アバターから移動用メソッドを呼んでも動かないときは、まずこの 2 つの設定を確認してください。

### プロパティ

| 名前 | 説明 |
| --- | --- |
| `IsAuthenticated : bool` | プレイヤーが認証済みかどうかです。 |
| `IsUsingVR : bool` | プレイヤーが VR モードかどうかです。 |
| `ImmersionDepth : float` | プレイヤーがどれだけ水に浸かっているかを表します。範囲は `0`（水に浸かっていない）から `1`（全身が水中）です。 |
| `IsImmobilized : bool` | プレイヤーが移動できない状態かどうかです。 |
| `IsFlying : bool` | プレイヤーが飛行中かどうかです。 |
| `IsFlyingWithNoClip : bool` | プレイヤーが衝突判定を無視して飛行しているかどうかです。 |
| `IsFlightAllowed : bool` | 現在のワールドで飛行が許可されているかどうかです。 |

### メソッド

| 名前 | 説明 |
| --- | --- |
| `GetHeadingOffset() : float` | プレイスペースの前方と、プレイヤーの現在の前方がなす角度です。 |
| `GetPlaySpaceScale() : float` | プレイヤーの実際の身長に対するアバターの身長の比率です。 |
| `GetPlaySpaceOffset() : Vector3` | プレイスペースの中心からプレイヤーの位置までのローカル座標系でのオフセットです。 |
| `GetControllerVelocity() : Vector3` | プレイヤーコントローラーの現在の速度です。 |

### 移動

| 名前 | 説明 |
| --- | --- |
| `Respawn() : void` | プレイヤーをリスポーンさせます。オーナー限定です。 |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | 飛行と衝突判定の無視を切り替えます。オーナー限定です。 |
| `SetImmobilized(bool isImmobilized) : void` | プレイヤーの移動を禁止したり、禁止を解除したりします。オーナー限定です。 |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | プレイヤーに力を加えます。 |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | 指定した速度でプレイヤーを飛ばします。 |
| `ResetAllForces() : void` | プレイヤーにかかる力をすべてクリアします。 |
| `PauseGroundConstraint() : void` | 接地の制約を 0.1 秒間解除し、プレイヤーが地面から離れられるようにします。 |
| `SetControllerVelocity(Vector3 velocity) : void` | プレイヤーコントローラーの速度を設定します。 |
| `SetPosition(Vector3 worldPosition) : void` | プレイヤーを指定位置へ移動します。補間、接地処理、速度の維持は行いません。細かく制御するには、[テレポート](#teleportation)を使ってください。 |
| `SetRotation(Quaternion worldRotation) : void` | 同じ方式でプレイヤーを回転させます。 |

### テレポート

| 名前 | 説明 |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | 指定位置にテレポートします。必要に応じて回転の差分も適用できます。 |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 指定位置にテレポートし、オイラー角で指定した向きに回転します。 |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 指定位置にテレポートし、指定した向きに回転します。このオーバーロードはワールドで飛行が許可されているかを確認しません。 |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 指定した Transform の位置と向きにテレポートします。 |

### アバターの管理

| 名前 | 説明 |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | ローカルプレイヤーのアバターを読み込みます。アバター切り替えに共通の 3 秒間のクールダウン中は `false` を返します。オーナー限定です。 |

### IK の制御

#### プロパティ

| 名前 | 説明 |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | 左手のボーンのローカル軸で、手首から手のひらに向かう方向です。 |
| `IKLeftPalmToThumbAxis : Vector3` | 左手のボーンのローカル軸で、手のひらから親指に向かう方向です。 |
| `IKRightWristToPalmAxis : Vector3` | 右手のボーンのローカル軸で、手首から手のひらに向かう方向です。 |
| `IKRightPalmToThumbAxis : Vector3` | 右手のボーンのローカル軸で、手のひらから親指に向かう方向です。 |

#### メソッド

ウェイトはすべて `0.0` から `1.0` の範囲です。以下のメソッドはすべてオーナー限定です。

| 名前 | 説明 |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | 身体制御システムでの頭のウェイトです。 |
| `SetBodyControlPelvisWeight(float value) : void` | 身体制御システムでの骨盤のウェイトです。 |
| `SetBodyControlLeftArmWeight(float value) : void` | 身体制御システムでの左腕のウェイトです。 |
| `SetBodyControlRightArmWeight(float value) : void` | 身体制御システムでの右腕のウェイトです。 |
| `SetBodyControlLeftLegWeight(float value) : void` | 身体制御システムでの左脚のウェイトです。 |
| `SetBodyControlRightLegWeight(float value) : void` | 身体制御システムでの右脚のウェイトです。 |
| `SetBodyControlLocomotionWeight(float value) : void` | 身体制御システムでのロコモーションのウェイトです。 |
