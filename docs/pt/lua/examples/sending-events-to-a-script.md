---
title: "Envio de eventos personalizados a um script"
description: "Um script Lua pode chamar uma função global de outro script por meio de CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Para chamar uma função de outro script, vincule o `CVRLuaClientBehaviour` do script receptor em `BoundObjects` e use `CallGlobalFunction("Name", ...)` na referência ao componente. Do lado do receptor, basta definir uma função global com o nome indicado na chamada.

## Script emissor [#sending-script]

Na seção Bound Objects do script emissor, vincule o componente Lua que executa o script receptor como `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Script receptor [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Observações [#notes]

A chamada só alcança funções globais, por isso declare com `local` as que devem ficar restritas ao próprio script. A API rejeita nomes de funções de evento, como `Update` e `OnTriggerEnter`.

Como os dois scripts são executados no mesmo cliente, a chamada não envia dados a outros jogadores. A página [Componente Lua](../api/lua-behaviour) lista os demais membros disponíveis na referência ao componente.
