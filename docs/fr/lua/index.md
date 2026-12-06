---
title: "Écriture de scripts Lua"
description: "Le composant CVRLuaClientBehaviour permet d’associer un script Lua à un avatar, à un prop ou à un monde. ChilloutVR l’exécute avec une version modifiée de MoonSharp."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR exécute les scripts [Lua](https://lua.org/about.html) à l’aide d’une version modifiée de l’interpréteur [MoonSharp](https://moonsharp.org). Le composant `CVRLuaClientBehaviour` associe un script à un avatar, à un prop ou à un monde, de sorte que chaque client qui charge ce contenu exécute le script.

L’exécution des scripts est réservée aux joueurs qui choisissent la branche Steam public-scripting (qui suit la version stable) ou public-nightly. La branche public, sélectionnée par défaut, n’exécute ni les scripts Lua ni les scripts WASM.

## Événements et API accessibles aux scripts [#what-a-script-can-do]

Un script reçoit aussi bien des événements de type Unity (`Start`, `Update`, collisions, etc.) que des événements de jeu propres à CVR, comme l’arrivée d’un joueur, le chargement d’un avatar ou un changement de connexion à une instance. Il a également accès à des API globales (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), au stockage persistant local via `Storage` et aux types Unity et CCK exposés par des classes d’enveloppe que le script charge avec `require(...)`. L’accès à chacun des membres exposés est soumis au modèle d’autorisation à quatre axes décrit dans [Contexte et autorisations](/lua/api/context-and-permissions/).

L’exécution se déroule exclusivement côté client, où chaque joueur dispose de sa propre copie du script. Le build actuel du jeu ne comporte aucun module réseau pour Lua.

Le nom *Lua*, qui reprend le mot portugais pour « lune », s’écrit avec une seule majuscule puisqu’il ne s’agit pas d’un sigle.

## Pages de démarrage et de référence [#start-here]

| Page | Contenu |
| --- | --- |
| [Premiers pas avec Lua](/lua/getting-started/) | Configurer VSCode pour un projet CCK. |
| [Votre premier script](/lua/hello-world/) | Écrire et envoyer un prop qui affiche « Hello, world! ». |
| [Référence de l’API](/lua/api/) | Variables globales, événements, liaisons et autorisations. |
| [Consignes de sécurité](/lua/security/) | Ce qu’un script côté client peut protéger et les limites de cette protection. |
| [Écriture de scripts assistée par IA](/lua/ai-assisted-authoring/) | Vérifier que les scripts écrits par un LLM utilisent les API disponibles. |

## Exemples et recettes [#examples-and-recipes]

Les [exemples](/lua/examples/) proposent des scripts complets qui vont du lancer de rayon et du stockage persistant à la génération de maillages en jeu, tandis que les [recettes](/lua/recipes/) fournissent de courts extraits pour les tâches courantes. L’[historique des modifications](/lua/changelog/) recense les changements apportés à l’API d’une version du jeu à l’autre.
