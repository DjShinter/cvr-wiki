---
title: "Aufwärtsschub per Daumen-hoch-Geste"
description: "Ein Weltskript beschleunigt den lokalen Spieler nach oben, wenn beide Hände die Daumen-hoch-Geste zeigen."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Dieses Weltskript beschleunigt den lokalen Spieler nach oben, sobald er mit beiden Händen die Daumen-hoch-Geste ausführt. Das Beispiel zeigt, wie sich Handgesten über `Player.Core` abfragen lassen, wie eine Aktion pro Geste nur einmal ausgelöst wird und wie sich der Spieler mit `LaunchCharacter` bewegen lässt.

## Einrichtung [#setup]

1. Ein `CVR Lua ClientBehaviour` zu einem beliebigen GameObject in der Welt hinzufügen.
2. Ein CVR Lua Script mit dem folgenden Code erstellen und in Script Asset ziehen.

## Code [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## Funktionsweise [#how-it-works]

`Player.Core` enthält die Werte der Kernparameter des Animators. `GestureLeftIdx` und `GestureRightIdx` geben die Gestenwerte der beiden Hände gerundet auf ganze Zahlen an. Der Wert `2` entspricht der Daumen-hoch-Geste. Die übrigen Werte stehen unter [Gestenwerte](../api/player-api#gesture-values). Das Skript merkt sich in `wasThumbsUp` den Zustand des vorherigen Frames, damit auch bei anhaltender Geste nur ein Sprung ausgelöst wird.

`LaunchCharacter(velocity, overrideVerticalVelocity)` addiert die übergebene Geschwindigkeit zur Bewegung des Spielers. Mit `true` als zweitem Argument wird die aktuelle vertikale Geschwindigkeit durch den neuen Wert ersetzt, sodass die Sprunghöhe beim Stehen und beim Fallen gleich ausfällt. Ein auf dem Boden stehender Spieler wird am Boden gehalten. `PauseGroundConstraint()` hebt diese Bindung unmittelbar vor dem Sprung für 0,1 Sekunden auf. Jeder Spieler führt eine eigene Kopie des Weltskripts aus und löst nur seinen eigenen Sprung aus.

## Einsatz außerhalb von Welten [#use-it-outside-a-world]

Als Weltskript funktioniert das Beispiel ohne weitere Voraussetzungen. Auf einem Avatar oder Prop wirken `LaunchCharacter`, `PauseGroundConstraint` und `AddForce` nur, wenn die Welt das Fliegen erlaubt und die Einstellung des Spielers für Bewegungen ohne eigene Eingabe den betreffenden Inhalt zulässt. Andernfalls bleiben die Aufrufe ohne Wirkung. Die [Zugriffsregeln](../api/player-api#who-can-call-what) beschreiben die Einzelheiten.

## Überprüfung im Spiel [#test-it]

Nach dem Erstellen des Welt-Builds die Welt im VR-Modus betreten und mit beiden Händen die Daumen-hoch-Geste ausführen. Der Spieler wird einmal nach oben beschleunigt. Nach dem Senken der Hände lässt sich der Sprung durch erneutes Ausführen der Geste wiederholen. Die Lua-Konsole im Main Menu zeigt bei jedem Sprung die Meldung an.
