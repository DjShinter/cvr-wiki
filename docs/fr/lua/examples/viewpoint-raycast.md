---
title: "Lancer de rayon depuis le point de vue du joueur"
description: "Un script d’avatar qui lance un rayon depuis le point de vue du joueur qui le porte pour détecter les colliders des calques de l’eau et des joueurs distants."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Ce script d’avatar lance un rayon dans la direction du regard du joueur qui porte l’avatar et affiche les informations sur ce que le rayon touche. Il montre comment construire un masque de calques à partir de `CVR.CVRLayers`, comment `Physics.Raycast` renvoie les informations d’impact et comment un script peut vérifier son contexte d’exécution et se supprimer si celui-ci ne convient pas.

Le rayon ne touche que les joueurs distants et le calque de l’eau. Il n’est lancé que lorsque le paramètre de base `Toggle` vaut `1`. Pour régler ce paramètre, ouvrez le menu rapide (Quick Menu), accédez à Emotes & Toggles et appuyez sur le deuxième bouton de la rubrique Toggles, `State 1` (ce bouton peut avoir un autre nom selon l’avatar, voir [Emplacements de bascule](/avatars/override-slots-and-layers#toggle-slots)). Le bouton `Default` rétablit la valeur `0`. En mode bureau, les raccourcis clavier des bascules permettent également de modifier ce paramètre.

## Configuration [#setup]

1. Ajoutez un composant `CVR Lua ClientBehaviour` à un GameObject quelconque de l’avatar en laissant activée l’option « Run only for Avatar's Wearer ».
2. Créez un CVR Lua Script contenant le code ci-dessous, puis glissez-le dans le champ Script Asset.
3. Envoyez l’avatar.

## Code [#code]

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## Fonctionnement [#how-it-works]

`Start` vérifie `RunningInAvatar` et `IsWornByMe` et appelle `Script.Destroy` avec le motif de l’arrêt si l’une des deux valeurs est fausse. Lorsque l’option d’exécution est activée, seul le joueur qui porte l’avatar exécute le script. Ces vérifications restent utiles si le script est copié sur un prop ou si l’option est désactivée. `Script.Destroy` inscrit son message dans `Player.log` sous forme d’erreur et retire le script, qui disparaît aussi de la console Lua. Consultez `Player.log` pour connaître le motif de sa disparition.

Les masques de calques sont des nombres dont chaque bit représente un calque. `bit32.lshift(1, layer)` construit le masque d’un calque et `bit32.bor` combine deux masques. `CVR.CVRLayers.PlayerNetwork` désigne le calque des joueurs distants.

À partir d’un point de départ et d’une direction, `UnityEngine.Physics.Raycast` reçoit la distance, le masque de calques et une option indiquant si le rayon doit toucher les colliders de déclenchement. La méthode renvoie deux valeurs, `true` ou `false`, puis les informations d’impact avec `point`, `normal` et `distance`. Limiter les lancers à un toutes les 200 images permet de garder le journal lisible. Dans un script conçu pour un usage réel, le lancer de rayon aurait lieu au moment où son résultat est nécessaire.

## Messages attendus [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Pour tester le script, portez l’avatar, appuyez sur `State 1` dans la rubrique Toggles de la page Emotes & Toggles du menu rapide, puis regardez un autre joueur ou de l’eau. La console Lua du menu principal affiche les lignes ci-dessus pour ce script. Sur les clients des autres joueurs, le script ne démarre jamais, car il ne s’exécute que pour le joueur qui porte l’avatar.
