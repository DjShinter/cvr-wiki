---
title: "Animator パラメーター"
description: "ChilloutVR がアバターの Animator で読み書きする 25 個のコアパラメーターと、ほかのプレイヤーへの伝わり方、ローカル専用の接頭辞 #、スクリプトからの読み取り方を解説します。"
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

ゲームはアバターの Animator にある 25 個のパラメーターを制御します。名前と型は `AvatarDefinitions.CoreParameter` に定義されており、同じ名前と型で宣言すればゲームが値を書き込みます。スクリプト、OSC、AAS メニューからは書き込めません。ほかのプレイヤーのクライアントでは、移動パケットから値を受け取るか、受信側で値を計算します。コア以外のパラメーターの同期には [Advanced Avatar Settings](/avatars/aas-bookkeeping/) を使います。

## コアパラメーター

25 個のコアパラメーターはすべて、外部のどの書き込み経路からも読み取り専用です。詳しくは[パラメーターの書き込み](/avatars/parameter-setters/)を参照してください。ゲーム自体は `AvatarAnimatorManager` の型付きプロパティを通じて値を書き込みます。

| 名前 | 型 | リモート側での取得方法 | 補足 |
| --- | --- | --- | --- |
| `MovementX` | `float` | 移動パケット | 左右への移動入力です。ローカルプレイヤーでは、入力にダッシュ倍率を掛け、ワールドのダッシュ倍率で割ります。そのため、歩行時は `1.0` 未満で、ダッシュ時に `1.0` に達します。 |
| `MovementY` | `float` | 移動パケット | 前後への移動入力です。倍率の計算は同じです。 |
| `Grounded` | `bool` | 移動フラグ | 接地中、遊泳中、着席中、一時停止中に真になります。 |
| `Crouching` | `bool` | 移動フラグ | しゃがんでいるかを示します。 |
| `Prone` | `bool` | 移動フラグ | 伏せているかを示します。 |
| `Flying` | `bool` | 移動フラグ | 飛行中、または無重力操作中に真になります。 |
| `Sitting` | `bool` | 移動フラグ | 座席に座っている間は真になります。 |
| `Swimming` | `bool` | 移動フラグ | コントローラーが遊泳アニメーションを使っている間は真になります。 |
| `GestureLeft` | `float` | 移動パケット | 左手のジェスチャーです。[ハンドジェスチャー](/avatars/hand-gestures/)を参照してください。 |
| `GestureRight` | `float` | 移動パケット | 右手のジェスチャーです。 |
| `GestureLeftIdx` | `int` | 受信側で計算 | `Mathf.RoundToInt(GestureLeft)` の結果です。`GestureLeft` に書き込むたびに更新されます。 |
| `GestureRightIdx` | `int` | 受信側で計算 | 右手について同じ処理を行います。 |
| `Toggle` | `int` | 移動パケット（1 バイト） | 選択中のトグルの状態で、`0` から `7` までの値を取ります。 |
| `Emote` | `int` | 移動パケット（1 バイト） | `0` はエモートなし、`1` から `8` は `Emote1` から `Emote8` を再生します。ローカルプレイヤーでは 0.1 秒後に `0` に戻ります。 |
| `CancelEmote` | `bool` | 移動フラグ | エモートを停止するときにセットされます。リモートアバターでは、プレイヤーが移動したときにもセットされます。 |
| `AFK` | `bool` | 移動フラグ | VR の AFK 検出が有効でヘッドセットを外している場合、または AFK の切り替え操作を使った場合に真になります。 |
| `IsLocal` | `bool` | 受信側で計算 | ローカルアバターでは `true`、リモート側のアバターではすべて `false` です。 |
| `IsFriend` | `bool` | 受信側で計算 | 見ているプレイヤーが、このアバターを使うプレイヤーとフレンドかどうかを示します。ローカルアバターでは常に `false` です。 |
| `DistanceTo` | `float` | 受信側で計算 | ローカルプレイヤーからこのアバターまでの距離です。単位はメートルで、ローカルアバターでは `0` です。 |
| `VisemeIdx` | `int` | 受信側で計算 | 受信側のリップシンクで求めた現在のビジームです。範囲は `0` から `14` です。 |
| `VisemeLoudness` | `float` | 受信側で計算 | ビジームの音量です。ビジームによるリップシンクでは、無音時の値は `1 - peak` です。このときビジームは `0` です。発話に合わせて上がるカーブが必要なら値を反転してください。単一のブレンドシェイプや顎ボーンを使うモードでは、元のウェイトがそのまま入ります。 |
| `VelocityX` | `float` | 受信側で計算 | ワールド座標系での X 方向の速度です。ローカルアバターではコントローラーの速度、リモートアバターではネットワークから得たルートの速度を使います。 |
| `VelocityY` | `float` | 受信側で計算 | ワールド座標系での Y 方向（上下）の速度です。 |
| `VelocityZ` | `float` | 受信側で計算 | ワールド座標系での Z 方向の速度です。 |
| `IsAnimatorEnabled` | `bool` | 受信側で計算 | リモートアバターの読み込み時に `true` になり、視界、距離、ランクに基づくカリング中は `false` になります。ローカルアバターにはゲームが値を書き込まないため、初期値を `true` にしてください。 |

