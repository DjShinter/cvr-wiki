---
title: "Écriture de scripts Lua"
description: "ChilloutVR exécute les scripts Lua des avatars, des props et des mondes avec une version modifiée de l’interpréteur MoonSharp. Les scripts sont attachés au composant CVRLuaClientBehaviour."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR exécute [Lua](https://lua.org/about.html) avec une version modifiée de l’interpréteur [MoonSharp](https://moonsharp.org). Vous attachez un script à un avatar, à un prop ou à un monde avec le composant `CVRLuaClientBehaviour`. Chaque client qui charge ce contenu exécute le script.

Les scripts s’exécutent uniquement pour les joueurs qui ont choisi l’une des deux branches Steam public-scripting et public-nightly. La branche public-scripting suit la version stable. La branche par défaut, public, n’exécute aucun script Lua ou WASM.

## Ce qu’un script peut faire

Un script reçoit des événements de type Unity (`Start`, `Update`, collisions, etc.) et des événements propres à CVR, par exemple l’arrivée d’un joueur, le chargement d’un avatar ou un changement de connexion à une instance. Il dispose aussi d’API globales (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), d’un stockage persistant local via `Storage` et de classes d’enveloppe pour les types Unity et CCK, que vous chargez avec `require(...)`. L’accès aux membres de ces classes dépend du modèle d’autorisation à quatre axes présenté dans [Contexte et autorisations](/lua/api/context-and-permissions/).

Les scripts s’exécutent uniquement côté client. Chaque joueur exécute sa propre copie. La version actuelle du jeu ne propose aucun module réseau pour Lua.

Le nom s’écrit *Lua*, le mot portugais pour « lune ». Ce n’est pas un sigle.

## Par où commencer

| Page | Contenu |
| --- | --- |
| [Premiers pas avec Lua](/lua/getting-started/) | Configurer VSCode pour un projet CCK. |
| [Votre premier script](/lua/hello-world/) | Écrire et envoyer un prop qui affiche « Hello, world! ». |
| [Référence de l’API](/lua/api/) | Variables globales, événements, liaisons et autorisations. |
| [Consignes de sécurité](/lua/security/) | Ce qu’un script côté client peut protéger et les limites de cette protection. |
| [Écriture de scripts assistée par IA](/lua/ai-assisted-authoring/) | Vérifier que les scripts écrits par un LLM utilisent les API disponibles. |

## Exemples et recettes

Les [exemples](/lua/examples/) sont des scripts complets qui couvrent notamment le lancer de rayon, le stockage persistant et la génération de maillages en jeu. Les [recettes](/lua/recipes/) donnent de courts extraits pour les tâches courantes. L’[historique des modifications](/lua/changelog/) détaille les changements de l’API entre les versions du jeu.
