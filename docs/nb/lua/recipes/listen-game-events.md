---
title: "Lytting etter spillhendelser"
description: "Et skript som logger instans-, spiller- og avatarhendelser med en kontroll av avatar- og propkopier."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Definer en global funksjon med navnet til spillhendelsen du vil lytte etter. Dette skriptet logger instans-, spiller- og avatarhendelser. En fullstendig hendelsesoversikt finnes på siden om [Hendelser](../api/events).

Skriptet kan knyttes til en verden, en prop eller en avatar. Når komponentens innstilling for å kjøre skriptet bare for eieren er på (som standard), kjører et avatar- eller propskript bare for spilleren som bruker avataren eller satte ut proppen. Hver funksjon begynner likevel med en `if`-sjekk som avslutter funksjonen med én gang på andre spilleres klienter. Dermed skriver skriptet fortsatt ut hver hendelse én gang selv om du slår av innstillingen og alle klienter kjører sin egen kopi.

Test skriptet ved å laste opp og laste inn innholdet. Få en venn til å bli med i instansen, bytte avatar og forlate instansen, eller bytt avatar selv. Hver hendelse skriver en linje i Lua-konsollen i hovedmenyen. Et verdensskript starter før du blir med i instansen, og mottar derfor `OnPlayerJoined` for hver spiller som allerede er der, med ett kall per spiller etter hvert som de dukker opp etter at du ble med, og deretter for alle som kommer senere. Et avatar- eller propskript som starter etter at spillere allerede er lastet inn, for eksempel på en prop du setter ut, mottar bare hendelsen for spillere som blir med etterpå. Les derfor `PlayerAPI.RemotePlayers` i `Start` for å finne de øvrige spillerne.

Kommentarene `--#region` og `--#endregion` er valgfrie. Enkelte kodeeditorer gjenkjenner dem som avgrensninger av blokker som kan foldes sammen og utvides.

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
