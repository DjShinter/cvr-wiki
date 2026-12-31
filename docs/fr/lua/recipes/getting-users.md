---
title: "Recherche de joueurs dans une instance"
description: "Accès au nombre de joueurs, à tous les joueurs, aux joueurs distants, au joueur local ou au joueur le plus proche avec PlayerAPI."
tags: [lua, recipes, players]
sourceHash: "b7816a666406"
---

La variable globale `PlayerAPI` regroupe les fonctions et propriétés nécessaires pour trouver les joueurs. Les extraits suivants présentent les cas les plus courants. La liste complète des membres figure sur la page [PlayerAPI](../api/player-api).

## Nombre de joueurs [#player-count]

```lua
-- Includes the local player
local count = PlayerAPI.PlayerCount
-- Same value:
local count2 = #PlayerAPI.AllPlayers
```

## Liste complète des joueurs [#all-players]

```lua
-- Everyone in the instance, including you
for _, player in ipairs(PlayerAPI.AllPlayers) do
    print(player.Username .. " (" .. player.UserID .. ")")
end
```

## Joueurs distants [#remote-players]

```lua
-- Everyone except you
local others = PlayerAPI.RemotePlayers
```

## Joueur local [#local-player]

```lua
local me = PlayerAPI.LocalPlayer
```

## Joueur le plus proche [#closest-player]

```lua
-- Can return the local player if they are closest. If nobody is within about 3 km
-- you get an empty player rather than nil, so test it with IsValid(closest)
local closest = PlayerAPI.GetClosestPlayer(transform.position)
```

## Suivi des joueurs dans le temps [#keeping-players-for-later]

Les listes évoluent au gré des arrivées et des départs. Pour garder la trace d’un joueur, conservez son `UserID`, car son nom d’utilisateur peut changer, puis retrouvez-le avec `PlayerAPI.FindPlayerByUserId`. Comme les autres méthodes de recherche, celle-ci renvoie un objet joueur vide plutôt que `nil` si aucun joueur ne correspond. Une référence conservée à un joueur qui a quitté l’instance est considérée comme égale à `nil` lors d’une comparaison. Vérifiez donc le résultat avec `IsValid` plutôt qu’avec `~= nil`.

```lua
-- The UserID you saved earlier, for example from player.UserID
local targetId = "the-user-id-you-saved"
local target = nil

function Start()
    target = PlayerAPI.FindPlayerByUserId(targetId)
end

function Update()
    if not IsValid(target) then return end -- not found, or they left
    -- use target here
end
```

Lorsqu’un joueur quitte l’instance et revient, il est représenté par un nouvel objet joueur. Recherchez-le de nouveau à son arrivée. La page [Écoute des événements de jeu](./listen-game-events) présente les événements d’arrivée et de départ.
