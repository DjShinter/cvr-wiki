---
title: "StateMachineCallbackSender"
description: "Animator からの相対パスで指定した CVR Interactable や Lua スクリプトに、ステートの開始と終了を通知するステートビヘイビアです。"
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "2a08e3e5b993"
---

StateMachineCallbackSender は、Animator のステートから Animator の外にある処理を実行するためのステートビヘイビアです。ステートに入るときや抜けるときに、Animator の階層下にある受信先の [CVR Interactable](/cck/components/cvr-interactable) または Lua スクリプトに通知します。扉が開ききったときやタイマー用のステートが終了したときなど、アニメーションの特定のタイミングでインタラクトアクションや Lua コードを実行できます。

## フィールド [#fields]

| 名前 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | リモートアバターと、ほかのプレイヤーがスポーンしたプロップではコールバックを省略します。[同期のルール](#sync-rules)を参照してください。 |
| `receiverPath` | `string` | 空 | Animator のゲームオブジェクトから受信先までのパスです。`Transform.Find` で検索します。 |

Inspector のパス入力欄の隣にあるオブジェクト欄へ受信先のオブジェクトをドラッグすると、CCK が相対パスを設定します。相対パスで指定するため、複数のオブジェクトでコントローラーを共有してもそのまま使えます。

## 受信先 [#receivers]

受信先には、次の表にある 2 種類の CCK コンポーネントのいずれかを指定します。独自の `MonoBehaviour` はコンテンツの読み込み時に除去されます。スクリプティング対応ビルドの WASM スクリプトにはステートマシンのイベントは届きません。ワールドやプロップのスクリプトからステートの変化に反応するには、`Update` で `Animator.GetCurrentAnimatorStateInfo` を使って確認するか、[Animator Driver](/cck/state-behaviours/animator-driver) でパラメーターを設定し、スクリプトで `GetBool` や `GetFloat` を使って読み取ります。

| 受信先 | 動作 |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | トリガーに On State Machine Enter または On State Machine Exit を指定したアクションが実行されます。アクションの State Tag で対象のステートタグを指定できます。空欄にするとどのステートにも反応します。 |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | スクリプトのイベント関数 `OnStateMachineEnter(animator, stateInfo, layerIndex)` または `OnStateMachineExit(...)` が呼び出されます。詳細は [Lua イベント](/lua/api/events) で確認できます。 |

送信側は、指定したオブジェクトで最初に見つけた受信用のコンポーネントを使います。

## ステートの開始と終了 [#enter-and-exit]

受信先を探すのは、最初にステートに入るか抜けるときの一度だけです。その時点で `receiverPath` に CVR Interactable も CVR Lua Client Behaviour もなければ、その Animator では以降の通知は行われず、再検索もされません。そのため、ステートが初めて実行される前に受信先を配置します。非アクティブでも構いません。受信先が見つかった後は、ステートに入るたび、抜けるたびに同じ受信先に通知されます。

## 同期のルール [#sync-rules]

コールバックは各クライアントで個別に転送され、このビヘイビア自体はネットワークを通じて送信しません。転送の可否は Animator の種別（[ステートビヘイビア](/cck/state-behaviours/)を参照）と Local Only の設定で決まります。

| Animator | Local Only がオン（既定） | Local Only がオフ |
| --- | --- | --- |
| ローカルアバターのメイン Animator | 転送 | 転送 |
| ほかのプレイヤーのアバターのメイン Animator | 省略 | 転送 |
| プロップの Animator（スポーンしたプレイヤーのクライアント） | 転送 | 転送 |
| プロップの Animator（ほかのプレイヤーのクライアント） | 省略 | 転送 |
| ワールドの Animator とアバターのサブ Animator | 転送 | 転送 |

ほかのプレイヤーにも結果を反映するには、受信側でネットワーク同期を行う必要があります。プロップのインタラクトアクションは常にローカルで実行されるため、全員の画面に結果を反映するには同期値を変更します。ワールドの CVR Interactable では、コンポーネントのページに記載されているネットワーク対応の実行方式を利用できます。

## アバター、プロップ、ワールドでの対応 [#avatars-props-and-worlds]

| コンテンツ | 対応 |
| --- | --- |
| アバター | Lua スクリプトで受信できます。CVR Interactable はアバターで許可されておらず、ゲームが除去します。 |
| プロップ | どちらの受信先も利用できます。インタラクトアクションはローカルで実行されます。 |
| ワールド | どちらの受信先も利用できます。ワールドの Animator では Local Only の設定は影響しません。 |
