---
title: "Écriture de scripts assistée par IA"
description: "Une instruction système, des références à fournir au modèle et des vérifications avant publication pour que Claude, Gemini, ChatGPT ou un modèle local utilise l’API Lua réelle de ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

Les modèles de langage écrivent par défaut du Lua standard. Quand ils ne connaissent pas l’API de CVR, ils en inventent une et ont recours à des fonctions telles que `io.open`, `socket.http` ou `os.execute`. Pour limiter ces erreurs, insérez le bloc de contraintes ci-dessous dans l’instruction système, indiquez au modèle les pages de référence et vérifiez chaque appel dans le [catalogue des liaisons](/lua/api/bindings/) avant de publier le script.

## Instruction système [#system-prompt]

Placez le bloc suivant à l’emplacement réservé à l’instruction système dans l’outil utilisé, qu’il s’agisse d’un projet Claude, d’un Gem de Gemini, des instructions personnalisées de ChatGPT ou de la ligne `SYSTEM` d’un Modelfile Ollama. Ce bloc contient le minimum de contexte nécessaire pour éviter la plupart des fonctionnalités inventées.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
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
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## Pages à fournir au modèle [#pages-to-give-the-model]

Demandez au modèle de consulter les pages suivantes ou copiez leur contenu directement dans la conversation.

| Page | Informations fournies au modèle |
| --- | --- |
| `/lua/api/bindings/` et les pages des modules accessibles depuis le catalogue | Tous les types accessibles en Lua, classés par module `require()`, avec leurs membres courants. |
| `/lua/api/context-and-permissions/` | Ce qu’un script peut modifier et les joueurs chez qui il s’exécute. Sans ces informations, le modèle risque d’écrire des appels qui échouent à l’exécution et arrêtent le script. |
| `/lua/api/globals/` | Les noms exacts des variables globales. |
| `/lua/api/events/` | Les noms et arguments des fonctions d’événement. |
| `/lua/api/storage/` | Le stockage persistant, pour éviter que le modèle ait recours à `io.open`. |
| `/lua/security/` | Une page utile à fournir au modèle lorsqu’il tente de « chiffrer » un mot de passe codé en dur. |
| `/lua/examples/` et `/lua/recipes/` | Des exemples de solutions fonctionnelles. |

Si l’outil dispose d’un accès au Web (consultation de pages dans Claude, recherche avec sources dans Gemini, navigation dans ChatGPT), demandez-lui de consulter ces URL plutôt que de s’appuyer sur ses connaissances acquises à l’entraînement.

## Consignes selon l’outil [#tool-notes]

| Outil | Conseils |
| --- | --- |
| Claude | Insérez le bloc dans les instructions d’un projet. Demandez au modèle d’ouvrir les URL de référence avant de rédiger le code et de réserver les commentaires aux passages dont la raison d’être nécessite une explication. |
| Gemini | Utilisez un Gem pour le bloc. Gemini revient plus rapidement au Lua standard. Rappelez les contraintes au cours des conversations longues. |
| ChatGPT | Utilisez les instructions personnalisées ou un projet. Les modèles de raisonnement donnent de bons résultats lorsqu’ils commencent par répertorier les liaisons qu’ils prévoient d’utiliser. |
| Modèles locaux | Dans le Modelfile, privilégiez un bloc court formulé en phrases déclaratives. Les petits modèles ont tendance à inventer des API. Une requête en deux temps, d’abord le plan puis la rédaction du code, permet de limiter ce problème. |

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

Demandez au modèle de lister ses modules et ses événements avant toute rédaction et d’attendre une confirmation. La plupart des API inventées peuvent ainsi être repérées avant leur intégration au code.

## Erreurs courantes [#common-mistakes]

| Erreur | Comportement réel |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Aucun de ces modules ne se charge, car Lua ne dispose pas de fonctions réseau. |
| `io.open`, `os.execute` | Fonctions indisponibles. Utilisez `Storage` pour le stockage persistant et `UnityEngine.Time` ou `os.time()` pour la gestion du temps. |
| `pcall` / `xpcall` | Fonctions indisponibles. `error` et `assert` existent, mais leurs erreurs ne peuvent pas être interceptées et provoquent donc l’arrêt du script. Vérifiez les valeurs avant chaque appel, par exemple avec `IsValid`. |
| `debug.*`, `load`, `loadstring` | Fonctions indisponibles. |
| Variables globales en minuscules ou inventées (`players`, `boundObjects`, `PublicBin`) | Les noms exacts figurent dans [Variables globales](/lua/api/globals/). |
| Boucles longues ou coroutines pour gérer les délais | Chaque appel de fonction d’événement est limité à 1 seconde. Le script s’arrête au-delà de cette limite. Cumulez le temps écoulé dans `Update()` à l’aide de `UnityEngine.Time.deltaTime`. |
| Modification dynamique des objets Unity ou du jeu | Ces objets sont de type userdata et `setmetatable` fonctionne uniquement sur les tables. |

## Vérifications avant publication [#checklist-before-you-ship]

1. Vérifiez que chaque appel à `require(...)` concerne l’un des huit modules disponibles.
2. Assurez-vous que tous les types utilisés par le script figurent sur les pages de référence des liaisons et testez en jeu chaque membre qui n’y figure pas. Ces pages recensent les membres courants sans être exhaustives. L’accès à un membre inexistant provoque une erreur visible dans la console Lua.
3. Vérifiez que seules les déclarations et les fonctions d’événement figurent au niveau global du fichier et que chaque fonction d’événement y est définie en tant que fonction globale.
4. Vérifiez l’absence de secrets codés en dur (voir [Sécurité](/lua/security/)).
5. Protégez chaque appel réservé au propriétaire avec `IsWornByMe` ou `IsSpawnedByMe`.
6. Assurez-vous que le script écrit uniquement dans les clés de stockage prévues, car les données de l’espace de stockage privé sont conservées d’une session à l’autre.

## Que faire si le modèle reste bloqué ? [#when-the-model-is-stuck]

Fournissez au modèle les noms exacts des types et des membres figurant sur les pages de référence des liaisons, par exemple `UnityEngine.Camera` avec `fieldOfView` ou `Player.TeleportPlayerTo` avec sa liste d’arguments. Les noms réels donnent au modèle un repère bien plus précis qu’une description.

Avant la rédaction du script, demandez-lui de proposer une méthode pour vérifier son fonctionnement en jeu. Si cela ne suffit toujours pas, essayez un autre modèle, car leurs lacunes diffèrent.

## Références complémentaires [#see-also]

[Premiers pas avec Lua](/lua/getting-started/), [Référence de l’API](/lua/api/), [Contexte et autorisations](/lua/api/context-and-permissions/) et [Conseils de sécurité](/lua/security/).
