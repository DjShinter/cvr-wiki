---
title: "WorldAPI"
description: "Accès à l’identifiant et à l’image du monde actuel via la variable globale WorldAPI et l’objet World."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld` représente le monde dans lequel se trouve le joueur local. L’API se limite à fournir l’identifiant du monde et à permettre de demander son image.

## Propriétés statiques [#static-properties]

| Nom | Description |
| --- | --- |
| `CurrentWorld : World` | L’objet [World](#world) du monde actuel. |

## World [#world]

### Propriétés [#properties]

| Propriété | Description |
| --- | --- |
| `WorldID : string` | Identifiant de la ressource du monde. |

### Image du monde [#world-picture]

| Méthode | Description |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Demande l’image du monde. Passez `true` pour recevoir une `Texture` au lieu d’une `Texture2D`. |
| `callback(texture, worldId)` | Fonction appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant du monde. |

La requête suit le même déroulement que dans l’exemple [Images de profil et d’avatar](../examples/player-profile-picture).
