---
title: "Écriture de scripts assistée par IA"
description: "Une instruction système, des pages de référence et des vérifications avant publication pour limiter Claude, Gemini, ChatGPT ou un modèle local aux appels pris en charge par l’API Lua de ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

Les modèles de langage produisent du Lua standard par défaut. Faute de connaître l’API de ChilloutVR, ils en improvisent une et proposent des appels comme `io.open`, `socket.http` ou `os.execute`. Pour limiter ces erreurs, ajoutez le bloc de contraintes ci-dessous à l’instruction système, fournissez au modèle les pages de référence et vérifiez chaque appel dans le [catalogue des liaisons](/lua/api/bindings/) avant de publier le script.

## Instruction système [#system-prompt]

Insérez le bloc ci-dessous dans l’instruction système de l’outil choisi, que ce soit dans un projet Claude, un Gem de Gemini, les instructions personnalisées de ChatGPT ou la ligne `SYSTEM` d’un Modelfile Ollama. Le bloc se limite au contexte nécessaire pour éviter la plupart des fonctionnalités inventées.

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

## Pages à fournir au modèle [#pages-to-give-the-model]

Demandez au modèle d’ouvrir les pages suivantes ou copiez directement leur contenu dans la conversation.

| Page | Ce que le modèle y trouve |
| --- | --- |
| `/lua/api/bindings/` et les pages des modules accessibles depuis le catalogue | Tous les types accessibles depuis Lua, classés par module `require()`. |
| `/lua/api/context-and-permissions/` | Les règles d’accès. Sans elles, le modèle propose des appels qui provoquent des erreurs en jeu. |
| `/lua/api/globals/` | Les noms des variables globales disponibles. |
| `/lua/api/events/` | Les noms et les arguments des fonctions d’événement. |
| `/lua/api/storage/` | Les mécanismes de stockage persistant, pour éviter que le modèle n’utilise `io.open`. |
| `/lua/security/` | Les règles de sécurité à lui rappeler s’il essaie de « chiffrer » un mot de passe codé en dur. |
| `/lua/examples/` et `/lua/recipes/` | Des exemples de solutions éprouvées. |

Si l’outil peut consulter le Web, par exemple en ouvrant des pages avec Claude, en effectuant une recherche avec sources dans Gemini ou en naviguant avec ChatGPT, demandez au modèle d’ouvrir ces URL et de faire primer leur contenu sur les connaissances acquises à l’entraînement.

## Consignes selon l’outil [#tool-notes]

| Outil | Conseils |
| --- | --- |
| Claude | Ajoutez le bloc aux instructions d’un projet. Demandez-lui d’ouvrir les URL de référence avant d’écrire et de réserver les commentaires de code aux passages dont la raison d’être mérite une explication. |
| Gemini | Placez le bloc dans un Gem. Gemini revient plus vite au Lua standard. Rappelez-lui les contraintes au cours des longues conversations. |
| ChatGPT | Utilisez les instructions personnalisées ou un projet. Avec un modèle de raisonnement, demandez-lui d’abord de lister les liaisons qu’il compte utiliser. |
| Modèles locaux | Dans le Modelfile, gardez un bloc court et formulez les règles en phrases simples. Les petits modèles ont tendance à inventer des API. Demandez-leur de proposer un plan, puis d’écrire le script dans un second temps. |

## Modèle de requête [#request-template]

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

Demandez d’abord au modèle d’indiquer les modules et les événements qu’il prévoit d’utiliser, puis d’attendre une confirmation avant d’écrire le script. Cette étape permet de repérer la plupart des éléments d’API inventés avant qu’ils se retrouvent dans le code.

## Erreurs courantes [#common-mistakes]

| Erreur | Comportement réel |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Aucun de ces modules ne se charge. Lua ne dispose pas d’API réseau. |
| `io.open`, `os.execute` | Ces fonctions sont indisponibles. Utilisez `Storage` pour conserver des données, et `UnityEngine.Time` ou `os.time()` pour obtenir l’heure ou mesurer le temps. |
| `pcall` / `error` | La bibliothèque de gestion des erreurs n’est pas chargée. Vérifiez les valeurs avant chaque appel, par exemple avec `IsValid`. |
| `debug.*`, `load`, `loadstring` | Ces fonctions sont indisponibles. |
| Variables globales en minuscules ou inventées (`players`, `boundObjects`, `PublicBin`) | Les noms disponibles figurent dans [Variables globales](/lua/api/globals/). |
| Coroutines qui attendent longtemps pour gérer les délais | Le script réagit à des événements. Gérez les délais dans `Update()`. |
| Modification des types exposés à Lua | Les objets Unity et CVR accessibles depuis Lua sont de type userdata. Un appel à `setmetatable` sur ces objets échoue. |

## Vérifications avant publication [#checklist-before-you-ship]

1. Assurez-vous que chaque appel à `require(...)` porte sur l’un des huit modules disponibles.
2. Vérifiez que chaque méthode appelée figure dans le catalogue des liaisons. Pour repérer les appels qui n’y figurent pas, soumettez de nouveau le script au modèle avec la page du catalogue et demandez-lui de les signaler.
3. Vérifiez que le code au niveau global se limite à des déclarations et à des définitions de fonctions d’événement.
4. Assurez-vous qu’aucun secret ne figure en dur dans le script (voir [Sécurité](/lua/security/)).
5. Avant tout appel réservé au propriétaire, vérifiez avec `IsWornByMe` ou `IsSpawnedByMe` que le joueur local est bien propriétaire.
6. Vérifiez que le script écrit uniquement dans les clés de stockage prévues, puisque les données de l’espace de stockage privé persistent d’une session à l’autre.

## Que faire si le modèle ne parvient pas à produire le script ? [#when-the-model-is-stuck]

Indiquez au modèle le nom exact de la classe d’enveloppe. Les pages de référence des liaisons répertorient des classes comme `_LUAINSTANCE_ScriptedCamera`, dont le nom constitue un repère plus précis qu’une description.

Avant que le modèle rédige le script, demandez-lui de proposer une façon d’en vérifier le fonctionnement en jeu. Si cette démarche ne suffit pas, essayez un autre modèle, dont les lacunes peuvent être différentes.

## Références complémentaires [#see-also]

[Premiers pas avec Lua](/lua/getting-started/), [Référence de l’API](/lua/api/), [Contexte et autorisations](/lua/api/context-and-permissions/) et [Recommandations de sécurité](/lua/security/).
