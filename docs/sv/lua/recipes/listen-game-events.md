---
title: "Loggning av spelhändelser"
description: "Ett skript som loggar instans-, spelar- och avatarhändelser med en kontroll för skriptkopior på avatarer och props."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Ett skript lyssnar efter en spelhändelse genom att definiera en global funktion med samma namn som händelsen. Skriptet här loggar händelser för instanser, spelare och avatarer. Den fullständiga listan över händelser finns på sidan [Händelser](../api/events).

Skriptet kan användas i en värld eller på en prop eller avatar. När komponentens kryssruta för skriptkörning är markerad (standardinställningen) körs avatar- eller propskriptet bara för spelaren som bär avataren eller har spawnat propen. Varje händelsefunktion börjar ändå med en `if`-kontroll som avslutar anropet direkt på alla andra spelares klienter. Varje händelse skrivs därmed ut bara en gång även om kryssrutan avmarkeras och varje klient kör en egen kopia av skriptet.

Ladda upp innehållet och läs in det för att testa skriptet. Låt en vän ansluta, byta avatar och lämna instansen, eller byt den lokala spelarens avatar. Varje händelse ger en rad i Lua-konsolen i huvudmenyn. Ett världsskript startar innan den lokala spelaren ansluter till instansen och får därför `OnPlayerJoined` för alla spelare som redan finns där, med ett anrop per spelare allteftersom de dyker upp efter anslutningen, samt för alla som ansluter senare. Ett avatar- eller propskript som startar när spelare redan har lästs in, exempelvis när en prop spawnas, får bara händelser för spelare som ansluter efter skriptstart. Läs därför av `PlayerAPI.RemotePlayers` i `Start` för att hitta de övriga spelarna.

Kommentarerna `--#region` och `--#endregion` är valfria. Vissa kodredigerare känner igen dem som gränser för kodavsnitt som kan fällas ihop och fällas ut.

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
