---
title: "StateMachineCallbackSender"
description: "Animator からの相対パスで見つけた CVR Interactable や Lua スクリプトに、ステートの開始と終了を伝えるステートビヘイビアです。"
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

StateMachineCallbackSender は、Animator のステートから Animator 外部の処理を起動するステートビヘイビアです。ステートの開始時と終了時に、Animator の階層下にある受信先の `OnStateMachineEnter` または `OnStateMachineExit` を呼び出します。扉が開ききった瞬間やタイマー用のステートが終わったときなど、アニメーションの決まったタイミングでインタラクトアクションや Lua コードを実行できます。

## フィールド [#fields]

| 名前 | 型 | 既定値 | 説明 |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | リモートアバターと、ローカルプレイヤーがスポーンしたプロップ以外のプロップでコールバックを省略します。[同期のルール](#sync-rules)を参照してください。 |
| `receiverPath` | `string` | 空 | Animator のゲームオブジェクトから受信先までのパスです。`Transform.Find` で検索します。 |

Inspector では、パスの隣にオブジェクト欄があります。そこに受信先のオブジェクトをドラッグすると、CCK が相対パスを入力します。相対パスのため、複数のオブジェクトで同じコントローラーを共有する場合も使えます。

## 受信先 [#receivers]

受信先には `ABI.CCK.Components.IStateMachineCallbackReceiver` を実装したコンポーネントを指定できます。

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

このインターフェースを実装するコンポーネントは二つあります。

| 受信先 | 動作 |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | On State Machine Enter または On State Machine Exit をトリガーに指定したアクションが実行されます。State Tag で対象のステートタグを絞り込み、空欄にするとすべてのステートに反応します。 |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | スクリプトのイベント関数 `OnStateMachineEnter(animator, stateInfo, layerIndex)` または `OnStateMachineExit(...)` が呼び出されます。[Lua イベント](/lua/api/events)を参照してください。 |

送信側は指定されたオブジェクトで最初に見つかった受信コンポーネントを使います。

## ステートの開始と終了 [#enter-and-exit]

受信先を探すのは、ステートの初回の開始時か終了時のどちらか一度だけです。その時点で `receiverPath` に対象のインターフェースを実装するコンポーネントがなければ、その Animator では受信先を再検索せず、通知も行いません。受信先は最初にステートが実行される前に配置します。非アクティブでも構いません。受信先が見つかれば、以降は開始のたびに `OnStateMachineEnter`、終了のたびに `OnStateMachineExit` を同じ受信先に伝えます。

## 同期のルール [#sync-rules]

呼び出しはクライアントごとに転送され、このビヘイビア自体はネットワークへ何も送りません。転送するかどうかは、Animator の種類（[ステートビヘイビア](/cck/state-behaviours/)を参照）と Local Only の設定で決まります。

| Animator | Local Only がオン（既定） | Local Only がオフ |
| --- | --- | --- |
| ローカルアバターのメイン Animator | 転送 | 転送 |
| リモートアバターのメイン Animator | 省略 | 転送 |
| プロップの Animator（スポーンしたプレイヤーのクライアント） | 転送 | 転送 |
| プロップの Animator（ほかのプレイヤーのクライアント） | 省略 | 転送 |
| ワールドの Animator とアバターのサブ Animator | 転送 | 転送 |

ほかのプレイヤーにも結果を反映するには、受信側で同期します。プロップのインタラクトアクションは常にローカルで実行されるため、全員に結果を反映したい場合は同期値を変更します。ワールドの CVR Interactable では、そのコンポーネントのページに記載されたネットワーク対応の実行方式を使えます。

## アバター、プロップ、ワールドでの対応 [#avatars-props-and-worlds]

| コンテンツ | 対応 |
| --- | --- |
| アバター | Lua スクリプトを受信先にできます。CVR Interactable はアバターでは許可されず、ゲームが除去します。 |
| プロップ | どちらの受信先も使えます。インタラクトアクションはローカルで実行されます。 |
| ワールド | どちらの受信先も使えます。ワールドの Animator には Local Only の設定は影響しません。 |
