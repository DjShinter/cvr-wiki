---
title: "Écoute des événements de jeu"
description: "Un script qui consigne les événements d’instance, de joueur et d’avatar, avec une condition pour écarter les copies distantes des avatars et des props."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Pour écouter un événement de jeu, définissez une fonction globale qui porte son nom. Ce script consigne les événements liés aux instances, aux joueurs et aux avatars. La page [Événements](../api/events) répertorie tous les événements.

Le script peut être associé à un monde, à un prop ou à un avatar. Lorsque l’option d’exécution du composant est activée, comme c’est le cas par défaut, un script d’avatar ou de prop s’exécute uniquement pour le joueur qui porte l’avatar ou qui a fait apparaître le prop. Chaque fonction commence tout de même par une condition `if` qui met fin à l’appel sur les clients des autres joueurs. Le script continue donc de consigner chaque événement une seule fois même si l’option est désactivée et que chaque client exécute sa propre copie.

Pour tester le script, envoyez le contenu, chargez-le et demandez à un ami de rejoindre l’instance, de changer d’avatar puis de partir, ou changez vous-même d’avatar. Chaque événement produit une ligne dans la console Lua du menu principal. Un script de monde démarre avant l’arrivée du joueur local dans l’instance. Il reçoit donc `OnPlayerJoined` pour chaque joueur déjà présent, à raison d’un appel par joueur au fur et à mesure de leur apparition après l’arrivée du joueur local, puis pour tous les nouveaux arrivants. Un script d’avatar ou de prop qui démarre alors que des joueurs sont déjà chargés, par exemple celui d’un prop qui vient d’apparaître, ne reçoit que les événements d’arrivée ultérieurs. Pour les joueurs déjà présents, consultez `PlayerAPI.RemotePlayers` dans `Start`.

Les commentaires `--#region` et `--#endregion` sont facultatifs. Certains éditeurs de code les interprètent comme les limites d’un bloc qu’il est possible de replier ou de déplier.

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
