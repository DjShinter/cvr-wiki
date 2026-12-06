---
title: "Wysyłanie własnych zdarzeń do skryptu"
description: "Wywoływanie funkcji globalnej innego skryptu Lua za pomocą metody CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Aby wywołać funkcję innego skryptu, powiąż jego komponent `CVRLuaClientBehaviour` w `BoundObjects`, a następnie wywołaj na tym komponencie metodę `CallGlobalFunction("Name", ...)`. W skrypcie odbierającym wystarczy zdefiniować funkcję globalną o podanej nazwie.

## Skrypt wysyłający [#sending-script]

Na liście Bound Objects skryptu wysyłającego powiąż komponent skryptu odbierającego pod nazwą `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Skrypt odbierający [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Uwagi [#notes]

Ponieważ ta metoda udostępnia tylko funkcje globalne, oznacz funkcje przeznaczone do użytku wyłącznie w obrębie skryptu jako `local`. Metoda odrzuca też nazwy funkcji obsługi zdarzeń, takie jak `Update` czy `OnTriggerEnter`.

Oba skrypty działają na tym samym kliencie, więc wywołanie nie przesyła danych innym graczom. Pozostałe składowe dostępne przez odwołanie do komponentu opisuje strona [Komponent skryptu Lua](../api/lua-behaviour).
