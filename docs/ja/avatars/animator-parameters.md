---
title: "Animator パラメーター"
description: "アバターの全 Animator パラメーターを解説します。25 個のコアパラメーター、他者への伝達、ローカル専用の # 接頭辞、スクリプト操作。"
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

アバターの Animator には、ゲームが値を設定するパラメーターが 25 個あります。コントローラーに対応する名前のパラメーターを宣言しておくと、ゲームが自動的に値を書き込みます。スクリプト、OSC、Advanced Settings メニューからは書き込めません。ほかのプレイヤーのクライアントでは、送信元の移動データから値を取得するか、受信側で値を計算します。それ以外のパラメーターは [Advanced Avatar Settings](/avatars/aas-bookkeeping/) を通じて同期されます。

## コアパラメーター [#core-parameters]

25 個のコアパラメーターは、ゲーム以外のあらゆる書き込み方法に対して読み取り専用です（[パラメーターの書き込み](/avatars/parameter-setters/)を参照）。表の「型」はゲームが書き込む値の種類です。コアパラメーターを別の型で宣言した場合、ゲームは通常の書き込みと同じように値を変換します。Int は整数に丸められ、Bool は `true` になるのが `0.5` 以上の場合であり、Trigger は `0.5` 以上でセット、それ未満でリセットされます。CCK 標準の `AvatarAnimator` コントローラーでは、`Emote` と `Toggle` が Float、`CancelEmote` が Trigger として宣言されています。

| 名前 | 型 | リモート側への伝達方法 | 補足 |
| --- | --- | --- | --- |
| `MovementX` | `float` | 移動データ | 左右への移動入力です。ローカルプレイヤーでは入力にダッシュ倍率を掛け、ワールドのダッシュ倍率で割った値です。歩行時は `1.0` 未満となり、ダッシュ時には `1.0` に達します。 |
| `MovementY` | `float` | 移動データ | 前後への移動入力です。同じ倍率で計算します。 |
| `Grounded` | `bool` | 移動フラグ | 接地中、遊泳中、着席中、一時停止中に真になります。 |
| `Crouching` | `bool` | 移動フラグ | しゃがみ状態です。 |
| `Prone` | `bool` | 移動フラグ | 伏せ状態です。 |
| `Flying` | `bool` | 移動フラグ | 飛行中や無重力操作中に真になります。 |
| `Sitting` | `bool` | 移動フラグ | 座席に着いている間は真になります。 |
| `Swimming` | `bool` | 移動フラグ | コントローラーで遊泳アニメーションを使用している間は真になります。 |
| `GestureLeft` | `float` | 移動データ | 左手のジェスチャーです。[ハンドジェスチャー](/avatars/hand-gestures/)を参照します。 |
| `GestureRight` | `float` | 移動データ | 右手のジェスチャーです。 |
| `GestureLeftIdx` | `int` | 各クライアントで計算 | `GestureLeft` を最も近い整数に丸めた値です。`GestureLeft` への書き込みに合わせて更新されます。 |
| `GestureRightIdx` | `int` | 各クライアントで計算 | 右手についても同様です。 |
| `Toggle` | `int` | 移動データ（1 バイト） | 選択されているトグルの状態で、`0` から `7` までの値を取ります。 |
| `Emote` | `int` | 移動データ（1 バイト） | `0` はエモートなし、`1` から `8` で `Emote1` から `Emote8` を再生します。ローカルプレイヤーでは 0.1 秒後に `0` に戻ります。 |
| `CancelEmote` | `bool` | 各クライアントで計算 | エモートを停止すべきときにセットされます。リモートアバターでは後述のとおり毎フレーム計算されます。 |
| `AFK` | `bool` | 移動フラグ | VR の AFK 検出が有効でヘッドセットを外している場合や、AFK の切り替え操作を使った場合に真になります。 |
| `IsLocal` | `bool` | 各クライアントで計算 | ローカルアバターでは `true`、すべてのリモートアバターのコピーでは `false` です。 |
| `IsFriend` | `bool` | 各クライアントで計算 | 表示する側のプレイヤーとアバターの使用者がフレンドかどうかを示します。ローカルアバターでは常に `false` です。 |
| `DistanceTo` | `float` | 各クライアントで計算 | ローカルプレイヤーから対象のアバターまでの距離（メートル）です。ローカルアバターでは `0` です。 |
| `VisemeIdx` | `int` | 各クライアントで計算 | 受信側のリップシンクによる現在のビジームで、`0` から `14` までの値を取ります。 |
| `VisemeLoudness` | `float` | 各クライアントで計算 | ビジームの音量です。ビジームによるリップシンクでは、値は `1 - peak` になります（ビジームが `0`（無音）の場合）。そのため、発話を表すカーブとして使う場合は値を反転させます。単一ブレンドシェイプ方式や顎のボーンを使う方式ではウェイトの値がそのまま入ります。 |
| `VelocityX` | `float` | 各クライアントで計算 | ワールド座標系の X 軸方向の速度です。ローカルアバターではコントローラーの速度、リモートアバターではネットワークで受信したルートの速度です。 |
| `VelocityY` | `float` | 各クライアントで計算 | ワールド座標系の Y 軸方向（上下）の速度です。 |
| `VelocityZ` | `float` | 各クライアントで計算 | ワールド座標系の Z 軸方向の速度です。 |
| `IsAnimatorEnabled` | `bool` | 各クライアントで計算 | セットアップ時から `true` です。リモートアバターが視界外、距離、ランクによってカリングされている間は `false` になります。 |

