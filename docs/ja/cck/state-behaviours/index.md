---
title: "ステートビヘイビア"
description: "CCK が Animator のステート向けに提供する StateMachineBehaviour、Animator Driver、BodyControl、StateMachineCallbackSender の機能と共通のルールを解説します。"
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "d201a159476d"
---

ステートビヘイビアは、Animator Controller 内のステートやサブステートマシンに追加するスクリプトです。ゲームオブジェクトに付けるスクリプトとは異なり、Animator がステートに入るときや抜けるときに実行されるので、遷移のたびに一度だけ処理したい場合に使います。

Unity の Animator ウィンドウでコントローラーを開き、ステートを選択して Inspector の Add Behaviour を押すと追加できます。サブステートマシンに追加すると、その中に含まれるすべてのステートに適用されます。

## CCK のステートビヘイビア [#behaviours-in-the-cck]

CCK には次の 3 種類のステートビヘイビアが用意されています。

| ビヘイビア | 用途 | アバター | プロップ | ワールド |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | ステートの開始時や終了時に Animator パラメーターを設定、コピーするほか、乱数や計算結果を書き込みます。 | 対応 | 対応 | 対応 |
| [BodyControl](/cck/state-behaviours/body-control) | ローカルプレイヤーの頭、骨盤、腕、脚、移動時の足運びの IK を有効または無効にします。 | アバターを使用しているプレイヤーのみ | 非対応 | 非対応 |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | ステートに入ったことや抜けたことを CVR Interactable または Lua スクリプトに通知します。 | Lua で受信 | 対応 | 対応 |

Animator Driver ステートビヘイビアと [CVR Animator Driver](/cck/components/cvr-animator-driver) コンポーネントは別の機能です。コンポーネントはゲームオブジェクトに追加し、アニメーションで制御する 16 個の浮動小数点スロットの値を毎フレームほかの Animator にコピーします。ステートビヘイビアは Animator のステートに追加し、開始時と終了時にそれぞれ一度だけパラメーターのタスクリストを実行します。

## ステートの開始と終了 [#enter-and-exit]

ビヘイビアは、Unity がステートに入るときと抜けるときに実行されます。開始時の処理はそのステートへの遷移が始まった時点、終了時の処理はそのステートから別のステートへの遷移が完了した時点で行われます。つまり遷移中は、新しいステートの開始時の処理がすでに実行されていても、元のステートの終了時の処理はまだ実行されていません。2 つのステートから同じパラメーターに書き込む場合は、この順序に注意します。

## Animator の種別 [#which-animator-is-running]

Animator Driver と StateMachineCallbackSender は、初回の実行時に、追加先の Animator がどの種類に該当するかを次の順序で判定します。

| 種別 | 対象の Animator |
| --- | --- |
| ローカルアバター | ローカルプレイヤーのアバターのメイン Animator です。 |
| リモートアバター | ローカルクライアントにある、ほかのプレイヤーのアバターのメイン Animator です。 |
| プロップ | `CVRSpawnable` の階層内にあるすべての Animator です。 |
| その他 | ワールドの Animator や、アバター上のサブ Animator など、上記以外のすべてが対象です。 |

Local Only の設定が効くのは、リモートアバターとプロップに分類される Animator だけです。この設定を有効にすると、リモートアバターではアバターを使用しているプレイヤー以外、プロップではスポーンしたプレイヤー以外のクライアントで実行を省略します。ワールドの Animator やアバターのサブ Animator を含むその他の Animator では Local Only の設定は無視され、対象の Animator があるすべてのクライアントでビヘイビアが動作します。

BodyControl の動作条件は、Animator がローカルプレイヤーの階層下にあることだけです。

## 関連ページ [#related]

アバターのパラメーターに値を書き込むほかの方法は[パラメーターの書き込み](/avatars/parameter-setters)、ゲームが読み取り専用として扱うコアパラメーターは [Animator パラメーター](/avatars/animator-parameters) で確認できます。
