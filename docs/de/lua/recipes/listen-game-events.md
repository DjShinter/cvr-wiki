---
title: "Verarbeitung von Spielereignissen"
description: "Ein Lua-Skript protokolliert Instanz-, Spieler- und Avatarereignisse und prüft bei Avatar- und Prop-Kopien, auf welchem Client es läuft."
tags: [lua, recipes]
sourceHash: "db39363a1477"
---

Damit ein Skript auf ein Spielereignis reagieren kann, wird eine globale Funktion mit dem Namen des Ereignisses definiert. Das Beispiel protokolliert Instanz-, Spieler- und Avatarereignisse. Die vollständige Liste ist unter [Ereignisse](../api/events) zu finden.

Das Skript lässt sich einer Welt, einem Prop oder einem Avatar hinzufügen. Weil Avatar- und Prop-Skripte auf jedem Client laufen, der sie lädt, beginnt jede Funktion mit einer `if`-Abfrage. Die Funktion endet vorzeitig, wenn der lokale Spieler den zugehörigen Avatar nicht trägt oder das zugehörige Prop nicht selbst gespawnt hat.

Manche Code-Editoren erkennen die optionalen Kommentare `--#region` und `--#endregion` als Markierungen für Blöcke, die sich ein- und ausklappen lassen.

```lua

function Start()
    print("Starting the Listening to Events example script")
end

--#region Instances Events

function OnInstanceConnected()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Connected to an instance.")
end

function OnInstanceDisconnected()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Disconnected to an instance.")
end

function OnInstanceConnectionLost()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Lost Connection to an instance.")
end

function OnInstanceConnectionRecovered()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Recovered Connection to an instance.")
end

--#endregion

--#region Player Events

function OnPlayerJoined(remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("A remote player has joined instance: " .. remotePlayer.Username)
end

function OnPlayerLeft(remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("A remote player has left the Instance: " .. remotePlayer.Username)
end

--#endregion

--#region Avatar Events

function OnLocalPlayerAvatarLoaded(avatar, localPlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The local player " .. localPlayer.Username .. " has Loaded INTO the avatar with the ID: " .. avatar.AvatarID)
end

function OnLocalPlayerAvatarClear(avatar, localPlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The local player " .. localPlayer.Username .. " has Cleared OUT of the avatar with the ID: " .. avatar.AvatarID)
end

function OnRemotePlayerAvatarLoaded(avatar, remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The remote player " .. remotePlayer.Username .. " has Loaded INTO the avatar with the ID: " .. avatar.AvatarID)
end

function OnRemotePlayerAvatarClear(avatar, remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The remote player " .. remotePlayer.Username .. " has Cleared OUT of the avatar with the ID: " .. avatar.AvatarID)
end

--#endregion

```