コントローラーでコアパラメーターに設定した既定値を前提にしてはいけません。ゲームはアバターのセットアップ時、着席または死亡時のアニメーションが[オーバーライドスロット](/avatars/override-slots-and-layers/)に差し替えられたあと、表示する側の Dehumanize Remote Avatars 設定によってアバターのヒューマノイドリグが除去または復元されたとき、非表示のリモートアバターが再表示されたときに、ゲーム側で管理する値を上書きします。セットアップ時の `IsAnimatorEnabled` はローカルアバターも含めてすべて `true` で、`DistanceTo` は最初の更新まで `-1` です。コントローラーに宣言していなくても、Lua の `Player.Core` で `GestureLeftIdx` と `GestureRightIdx` の値を取得できます。

### 変更点 [#what-changed]

`Swimming`、`AFK`、`IsAnimatorEnabled` がコアパラメーターになりました。以前のゲームビルドでは `Swimming` と `AFK` は書き込み可能なローカル専用パラメーターでした。現在は読み取り専用となり、移動フラグによってリモート側に値が伝わります。`IsAnimatorEnabled` は新規追加です。

CCK 4.0.4 では、アバターの詳細設定の同期ビット数に `IsAnimatorEnabled` は含まれません。

## コアパラメーターの値の伝達方法 [#how-core-values-reach-other-players]

送信側の移動データには、`MovementX`、`MovementY`、`GestureLeft`、`GestureRight` が浮動小数点数、`Emote` と `Toggle` がバイト値、`Grounded`、`Sitting`、`Crouching`、`Flying`、`Prone`、`Swimming`、`AFK` がフラグビットとして含まれます。受信側の各クライアントは、送信元のアバターのコピーにこれらの値を毎フレーム書き込みます。送信元の `CancelEmote` は適用せず、後述する方法で受信側が計算します。

例外として、戦闘による死亡アニメーションの再生中は、リモートアバターに移動データの `Grounded` と `Emote` が適用されなくなり、再生が終わると適用が再開されます。

残りのパラメーターである `GestureLeftIdx`、`GestureRightIdx`、`CancelEmote`、`IsLocal`、`IsFriend`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness`、`VelocityX/Y/Z`、`IsAnimatorEnabled` は、それぞれ受信側が自身の状態を基に計算します。

ローカルアバターではエモートの再生中に移動入力があると `CancelEmote` が `true` になります。リモートアバターでは毎フレームの更新時に、エモートを再生していて、そのプレイヤーに移動入力がある場合（戦闘による死亡アニメーションの再生中を除く）に限り `CancelEmote` を `true` にし、それ以外の場合は `false` にします。また、非表示だったリモートアバターの再表示時と死亡アニメーションの開始時、終了時には、次の通常更新まで強制的に `true` になります。2026.4.0 より前は、受信側が移動データに含まれるアバター使用者の `CancelEmote` を適用していました。

## ローカル専用の接頭辞 `#` [#local-only--prefix]

