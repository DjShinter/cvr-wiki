---
title: "Animator パラメーター"
description: "ChilloutVR がアバターの Animator で読み書きする 25 個のコアパラメーターを一覧にし、リモート側での値の取得方法、ローカル専用の接頭辞 #、スクリプトからの参照方法を解説します。"
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

ゲームが値を管理するアバターの Animator パラメーターは、`AvatarDefinitions.CoreParameter` に定義された 25 個です。アバター側で名前と型を合わせて宣言しておくとゲームが値を書き込み、スクリプト、OSC、AAS メニューからは書き込めません。ほかのプレイヤーのクライアントは、パラメーターに応じて移動パケットから値を取得するか、受信側で値を計算します。コア以外のパラメーターを同期する仕組みは [Advanced Avatar Settings](/avatars/aas-bookkeeping/) です。

## コアパラメーター [#core-parameters]

25 個のコアパラメーターはすべて、外部からの[パラメーターの書き込み](/avatars/parameter-setters/)に対して読み取り専用です。ゲーム自体は `AvatarAnimatorManager` の型付きプロパティを使って値を書き込みます。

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

:::note[public-nightly での変更予定]
ビルド 27075534（2026-12-02）以降、ゲームはすべてのコアパラメーターの値を Animator とは別に保持します。アバターをセットアップしたときや、着席や死亡アニメーションのクリップを差し替えた直後、リモートアバターの Humanoid アバターを差し替えたとき、非表示だったリモートアバターを再表示したときには、保持している値を Animator に書き込み、コントローラーの既定値を上書きします。ゲームが保持する値は `IsAnimatorEnabled` が `true`、`DistanceTo` が `-1` から始まります。ローカルアバターのセットアップ時にも `IsAnimatorEnabled` に `true` が書き込まれるため、上の表にあるコントローラー側での既定値の設定は不要になります。
:::

:::note[public-nightly での変更予定]
ビルド 27075534（2026-12-02）以降、ゲームはコントローラーに宣言がなくても `GestureLeftIdx` と `GestureRightIdx` の値を管理するため、Lua の `Player.Core` では常に両方を取得できます。リモートアバターの `CancelEmote` は、アバターを使用しているプレイヤーから届くフラグに代わり、受信側が毎フレームの通常更新で設定します。戦闘での死亡アニメーション中を除いて、エモートを再生中のプレイヤーに移動入力がある場合に限り `true` となり、それ以外は `false` です。非表示だったリモートアバターを再表示したときと、死亡アニメーションの開始時および終了時には、従来どおりゲームが `true` を設定し、次の通常更新までその値を保持します。
:::

### 変更点 [#what-changed]

`Swimming`、`AFK`、`IsAnimatorEnabled` がコアパラメーターに加わりました。以前のゲームビルドでは `Swimming` と `AFK` は書き込み可能で、値はローカルでのみ使われていましたが、現在は読み取り専用になり、移動フラグでほかのプレイヤーにも伝わります。`IsAnimatorEnabled` は新設のパラメーターです。

## コアパラメーターの伝達と受信側での計算 [#how-core-values-reach-other-players]

移動パケットでは、`MovementX`、`MovementY`、`GestureLeft`、`GestureRight` を浮動小数点値、`Emote` と `Toggle` をそれぞれ 1 バイトの値、`Grounded`、`Sitting`、`Crouching`、`Flying`、`Prone`、`CancelEmote`、`Swimming`、`AFK` をフラグ用のビットとして送ります。受信側の各クライアントは、送信元プレイヤーのアバターを表示するために保持しているコピーに、受け取った値を毎フレーム書き込みます。

残りの `GestureLeftIdx`、`GestureRightIdx`、`IsLocal`、`IsFriend`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness`、`VelocityX/Y/Z`、`IsAnimatorEnabled` は、各クライアントが受信側で保持している状態をもとに計算します。

例外として、リモートアバターで戦闘時の死亡アニメーションを再生している間は、移動パケットの `Grounded` と `Emote` を適用せず、再生が終わってから適用を再開します。

:::note[public-nightly での変更予定]
ビルド 27075534（2026-12-02）以降も `CancelEmote` のビットは移動パケットで送られますが、受信側はそのビットを適用しません。送信元プレイヤーのエモートの再生状態と移動状況から受信側が `CancelEmote` を求めるため、この値も上記の受信側で計算するパラメーターに含まれます。
:::

## ローカル専用の接頭辞 `#` [#local-only--prefix]

パラメーター名の先頭に `#` を付けると、ローカル専用として扱われます。

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

ローカル専用のパラメーターも `Trigger` 型のパラメーターも、同期対象から外れるため AAS の同期容量を消費しません。メニューの状態やデバッグ用のトグルなど、ローカルクライアントだけで使うパラメーターには、名前の先頭に `#` を付けます。

## AAS によるカスタムパラメーターの同期 [#everything-else-aas-sync]

Advanced Avatar Settings で同期できるのは、ローカル専用、トリガー型、コアパラメーター、アニメーションカーブで制御されるパラメーターのいずれにも該当しないものです。同期するには、`CVRAvatar` で Advanced Avatar Settings が有効（`avatarUsesAdvancedSettings`）であり、パラメーターが 3200 ビットの上限に収まる必要があります。同期の判定と容量の内訳は [AAS の同期と保存](/avatars/aas-bookkeeping/)で確認できます。

## スクリプトからの読み取り [#scripting-view]

Lua の `Player.Core` で参照できるコアパラメーターは、`MovementX`、`MovementY`、`Grounded`、`Crouching`、`Prone`、`Flying`、`Sitting`、`Swimming`、`GestureLeft`、`GestureLeftIdx`、`GestureRight`、`GestureRightIdx`、`Toggle`、`Emote`、`CancelEmote`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness`、`AFK` です。Lua での参照方法は [PlayerAPI](/lua/api/player-api#core-parameters) に記載しています。

`IsLocal`、`IsFriend`、`IsAnimatorEnabled`、`VelocityX/Y/Z` は `Player.Core` では取得できませんが、アバターに宣言してあれば、`Avatar.GetParameterAsBool` または `GetParameterAsFloat` でアバターから直接読み取れます。
