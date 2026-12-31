---
title: "Escucha de eventos del juego"
description: "Un script que registra eventos de instancias, jugadores y avatares, con una comprobación para las copias de avatares y props."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Para escuchar un evento del juego se define una función global con el nombre correspondiente. Este script registra los eventos de instancias, jugadores y avatares. La lista completa está en la página [Eventos](../api/events).

El script se puede añadir a un mundo, un prop o un avatar. Con la casilla de ejecución del componente marcada (el valor predeterminado), un script de avatar o prop solo se ejecuta en el cliente de quien lleva el avatar o de quien generó el prop. Aun así, cada función comienza con una comprobación mediante `if` que interrumpe la ejecución de inmediato en los clientes de los demás jugadores. De este modo, el script sigue escribiendo cada evento una sola vez aunque se desmarque la casilla y cada cliente ejecute su propia copia.

Para probarlo, se sube el contenido, se carga en el juego y se comprueban los eventos cuando un amigo entra, cambia de avatar y sale, o cuando el jugador local cambia de avatar. Cada evento escribe una línea en la consola de Lua del menú principal. Un script de mundo se inicia antes de que el jugador local entre en la instancia, por lo que recibe `OnPlayerJoined` una vez por cada jugador que ya se encontraba allí, a medida que aparecen tras la entrada del jugador local, y después por cada jugador que llega. Un script de avatar o prop que se inicia cuando ya hay otros jugadores cargados, por ejemplo al generar un prop, solo recibe los eventos de los jugadores que entran a partir de ese momento. Para conocer a los demás, se consulta `PlayerAPI.RemotePlayers` en `Start`.

Los comentarios `--#region` y `--#endregion` son opcionales. Algunos editores de código los reconocen como delimitadores de bloques que se pueden plegar y desplegar.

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
