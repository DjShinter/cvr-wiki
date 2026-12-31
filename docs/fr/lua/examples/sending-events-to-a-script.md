---
title: "Envoi d’événements personnalisés à un script"
description: "Appel d’une fonction globale d’un autre script Lua avec CallGlobalFunction et utilisation de sa valeur de retour."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Un script peut appeler une fonction d’un autre script en liant le composant `CVR Lua ClientBehaviour` du destinataire dans Bound Objects, puis en appelant `CallGlobalFunction("Name", ...)` sur cette référence. Ce mécanisme permet de répartir la logique d’un contenu complexe entre plusieurs scripts, par exemple pour que plusieurs boutons communiquent avec un même contrôleur. Il suffit que le script destinataire définisse une fonction globale du nom indiqué au niveau supérieur du script, comme `RECEIVE_Touch` ci-dessous. Le jeu recense les fonctions globales une seule fois, juste après la première exécution du script. Une fonction créée ultérieurement (par exemple dans `Start`) ne sera donc jamais appelée par ce mécanisme et l’émetteur recevra `nil`.

Dans cet exemple, une zone de déclenchement signale à un script de comptage chaque collider qui y entre. Le compteur renvoie leur nombre cumulé. Les deux scripts doivent appartenir au même contenu (avatar, prop ou monde). Un monde constitue le contexte le plus simple pour cet essai.

## Configuration [#setup]

1. Créez un GameObject nommé `Counter`, ajoutez un composant `CVR Lua ClientBehaviour` et affectez-lui le script destinataire ci-dessous.
2. Créez un GameObject nommé `Zone` avec un composant `BoxCollider` dont l’option Is Trigger est activée, ajoutez un composant `CVR Lua ClientBehaviour` et affectez-lui le script émetteur ci-dessous.
3. Dans le champ Bound Objects du composant de `Zone`, ajoutez une entrée nommée `OtherScript`, glissez-y `Counter` et utilisez le bouton C pour sélectionner son composant `CVRLuaClientBehaviour`.

## Script destinataire [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Script émetteur [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## Fonctionnement [#how-it-works]

`CallGlobalFunction` exécute immédiatement la fonction du destinataire et renvoie son résultat. `total` contient donc la valeur de son compteur. Seules les fonctions globales peuvent être appelées de cette manière. Comme `touches` est déclarée avec `local`, l’émetteur ne peut ni la lire ni la modifier, ce qui permet de garder l’état du script privé.

Si l’appel ne peut pas aboutir, il échoue sans signaler d’erreur. Il renvoie `nil` si la fonction n’existe pas chez le destinataire ou si celui-ci est arrêté. Si la fonction appelée lève une erreur, le script destinataire s’arrête et le script émetteur reçoit `nil`, puis poursuit son exécution. Le temps d’exécution du destinataire compte aussi dans la limite d’une seconde imposée à l’émetteur. Si le destinataire dépasse une seconde, il s’arrête en premier, puis l’émetteur s’arrête dès qu’il exécute sa ligne suivante. Les fonctions d’événement telles que `Update` ou `OnTriggerEnter` ne peuvent pas être appelées de cette façon. Si le destinataire définit une telle fonction, l’appel arrête son script et inscrit par exemple `Update is a Game Event function, and can't be manually called!` dans le journal. Si la fonction est absente, l’appel renvoie simplement `nil`.

Les deux scripts s’exécutent sur le même client, sans aucune transmission aux autres joueurs. La page sur le [composant de script Lua](../api/lua-behaviour) répertorie les autres membres accessibles par référence au composant.

## Essai en jeu [#test-it]

Entrez dans la zone. La console Lua du menu principal affiche le message du compteur sous le nom du script destinataire et le total sous le nom du script émetteur. Les deux valeurs augmentent à chaque entrée d’un collider dans la zone.
