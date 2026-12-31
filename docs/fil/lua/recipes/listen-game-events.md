---
title: "Pagtanggap ng mga event sa laro"
description: "Script na nagtatala ng mga event ng instance, manlalaro at avatar, na may guard para sa mga kopya sa avatar at prop."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Upang makatanggap ng event sa laro, magdeklara ng global na function na kapangalan nito. Nagtatala ang script na ito ng mga event ng instance, manlalaro at avatar. Makikita sa [Mga Event](../api/events) ang buong listahan ng mga event.

Puwedeng ilagay ang script sa world, prop o avatar. Kapag naka-on ang toggle ng component para sa pagpapatakbo ng script (ang default), ang gumagamit lamang ng avatar o nag-spawn ng prop ang nagpapatakbo ng script. Gayunman, nagsisimula pa rin ang bawat function sa isang guard na `if` na maagang nagtatapos ng tawag sa client ng ibang manlalaro. Kaya tig-isang beses pa ring napi-print ang bawat event kahit i-off ang toggle at magpatakbo ng sariling kopya ang bawat client.

Para subukan ito, i-upload at i-load ang content, pagkatapos ay hilingin sa isang kaibigan na sumali, magpalit ng avatar at umalis, o palitan ang avatar ng lokal na manlalaro. Nagpi-print ang bawat event ng isang linya sa Lua console sa Main Menu. Nagsisimula ang script ng world bago sumali ang lokal na manlalaro sa instance, kaya nakakatanggap ito ng `OnPlayerJoined` para sa bawat manlalarong naroon na, tig-isang tawag habang lumilitaw sila pagkatapos sumali ang lokal na manlalaro, at pagkatapos ay para sa lahat ng darating pa. Ang script ng avatar o prop na nagsisimula habang may mga na-load nang manlalaro, gaya ng bagong ini-spawn na prop, ay nakakatanggap lamang ng event para sa mga manlalarong sumali matapos itong magsimula. Kaya para sa iba pang manlalaro, basahin ang `PlayerAPI.RemotePlayers` sa `Start`.

Opsyonal ang mga comment na `--#region` at `--#endregion`. Kinikilala ng ilang code editor ang mga ito bilang hangganan ng mga block na maaaring itiklop at muling buksan.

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
