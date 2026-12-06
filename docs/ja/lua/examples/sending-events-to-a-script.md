---
title: "スクリプトへのカスタムイベント送信"
description: "CallGlobalFunction を使った、別の Lua スクリプトのグローバル関数の呼び出し方です。"
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

呼び出し先の `CVRLuaClientBehaviour` を `BoundObjects` に登録し、その参照を使って `CallGlobalFunction("Name", ...)` を呼び出すと、別の Lua スクリプトに定義された関数を実行できます。受信側で必要なのは、指定した名前のグローバル関数を定義することだけです。

## 送信側のスクリプト [#sending-script]

送信側の Bound Objects に、受信側の CVR Lua Client Behaviour を `OtherScript` として登録します。

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## 受信側のスクリプト [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## 呼び出しの制約 [#notes]

この方法で呼び出せるのはグローバル関数に限られるため、ほかのスクリプトに公開しない関数は `local` で宣言します。`Update` や `OnTriggerEnter` など、イベント関数の名前を指定した場合は呼び出しが拒否されます。

送信側と受信側のスクリプトは同じクライアントで動作するため、ほかのプレイヤーには何も送信されません。CVR Lua Client Behaviour の参照から利用できるほかのメンバーは、[Lua Behaviour](../api/lua-behaviour) に掲載しています。
