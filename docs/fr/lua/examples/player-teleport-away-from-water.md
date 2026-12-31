---
title: "Téléportation hors de l’eau"
description: "Un script de monde qui téléporte le joueur local à une position fixe dès qu’il est entièrement immergé."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Ce script de monde téléporte le joueur local à un emplacement fixe dès qu’il est entièrement sous l’eau, par exemple pour le ramener sur la rive lorsqu’il plonge en eau profonde. Il illustre la lecture de l’état du joueur local à chaque image et son déplacement avec `TeleportPlayerTo`.

## Configuration [#setup]

1. Le monde doit contenir de l’eau dans laquelle le joueur peut nager, créée à l’aide d’un composant [Fluid Volume](/cck/components/fluid-volume) du CCK. Sans ce composant, le joueur n’est jamais immergé.
2. Ajoutez un composant `CVR Lua ClientBehaviour` à un GameObject quelconque du monde, par exemple un objet vide nommé `Scripts`.
3. Créez un CVR Lua Script contenant le code ci-dessous, puis glissez-le dans le champ Script Asset. Remplacez `(0, 10, 0)` par une position sûre dans le monde.

## Code [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## Fonctionnement [#how-it-works]

`ImmersionDepth` varie de `0` (hors de l’eau) à `1` (immersion totale) et n’est disponible que pour le joueur local. Chaque joueur exécute sa propre copie du script de monde, qui ne peut déplacer que ce joueur. La téléportation est donc effectuée par le client de chaque joueur.

Dans cet exemple, `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` déplace instantanément le joueur (sans interpolation), actualise son état de contact avec le sol au nouvel emplacement et annule sa vitesse, de sorte qu’il cesse de s’enfoncer après la téléportation.

## Utilisation hors d’un monde [#use-it-outside-a-world]

Conservez cet exemple sous forme de script de monde. Un script de monde peut toujours déplacer le joueur. Un script d’avatar ou de prop peut appeler la même fonction, mais le jeu ne déplace le joueur que si le monde autorise le vol et si les paramètres personnels de déplacement sans commande du joueur autorisent cet avatar ou ce prop (par défaut, les contenus du joueur et de ses amis). Sinon, l’appel reste sans effet et ne signale aucune erreur. La section [Règles d’accès aux fonctions](../api/player-api#who-can-call-what) précise les conditions.

## Essai en jeu [#test-it]

Compilez le monde, sautez dans l’eau et nagez vers le fond jusqu’à être entièrement immergé. Le joueur atterrit à la position cible et la console Lua du menu principal affiche le message « Teleporting » une fois par téléportation.
