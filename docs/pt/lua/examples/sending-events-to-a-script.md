---
title: "Envio de eventos personalizados a um script"
description: "Chame uma função global de outro script Lua com CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Para chamar uma função de outro script, vincule o `CVRLuaClientBehaviour` dele em `BoundObjects` e chame `CallGlobalFunction("Name", ...)` nessa referência. O script receptor só precisa definir uma função global com o nome usado na chamada.

## Script emissor

Em Bound Objects do script emissor, vincule o componente Lua do script receptor como `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Script receptor

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Observações

Só funções globais podem ser chamadas dessa forma. Declare com `local` as funções que devem ficar restritas ao próprio script. A API recusa nomes de funções de evento, como `Update` e `OnTriggerEnter`.

Os dois scripts rodam no mesmo cliente e a chamada fica restrita a ele. Veja em [Componente Lua](../api/lua-behaviour) os outros membros disponíveis na referência ao componente.
