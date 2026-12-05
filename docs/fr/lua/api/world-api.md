---
title: "WorldAPI"
description: "La variable globale WorldAPI et l’objet World donnent accès à l’identifiant et à l’image du monde actuel."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` représente le monde dans lequel vous vous trouvez. Cette API donne uniquement accès à l’identifiant et à l’image de ce monde.

## Propriétés statiques

| Nom | Description |
| --- | --- |
| `CurrentWorld : World` | L’objet [World](#world) du monde actuel. |

## World

### Propriétés

| Propriété | Description |
| --- | --- |
| `WorldID : string` | Identifiant de la ressource du monde. |

### Image du monde

| Méthode | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Demande l’image du monde. Passez `true` pour recevoir une `Texture` au lieu d’une `Texture2D`. |
| `callback(texture, worldId)` | Fonction appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant du monde. |

La méthode s’utilise comme dans l’[exemple sur l’image de profil du joueur et l’image de l’avatar](../examples/player-profile-picture).