名前が `#` で始まるパラメーターはローカル専用です。ローカル専用パラメーターと `Trigger` 型のパラメーターは同期されず、AAS の同期容量も消費しません。メニューの状態やデバッグ用トグルなど、ローカルクライアント内だけで扱うパラメーターの名前には `#` を付けます。

## AAS によるその他のパラメーターの同期 [#everything-else-aas-sync]

ローカル専用、Trigger 型、コアパラメーター、アニメーションカーブで制御されるパラメーターのいずれにも該当しないものは、[CVR Avatar](/cck/components/cvr-avatar) の Advanced Settings にチェックが入っていて、3200 ビットの同期上限に収まる場合に Advanced Avatar Settings によって同期されます。詳しくは [AAS の同期と保存](/avatars/aas-bookkeeping/) で確認できます。

## スクリプトからの参照 [#scripting-view]

Lua スクリプトでは一部のコアパラメーターを `Player.Core` から読み取れます（[PlayerAPI](/lua/api/player-api#core-parameters) を参照）。対象は `MovementX`、`MovementY`、`Grounded`、`Crouching`、`Prone`、`Flying`、`Sitting`、`Swimming`、`GestureLeft`、`GestureLeftIdx`、`GestureRight`、`GestureRightIdx`、`Toggle`、`Emote`、`CancelEmote`、`DistanceTo`、`VisemeIdx`、`VisemeLoudness`、`AFK` です。

`IsLocal`、`IsFriend`、`IsAnimatorEnabled`、`VelocityX/Y/Z` は `Player.Core` にはありません。アバターで宣言されている場合は、`Avatar.GetParameterAsBool` または `GetParameterAsFloat` を使ってアバターから読み取ります。

WASM のワールドスクリプトとプロップスクリプトでは、どのプレイヤーでもアバターのルートにある `Animator` のコアパラメーターを読み取れますが、変更はできません。`GetWornAvatar()` を `CVR.Player` に対して呼び出してアバターを取得し、`GetRootObject()` でルートを取得します。次に `GetComponent<Animator>()` を呼び、`GetFloat`、`GetBool`、`GetInteger` で値を読み取ります。プレイヤーのアバターがそのクライアントで読み込まれていない場合があるため、それぞれの段階で `null` かどうかを確認します。読み込み中、ブロックやフィルタリングの対象になっている場合、強制的に Lookalike に切り替えられた場合、しばらく非表示になってアンロードされた場合などが該当します。距離や表示する側の Max Shown Avatar Limit の設定だけで非表示になったプレイヤーは [Lookalike](/avatars/lookalikes) で表示されますが、ゲームがアンロードするまでは `GetWornAvatar()` でアバターを取得できます（Unload Hidden Avatars After の既定値は 60 秒です）。Cull Avatars by View で非表示になった場合も、視界によるカリングではアンロードされないため、引き続きアバターを取得できます。どちらの場合もルートは非アクティブになり、アバターが再表示されるまでコアパラメーターの更新は止まります（[スケーリングとカリング](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)を参照）。プレイヤーがアバターを変更したり、非表示だったアバターが再読み込みされたりすると Animator が置き換わるため、参照を保持せずその都度取得します。コントローラーに宣言されていないパラメーターを読み取ると `0` になります。セッターでは対象のアバターがスクリプトの属するコンテンツではないため例外が発生します（`... requires Self scope, the target object is ExternalContent.`）。アバタースクリプトでは、ほかのアクセスチェック付きの呼び出しと同じく、`GetComponent` やゲッターでも例外が発生します（[パラメーターの書き込み](/avatars/parameter-setters/#wasm-scripts)を参照）。

次のワールドまたはプロップ用スクリプトは、ローカルプレイヤーが左手で指差しをしていて、`Grounded` が真の間、毎フレームログを出力します。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

テスト中に値を確認するには、ゲームの送信ポートを OSC モニターで監視します。ゲームは宣言されているパラメーターの値が変わるたびに、コアパラメーターも含めて OSC で通知します（[OSC](/avatars/osc/) を参照）。
