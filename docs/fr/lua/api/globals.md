---
title: "Variables globales"
description: "Variables globales disponibles dès le démarrage d’un script Lua dans ChilloutVR, dont require, les fonctions utilitaires, les indicateurs de contexte, les objets du script, Bound Objects, les API du jeu et la bibliothèque standard."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Chaque script dispose dès son lancement des mêmes variables globales : `require`, les fonctions utilitaires `cast`, `typeof` et `IsValid`, les indicateurs du contexte d’exécution, les objets propres au script `gameObject`, `transform`, `BoundObjects` et `Script`, le stockage persistant local dans `Storage` et six objets d’API du jeu. Évitez de réutiliser ces noms pour les variables du script. Le reste est accessible par `require(...)`.

## Modules [#modules]

`require(moduleName)` charge un module et le renvoie. Les appels suivants renvoient le même module.

| Nom du module | Contenu | Référence |
| --- | --- | --- |
| `System` | `System.ValueType` | [Catalogue des liaisons](./bindings#system) |
| `UnityEngine` | Types de base de Unity, structures mathématiques, physique, rendu, audio, particules | [Liaisons UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` et types associés | [Liaisons UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Composants uGUI | [Liaisons UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Catalogue des liaisons](./bindings#cvr) |
| `CVR.CCK` | Composants du CCK et leurs énumérations | [Liaisons CCK et RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Catalogue des liaisons](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Liaisons CCK et RCC](./bindings-cck#rcc-realistic-car-controller) |

Tout autre nom renvoie `nil`, y compris `CVR.Network` et les bibliothèques standard de Lua qui ne sont pas chargées. Lorsqu’une entrée de `BoundObjects` nécessite un module (par exemple un objet lié de type `AudioSource`), le jeu le charge automatiquement. L’appel à `require` reste nécessaire pour accéder aux membres statiques, aux énumérations et aux constructeurs du module.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Fonctions utilitaires [#helper-functions]

| Fonction | Description |
| --- | --- |
| `IsValid(object) : bool` | Renvoie `false` pour `nil`, les objets Unity détruits et les objets d’API devenus invalides (par exemple un [Player](./player-api#player) qui a quitté l’instance). Utilisez cette fonction avant d’accéder à un objet dont la référence a été conservée. |
| `typeof(object) : string` | Nom complet du type de la valeur, par exemple `"UnityEngine.Transform"`. Renvoie `nil` pour les objets Unity détruits et les objets d’API invalides. |
| `cast(object, typeName) : value` | Le même objet sous un autre type, par exemple `cast(component, "UnityEngine.Collider")`. `typeName` est le nom complet du type. |
| `print(...)` | Écrit `print: <text>` dans le journal du script (voir ci-dessous). Les sauts de ligne et les autres caractères de contrôle sont supprimés, de sorte que chaque `print` tient sur une ligne. |
| `error(message)`, `assert(value, message)` | Provoquent une erreur Lua. Comme les scripts ne peuvent pas intercepter les erreurs, une telle erreur dans une fonction d’événement arrête le script. Voir [Événements](./events#when-something-goes-wrong). |

Les sorties de `print`, les avertissements émis par le jeu et les erreurs du script figurent à deux endroits. Le fichier `Player.log` du jeu contient les lignes qui commencent par `[Lua]`, suivi du chemin et du nom de l’objet qui porte le script. La console Lua du menu principal du jeu répertorie chaque script en cours d’exécution par le nom de sa ressource. La page [Journaux du jeu](/logs/) indique où trouver `Player.log`.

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

Lorsque l’option d’exécution du composant est activée (par défaut), seul le joueur qui porte l’avatar ou qui a fait apparaître le prop exécute le script correspondant. Les indicateurs `IsWornByMe` et `IsSpawnedByMe` valent donc toujours `true` dans ces contextes respectifs. Ils deviennent utiles lorsque l’option est désactivée. La page [Contexte et autorisations](./context-and-permissions#which-players-run-your-script) explique le rôle de cette option.

## Objets propres au script [#the-scripts-own-objects]

| Variable globale | Description |
| --- | --- |
| `gameObject` | Le GameObject qui porte le composant `CVR Lua ClientBehaviour`. Le script peut le modifier puisqu’il fait partie du même contenu. |
| `transform` | Le Transform de ce GameObject. |
| `name` | Le nom du GameObject. |
| `Hash` | Empreinte SHA-512 du texte du script, encodée en Base64. |
| `BoundObjects` | Table en lecture seule des objets renseignés dans Bound Objects sur le composant, indexée par les noms attribués à ces objets. Voir ci-dessous. |
| [`Script`](./lua-behaviour) | Le composant `CVRLuaClientBehaviour` en cours d’exécution. Par exemple `Script.Destroy("done")`. |
| [`Storage`](./storage) | Stockage persistant local de ce contenu. |

### Bound Objects [#bound-objects]

Les objets liés permettent au script d’accéder à d’autres objets du même contenu. Sur le composant, cliquez sur Add Bound Object, saisissez un nom dans la colonne de gauche et glissez l’objet dans celle de droite. Le bouton C à côté d’un GameObject permet de sélectionner un de ses composants à la place du GameObject lui-même. Dans le script, l’entrée est accessible par `BoundObjects.<name>`.

Une entrée peut désigner un GameObject, un composant ou un autre objet Unity, comme un matériau, une texture ou un clip audio. Un composant lié conserve son propre type. Pour appeler les membres d’un renderer, liez directement le `MeshRenderer`. Si deux entrées portent le même nom, la dernière l’emporte.

Certaines entrées valent `nil`. Le journal du script indique le cas rencontré.

| Cas | Contenu du journal |
| --- | --- |
| Le nom est vide ou contient uniquement des espaces. | L’entrée est ignorée et un avertissement est émis. |
| La référence est vide. | `Found a null reference assigned to BoundObjects.<name>` |
| Le GameObject ou le composant se trouve hors de l’avatar ou du prop du script. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| L’objet est un prefab et le script ne se trouve pas dans un monde. | Seuls les scripts de monde peuvent lier des prefabs. Le journal du jeu signale le prefab ignoré. |
| Le type de l’objet n’est pas pris en charge en Lua. | `There are currently no bindings for <type>.` |

Vérifiez une entrée avant de l’utiliser, par exemple avec `if not BoundObjects.Door then return end`, pour éviter qu’une liaison manquante provoque une erreur et arrête le script.

## API du jeu [#game-apis]

| Variable globale | Description | Exemple |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Joueurs de l’instance. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Avatar local et avatar auquel appartient le script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Instance actuelle. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props de l’instance. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Monde actuel. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmos en jeu. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Bibliothèque standard [#standard-library]

Les scripts s’exécutent dans MoonSharp, un interpréteur Lua 5.2, avec une partie de la bibliothèque standard.

| Éléments disponibles | Fonctions |
| --- | --- |
| Fonctions de base | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Métatables | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Bibliothèques | `string`, `table`, `math`, `coroutine`, `bit32` |
| Temps | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Constantes | `_G`, `_VERSION` |

Les fonctions `pcall` et `xpcall`, les fonctions de chargement (`load`, `loadstring`, `loadfile`, `dofile`), `io`, les autres fonctions de `os`, `debug` et `json` sont indisponibles. Le chargeur de modules présenté plus haut remplace le `require` standard. En l’absence de `pcall`, le script ne peut pas intercepter les erreurs. Vérifiez donc les valeurs avec `IsValid` ou des tests de `nil` avant de les utiliser.
