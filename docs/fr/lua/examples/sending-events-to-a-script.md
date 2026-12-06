---
title: "Envoi d’événements personnalisés à un script"
description: "Appel d’une fonction globale d’un autre script Lua au moyen de CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Un script peut appeler une fonction d’un autre script si le composant `CVRLuaClientBehaviour` du destinataire figure dans `BoundObjects`. L’appel à `CallGlobalFunction("Name", ...)` passe alors par cette référence. Il suffit que le script destinataire définisse une fonction globale portant le nom indiqué.

## Script émetteur [#sending-script]

Ajoutez le composant du script destinataire au champ Bound Objects du script émetteur sous le nom `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Script destinataire [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Portée des appels [#notes]

Comme le mécanisme donne accès aux seules fonctions globales, déclarez avec `local` celles qui doivent rester internes au script. Les noms de fonctions d’événement tels que `Update` et `OnTriggerEnter` sont refusés.

Comme les deux scripts s’exécutent sur le même client, l’appel ne transmet rien aux autres joueurs. La page sur le [composant de script Lua](../api/lua-behaviour) répertorie les autres membres accessibles par référence au composant.
