---
title: "PlayerAPI"
description: "グローバル変数 PlayerAPI と Player オブジェクトによるプレイヤー一覧、Animator のコアパラメーター、位置の取得と、ローカルプレイヤーの移動、テレポート、IK の制御。"
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` からインスタンス内のプレイヤーの一覧や、個々の [Player](#player) オブジェクトを取得できます。各プレイヤーの識別情報や Animator のコアパラメーター、位置を参照できます。ローカルプレイヤーは移動、テレポート、飛行、アバターの切り替え、IK のウェイトの調整も可能です。このうち一部の操作はコンテンツのオーナーに限られ、移動はプレイヤー自身の設定にも従います。各クライアントで移動を制御できるのは、そのクライアントのローカルプレイヤーに限られるため、スクリプトでほかのプレイヤーを押して動かすことはできません。参加時や退出時のコールバックについては、[プレイヤーのイベント](./events#player-events)を参照します。

## 静的関数 [#static-functions]

| 名前 | 説明 |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | 大文字と小文字を区別し、ユーザー名が完全に一致するプレイヤーを返します。見つからなければ `nil` を返します。 |
| `FindPlayerByUserId(string userId) : Player` | 指定のユーザー ID に対応するプレイヤーを返します。見つからなければ `nil` を返します。 |
| `GetClosestPlayer(Vector3 position) : Player` | `position` に最も近いプレイヤー（ローカルまたはリモート）を返します。約 3 km 以内に誰もいなければ `nil` を返します。 |
| `IsFriendsWith(string userId) : bool` | 指定のユーザーがローカルプレイヤーのフレンドかどうかを返します。ローカルプレイヤー自身のユーザー ID を指定した場合も `true` になります。 |

## 静的プロパティ [#static-properties]

| 名前 | 説明 |
| --- | --- |
| `LocalPlayer : Player` | ローカルプレイヤーです。 |
| `AllPlayers : List<Player>` | ローカルプレイヤーも含めた全員です。 |
| `RemotePlayers : List<Player>` | リモートプレイヤー全員です。 |
| `PlayerCount : int` | ローカルプレイヤーも含めた人数です。 |

## Player [#player]

`Player` はローカルプレイヤーまたはリモートプレイヤーを表し、この節のメンバーはどちらにも使えます。退出したプレイヤーの参照は無効になるため、以前に取得しておいたプレイヤーを使う前に `IsValid(player)` で確認します。

### プロパティ [#properties]

| 名前 | 説明 |
| --- | --- |
| `IsLocal : bool` | ローカルプレイヤーかどうかです。 |
| `IsRemote : bool` | リモートプレイヤーかどうかです。 |
| `Username : string` | プレイヤーのユーザー名です。 |
| `UserID : string` | プレイヤーのユーザー ID です。ユーザー名ではなく、この ID でプレイヤーを識別します。 |
| `Avatar : Avatar` | プレイヤーの [Avatar](./avatar-api#avatar) です。 |
| `Spawnables : List<Spawnable>` | プレイヤーがスポーンしたプロップの一覧です（[Spawnable](./spawnable-api#spawnable) を参照）。 |
| `Core` | プレイヤーの[コアパラメーター](#core-parameters)です。 |
| `IsNameplateActive : bool` | ローカルまたはリモートのネームプレート設定に従い、このプレイヤーのネームプレートが表示されているかどうかを示します。 |

### コアパラメーター [#core-parameters]

`Player.Core` からは、アバターの Animator のコアパラメーターを読み取り専用で参照できます。ゲームがアバターのアニメーションを制御するための値であり、プレイヤーの入力値そのものとは異なることがあります。各値の決まり方は [Animator パラメーター](/avatars/animator-parameters/) で説明しています。

| 名前 | 説明 |
| --- | --- |
| `Core.MovementX : float` | 左右方向の移動値（`-1.0` から `1.0`）。 |
| `Core.MovementY : float` | 前後方向の移動値（`-1.0` から `1.0`）。 |
| `Core.GestureLeft : float` | 左手のハンドジェスチャー（`-1.0` から `6.0`）。`0.0` から `1.0` は拳の握り具合を表す連続値です。[ハンドジェスチャーの値](#gesture-values)を参照します。 |
| `Core.GestureLeftIdx : float` | 左手のハンドジェスチャーの値を最も近い整数に丸めたものです。 |
| `Core.GestureRight : float` | 右手のハンドジェスチャーです。範囲は左手と同じです。 |
| `Core.GestureRightIdx : float` | 右手のハンドジェスチャーの値を最も近い整数に丸めたものです。 |
| `Core.Crouching : bool` | しゃがんでいる状態です。 |
| `Core.Prone : bool` | 伏せている状態です。 |
| `Core.Flying : bool` | 飛行中または無重力での操作中です。 |
| `Core.Sitting : bool` | 着席中です。 |
| `Core.Swimming : bool` | 遊泳中です。 |
| `Core.Grounded : bool` | 接地している状態です。遊泳中、着席中、一時停止中も真になります。 |
| `Core.AFK : bool` | 離席中です。AFK 検出が有効な状態で VR ヘッドセットを外した場合や、AFK トグルをオンにした場合に真になります。 |
| `Core.Toggle : int` | 選択中のトグル状態（`0` から `7`）。 |
| `Core.Emote : int` | 再生するエモート（`0` はなし、最大 `8`）。ローカルプレイヤーでは設定後 0.1 秒以内に `0` に戻ります。 |
| `Core.CancelEmote : bool` | プレイヤーの移動時など、エモートを中断する必要がある間は真になります。 |
| `Core.VisemeIdx : int` | 現在のビジームのインデックス（`0` から `14`）。[ビジームの値](#viseme-values)を参照します。 |
| `Core.VisemeLoudness : float` | ビジームの音量（`0.0` から `1.0`）。 |
| `Core.DistanceTo : float` | ローカルプレイヤーまでの距離（メートル単位）。ローカルプレイヤー自身の場合は常に `0.0` です。 |

`Core.GestureLeftIdx` と `Core.GestureRightIdx` は、アバターのコントローラーに同名のパラメーターがなくても、丸めたハンドジェスチャーの値に追従します。リモートプレイヤーの `Core.CancelEmote` は通常、エモートを再生しながら移動している間だけ `true` になり、ほかの状態では `false` になります。ただし、アバターの表示が復帰したときや戦闘での死亡アニメーションの前後には、ゲームが次の通常更新まで強制的に `true` にすることがあります。2026.4.0 より前は、コントローラーに各パラメーターが宣言されている場合に限って、この 2 つの `Idx` の値が更新されていました。

#### ハンドジェスチャーの値 [#gesture-values]

CCK の列挙型 `ABI.CCK.Scripts.CVRCommon.GestureIndex`（`Assembly-CSharp.dll`） と同じ割り当てです。

| 値 | ハンドジェスチャー |
| --- | --- |
| `-1` | 開いた手 |
| `0` | ニュートラル |
| `0` から `1` | 握り拳（握り具合の連続値。完全に握ると `1`） |
| `2` | サムズアップ |
| `3` | 指で作るピストル |
| `4` | 指差し |
| `5` | ピースサイン |
| `6` | ロックサイン |

入力デバイスごとの値の決まり方は、[ハンドジェスチャー](/avatars/hand-gestures/)で説明しています。

#### ビジームの値 [#viseme-values]

| インデックス | ビジーム | インデックス | ビジーム | インデックス | ビジーム |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### 位置と向き [#position-and-orientation]

| 名前 | 説明 |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | プレイヤーの現在位置（ワールド座標系）。 |
| `GetRotation() : Quaternion` | プレイヤーの現在の回転（ワールド座標系）。 |
| `GetForward(): Vector3` | プレイヤーの正面方向を示すベクトル。 |

### 視点と音声位置 [#view-and-voice-points]

| 名前 | 説明 |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | 視点のワールド座標。 |
| `GetViewPointRotation() : Quaternion` | 視点のワールド座標系での回転。 |
| `GetVoicePointPosition() : Vector3` | 音声位置のワールド座標。 |
| `GetVoicePointRotation() : Quaternion` | 音声位置のワールド座標系での回転。 |

ローカルクライアントでリモートプレイヤーが Lookalike や代替モデルとして表示されている間、この 4 つのメソッドが参照する視点と音声位置は、表示中のモデルの頭に追従します。

### 重力 [#gravity]

| 名前 | 説明 |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | 現在プレイヤーに作用している重力のベクトル。 |
| `GetGravityDirection() : Vector3` | プレイヤーに作用する重力の方向。 |

### プロフィール画像 [#profile-picture]

画像のダウンロードが必要なため、`RequestProfileImage` 自体には戻り値がなく、リクエスト完了時に指定した関数が呼び出されます。一連の処理は [プレイヤーのプロフィール画像とアバター画像のサンプル](../examples/player-profile-picture)で確認できます。

| 名前 | 説明 |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | プレイヤーのプロフィール画像を取得するようリクエストします。第 2 引数に `true` を渡すと、`Texture` が `Texture2D` の代わりに返されます（`Material.SetTexture` に必要です）。 |
| `callback(texture, userId)` | テクスチャ（ダウンロードに失敗すると `nil`）とプレイヤーのユーザー ID を引数として呼び出されます。 |

### ネームプレート [#nameplate]

| 名前 | 説明 |
| --- | --- |
| `GetNameplatePosition() : Vector3` | プレイヤーの上に表示されるネームプレートのワールド座標です。 |

## ローカルプレイヤー [#local-player]

ここからのメンバーはローカルプレイヤーに対してのみ値を返します。リモートプレイヤーの場合、ゲッターは `nil` を返し、メソッドは何も実行しません。

### 呼び出し条件 [#who-can-call-what]

[実行コンテキストのルール](./context-and-permissions)に加えて、2 種類のチェックがあります。

オーナー限定のメソッド（`Respawn`、`SetFlight`、`SetImmobilized`、`SwitchAvatar`、`SetBodyControl*`）は、ローカルプレイヤーがスクリプトの属するコンテンツのオーナーである場合にだけ機能します。すべてのワールドスクリプト、アバターを使用しているプレイヤーのクライアント上のアバタースクリプト（`IsWornByMe`）、プロップをスポーンしたプレイヤーのクライアント上のプロップスクリプト（`IsSpawnedByMe`）が該当します。それ以外から呼び出すと `Access to method Respawn denied in a OTHER owner context.` というエラーが発生し、スクリプトが停止します。

移動用メソッド（`SetPosition`、`SetRotation`、`SetControllerVelocity`、`AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint`、`TeleportPlayerTo`）はいずれのスクリプトからでも呼び出せますが、プレイヤー側の「ユーザー入力なしの移動」に関する設定で呼び出し元が許可されている場合にのみ、ゲームは移動を反映します。ワールドスクリプトとワールドからスポーンされたプロップは常に許可されます。アバターとプロップのスクリプトはこの設定に従い、既定では、ローカルプレイヤーまたはフレンドが使用しているアバターと、ローカルプレイヤーまたはフレンドがスポーンしたプロップが許可されます。さらに、`AddForce`、`LaunchCharacter`、`ResetAllForces`、`PauseGroundConstraint` および大半の `TeleportPlayerTo` のオーバーロードは、ワールドで飛行が許可されている場合に限りアバターやプロップから実行できます。アバターから移動用メソッドを呼び出しても変化がないように見える場合は、まずこの 2 つの設定を確認します。

### プロパティ [#properties-1]

| 名前 | 説明 |
| --- | --- |
| `IsAuthenticated : bool` | 認証済みのプレイヤーかどうかです。 |
| `IsUsingVR : bool` | VR でプレイしているかどうかです。 |
| `ImmersionDepth : float` | 水に浸かっている度合いを示します。`0`（水に浸かっていない）から `1`（全身が水中）までの値です。 |
| `IsImmobilized : bool` | 移動が禁止されているかどうかです。 |
| `IsFlying : bool` | 飛行中かどうかです。 |
| `IsFlyingWithNoClip : bool` | 衝突判定を無視して飛行中かどうかです。 |
| `IsFlightAllowed : bool` | 現在のワールドで飛行が許可されているかどうかです。 |

### メソッド [#methods]

| 名前 | 説明 |
| --- | --- |
| `GetHeadingOffset() : float` | プレイスペースの正面方向とプレイヤーの現在の正面方向との角度です。 |
| `GetPlaySpaceScale() : float` | 現実のプレイヤーの身長に対するアバターの身長の比率です。 |
| `GetPlaySpaceOffset() : Vector3` | プレイスペースの中心からプレイヤーの位置までのローカル座標系での変位です。 |
| `GetControllerVelocity() : Vector3` | プレイヤーコントローラーの現在の速度です。 |

### 移動 [#movement]

| 名前 | 説明 |
| --- | --- |
| `Respawn() : void` | プレイヤーをリスポーンさせます。オーナー限定です。 |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | 飛行の有効化と衝突判定の無視を切り替えます。オーナー限定です。 |
| `SetImmobilized(bool isImmobilized) : void` | プレイヤーの移動を禁止または許可します。オーナー限定です。 |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | プレイヤーに力を加えます。 |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | 指定した速度でプレイヤーを飛ばします。 |
| `ResetAllForces() : void` | プレイヤーに作用する力をすべてリセットします。 |
| `PauseGroundConstraint() : void` | プレイヤーが地面から離れられるよう、接地の制約を 0.1 秒間解除します。 |
| `SetControllerVelocity(Vector3 velocity) : void` | プレイヤーコントローラーの速度を設定します。 |
| `SetPosition(Vector3 worldPosition) : void` | 補間、接地処理、速度の維持を行わずにプレイヤーを移動します。さらに細かい制御には [テレポート](#teleportation) を使います。 |
| `SetRotation(Quaternion worldRotation) : void` | 同じ方式でプレイヤーの向きを変更します。 |

### テレポート [#teleportation]

| 名前 | 説明 |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | 指定位置にテレポートし、必要に応じて回転の差分を適用します。 |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 指定位置とオイラー角で指定した回転にテレポートします。 |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 指定位置と回転にテレポートします。このオーバーロードではワールドの飛行許可をチェックしません。 |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | 指定した Transform の位置と向きにテレポートします。 |

### アバターの管理 [#avatar-management]

| 名前 | 説明 |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | ローカルプレイヤーのアバターを読み込みます。アバター切り替えに共通の 3 秒間のクールダウン中は `false` を返します。オーナー限定です。 |

### IK の制御 [#ik-control]

#### プロパティ [#properties-2]

| 名前 | 説明 |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | 左手のボーンのローカル軸で、手首から手のひらを指す方向。 |
| `IKLeftPalmToThumbAxis : Vector3` | 左手のボーンのローカル軸で、手のひらから親指を指す方向。 |
| `IKRightWristToPalmAxis : Vector3` | 右手の手首から手のひらを指す同様の軸。 |
| `IKRightPalmToThumbAxis : Vector3` | 右手の手のひらから親指を指す同様の軸。 |

#### メソッド [#methods-1]

各ウェイトの範囲は `0.0` から `1.0` です。以下のメソッドはすべてオーナー限定です。

| 名前 | 説明 |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | 身体制御システムの頭のウェイト。 |
| `SetBodyControlPelvisWeight(float value) : void` | 身体制御システムの骨盤のウェイト。 |
| `SetBodyControlLeftArmWeight(float value) : void` | 身体制御システムの左腕のウェイト。 |
| `SetBodyControlRightArmWeight(float value) : void` | 身体制御システムの右腕のウェイト。 |
| `SetBodyControlLeftLegWeight(float value) : void` | 身体制御システムの左脚のウェイト。 |
| `SetBodyControlRightLegWeight(float value) : void` | 身体制御システムの右脚のウェイト。 |
| `SetBodyControlLocomotionWeight(float value) : void` | 身体制御システムの移動時の足運びのウェイト。 |
