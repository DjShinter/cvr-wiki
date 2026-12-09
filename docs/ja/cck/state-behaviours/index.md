---
title: "ステートビヘイビア"
description: "Animator のステートに追加できる CCK の StateMachineBehaviour、Animator Driver、BodyControl、StateMachineCallbackSender の用途と共通の動作を解説します。"
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

ステートビヘイビアは、ゲームオブジェクトの代わりに Animator Controller のステートやサブステートマシンに追加するスクリプトです。ステートに入ったときや抜けたときに実行されるため、毎フレームではなく、遷移ごとに一度だけ必要な処理に使います。

追加するには、Unity の Animator ウィンドウでコントローラーを開き、ステートを選んで Inspector の Add Behaviour を押します。サブステートマシンに追加したビヘイビアは、その中の全ステートに適用されます。

## CCK のステートビヘイビア [#behaviours-in-the-cck]

CCK には 3 種類のステートビヘイビアがあります。いずれも `ABI.CCK.Components` 名前空間にあり、`Assembly-CSharp.dll` にコンパイルされます。

| ビヘイビア | 用途 | アバター | プロップ | ワールド |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | ステートの開始時と終了時に Animator パラメーターの設定、コピー、乱数生成、計算を行います。 | 対応 | 対応 | 対応 |
| [BodyControl](/cck/state-behaviours/body-control) | ローカルプレイヤーの頭、骨盤、腕、脚、移動時の足運びの IK を切り替えます。 | 装着者のみ | 非対応 | 非対応 |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | ステートの開始と終了を CVR Interactable や Lua スクリプトに伝えます。 | Lua で受信 | 対応 | 対応 |

[CVR Animator Driver](/cck/components/cvr-animator-driver) コンポーネントはゲームオブジェクトに追加し、アニメーションで変化する 16 個の浮動小数点スロットの値を毎フレーム別の Animator にコピーします。ステートビヘイビアの Animator Driver はステートに追加し、開始時と終了時にパラメーターのタスクリストをそれぞれ 1 回実行します。

## ステートの開始と終了 [#enter-and-exit]

ゲームは Unity 標準の `OnStateEnter` と `OnStateExit` を使います。Unity が開始を通知するのはそのステートへの遷移が始まったときで、終了を通知するのはそのステートからの遷移が終わったときです。遷移中は新しいステートの開始が先に通知され、古いステートの終了はまだ通知されません。二つのステートが同じパラメーターに書き込む場合は、この順序を考慮します。

## Animator の種別 [#which-animator-is-running]

Animator Driver と StateMachineCallbackSender は、初回の実行時に、追加先の Animator がどの種類にあたるかを判定します。確認する順序はどちらも同じです。

| 種別 | ゲームの判定 |
| --- | --- |
| ローカルアバター | ローカルプレイヤーのアバターのメイン Animator です。 |
| リモートアバター | ローカルクライアント上にある、ほかのプレイヤーのアバターのメイン Animator です。 |
| プロップ | `CVRSpawnable` の階層内の Animator です。 |
| その他 | ワールドの Animator や、アバターのサブ Animator などが該当します。 |

Local Only が適用されるのは、リモートアバターとプロップの種別だけです。この設定を有効にすると、アバターでは装着者以外、プロップではスポーンしたプレイヤー以外のクライアントが処理を省略します。ワールドの Animator やアバターのサブ Animator など、ほかの種類では Local Only が無視され、その Animator があるすべてのクライアントでビヘイビアが実行されます。

BodyControl が動作する条件は、Animator がローカルプレイヤーの階層下にあることです。

## 関連ページ [#related]

アバターのパラメーターに書き込むほかの経路は[パラメーターの書き込み](/avatars/parameter-setters)、ゲームが読み取り専用とするコアパラメーターは [Animator パラメーター](/avatars/animator-parameters)を参照してください。
