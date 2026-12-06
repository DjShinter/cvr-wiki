---
title: "Envío de eventos personalizados a un script"
description: "Llamadas a funciones globales de otro script de Lua mediante CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Para invocar una función de otro script, el emisor necesita una referencia al `CVRLuaClientBehaviour` del receptor en `BoundObjects`. Con esa referencia puede llamar a `CallGlobalFunction("Name", ...)`, siempre que el script receptor defina una función global con el nombre indicado.

## Script emisor [#sending-script]

En el campo Bound Objects del emisor se vincula el comportamiento que aloja el script receptor con el nombre `OtherScript`.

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

## Alcance de las llamadas [#notes]

Este mecanismo admite únicamente funciones globales, por lo que las funciones reservadas al propio script se declaran con `local`. También se rechazan los nombres de funciones de evento, como `Update` u `OnTriggerEnter`.

Como los dos scripts se ejecutan en el mismo cliente, la llamada queda en ese cliente y no se envía nada a los demás jugadores. La página [Comportamiento de Lua](../api/lua-behaviour) recoge los demás miembros accesibles mediante una referencia al comportamiento.
