---
title: "BodyControl"
description: "Animator のステートの開始時や終了時に、ローカルプレイヤーの頭、骨盤、腕、脚、移動時の足運びの IK を切り替えるステートビヘイビアです。"
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl は、アバターの各部位の制御をトラッキングからアニメーションに切り替えるステートビヘイビアです。ステートの開始時や終了時にローカルプレイヤーの部位別 IK ウェイトを設定し、エモートで腕を動かしたり、着席ポーズで脚を固定したり、ダンス中に自動の足運びを止めたりできます。後続のステートや終了時のタスクでウェイトを戻すと、その部位は再びトラッキングに従います。

## フィールド [#fields]

| 名前 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | 空 | `OnStateEnter` で実行するタスクです。 |
| `ExitTasks` | `List<BodyControlTask>` | 空 | `OnStateExit` で実行するタスクです。 |

各リストには同じ部位を一つまで登録できます。エディターには未登録の部位だけが表示され、重複は `OnValidate` で取り除かれます。

## タスクのフィールド [#task-fields]

各エントリーの型は `ABI.CCK.Components.BodyControlTask` です。

| 名前 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | 対象部位です。`Head`、`Pelvis`、`LeftArm`、`RightArm`、`LeftLeg`、`RightLeg`、`Locomotion` のいずれかを指定します。 |
| `targetWeight` | `float`（0 から 1） | `1` | 設定する IK ウェイトです。Inspector ではドロップダウンに表示され、Enabled で `1`、Disabled で `0` を書き込みます。 |
| `transitionDuration` | `float` | `0` | 現行のゲームビルドでは使われません。 |
| `isBlend` | `bool` | `false` | エディターでは非表示のブレンドモード用の予約フィールドです。現行のゲームビルドでは、`isBlend` をオンにしたタスクは何も行いません。 |

## 部位別の制御 [#what-each-part-controls]

ウェイトはローカルプレイヤー用に保持され、IK システムが毎フレーム読み取ります。部位がトラッカーに従うには、その部位のトラッキングが有効でウェイトがゼロより大きい必要があります。ウェイトが `0` ならアニメーションで動きます。

| 対象 | ウェイトが `0` の場合の動作 |
| --- | --- |
| `Head` | 頭が IK でヘッドセットに追従しなくなります。 |
| `Pelvis` | 骨盤がトラッカーに追従しなくなります。 |
| `LeftArm`、`RightArm` | 腕がコントローラーに追従しなくなります。 |
| `LeftLeg`、`RightLeg` | 脚が足のトラッカーに追従しなくなります。 |
| `Locomotion` | 自動の足運びが無効になり、足はアニメーションで指定した位置にとどまります。 |

## ステートの開始と終了 [#enter-and-exit]

ステートの開始時や終了時にタスクがリスト順に実行され、ウェイトが即座に設定されます。ステートが終わるだけではリセットされないため、一度無効にした部位は別のタスクやスクリプトで有効にするまで無効のままです。アバターを切り替えるときなど、現在のアバターがクリアされると、ゲームは全ウェイトを `1` に戻します。そのため、設定したウェイトが次のアバターまで持ち越されることはありません。

Lua スクリプトでは [Player API](/lua/api/player-api) の `SetBodyControl...Weight` メソッドでも同じウェイトに書き込めます。最後に書き込んだ値が適用されます。

## 同期のルール [#sync-rules]

BodyControl は、Animator がローカルプレイヤーの階層下にある場合、つまり装着者のクライアント上のアバターでのみ動作します。ほかのクライアントは初回の実行時にこの条件を確認し、それ以降も処理しません。装着者のクライアントで変更されたポーズはネットワークで送られるため、結果はほかのプレイヤーにも見えます。ビヘイビア自体は常にローカルで動作するため、Local Only の設定はありません。

## アバター、プロップ、ワールドでの対応 [#avatars-props-and-worlds]

| コンテンツ | 対応 |
| --- | --- |
| アバター | 装着者に対し、メイン Animator とアバター内のその他の Animator で動作します。 |
| プロップ | 非対応です。プロップの Animator はローカルプレイヤーの階層下にありません。 |
| ワールド | 非対応です。ワールドからウェイトを変更するには、Lua の [Player API](/lua/api/player-api) を使います。 |