:::note[Coming in public-nightly]
ビルド 27075534（2026-12-02）以降、ゲームはすべてのコアパラメーターの値を別に保持し、アバターのセットアップ時、クリップのオーバーライド適用後（着席や死亡のアニメーション）、リモートアバターの Humanoid アバターの差し替え時、非表示だったリモートアバターの再表示時に、保持した値を Animator に書き込みます。このとき、コントローラーのコアパラメーターの初期値は上書きされます。ゲームが保持する初期値は `IsAnimatorEnabled` が `true`、`DistanceTo` が `-1` です。そのため、ローカルアバターにもセットアップ時に `IsAnimatorEnabled` が `true` として書き込まれ、上の表で案内しているコントローラー側の初期値の設定は不要になります。
:::

:::note[Coming in public-nightly]
ビルド 27075534（2026-12-02）以降、コントローラーで宣言していなくても `GestureLeftIdx` と `GestureRightIdx` が追跡されるため、Lua の `Player.Core` では常に両方を取得できます。リモートアバターでは、使用者が送ったフラグを適用する代わりに、毎フレームの更新で `CancelEmote` を設定します。戦闘での死亡アニメーション中を除き、エモートの再生中にプレイヤーの移動入力がある場合だけ `true` になり、それ以外は `false` になります。非表示だったリモートアバターを再表示したときや死亡アニメーションの開始時と終了時には、引き続きゲームが `true` に設定し、次の通常更新までその値が保持されます。
:::

### 変更点

`Swimming`、`AFK`、`IsAnimatorEnabled` は現在コアパラメーターです。以前のゲームビルドでは `Swimming` と `AFK` に書き込むことができ、値はローカルにとどまっていました。現在は読み取り専用で、移動フラグを通じてほかのプレイヤーに届きます。`IsAnimatorEnabled` は新たに追加されたパラメーターです。

## コアパラメーターの値がほかのプレイヤーに届く仕組み

移動パケットには、`MovementX`、`MovementY`、`GestureLeft`、`GestureRight` が浮動小数点値として、`Emote` と `Toggle` がそれぞれ 1 バイトの値として含まれます。`Grounded`、`Sitting`、`Crouching`、`Flying`、`Prone`、`CancelEmote`、`Swimming`、`AFK` はフラグ用のビットとして含まれます。リモートの各クライアントは、受け取った値を毎フレーム、受信側のアバターに書き込みます。

受信側は、残りの `GestureLeftIdx`、`GestureRightIdx`、`IsLocal`、`IsFriend`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness`、`VelocityX/Y/Z`、`IsAnimatorEnabled` を自分の状態から計算します。

戦闘での死亡アニメーション中は例外です。リモートアバターは再生が終わるまで、パケットの `Grounded` と `Emote` を適用しません。

:::note[Coming in public-nightly]
ビルド 27075534（2026-12-02）以降も `CancelEmote` のビットは移動パケットに含まれますが、受信側では適用されません。エモートが再生中か、プレイヤーが移動しているかを基に、受信側が `CancelEmote` を計算します。このため、上記の受信側で計算する値に含まれます。
:::

## ローカル専用の接頭辞 `#`

名前が `#` で始まるパラメーターはローカル専用です。

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

ローカル専用のパラメーターと `Trigger` 型のパラメーターは同期されず、AAS の同期容量も消費しません。メニューの状態やデバッグ用のトグルなど、自分のクライアント内だけで使うパラメーターの名前は `#` で始めてください。

## そのほかのパラメーターの AAS 同期

ローカル専用、トリガー型、コアパラメーター、アニメーションカーブで制御されるパラメーターのいずれにも該当しない場合は、Advanced Avatar Settings で同期できます。`CVRAvatar` で Advanced Avatar Settings が有効（`avatarUsesAdvancedSettings`）で、パラメーターが 3200 ビットの上限に収まることが条件です。詳しくは [AAS の同期と保存](/avatars/aas-bookkeeping/)を参照してください。

## スクリプトからの読み取り

Lua スクリプトでは、`Player.Core` を通じて `MovementX`、`MovementY`、`Grounded`、`Crouching`、`Prone`、`Flying`、`Sitting`、`Swimming`、`GestureLeft`、`GestureLeftIdx`、`GestureRight`、`GestureRightIdx`、`Toggle`、`Emote`、`CancelEmote`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness`、`AFK` を読み取れます。詳しくは [PlayerAPI](/lua/api/player-api#core-parameters) を参照してください。

`IsLocal`、`IsFriend`、`IsAnimatorEnabled`、`VelocityX/Y/Z` は `Player.Core` に含まれません。アバターで宣言していれば、`Avatar.GetParameterAsBool` または `GetParameterAsFloat` を使って、アバターから直接読み取れます。
