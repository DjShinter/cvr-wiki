---
title: "Lytning efter spilhændelser"
description: "Et script, der skriver spilhændelser for instanser, spillere og avatarer til loggen, med en kontrol for scriptkopier på avatarer og props."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Definér en global funktion med samme navn som den spilhændelse, scriptet skal lytte efter. Scriptet skriver instans-, spiller- og avatarhændelser til loggen. Den fulde liste over hændelser findes under [Hændelser](../api/events).

Scriptet kan knyttes til en verden, en prop eller en avatar. Når komponentens indstilling for kun at køre scriptet hos ejeren er slået til (standard), kører et avatar- eller propscript kun hos spilleren, der bruger avataren eller har spawnet proppen. Hver funktion begynder alligevel med en `if`-betingelse, som afslutter funktionen med det samme på alle andre spilleres klienter. Scriptet skriver derfor stadig hver hændelse én gang, også hvis indstillingen slås fra, og hver klient kører sin egen kopi.

Upload indholdet, og indlæs det for at afprøve scriptet. Få en ven til at komme ind i instansen, skifte avatar og forlade instansen, eller skift selv avatar. Hver hændelse skriver en linje i Lua-konsollen i hovedmenuen. Et verdensscript starter, inden du kommer ind i instansen, så det modtager `OnPlayerJoined` én gang for hver spiller, der allerede er der, efterhånden som spillerne vises efter din ankomst, og derefter for alle spillere, der kommer senere. Et avatar- eller propscript, som starter, mens andre spillere allerede er indlæst, f.eks. på en prop, du spawner, modtager kun hændelsen for spillere, der kommer ind i instansen senere. Læs derfor `PlayerAPI.RemotePlayers` i `Start` for at finde de øvrige spillere.

Kommentarerne `--#region` og `--#endregion` er valgfrie. Nogle kodeeditorer genkender dem som afgrænsninger af kodeblokke, der kan foldes sammen og ud.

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
