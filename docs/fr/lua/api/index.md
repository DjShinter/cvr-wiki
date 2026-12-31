---
title: "Référence de l’API Lua"
description: "Répertoire de l’API Lua de ChilloutVR, des variables globales, des événements, des API du jeu, du stockage, des liaisons et du modèle d’autorisation."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Cette référence recense tout ce qu’un script Lua peut appeler dans ChilloutVR. Pour découvrir l’API, consultez d’abord les [Variables globales](./globals) pour connaître les éléments disponibles dans chaque script sans appel à `require`, puis les [Événements](./events) pour connaître les fonctions que le jeu appelle dans le script. Lorsqu’un appel provoque une erreur et arrête le script, la page [Contexte et autorisations](./context-and-permissions) permet généralement d’en comprendre la cause.

## Principes de base des scripts [#script-basics]

| Page | Contenu |
| --- | --- |
| [Variables globales](./globals) | Variables globales disponibles dès le lancement du script, Bound Objects, modules et bibliothèque standard. |
| [Événements](./events) | Fonctions d’événement de Unity et du jeu, ordre de démarrage, limites de temps et erreurs. |
| [Composant de script Lua](./lua-behaviour) | Variable globale `Script` et appels à d’autres scripts. |
| [Contexte et autorisations](./context-and-permissions) | Joueurs qui exécutent le script, éléments qu’il peut modifier, appels réservés au propriétaire et erreurs d’accès. |

## API du jeu [#game-apis]

| Page | Contenu |
| --- | --- |
| [PlayerAPI](./player-api) | Joueurs, paramètres de base, déplacements et contrôle de la cinématique inverse (IK). |
| [AvatarAPI](./avatar-api) | Avatars, os, paramètres de l’Animator et images. |
| [InstancesAPI](./instances-api) | Instance actuelle. |
| [SpawnableAPI](./spawnable-api) | Props. |
| [WorldAPI](./world-api) | Monde actuel. |
| [DebugAPI](./debug-api) | Gizmos en jeu. |
| [Storage](./storage) | Stockage persistant local. |

## Liaisons [#bindings]

| Page | Contenu |
| --- | --- |
| [Catalogue des liaisons](./bindings) | Comportement des types Unity en Lua, objets des API du jeu, recherche de composants et modules `System`, `CVR` et `TextMeshPro`. |
| [Liaisons UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` et `UnityEngine.UI`. |
| [Liaisons CCK et RCC](./bindings-cck) | `CVR.CCK` et `RCC`. |
