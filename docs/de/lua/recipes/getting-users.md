---
title: "Spielerabfragen in einer Instanz"
description: "Mit PlayerAPI lassen sich die Spielerzahl, alle Spieler, andere Spieler sowie der lokale oder der nächstgelegene Spieler abfragen."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

Alle Funktionen für Spielerabfragen sind über die globale Variable `PlayerAPI` verfügbar. Die folgenden Codeausschnitte zeigen die häufigsten Anwendungsfälle. Unter [PlayerAPI](../api/player-api) sind sämtliche API-Elemente aufgeführt.

## Spielerzahl [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Alle Spieler [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Andere Spieler [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Lokaler Spieler [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Nächstgelegener Spieler [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Erneutes Abrufen eines Spielers [#keeping-players-for-later]

Die Listen ändern sich, wenn Spieler der Instanz beitreten oder sie verlassen. Um einen bestimmten Spieler später wiederzufinden, wird dessen `UserID` gespeichert, da sich der Benutzername ändern kann. Der Spieler lässt sich mit `PlayerAPI.FindPlayerByUserId` erneut abrufen. Wie bei den anderen Suchfunktionen wird ein leeres Spielerobjekt anstelle von `nil` zurückgegeben, wenn kein Spieler gefunden wird. Da ein gespeichertes Spielerobjekt nach dem Verlassen der Instanz durch den Spieler bei einem Vergleich als gleich `nil` gilt, sollte das Ergebnis mit `IsValid` anstelle von `~= nil` geprüft werden.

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

Verlässt ein Spieler die Instanz und tritt erneut bei, erhält er ein neues Spielerobjekt. Deshalb muss bei der Rückkehr die Spielerabfrage erneut erfolgen. Die entsprechenden Ereignisse für Beitritt und Verlassen sind unter [Verarbeitung von Spielereignissen](./listen-game-events) beschrieben.
