---
title: "Variables globales"
description: "Variables globales enregistrées par ChilloutVR pour chaque script Lua, dont require, les fonctions utilitaires, les indicateurs de contexte, les objets propres au script et les API du jeu."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Au démarrage de chaque script, `LuaScriptFactory.ForLuaBehaviour` enregistre le même ensemble de variables globales en lecture seule. Le script dispose ainsi d’emblée de `require`, `cast`, `typeof` et `IsValid`, des indicateurs de contexte `Running*`, de `IsWornByMe` et `IsSpawnedByMe`, de ses propres objets (`gameObject`, `transform`, `BoundObjects` et `Script`), de `Storage` et de six objets d’API. Pour accéder aux autres éléments de l’API, utilisez `require(...)`.

## Modules [#modules]

`require(moduleName)` enregistre auprès de l’interpréteur les types que le module expose par des enveloppes et renvoie l’objet qui représente ce module. Un deuxième appel pour le même module renvoie le même objet.

| Nom du module | Contenu | Référence |
| --- | --- | --- |
| `System` | `System.ValueType` | [Catalogue des liaisons](./bindings#system) |
| `UnityEngine` | Types de base de Unity, structures mathématiques, physique, rendu, audio et particules | [Liaisons UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` et les types associés | [Liaisons UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Composants uGUI | [Liaisons UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Catalogue des liaisons](./bindings#cvr) |
| `CVR.CCK` | Composants du CCK et leurs énumérations | [Liaisons CCK et RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Catalogue des liaisons](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Liaisons CCK et RCC](./bindings-cck#rcc-realistic-car-controller) |

La fonction renvoie `nil` pour tout nom absent du tableau, y compris `CVR.Network`. Le jeu charge automatiquement le module nécessaire à une entrée de `BoundObjects`, par exemple lorsque l’entrée désigne un composant `AudioSource`. Appelez tout de même `require` pour accéder aux membres statiques et aux constructeurs de ce module.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Fonctions utilitaires [#helper-functions]

| Fonction | Description |
| --- | --- |
| `IsValid(object) : bool` | Renvoie `false` pour `nil`, pour les objets Unity détruits et pour les objets d’API devenus invalides, par exemple un [Player](./player-api#player) qui a quitté l’instance. Pour les objets Unity, la fonction utilise le test de nullité de Unity. |
| `typeof(object) : string` | Renvoie le nom complet du type .NET de la valeur enveloppée, par exemple `"UnityEngine.Transform"`. Renvoie `nil` pour les objets Unity détruits et les objets d’API invalides. |
| `cast(wrapper, typeName) : value` | Crée une nouvelle enveloppe pour la même valeur avec un autre type, par exemple `cast(component, "UnityEngine.Collider")`. `typeName` est le nom complet du type. |
| `print(...)` | Écrit `print: <text>` dans le journal du jeu et dans la console du script. |

## Indicateurs de contexte [#context-flags]

| Variable globale | Description |
| --- | --- |
| `RunningOnClient` | Vaut `true` si le script s’exécute sur un client. Vaut toujours `true` dans la version actuelle. |
| `RunningOnServer` | Vaut `true` si le script s’exécute sur un serveur. Vaut toujours `false` dans la version actuelle. |
| `RunningInAvatar` | Indique que le script est sur un avatar. |
| `RunningInProp` | Indique que le script est sur un prop. |
| `RunningInWorld` | Indique que le script est dans un monde. |
| `IsWornByMe` | Sur un avatar, vaut `true` pour le joueur qui le porte et `false` pour les autres. Vaut `nil` hors d’un avatar. |
| `IsSpawnedByMe` | Sur un prop, vaut `true` pour le joueur qui l’a fait apparaître et `false` pour les autres. Vaut `nil` hors d’un prop. |

## Objets propres au script [#the-scripts-own-objects]

| Variable globale | Description |
| --- | --- |
| `gameObject` | Le GameObject qui porte le composant `CVRLuaClientBehaviour` (portée `SELF`). |
| `transform` | Le Transform de ce GameObject. |
| `name` | Le nom du composant de script. |
| `Hash` | L’empreinte SHA-512 du texte du script, encodée en Base64. |
| `BoundObjects` | Table en lecture seule des objets renseignés dans le champ Bound Objects du composant dans l’éditeur. Chaque clé est le nom que vous avez donné à l’objet. Consultez la section ci-dessous. |
| [`Script`](./lua-behaviour) | Le `CVRLuaClientBehaviour` en cours d’exécution. Vous pouvez par exemple appeler `Script.Destroy("done")`. |
| [`Storage`](./storage) | Le stockage persistant local de ce contenu. |

### Bound Objects [#bound-objects]

Une entrée peut désigner un GameObject, un composant ou un autre objet Unity, par exemple un matériau ou une texture. Si une entrée n’a pas de nom, le jeu l’ignore et émet un avertissement.

Une entrée vaut `nil` si la référence est vide, si elle désigne un objet situé hors du contenu auquel appartient le script (par exemple hors de son avatar ou de son prop), ou si le type de l’objet ne dispose d’aucune liaison Lua. Il en va de même si l’entrée désigne un prefab alors que le script ne se trouve pas dans un monde, puisque seuls les scripts de monde peuvent lier des prefabs. Dans chacun de ces quatre cas, le journal du script précise pourquoi la référence est indisponible.

## API du jeu [#game-apis]

| Variable globale | Description | Exemple |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Les joueurs de l’instance. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | L’avatar local et celui auquel appartient le script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | L’instance actuelle. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Les props de l’instance. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Le monde actuel. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Les gizmos en jeu. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Bibliothèque standard [#standard-library]

Les modules de base de MoonSharp chargés pour les scripts donnent accès aux fonctions élémentaires, aux constantes globales, aux itérateurs de tables et aux métatables, ainsi qu’à `string`, `table`, `math`, `coroutine`, `bit32` et aux fonctions de `os` liées au temps. L’interpréteur laisse de côté les fonctions de chargement (`load`, `loadstring`, `dofile`) et de gestion des erreurs (`pcall`, `xpcall`, `error`), ainsi que `io`, les autres fonctions de `os`, `debug` et `json`. Le chargeur de modules propre à CVR, présenté plus haut, tient lieu de `require` standard.
