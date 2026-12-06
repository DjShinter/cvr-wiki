---
title: "Pelitapahtumien kuuntelu"
description: "Skripti kirjaa instanssin, pelaajien ja avatarien tapahtumat lokiin. Avatarissa tapahtumat kirjataan vain avatarin käyttäjän peliasiakkaalla, propissa sen maailmaan tuoneen pelaajan peliasiakkaalla."
tags: [lua, recipes]
sourceHash: "db39363a1477"
---

Määritä pelitapahtumalle samanniminen globaali funktio, jotta skripti voi kuunnella tapahtumaa. Esimerkkiskripti kirjaa instanssin, pelaajien ja avatarien tapahtumat lokiin. Kaikki tapahtumat on lueteltu sivulla [Tapahtumat](../api/events).

Skriptin voi liittää maailmaan, propiin tai avatariin. Avatarin ja propin skriptin suorittaa jokainen sisällön lataava peliasiakas, joten kunkin tapahtumafunktion alussa on `if`-ehto, joka rajaa tapahtumien käsittelyä. Avatarissa funktiosta palataan heti, jos paikallinen pelaaja ei käytä avataria, ja propissa, jos paikallinen pelaaja ei tuonut propia maailmaan.

Kommentit `--#region` ja `--#endregion` voi jättää pois. Jotkin koodieditorit tunnistavat niiden rajaaman koodilohkon, jolloin lohkon voi supistaa ja laajentaa editorissa.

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