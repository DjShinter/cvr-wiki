---
title: "Afhandeling van spelgebeurtenissen"
description: "Een script dat gebeurtenissen rond instanties, spelers en avatars naar het logbestand schrijft en bij avatars en props controleert of de lokale speler de eigenaar is."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Definieer voor elke spelgebeurtenis waarop het script moet reageren een globale functie met de naam van die gebeurtenis. Dit voorbeeld schrijft gebeurtenissen rond instanties, spelers en avatars naar het logbestand. De pagina [Gebeurtenissen](../api/events) bevat de volledige lijst.

Het script is bruikbaar in een wereld, op een prop of op een avatar. Zolang de uitvoeringsschakelaar van de component aanstaat (de standaardinstelling), draait een avatar- of propscript alleen voor de speler die de avatar draagt of de prop heeft gespawnd. Elke afhandelingsfunctie begint ook met een `if`-controle die de functie op andere clients direct beëindigt. Daardoor drukt het script elke gebeurtenis nog steeds één keer af wanneer de schakelaar uitstaat en elke client een eigen kopie van het script uitvoert.

Upload de content om het script te testen en laad die in het spel. Laat een vriend aansluiten, van avatar wisselen en vertrekken, of wissel zelf van avatar. Elke gebeurtenis levert een regel op in de Lua-console in het hoofdmenu. Een wereldscript begint te draaien voordat de lokale speler zich bij de instantie aansluit. Het ontvangt daarom voor elke speler die al aanwezig is één aanroep van `OnPlayerJoined` zodra die na het aansluiten verschijnt, en daarna ook een aanroep voor elke speler die later aansluit. Begint een avatar- of propscript pas te draaien nadat spelers al zijn geladen, bijvoorbeeld bij het spawnen van een prop, dan ontvangt het alleen gebeurtenissen voor spelers die daarna aansluiten. Lees daarom voor de andere spelers `PlayerAPI.RemotePlayers` uit in `Start`.

De commentaarregels `--#region` en `--#endregion` zijn optioneel. Sommige code-editors herkennen ze als de grenzen van een codeblok dat kan worden in- en uitgeklapt.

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
