---
title: "Verarbeitung von Spielereignissen"
description: "Ein Skript protokolliert Instanz-, Spieler- und Avatarereignisse und beschränkt die Ausgabe bei Avatar- und Prop-Kopien auf den zuständigen Client."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Spielereignisse lassen sich verarbeiten, indem jeweils eine globale Funktion mit dem Namen des Ereignisses definiert wird. Das Beispielskript protokolliert Instanz-, Spieler- und Avatarereignisse. Eine vollständige Liste der Ereignisse findet sich unter [Ereignisse](../api/events).

Das Skript lässt sich einer Welt, einem Prop oder einem Avatar hinzufügen. Bei aktivierter Ausführungsbeschränkung der Komponente (Standardeinstellung) läuft ein Avatar- oder Prop-Skript nur beim Avatarträger beziehungsweise bei dem Spieler, der das Prop gespawnt hat. Trotzdem beginnt jede Funktion mit einer `if`-Abfrage, durch die sie auf den Clients anderer Spieler vorzeitig endet. So wird jedes Ereignis weiterhin nur einmal ausgegeben, auch wenn die Ausführungsbeschränkung deaktiviert ist und jeder Client eine eigene Kopie des Skripts ausführt.

Zum Testen wird der Inhalt hochgeladen und im Spiel geladen. Anschließend kann ein Freund der Instanz beitreten, seinen Avatar wechseln und die Instanz verlassen. Auch ein eigener Avatarwechsel ist möglich. Für jedes Ereignis erscheint eine Zeile in der Lua-Konsole des Main Menu. Ein Weltskript startet vor dem Beitritt des lokalen Spielers zur Instanz. Es empfängt `OnPlayerJoined` deshalb auch für alle bereits anwesenden Spieler, jeweils einmal, sobald sie nach dem Beitritt geladen werden, und anschließend für jeden später beitretenden Spieler. Startet ein Avatar- oder Prop-Skript erst, wenn bereits Spieler geladen sind, etwa beim Spawnen eines Props, empfängt es nur Ereignisse für Spieler, die danach beitreten. Die übrigen Spieler lassen sich über `PlayerAPI.RemotePlayers` in `Start` abrufen.

Die Kommentare `--#region` und `--#endregion` sind optional. Einige Code-Editoren erkennen sie als Markierungen für ein- und ausklappbare Blöcke.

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
