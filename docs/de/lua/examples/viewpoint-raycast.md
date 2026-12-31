---
title: "Raycast von der Blickposition aus"
description: "Ein Avatar-Skript führt einen Raycast von der Blickposition des Avatarträgers gegen die Layer für Wasser und andere Spieler aus."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Dieses Avatar-Skript sendet einen Strahl in Blickrichtung des Avatarträgers aus und protokolliert, worauf er trifft. Das Beispiel zeigt, wie sich mit `CVR.CVRLayers` eine Layermaske erstellen lässt, welche Trefferinformationen `Physics.Raycast` zurückgibt und wie ein Skript seinen Ausführungskontext prüfen und sich bei unzulässigem Einsatz selbst entfernen kann.

Der Strahl trifft nur andere Spieler und den Layer für Wasser. Der Raycast wird nur ausgeführt, solange der Kernparameter `Toggle` des Avatarträgers auf `1` steht. Der Wert lässt sich im Quick Menu unter Emotes & Toggles mit der zweiten Schaltfläche `State 1` im Bereich Toggles setzen (bei manchen Avataren ist die Schaltfläche umbenannt, siehe [Toggle-Slots](/avatars/override-slots-and-layers#toggle-slots)). `Default` setzt den Wert zurück auf `0`. Im Desktop-Modus lässt sich der Wert auch über die Tastenbelegung für Toggles einstellen.

## Einrichtung [#setup]

1. Ein `CVR Lua ClientBehaviour` zu einem beliebigen GameObject innerhalb des Avatars hinzufügen und „Run only for Avatar's Wearer“ aktiviert lassen.
2. Ein CVR Lua Script mit dem folgenden Code erstellen und in Script Asset ziehen.
3. Den Avatar hochladen.

## Code [#code]

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## Funktionsweise [#how-it-works]

`Start` prüft `RunningInAvatar` und `IsWornByMe`. Ist einer der Werte falsch, ruft die Funktion `Script.Destroy` mit einer Begründung auf. Bei aktivierter Ausführungsbeschränkung läuft das Skript ohnehin nur für den Avatarträger. Die Prüfungen verhindern eine unerwünschte Ausführung, falls das Skript auf ein Prop kopiert oder die Beschränkung deaktiviert wird. `Script.Destroy` schreibt seine Meldung als Fehler in `Player.log` und entfernt das Skript, sodass es auch aus der Lua-Konsole verschwindet. Der Grund dafür lässt sich in `Player.log` nachlesen.

Layermasken sind Zahlen mit einem Bit pro Layer. `bit32.lshift(1, layer)` erzeugt die Maske für einen einzelnen Layer, `bit32.bor` kombiniert zwei Masken. Auf dem Layer `CVR.CVRLayers.PlayerNetwork` befinden sich die anderen Spieler.

`UnityEngine.Physics.Raycast` erwartet neben dem Ursprung und der Richtung die Reichweite, die Layermaske und die Angabe, ob Trigger getroffen werden sollen. Der Aufruf liefert zwei Werte zurück: `true` oder `false` sowie die Trefferinformationen mit `point`, `normal` und `distance`. Durch die Ausführung nur alle 200 Frames bleibt das Log übersichtlich. In einem produktiv eingesetzten Skript würde der Raycast bei Bedarf ausgeführt.

## Erwartete Ausgabe [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Zum Testen den Avatar anlegen, im Quick Menu auf der Seite Emotes & Toggles im Bereich Toggles die Schaltfläche `State 1` betätigen und auf einen anderen Spieler oder auf Wasser blicken. In der Lua-Konsole im Main Menu erscheinen die oben gezeigten Zeilen für das Skript. Auf den Clients anderer Spieler startet das Skript gar nicht, da es ausschließlich für den Avatarträger ausgeführt wird.
