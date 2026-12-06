---
title: "Référence de l’API Lua"
description: "Répertoire des variables globales, des événements, des API du jeu, du stockage et des liaisons Lua de ChilloutVR, avec le modèle d’autorisation."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Cette référence recense tout ce qu’un script Lua peut appeler dans ChilloutVR. Pour prendre en main l’API, consultez d’abord la page [Variables globales](./globals) pour repérer les éléments dont chaque script dispose sans appel à `require`, puis la page [Événements](./events) pour connaître les fonctions que le jeu appelle dans le script. Lorsqu’un appel lève une exception dont la cause n’est pas claire, la page [Contexte et autorisations](./context-and-permissions) permet généralement d’en trouver l’origine.

## Principes de base des scripts [#script-basics]

| Page | Contenu |
| --- | --- |
| [Variables globales](./globals) | Variables globales préenregistrées, modules et fonctions utilitaires. |
| [Événements](./events) | Fonctions d’événement de Unity et de CVR. |
| [Composant de script Lua](./lua-behaviour) | La variable globale `Script` et les appels à d’autres scripts. |
| [Contexte et autorisations](./context-and-permissions) | Le contrôle d’accès selon quatre axes pour chaque membre exposé par une enveloppe. |

## API du jeu [#game-apis]

| Page | Contenu |
| --- | --- |
| [PlayerAPI](./player-api) | Joueurs, paramètres de base, déplacements et réglages de cinématique inverse (IK). |
| [AvatarAPI](./avatar-api) | Avatars, os, paramètres d’Animator et images. |
| [InstancesAPI](./instances-api) | L’instance actuelle. |
| [SpawnableAPI](./spawnable-api) | Les props. |
| [WorldAPI](./world-api) | Le monde actuel. |
| [DebugAPI](./debug-api) | Les gizmos en jeu. |
| [Storage](./storage) | Le stockage persistant local. |

## Liaisons [#bindings]

| Page | Contenu |
| --- | --- |
| [Catalogue des liaisons](./bindings) | Fonctionnement des enveloppes, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` et fonctions utilitaires des composants. |
| [Liaisons UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` et `UnityEngine.UI`. |
| [Liaisons CCK et RCC](./bindings-cck) | `CVR.CCK` et `RCC`. |
