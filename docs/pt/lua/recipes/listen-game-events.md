---
title: "Escuta de eventos do jogo"
description: "Script que registra eventos da instância, dos jogadores e dos avatares com uma verificação nas cópias executadas em avatares e props."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Para escutar um evento do jogo, defina uma função global com o nome do evento. O script abaixo registra os eventos da instância, dos jogadores e dos avatares. A página [Eventos](../api/events) traz a lista completa.

O script pode ser usado em um mundo, prop ou avatar. Com a opção de execução do componente ativada (a configuração padrão), um script em um avatar ou prop só é executado no cliente de quem usa o avatar ou colocou o prop na cena. Mesmo assim, cada função começa com uma verificação por meio de `if` que encerra a chamada imediatamente nos clientes dos demais jogadores. Dessa forma, o script continua imprimindo cada evento uma única vez, mesmo que a opção seja desativada e cada cliente execute a própria cópia.

Para testar, envie o conteúdo, carregue-o e peça a um amigo que entre na instância, troque de avatar e saia, ou troque de avatar no próprio cliente. Cada evento imprime uma linha no console Lua do menu principal. Um script de mundo começa antes de o jogador local entrar na instância, por isso recebe `OnPlayerJoined` uma vez para cada jogador que já está lá, à medida que aparecem após a entrada do jogador local, e depois para cada jogador que chegar. Um script de avatar ou prop que inicia com jogadores já carregados, como no caso de um prop recém-colocado na cena, só recebe eventos relativos a jogadores que entram após o início do script. Para consultar os demais, leia `PlayerAPI.RemotePlayers` em `Start`.

Os comentários `--#region` e `--#endregion` são opcionais. Alguns editores de código os reconhecem como delimitadores de blocos que podem ser recolhidos e expandidos.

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
