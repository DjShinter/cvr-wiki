---
title: "Wyszukiwanie graczy w instancji"
description: "Pobieranie liczby graczy, wszystkich graczy, innych graczy, lokalnego lub najbliższego gracza za pomocą PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

Globalny obiekt `PlayerAPI` udostępnia wszystkie operacje potrzebne do wyszukiwania graczy. Poniższe fragmenty kodu przedstawiają typowe zastosowania, a pełny wykaz składowych zawiera strona [PlayerAPI](../api/player-api).

## Liczba graczy [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Wszyscy gracze [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Inni gracze [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokalny gracz [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Najbliższy gracz [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Zachowywanie referencji do graczy [#keeping-players-for-later]

Listy zmieniają się, gdy gracze dołączają do instancji lub ją opuszczają. Aby śledzić konkretnego gracza, zapisz jego `UserID`, ponieważ nazwa użytkownika może się zmienić, i wyszukaj go za pomocą `PlayerAPI.FindPlayerByUserId`. Tak jak pozostałe metody wyszukiwania, zwraca ona pusty obiekt gracza zamiast `nil`, jeśli nikt nie pasuje do kryterium. Z kolei zachowany obiekt gracza, który opuścił instancję, w porównaniu jest równy `nil`, więc sprawdzaj wynik za pomocą `IsValid` zamiast `~= nil`.

```lua
-- The UserID you saved earlier, for example from player.UserID
local targetId = "the-user-id-you-saved"
local target = nil

function Start()
    target = PlayerAPI.FindPlayerByUserId(targetId)
end

function Update()
    if not IsValid(target) then return end -- not found, or they left
    -- use target here
end
```

Gdy gracz opuści instancję i wróci, powstaje nowy obiekt gracza, więc po ponownym dołączeniu trzeba go jeszcze raz wyszukać. Strona [Nasłuchiwanie zdarzeń](./listen-game-events) pokazuje obsługę zdarzeń dołączenia i opuszczenia instancji.
