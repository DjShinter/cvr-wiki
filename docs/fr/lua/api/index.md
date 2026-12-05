---
title: "Référence de l’API Lua"
description: "Index de l’API Lua de ChilloutVR, avec les variables globales, les événements, les API du jeu, le stockage, les liaisons et le modèle d’autorisations."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Cette référence couvre les fonctions accessibles depuis un script Lua dans ChilloutVR. Si vous débutez, consultez d’abord les [variables globales](./globals) pour savoir ce que chaque script reçoit sans appeler `require`, puis les [événements](./events) pour connaître les fonctions que le jeu appelle dans votre script. Si un appel lève une exception et que vous cherchez à comprendre pourquoi, consultez [Contexte et autorisations](./context-and-permissions).

## Bases des scripts

| Page | Contenu |
| --- | --- |
| [Variables globales](./globals) | Variables globales préenregistrées, modules et fonctions utilitaires. |
| [Événements](./events) | Fonctions d’événement de Unity et de CVR. |
| [Composant de script Lua](./lua-behaviour) | La variable globale `Script` et les appels à d’autres scripts. |
| [Contexte et autorisations](./context-and-permissions) | Le contrôle d’accès selon quatre axes pour chaque membre exposé par une enveloppe. |

## API du jeu

| Page | Contenu |
| --- | --- |
| [PlayerAPI](./player-api) | Joueurs, paramètres de base, déplacements et réglages de cinématique inverse (IK). |
| [AvatarAPI](./avatar-api) | Avatars, os, paramètres d’Animator et images. |
| [InstancesAPI](./instances-api) | L’instance actuelle. |
| [SpawnableAPI](./spawnable-api) | Les props. |
| [WorldAPI](./world-api) | Le monde actuel. |
| [DebugAPI](./debug-api) | Les gizmos en jeu. |
| [Storage](./storage) | Le stockage persistant local. |

## Liaisons

| Page | Contenu |
| --- | --- |
| [Catalogue des liaisons](./bindings) | Fonctionnement des enveloppes, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` et fonctions utilitaires des composants. |
| [Liaisons UnityEngine](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` et `UnityEngine.UI`. |
| [Liaisons CCK et RCC](./bindings-cck) | `CVR.CCK` et `RCC`. |
