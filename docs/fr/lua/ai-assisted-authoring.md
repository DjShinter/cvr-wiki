---
title: "Écriture de scripts assistée par IA"
description: "Comment faire respecter l’API Lua de ChilloutVR à Claude, Gemini, ChatGPT ou un modèle local, avec une instruction système, des pages de référence et des vérifications avant publication."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Les modèles de langage écrivent du Lua standard par défaut. Lorsqu’ils connaissent mal l’API de CVR, ils inventent des appels ou se rabattent sur des fonctions comme `io.open`, `socket.http` ou `os.execute`. Collez le bloc de contraintes ci-dessous dans l’instruction système, fournissez les pages de référence au modèle, puis vérifiez chaque appel dans le [catalogue des liaisons](/lua/api/bindings/) avant de publier votre script.

## Instruction système

Placez ce bloc à l’endroit où votre outil attend ses instructions système, par exemple dans un projet Claude, un Gem de Gemini, les instructions personnalisées de ChatGPT ou la ligne `SYSTEM` d’un Modelfile Ollama. Ce contexte suffit à éviter la plupart des fonctions inventées.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Pages à fournir au modèle

Demandez au modèle de consulter ces pages ou collez leur contenu dans la conversation.

| Page | Ce que le modèle y trouve |
| --- | --- |
| `/lua/api/bindings/` et les pages des modules accessibles depuis le catalogue | Tous les types accessibles depuis Lua, classés par module `require()`. |
| `/lua/api/context-and-permissions/` | Les règles d’accès. Sans elles, le modèle propose des appels qui provoquent des erreurs en jeu. |
| `/lua/api/globals/` | Les noms des variables globales disponibles. |
| `/lua/api/events/` | Les noms et les arguments des fonctions d’événement. |
| `/lua/api/storage/` | Les mécanismes de stockage persistant, pour éviter que le modèle n’utilise `io.open`. |
| `/lua/security/` | Les règles de sécurité à lui rappeler s’il essaie de « chiffrer » un mot de passe codé en dur. |
| `/lua/examples/` et `/lua/recipes/` | Des exemples de solutions éprouvées. |

Si votre outil peut consulter le Web, par exemple avec la récupération de pages dans Claude, la recherche avec sources dans Gemini ou la navigation dans ChatGPT, demandez-lui d’ouvrir ces URL. Il pourra ainsi s’appuyer sur la documentation à jour.

## Réglages selon l’outil

| Outil | Conseils |
| --- | --- |
| Claude | Ajoutez le bloc aux instructions d’un projet. Demandez-lui d’ouvrir les URL de référence avant d’écrire et de réserver les commentaires de code aux passages dont la raison d’être mérite une explication. |
| Gemini | Placez le bloc dans un Gem. Gemini revient plus vite au Lua standard. Rappelez-lui les contraintes au cours des longues conversations. |
| ChatGPT | Utilisez les instructions personnalisées ou un projet. Avec un modèle de raisonnement, demandez-lui d’abord de lister les liaisons qu’il compte utiliser. |
| Modèles locaux | Dans le Modelfile, gardez un bloc court et formulez les règles en phrases simples. Les petits modèles ont tendance à inventer des API. Demandez-leur de proposer un plan, puis d’écrire le script dans un second temps. |

## Modèle de demande

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

En demandant au modèle de lister les modules et les événements, puis d’attendre votre confirmation, vous repérez la plupart des appels inventés avant qu’ils se retrouvent dans le script.

## Erreurs courantes

| Erreur | Comportement réel |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Aucun de ces modules ne se charge. Lua ne dispose pas d’API réseau. |
| `io.open`, `os.execute` | Ces fonctions sont indisponibles. Utilisez `Storage` pour conserver des données, et `UnityEngine.Time` ou `os.time()` pour obtenir l’heure ou mesurer le temps. |
| `pcall` / `error` | La bibliothèque de gestion des erreurs n’est pas chargée. Vérifiez les valeurs avant chaque appel, par exemple avec `IsValid`. |
| `debug.*`, `load`, `loadstring` | Ces fonctions sont indisponibles. |
| Variables globales en minuscules ou inventées (`players`, `boundObjects`, `PublicBin`) | Les noms disponibles figurent dans [Variables globales](/lua/api/globals/). |
| Coroutines qui attendent longtemps pour gérer les délais | Le script réagit à des événements. Gérez les délais dans `Update()`. |
| Modification des types exposés à Lua | Les objets Unity et CVR accessibles depuis Lua sont de type userdata. Un appel à `setmetatable` sur ces objets échoue. |

## Vérifications avant publication

1. Vérifiez que chaque appel à `require(...)` charge l’un des huit modules disponibles.
2. Vérifiez que chaque méthode appelée figure dans le catalogue des liaisons. Renvoyez le script au modèle avec la page du catalogue et demandez-lui de signaler les appels qu’il ne retrouve pas.
3. Vérifiez que le niveau global du script contient uniquement des déclarations et des fonctions d’événement.
4. Retirez les secrets codés en dur (voir [Sécurité](/lua/security/)).
5. Protégez les appels réservés au propriétaire avec `IsWornByMe` ou `IsSpawnedByMe`.
6. Vérifiez que le script écrit uniquement dans les clés de stockage prévues. Les données de l’espace de stockage privé sont conservées d’une session à l’autre.

## Si le modèle bloque

Donnez-lui le nom de la classe d’enveloppe. Les pages des liaisons répertorient des classes comme `_LUAINSTANCE_ScriptedCamera`. Un nom de classe précis donne au modèle un meilleur point de départ qu’une description.

Avant que le modèle n’écrive le script, demandez-lui comment vérifier son fonctionnement en jeu. Si cela ne suffit pas, essayez un autre modèle, qui aura des lacunes différentes.

## Voir aussi

[Premiers pas](/lua/getting-started/), [Référence de l’API](/lua/api/), [Contexte et autorisations](/lua/api/context-and-permissions/) et [Conseils de sécurité](/lua/security/).
