---
title: ワールド設定
description: "CVR.WorldSettings でショーや静かな部屋向けにローカルプレイヤーからプロップや他のプレイヤーを隠す方法と、その際の表示を解説します。"
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

`CVR.WorldSettings` を使うと、映画館やショーの演出中、一人で解く必要があるパズルなどで、ローカルプレイヤーからプロップやほかのプレイヤーを隠すことができます。どちらの呼び出しも、そのクライアントでの表示だけを切り替えるもので、ワールドスクリプトでのみ機能します。

## メンバー [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

CCK 側のクラスには `SetPropUsability`、`SetPenVisibility`、`SetPenUsability` もありますが、コメントアウトされているためスクリプトからは使えません。

プロップやアバターのスクリプトでは、どちらもコンパイルは通りますが何も起きません。ゲッターもイベントもないため、設定した値はスクリプトのフィールドに保持します。すでに設定されている値を指定しても何も起きず、メッセージも表示されません。

## プロップの表示 [#prop-visibility]

`SetPropVisibility(false)` を呼び出すと、そのクライアントで 4 つの変化が起きます。ローカルプレイヤーがスポーンしたプロップは全員に対して削除され、HUD に「Your props were removed」と「This world hides props for you」が表示されます。ほかのプレイヤーのプロップは無効になりますが、ロードされたままなので後ですぐに表示を戻せます。プロップのスポーンも禁止され、ゲームは「This world hides props for you」という理由でスポーンを拒否します。非表示の間にほかのプレイヤーがスポーンしたプロップは、表示を戻すまでダウンロードされません。

`SetPropVisibility(true)` を呼び出すと、プロップが再び有効になり、待機中のプロップもダウンロードされて表示されます。ローカルプレイヤーの削除されたプロップは元に戻らないため、改めてスポーンする必要があります。

## プレイヤーの表示 [#player-visibility]

`SetPlayerVisibility(false)` を呼び出すと、そのクライアントでほかのすべてのプレイヤーのアバターと音声が無効になります。その後に参加したりアバターを変更したりしたプレイヤーも非表示になります。HUD には「Player visibility changed by world!」と「Other players are now hidden for you」が表示されます。`SetPlayerVisibility(true)` を呼び出すと元に戻り、「Other players are now visible for you」と表示されます。

設定が適用されるのはそのクライアントだけなので、ほかのプレイヤーには引き続きローカルプレイヤーの姿が見え、声も聞こえます。プロップには影響しません。

## 設定が適用される対象 [#who-it-affects]

ワールドスクリプトはすべてのクライアントで実行されます。条件を付けずに呼び出すと、インスタンス内の全員のクライアントでプロップやプレイヤーが非表示になります。一人だけを対象にする場合は、ローカルプレイヤーがトリガーに入ったときなど、対象のプレイヤーのクライアントで条件を判定します。

次のワールドスクリプトをトリガーコライダーに設定すると、領域内にいるプレイヤーのクライアントでほかのプレイヤーが非表示になり、領域から出ると表示が戻ります。

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## スクリプトを使わない設定 [#without-a-script]

ワールドの `CVRWorld` コンポーネントには、同じ動作をする公開メソッド `SetPlayerPropVisibility(bool)` と `SetPlayerRemotePlayerVisibility(bool)` があります。ゲームではどちらもワールドの UnityEvent から呼び出せるため、コードを書かずにボタンや操作可能なオブジェクトから利用できます。

## 設定のリセット [#when-it-resets]

プレイヤーがワールドを離れるとどちらの設定も表示に戻るため、次のワールドには持ち越されません。同じワールド内では変更するまで設定が保持されるので、必要な演出が終わった時点で必ず表示を戻します。上の例のように `OnDisable` でも表示を戻します。

## テスト [#testing]

Build & Test で開いたワールドは一人用のローカルテストインスタンスになるため、2 台目のクライアントからは参加できません。ワールドをアップロードし、2 台目のクライアントから同じインスタンスに参加します。設定を変更するたびに HUD のメッセージが 1 回表示されること、2 台目でスポーンしたプロップが消えて再び表示されること、1 台目でほかのプレイヤーを非表示にしても 2 台目からは 1 台目のプレイヤーが見えることを確認します。プロップ、プレイヤー、HUD はゲーム内にしか存在しないため、Unity の Play Mode ではこれらの動作を確認できません。

## 関連ページ [#related]

ChilloutVR のその他の API は [CVR API](cvr-bindings.md#worldsettings)、`OnPlayerTriggerEnter` と `OnPlayerTriggerExit` は[イベント](../events.md)で確認できます。
