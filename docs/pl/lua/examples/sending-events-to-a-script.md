---
title: "Wysyłanie własnych zdarzeń do skryptu"
description: "Wywołaj funkcję globalną innego skryptu Lua za pomocą CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Żeby wywołać funkcję innego skryptu, powiąż jego komponent `CVRLuaClientBehaviour` w `BoundObjects` i wywołaj na nim `CallGlobalFunction("Name", ...)`. W skrypcie odbierającym wystarczy zdefiniować funkcję globalną o podanej nazwie.

## Skrypt wysyłający

W polu Bound Objects skryptu wysyłającego powiąż komponent skryptu odbierającego pod nazwą `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Skrypt odbierający

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Uwagi

W ten sposób możesz wywołać tylko funkcje globalne. Jeśli chcesz ograniczyć dostęp do funkcji do własnego skryptu, zadeklaruj ją jako `local`. Próby wywołania funkcji obsługi zdarzeń o nazwach takich jak `Update` czy `OnTriggerEnter` są odrzucane.

Oba skrypty działają na tym samym kliencie i żadne dane nie trafiają do innych graczy. Pozostałe składowe dostępne za pośrednictwem odwołania do komponentu opisuje strona [Lua Behaviour](../api/lua-behaviour).
