---
title: "Propulsion du joueur avec les deux pouces levés"
description: "Un script de monde qui propulse le joueur local vers le haut lorsqu’il fait le geste du pouce levé des deux mains."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Ce script de monde propulse le joueur local dans les airs lorsqu’il lève les deux pouces. Il illustre la lecture des gestes dans `Player.Core`, le déclenchement d’une action une seule fois par geste et le déplacement du joueur avec `LaunchCharacter`.

## Configuration [#setup]

1. Ajoutez un composant `CVR Lua ClientBehaviour` à un GameObject quelconque du monde.
2. Créez un CVR Lua Script contenant le code ci-dessous, puis glissez-le dans le champ Script Asset.

## Code [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## Fonctionnement [#how-it-works]

`Player.Core` contient les valeurs des paramètres de base de l’Animator du joueur. `GestureLeftIdx` et `GestureRightIdx` indiquent les gestes de chaque main sous forme de valeurs arrondies à des nombres entiers. La valeur `2` correspond au pouce levé. Les autres valeurs figurent dans la section [Valeurs des gestes](../api/player-api#gesture-values). Le script mémorise dans `wasThumbsUp` l’état du geste à l’image précédente, de sorte que le maintien du geste ne déclenche la propulsion qu’une fois.

`LaunchCharacter(velocity, overrideVerticalVelocity)` ajoute une vitesse au déplacement du joueur. Avec `true` comme second argument, cette fonction remplace la vitesse verticale actuelle, ce qui permet de sauter à la même hauteur que le joueur soit debout ou en pleine chute. Le jeu maintient au sol un joueur qui s’y tient. `PauseGroundConstraint()` suspend ce maintien pendant 0,1 seconde juste avant la propulsion. Chaque joueur exécute sa propre copie du script de monde et ne propulse que lui-même.

## Utilisation hors d’un monde [#use-it-outside-a-world]

La propulsion fonctionne toujours dans un script de monde. Sur un avatar ou un prop, `LaunchCharacter`, `PauseGroundConstraint` et `AddForce` ne prennent effet que si le monde autorise le vol et si les paramètres personnels de déplacement sans commande du joueur autorisent ce contenu. Dans les autres cas, ces appels restent sans effet. La section [Règles d’accès aux fonctions](../api/player-api#who-can-call-what) précise les conditions.

## Essai en jeu [#test-it]

Compilez le monde, rejoignez-le en VR et faites le geste du pouce levé des deux mains. Le joueur est propulsé une fois vers le haut. Relâchez le geste, puis répétez-le pour déclencher un nouveau saut. La console Lua du menu principal affiche le message à chaque propulsion.
