---
title: "Nasłuchiwanie zdarzeń"
description: "Skrypt zapisuje w logu zdarzenia instancji, graczy i avatarów, a w przypadku avatarów i propów robi to tylko na kliencie gracza, który korzysta z avatara albo przywołał prop."
tags: [lua, recipes]
sourceHash: "db39363a1477"
---

Aby nasłuchiwać zdarzenia gry, zdefiniuj funkcję globalną o nazwie odpowiadającej temu zdarzeniu. Przykładowy skrypt zapisuje w logu zdarzenia dotyczące instancji, graczy i avatarów, a pełny wykaz zawiera strona [Zdarzenia](../api/events).

Skrypt może działać w świecie, propie lub avatarze. Ponieważ skrypty avatarów i propów uruchamiają się na każdym kliencie, który je wczyta, funkcje obsługi zdarzeń zaczynają się od warunku `if`. Funkcja kończy działanie od razu, gdy skrypt działa w avatarze, z którego lokalny gracz nie korzysta, albo w propie, którego lokalny gracz nie przywołał.

Niektóre edytory kodu rozpoznają opcjonalne komentarze `--#region` i `--#endregion` jako granice bloków, które można zwijać i rozwijać.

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
