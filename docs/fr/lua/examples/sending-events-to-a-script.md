---
title: "Envoyer des événements personnalisés à un script"
description: "Appelez une fonction globale d’un autre script Lua avec CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

Pour appeler une fonction d’un autre script, liez le composant `CVRLuaClientBehaviour` de ce script dans `BoundObjects`, puis appelez `CallGlobalFunction("Name", ...)` sur le composant. Il suffit que le script destinataire définisse une fonction globale du même nom.

## Script émetteur

Dans le champ Bound Objects du script émetteur, liez le composant du script destinataire sous le nom `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## Script destinataire

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## Remarques

Seules les fonctions globales sont accessibles de cette façon. Déclarez avec `local` les fonctions que vous voulez réserver à votre script. Les noms de fonctions d’événement comme `Update` ou `OnTriggerEnter` sont refusés.

Les deux scripts s’exécutent sur le même client et aucun message n’est envoyé aux autres joueurs. La page [Composant de script Lua](../api/lua-behaviour) présente les autres membres accessibles depuis une référence au composant.
