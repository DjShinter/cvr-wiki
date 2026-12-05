---
title: "スクリプトにカスタムイベントを送る"
description: "CallGlobalFunction を使って、別の Lua スクリプトのグローバル関数を呼び出します。"
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

呼び出し先の `CVRLuaClientBehaviour` を `BoundObjects` にバインドし、その参照で `CallGlobalFunction("Name", ...)` を呼び出すと、別のスクリプトの関数を実行できます。受信側では、指定した名前のグローバル関数を定義するだけです。

## 送信側のスクリプト

送信側の Bound Objects に、受信側の CVR Lua Client Behaviour を `OtherScript` として登録してください。

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## 受信側のスクリプト

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## 注意点

この方法で呼び出せるのはグローバル関数だけです。ほかのスクリプトから呼び出されたくない関数は `local` で宣言してください。`Update` や `OnTriggerEnter` など、イベント関数の名前を指定すると呼び出しは拒否されます。

どちらのスクリプトも同じクライアントで動作し、ほかのプレイヤーには何も送信されません。CVR Lua Client Behaviour の参照から使えるほかのメンバーは、[Lua Behaviour](../api/lua-behaviour) を参照してください。
