---
title: "Enviar eventos personalizados a un script"
description: "Llama a una función global de otro script de Lua con CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Para que un script llame a una función de otro, vincula el `CVRLuaClientBehaviour` del otro script en `BoundObjects` y llama a `CallGlobalFunction("Name", ...)` en ese componente. Al script receptor le basta con definir una función global con ese nombre.

## Script emisor

En Bound Objects del emisor, vincula el componente del script receptor con el nombre `OtherScript`.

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

## Notas

Solo puedes llamar a funciones globales de esta forma. Declara con `local` las funciones que quieras reservar para el propio script. La llamada también rechaza nombres de funciones de evento como `Update` u `OnTriggerEnter`.

Ambos scripts se ejecutan en el mismo cliente. Estas llamadas se quedan ahí. En [Comportamiento de Lua](../api/lua-behaviour) puedes consultar los demás miembros disponibles cuando tienes una referencia al componente.
