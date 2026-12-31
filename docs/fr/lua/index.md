---
title: "Écriture de scripts Lua"
description: "ChilloutVR exécute les scripts Lua des avatars, des props et des mondes avec une version modifiée de l’interpréteur MoonSharp. Le composant CVR Lua ClientBehaviour permet de leur associer un script."
tags: [lua, overview]
sourceHash: "cc44eca42811"
---

ChilloutVR exécute les scripts [Lua](https://lua.org/about.html) avec une version modifiée de l’interpréteur [MoonSharp](https://moonsharp.org). Écrivez un fichier `.lua`, associez-le à un avatar, à un prop ou à un monde avec le composant `CVR Lua ClientBehaviour`, puis envoyez le contenu à l’aide du CCK. Lua convient aux petits comportements qui réagissent aux joueurs et aux événements, comme une porte qui s’ouvre pour son propriétaire, un prop qui suit le joueur ou un monde qui mémorise un réglage.

## Conditions d’exécution des scripts [#where-scripts-run]

L’exécution des scripts est réservée aux joueurs qui choisissent l’une des branches Steam public-scripting, qui suit la version stable, ou public-nightly. La branche public, sélectionnée par défaut, retire les composants Lua de tous les contenus. Vérifiez donc que le contenu reste fonctionnel sans son script.

Chaque joueur exécute sa propre copie du script sur son ordinateur. Le build actuel du jeu ne prend pas en charge les communications réseau en Lua, de sorte que les copies exécutées sur des ordinateurs différents ne peuvent pas communiquer entre elles. Les joueurs qui exécutent le script dépendent du type de contenu.

| Contenu | Joueurs qui exécutent le script |
| --- | --- |
| Avatar | Par défaut, seul le joueur qui porte l’avatar. Désactivez l’option « Run only for Avatar's Wearer » du composant pour que chaque client qui charge l’avatar exécute le script. |
| Prop | Par défaut, seul le joueur qui a fait apparaître le prop. Désactivez l’option « Run only for Prop's Spawner » pour que chaque client qui charge le prop exécute le script. |
| Monde | Tous les joueurs du monde. |

Les joueurs peuvent aussi bloquer les scripts des avatars et des props avec le filtre Scripts dans les paramètres de filtre de contenu. Par défaut, seuls les scripts des avatars portés par des amis et des props qu’ils ont fait apparaître s’exécutent, les propres contenus du joueur étant traités comme ceux d’un ami. Ce filtre ne permet pas de bloquer les scripts de monde. La page [Contexte et autorisations](/lua/api/context-and-permissions/) détaille ces règles.

## Fonctionnalités accessibles aux scripts [#what-a-script-can-do]

Un script définit des fonctions que le jeu appelle lors d’événements Unity tels que `Start`, `Update` et les collisions, ou d’événements de jeu comme l’arrivée d’un joueur, le chargement d’un avatar ou un changement de connexion à l’instance. Ces fonctions utilisent les API globales du jeu (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), le stockage persistant local via `Storage` et les types Unity et CCK chargés avec `require(...)`.

Un script peut lire presque tout ce qui se trouve dans la scène. Il ne peut modifier les propriétés que des objets appartenant à son propre contenu, et la plupart des méthodes qui effectuent des modifications sont soumises à la même limite. Quelques opérations fonctionnent aussi sur d’autres contenus, notamment `AudioSource.Play`, `Rigidbody.AddForce`, la modification de matériaux via `renderer.material` et les appels à d’autres scripts. Certains appels sont réservés au propriétaire du contenu ou à un seul type de contenu. Un appel non autorisé déclenche une erreur qui arrête le script. Aucun message ne s’affiche pour les joueurs, mais l’erreur figure dans le journal du jeu ou dans la console Lua du menu principal.

Les scripts ne peuvent pas intercepter les erreurs, car `pcall` et `xpcall` sont indisponibles. Vérifiez donc les valeurs avant de les utiliser, par exemple avec `IsValid`. Un script arrêté le reste jusqu’au prochain chargement du contenu. L’interpréteur suit la version Lua 5.2. Utilisez la bibliothèque `bit32` à la place des opérateurs bit à bit de Lua 5.3. La page [Variables globales](/lua/api/globals#standard-library) répertorie les fonctions disponibles de la bibliothèque standard.

Le nom *Lua* reprend le mot portugais pour « lune ». Il ne s’agit pas d’un sigle.

## Pages de démarrage et de référence [#start-here]

| Page | Contenu |
| --- | --- |
| [Premiers pas avec Lua](/lua/getting-started/) | Configuration de VSCode pour un projet CCK. |
| [Premier script](/lua/hello-world/) | Écriture, envoi et test d’un prop qui affiche « Hello, world! ». |
| [Référence de l’API](/lua/api/) | Variables globales, événements, API du jeu, liaisons et autorisations. |
| [Consignes de sécurité](/lua/security/) | Ce qu’un script côté client peut protéger et les limites de cette protection. |
| [Écriture de scripts assistée par IA](/lua/ai-assisted-authoring/) | Utilisation des API réellement disponibles dans les scripts écrits par un LLM. |

## Exemples et recettes [#examples-and-recipes]

Les [exemples](/lua/examples/) proposent des scripts complets et leur configuration, du lancer de rayon et du stockage persistant à la génération de maillages en jeu. Les [recettes](/lua/recipes/) fournissent de courts extraits pour les tâches courantes. L’[historique des modifications](/lua/changelog/) recense les changements apportés à l’API d’une version du jeu à l’autre.
