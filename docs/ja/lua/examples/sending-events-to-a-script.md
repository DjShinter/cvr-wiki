---
title: "スクリプトへのカスタムイベント送信"
description: "CallGlobalFunction で別の Lua スクリプトのグローバル関数を呼び出し、その戻り値を利用します。"
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

別のスクリプトの `CVR Lua ClientBehaviour` を Bound Objects に登録し、その参照から `CallGlobalFunction("Name", ...)` を呼び出すと、相手の関数を実行できます。たとえば複数のボタンから 1 つのコントローラーに通知するような、大きな仕組みを小さなスクリプトに分けるときに使います。受信側には、以下の `RECEIVE_Touch` のように、指定した名前のグローバル関数をトップレベルに定義するだけで十分です。ゲームがグローバル関数を登録するのはスクリプトの初回実行直後の 1 回だけなので、それ以降（たとえば `Start` の中）に作成した関数は呼び出せず、送信側には `nil` が返ります。

ここでは、トリガー領域にコライダーが入るたびにカウンタースクリプトに通知し、カウンターがそれまでの進入回数を返します。2 つのスクリプトは同じコンテンツ（アバター、プロップ、ワールド）内に配置する必要があります。ワールドで試すのが最も簡単です。

## 設定手順 [#setup]

1. `Counter` という名前のゲームオブジェクトを作成し、`CVR Lua ClientBehaviour` を追加して、以下の受信側のスクリプトを設定します。
2. `Zone` という名前のゲームオブジェクトを作成し、`BoxCollider` を追加して Is Trigger を有効にします。`CVR Lua ClientBehaviour` を追加し、以下の送信側のスクリプトを設定します。
3. `Zone` のコンポーネントに `OtherScript` という名前の Bound Object を追加し、`Counter` をドラッグ＆ドロップして C ボタンでその `CVRLuaClientBehaviour` コンポーネントを選択します。

## 受信側のスクリプト [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## 送信側のスクリプト [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## 仕組み [#how-it-works]

`CallGlobalFunction` は受信側の関数をその場で実行し、戻り値を返します。そのため、`total` には受信側のカウントが入ります。この方法で呼び出せるのはグローバル関数だけです。`touches` は `local` で宣言してあるため、送信側からの読み取りや変更はできません。このようにしてスクリプト内部の状態を非公開にできます。

呼び出せない場合は通知なしで失敗します。受信側に該当する関数がない場合や、受信側のスクリプトが停止している場合は `nil` が返ります。受信側の関数でエラーが発生すると、受信側は停止し、送信側には `nil` が返って処理が続きます。受信側の実行時間も送信側の 1 秒間の実行時間制限に含まれます。受信側の処理が 1 秒を超えると受信側が先に停止し、送信側も次の行を実行した時点で停止します。`Update` や `OnTriggerEnter` などのイベント関数はこの方法では呼び出せません。受信側にその関数の定義がある場合、呼び出しによって受信側が停止し、たとえば `Update is a Game Event function, and can't be manually called!` とログに記録されます。定義がなければ単に `nil` が返ります。

両方のスクリプトは同じクライアントで動作し、ほかのプレイヤーにデータは送信されません。コンポーネントの参照から利用できるほかのメンバーは [Lua Behaviour](../api/lua-behaviour) に掲載しています。

## 動作確認 [#test-it]

トリガー領域に入ります。メインメニューの Lua コンソールで、受信側のスクリプト名の下にカウンターのメッセージが、送信側のスクリプト名の下に合計回数が表示されます。どちらの回数もコライダーが入るたびに増えます。
