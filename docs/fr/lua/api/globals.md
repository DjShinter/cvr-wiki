---
title: "Variables globales"
description: "Toutes les variables globales que ChilloutVR fournit aux scripts Lua, dont require, les fonctions utilitaires, les indicateurs de contexte, les objets propres au script et les API du jeu."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` fournit à chaque script les mêmes variables globales en lecture seule. Vous disposez de `require`, `cast`, `typeof` et `IsValid`, des indicateurs de contexte `Running*`, de `IsWornByMe` et `IsSpawnedByMe`, des objets propres au script (`gameObject`, `transform`, `BoundObjects` et `Script`), de `Storage` et de six objets d’API. Pour accéder au reste, utilisez `require(...)`.

## Modules

`require(moduleName)` renvoie un objet de module et enregistre auprès de l’interpréteur les types exposés par ses enveloppes. Si vous l’appelez une deuxième fois, vous récupérez le même objet.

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

Tout autre nom renvoie `nil`, y compris `CVR.Network`. Le jeu charge automatiquement le module dont une entrée de `BoundObjects` a besoin, par exemple si vous liez un `AudioSource`. Utilisez tout de même `require` pour accéder aux membres statiques et aux constructeurs du module.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Fonctions utilitaires

| Fonction | Description |
| --- | --- |
| `IsValid(object) : bool` | Renvoie `false` pour `nil`, pour les objets Unity détruits et pour les objets d’API devenus invalides, par exemple un [Player](./player-api#player) qui a quitté l’instance. Pour les objets Unity, la fonction utilise le test de nullité de Unity. |
| `typeof(object) : string` | Renvoie le nom complet du type .NET de la valeur enveloppée, par exemple `"UnityEngine.Transform"`. Renvoie `nil` pour les objets Unity détruits et les objets d’API invalides. |
| `cast(wrapper, typeName) : value` | Crée une nouvelle enveloppe pour la même valeur avec un autre type, par exemple `cast(component, "UnityEngine.Collider")`. `typeName` est le nom complet du type. |
| `print(...)` | Écrit `print: <text>` dans le journal du jeu et dans la console du script. |

## Indicateurs de contexte

| Variable globale | Description |
| --- | --- |
| `RunningOnClient` | Vaut `true` si le script s’exécute sur un client. Vaut toujours `true` dans la version actuelle. |
| `RunningOnServer` | Vaut `true` si le script s’exécute sur un serveur. Vaut toujours `false` dans la version actuelle. |
| `RunningInAvatar` | Indique que le script est sur un avatar. |
| `RunningInProp` | Indique que le script est sur un prop. |
| `RunningInWorld` | Indique que le script est dans un monde. |
| `IsWornByMe` | Sur un avatar, vaut `true` pour le joueur qui le porte et `false` pour les autres. Vaut `nil` hors d’un avatar. |
| `IsSpawnedByMe` | Sur un prop, vaut `true` pour le joueur qui l’a fait apparaître et `false` pour les autres. Vaut `nil` hors d’un prop. |

## Objets propres au script

| Variable globale | Description |
| --- | --- |
| `gameObject` | Le GameObject qui porte le composant `CVRLuaClientBehaviour` (portée `SELF`). |
| `transform` | Le Transform de ce GameObject. |
| `name` | Le nom du composant de script. |
| `Hash` | L’empreinte SHA-512 du texte du script, encodée en Base64. |
| `BoundObjects` | Table en lecture seule des objets renseignés dans le champ Bound Objects du composant dans l’éditeur. Chaque clé est le nom que vous avez donné à l’objet. Consultez la section ci-dessous. |
| [`Script`](./lua-behaviour) | Le `CVRLuaClientBehaviour` en cours d’exécution. Vous pouvez par exemple appeler `Script.Destroy("done")`. |
| [`Storage`](./storage) | Le stockage persistant local de ce contenu. |

### Bound Objects

Une entrée peut désigner un GameObject, un composant ou un autre objet Unity, comme un matériau ou une texture. Le jeu ignore les entrées sans nom et émet un avertissement. Une entrée vaut `nil` dans quatre cas. La référence est vide, elle pointe hors du contenu auquel appartient le script (hors de votre avatar ou de votre prop, par exemple), elle désigne un prefab alors que le script ne se trouve pas dans un monde (seuls les scripts de monde peuvent lier des prefabs), ou son type n’a pas de liaison Lua. Le journal du script vous indique de quel cas il s’agit.

## API du jeu

| Variable globale | Description | Exemple |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Les joueurs de l’instance. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | L’avatar local et celui auquel appartient le script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | L’instance actuelle. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Les props de l’instance. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Le monde actuel. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Les gizmos en jeu. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Bibliothèque standard

Les modules de base de MoonSharp donnent aux scripts accès aux fonctions de base, aux constantes globales, aux itérateurs de tables, aux métatables, à `string`, `table`, `math`, `coroutine`, `bit32` et aux fonctions de gestion du temps de `os`. Les fonctions de chargement (`load`, `loadstring`, `dofile`), les fonctions de gestion des erreurs (`pcall`, `xpcall`, `error`), `io`, le reste de `os`, `debug` et `json` ne sont pas chargés. Le chargeur de modules de CVR décrit plus haut remplace le `require` standard.
