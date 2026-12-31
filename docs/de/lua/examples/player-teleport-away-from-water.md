---
title: "Teleport aus dem Wasser"
description: "Ein Weltskript teleportiert den lokalen Spieler an eine festgelegte Position, sobald er vollständig untergetaucht ist."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Dieses Weltskript teleportiert den lokalen Spieler an eine festgelegte Position, sobald er vollständig unter Wasser ist. In einer Welt lässt sich damit beispielsweise ein Spieler, der in tiefes Wasser abtaucht, zurück ans Ufer versetzen. Das Beispiel zeigt, wie der Zustand des lokalen Spielers in jedem Frame abgefragt und der Spieler mit `TeleportPlayerTo` bewegt werden kann.

## Einrichtung [#setup]

1. Mit einem [Fluid Volume](/cck/components/fluid-volume) aus dem CCK in der Welt einen Wasserbereich anlegen, in dem der Spieler schwimmen kann. Ohne diese Komponente kann der Spieler nicht untertauchen.
2. Ein `CVR Lua ClientBehaviour` zu einem beliebigen GameObject in der Welt hinzufügen, etwa zu einem leeren Objekt namens `Scripts`.
3. Ein CVR Lua Script mit dem folgenden Code erstellen und in Script Asset ziehen. Die Koordinaten `(0, 10, 0)` durch eine sichere Position in der Welt ersetzen.

## Code [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## Funktionsweise [#how-it-works]

`ImmersionDepth` reicht von `0` (außerhalb des Wassers) bis `1` (vollständig untergetaucht) und ist nur für den lokalen Spieler verfügbar. Jeder Spieler führt eine eigene Kopie des Weltskripts aus, die ausschließlich den lokalen Spieler bewegt. Der Teleport erfolgt somit auf dem jeweiligen Client.

`TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` versetzt den Spieler hier sofort an die Zielposition (ohne Interpolation), aktualisiert dort seinen Bodenkontakt und verwirft die bisherige Geschwindigkeit, damit der Spieler nach dem Teleport nicht weiter absinkt.

## Einsatz außerhalb von Welten [#use-it-outside-a-world]

Das Beispiel sollte als Weltskript eingesetzt werden, da Weltskripte den Spieler jederzeit bewegen dürfen. Avatar- und Prop-Skripte können dieselbe Funktion aufrufen. Das Spiel führt die Bewegung aber nur aus, wenn die Welt das Fliegen erlaubt und die Einstellung des Spielers für Bewegungen ohne eigene Eingabe das betreffende Avatar- oder Prop-Skript zulässt (standardmäßig eigene Inhalte und Inhalte von Freunden). Andernfalls bleibt der Aufruf ohne Wirkung und ohne Fehlermeldung. Die [Zugriffsregeln](../api/player-api#who-can-call-what) beschreiben die Einzelheiten.

## Überprüfung im Spiel [#test-it]

Nach dem Erstellen des Welt-Builds ins Wasser springen und vollständig untertauchen. Der Spieler landet an der Zielposition. Die Lua-Konsole im Main Menu zeigt bei jedem Teleport einmal die Meldung mit „Teleporting“ an.
