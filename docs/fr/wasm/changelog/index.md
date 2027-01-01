---
title: Historique des modifications du CCK WASM
description: Historique complet du CCK WASM de CVR, de la première préversion de test à 4.0.3-Preview.2-WASM, vérifié à partir des paquets publiés.
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

Cette page recense toutes les versions du CCK WASM de CVR publiées sur la branche de test privé, des séries `Preview.N-WASM.M` et `Release-WASM.M` aux séries `4.0.2 Preview.N` et `4.0.3` (la plus récente étant `4.0.3-Preview.2-WASM`). La refonte des liaisons dans 4.0.2 Preview.3 rend incompatibles les contenus compilés précédemment. Consultez l’entrée correspondante avant toute mise à jour.

Chaque entrée présente les modifications annoncées par l’équipe, avec leur identifiant de build Steam lorsqu’il est disponible. Les clés des branches Steam sont masquées, mais les noms de branche et les identifiants de build sont conservés. Les mentions **[vérifié]** et **[non annoncé]** signalent des observations issues de la comparaison entre les paquets et les messages de l’équipe.

## Versions [#versions]

| Page | Versions couvertes |
| --- | --- |
| [Versions 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (la plus récente) |
| [Versions 4.0.2](./4-0-2.md) | Preview.1 à Preview.3-Wasm.44 |
| [Versions 4.0.1](./4-0-1.md) | Release-WASM.35 à Release-WASM.38 |
| [Versions Release 4.0.0](./4-0-0-release.md) | Release-WASM.28 à Release-WASM.34 |
| [Versions Preview 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 à Preview.27-WASM.27 |

## Principales modifications [#at-a-glance]

| Version | Identifiant de build | Changement |
| --- | --- | --- |
| Preview.11.WASM.1 | Aucun | Première publication. Téléchargement automatique du module Wasm et appels de méthodes dans WASM via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | Aucun | Tests locaux, correction des tests en Play Mode et ajout d’une entrée de menu pour créer un WasmBehaviour. |
| Preview.11-WASM.3 | Aucun | Les appels de méthodes entre les éléments interactifs et WASM deviennent fonctionnels. |
| Preview.11-WASM.4 | 20022802 | Intégration des modifications de develop et correction de l’initialisation de `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Prise en charge des événements `OnBecameVisible/Invisible` et ajout de `GetPosition/GetRotation` à LocalPlayer. |
| Preview.11-WASM.6 | Aucun | Correction de la corruption des données de lightmap lors de la compilation des mondes. Ajout d’un descripteur de projet et possibilité de prise en charge de Linux. |
| Preview.12-WASM.8 | Aucun | Publication du composant `CCKWasmProjectDescriptor`. Option de journalisation détaillée de la compilation Wasm. |
| Preview.12-WASM.9 | Aucun | Nouvelle génération des liaisons. |
| Preview.12-WASM.10 | (NAK 20249206) | Propriétés de LocalPlayer accessibles via `Get/Set`. Corrections du générateur de code source. |
| Preview.12-WASM.12 | Aucun | Événements de portail et liaisons de `CustomRenderTexture`, `Texture2DArray` et `Texture3D`. Initialisation des WasmBehaviours sans réflexion. |
| Preview.12-WASM.13 | 20599241 | Correction de la sérialisation des types `List<Object>` et `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Ajout du système d’autorisations.** Les exceptions de liaison sont transmises à la VM. Sérialisation des structures. |
| Preview.12-WASM.15 | Aucun | Le module WASM exclut les attributs de l’éditeur lorsque le symbole `UNITY_EDITOR_ATTRIBUTES` n’est pas défini. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` prend en charge `Instantiate`, `AddComponent` et `GetComponent`. API CVR Input. Création de dossiers avec FileStorage. |
| Preview.13-WASM.17 | 20940079 | Correction des commandes VR et d’un pointeur de fichier nul dans FileStorage. |
| Preview.13-WASM.18 | 21097861 | Liaisons de `GraphicsBuffer`, `GeometryUtility` et `CVRCamera`. Symboles de compilation des scripts selon le contexte de contenu. |
| Preview.13-WASM.18.1 | Aucun | Résolution d’un conflit d’assembly Newtonsoft.Json. |
| Preview.16-WASM.18.1 | Aucun | Correction de l’envoi de contenu dans les versions Unity 2022. |
| Preview.16-WASM.19 | Aucun | Ajout de `Unity.Mathematics`. Types sérialisables répartis sur plusieurs déclarations partielles. Comportements sans réflexion. |
| Preview.16-WASM.20 | Aucun | Prise en charge des chaînes d’héritage jusqu’à WasmBehaviour et corrections de `Object.Instantiate` sans réflexion. |
| Preview.16-WASM.20.1 | Aucun | Correction des événements de jeu. |
| Preview.16-WASM.20.2 | Aucun | Correction de l’ensemble des événements WasmBehaviour. |
| Preview.16-WASM.21 | Aucun | Refonte de la sérialisation et ajout d’un environnement de test. Sérialisation des UnityEvent sur les WasmBehaviours. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** L’accès à Username et UserId requiert une autorisation d’accès à l’identité. Refonte du gestionnaire de références. Le budget d’instructions laisse place à l’interruption par époque. |
| Preview.27-WASM.23 | 22724834 | API pour exclure des calques des collisions des props. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` pour interroger le contexte. Journalisation des exceptions de liaison côté Unity. |
| Preview.27-WASM.25 | 22791065 | LocalPlayer reçoit les méthodes `IgnoreCollision`, `SetHeadHiddenCamera` et `Respawn`. API WorldSettings. Suppression des implémentations vides inutilisées des autorisations de FileStorage. |
| Preview.27-WASM.26 | 22792582 | Ajout de `SetPositionAndRotation` et `SignalDiscontinuity` à LocalPlayer. Méthodes de Networking pour obtenir l’heure du serveur. |
| Preview.27-WASM.27 | 22810120 | **Changement incompatible.** Les propriétés des API CVR deviennent des méthodes `Get*()`. Mise en service des liaisons de `CVR.Avatar`. Username devient accessible sans autorisation d’accès à l’identité. |
| Release-WASM.28 | Aucun | **Premier CCK WASM publié sous la mention Release.** Toutes les exceptions sont encapsulées dans `ScriptException`, avec le fichier et le numéro de ligne dans le code source, un aperçu de la ligne en cause et la pile d’appels par image. Le module d’exécution passe de la version 0.0.65 à 0.0.66. |
| Release-WASM.29 | Aucun | Correction de la gestion des exceptions qui échouait dans les projets contenant beaucoup de code. Le module d’exécution passe de 0.0.66 à 0.0.67. |
| Release-WASM.30 | Aucun | Correction du fonctionnement des types mathématiques de Unity. Le module d’exécution passe de 0.0.67 à 0.0.68. |
| Release-WASM.31 | 23402374 | **Premier changement de l’API exposée depuis .28.** Liaisons de `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` et de l’attribut `RequireComponent`. Refonte de la redirection des événements Unity vers les propriétés du Behaviour cible. Le module d’exécution passe de 0.0.68 à 0.0.71. |
| Release-WASM.32 | Aucun | **La version de base du CCK passe de 4.0.0 à 4.0.1.** Refonte du sérialiseur, qui gère correctement les faux nuls de Unity. Les références sont désormais encapsulées dans `.Value`. Nouveau générateur de noms de fichier de préversion (`PreviewNumber`). Correction du libellé de `CVRLineRendererHelper` dans `[AddComponentMenu]`. Le module d’exécution passe de 0.0.71 à 0.0.72. |
| Release-WASM.33 | Aucun | **Correctif.** Dans le sérialiseur, le `return` sur une valeur nulle est devenu un `continue`. Les listes étaient tronquées au premier élément nul, ce qui corrompait les données sauvegardées sans avertissement. Le processeur de compilation sérialise au préalable chaque `WasmBehaviour` une seule fois dans un dictionnaire au lieu de répéter cette opération pour chaque cible. Modification limitée à l’éditeur du CCK. Le module d’exécution reste en version 0.0.72. |
| Release-WASM.34 | Aucun | La sérialisation des `AnimationCurve` et `Gradient` dans un `WasmBehaviour` préserve leurs références. Le module d’exécution passe de 0.0.72 à 0.0.73. |
| Release-WASM.35 | Aucun | Le nom du fichier porte désormais la version `4.0.1`. Le processeur de compilation conserve le composant d’origine jusqu’à la réaffectation des références. Correction de l’indice des champs UnityEvent. |
| Release-WASM.36 | Aucun | **Changement incompatible dans le code source.** Les membres de `LocalPlayer` qui gèrent les déplacements passent dans la nouvelle API `LocalPlayer.CharacterController` (environ 140 membres). Module d’exécution en version 0.0.75. |
| Release-WASM.38 | Aucun | **Changement incompatible dans le code source.** Scission de `BufferReaderWriter` en `BufferReader` et `BufferWriter`, avec un nouveau format de données réseau. Budget réseau multiplié par quatre. Fonctions de rappel du rendu des caméras. Suppression de `GetComponent(string)`. Module d’exécution en version 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, préfixe `CCK_WASM_` dans le nom de fichier. Liaisons des menus déroulants et des champs de saisie TMP, ainsi que de `Selectable`, `Slider` et `Toggle` dans UGUI. Suppression des anciennes fonctions hôtes de `LocalPlayer`. Ajout de `CVRContentPlacard`. Renforcement de la sécurité de FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Modification limitée au CCK. Le mode de sérialisation Force Text n’est plus nécessaire à la compilation des mondes. Le clonage des données d’éclairage prend en charge les scènes binaires. |
| 4.0.2 Preview.3 | 25084587 | **Changement incompatible dû à la refonte des liaisons.** Liaisons distinctes pour les mondes et les props, renommage de toutes les fonctions hôtes, chaînes UTF-8, références avec numéro de version, budget de temps de calcul, garde-fous et liaison Wasmtime compilée par CVR. Les contenus déjà envoyés doivent être recompilés. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Changement incompatible pour les props.** `GameObject.AddComponent` est désormais réservé aux mondes. Retour de `RenderParams` pour les mondes uniquement. Correction de `TriggerScriptEvent` avec un objet en argument. Module d’exécution en version 0.0.86. |
| 4.0.3-Preview.2-WASM | Non consigné | CCK 4.0.3, liaisons inchangées. Entrées d’expression et validation du suivi du visage, vérification d’Update Mode sur l’Animator, nouveaux types de Parameter Stream, gestion plus stricte des erreurs de compilation WASM et refonte de FileStorage limitée à la version du CCK. Le module d’exécution reste en version 0.0.86. |

Toutes les versions `Preview.27-WASM.2x` ont été publiées sur la branche Steam `feature_wasm`. Les versions antérieures remontent à la période précédant le regroupement des publications sur cette branche. `Release-WASM.28` est la première version dont le nom de fichier abandonne le préfixe `Preview.N` (`CCK_4.0.0_Release-WASM.28.unitypackage`). La mention de préversion disparaît alors que les API sont encore en cours de conception. À partir de Release-WASM.35, le nom de fichier porte le numéro `4.0.1`. La série 4.0.2 reprend la mention de préversion sous la forme `CCK_WASM_4.0.2_Preview.N.unitypackage`, puis `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. L’équipe n’a publié aucune note de version à partir de Release-WASM.34. Les entrées correspondantes reposent donc entièrement sur le contenu des paquets. L’archive ne contient aucun paquet `Release-WASM.37`.

## Versions du client sans nouveau CCK [#client-builds-without-a-cck]

Ces versions du client `feature_wasm` ont été annoncées sans nouveau paquet CCK. La colonne CCK indique le paquet prévu pour chaque version.

| Date de publication | Identifiant de build | CCK | Changement |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Journalisation plus lisible de l’initialisation de WasmVM. Chargement expérimental des modules depuis le cache sous Wine et Proton. Si l’instanciation d’un WasmBehaviour échoue, seul ce comportement est désormais désactivé, au lieu de la VM entière. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Sérialisation des tableaux, listes, énumérations et WasmBehaviours au même titre que dans Unity. Les WasmBehaviours doivent désormais être `partial` et être recompilés. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Correction d’un ajout incorrect du joueur local par `GetAllPlayers`. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Le filtrage des composants et des UnityEvent s’effectue désormais à chaque appel à `Object.Instantiate`. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Correction d’un important ralentissement lors de la création d’enveloppes pour des milliers de composants dans le système de contextes de script. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | La portée des objets transmis en paramètres aux méthodes fait désormais l’objet d’une vérification. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Les objets Unity créés en jeu (par un constructeur ou `Object.Instantiate`) sont détruits avec le contenu. Un deuxième build publié le même jour étend ce comportement à `.materials` et `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Possibilité de remplacer les autorisations de liaison au niveau de chaque membre. Correction des liaisons de `GetComponent` dans le contexte de propriétaire Any. Les liaisons en lecture seule de `Transform` et `Camera` sont accessibles dans la portée Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Mise à jour à la dernière version nocturne. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Mise à jour à la dernière version nocturne et accélération de la correspondance entre les objets et leurs indices dans la VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Mise à jour à la dernière version stable. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Mise à jour à la dernière version stable. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synchronisation avec la branche publique de scripts. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Compilation avec GS2, ce qui empêche de rejoindre des joueurs sur une autre branche. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Recompilation avec les dernières modifications de develop (GS2). L’écran de démarrage de Unity s’affiche. |
| 2026-11-24 | Non publié | 4.0.2 Preview.3-Wasm.44 | Synchronisation avec `public-scripting` pour GS2. Les contenus compilés avant la refonte des liaisons en 4.0.2 doivent être recompilés. |
| 2026-11-27 | Non publié | 4.0.2 Preview.3-Wasm.44 | Synchronisation avec la dernière version nocturne. Liaisons WASM Unity 2022 temporaires pour les API supprimées lors du passage du client à Unity 6. |

## Versions du client public-scripting [#public-scripting-client-builds]

Ces versions du client `public-scripting` sont sorties sans nouveau paquet CCK ni annonce de l’équipe. Chaque entrée décrit donc les changements constatés dans le build du jeu lui-même.

### 2027-01-01 [#2027-01-01]

Le build 27823568 conserve la même API WASM et le CCK 4.0.3-Preview.2-WASM. Voir les [correctifs audio de la version 2026.6.1](/releases/2026-6-0#hotfix-202661).

### 2026-12-31 [#2026-12-31]

Build 27800895, à utiliser avec le CCK 4.0.3-Preview.2-WASM. Les liaisons restent identiques. Le filtre de contenu Scripts retire désormais les scripts WASM des avatars et des props sur les clients qui les filtrent. Les méthodes de lecture des points de l’avatar tiennent compte du Lookalike du joueur distant. Voir les [versions 4.0.3](./4-0-3.md#game-build-27800895).

### 2026-12-20 [#2026-12-20]

Build 27542724, à utiliser avec le CCK 4.0.3-Preview.2-WASM. La liaison de `AudioSource.SetSpatializerFloat` a été retirée et les accesseurs en écriture de `priority` et `spatialize` sont désormais réservés aux mondes. Voir les [versions 4.0.3](./4-0-3.md#game-build-27542724).

## Notes [#notes]

Les sections **Annonce de l’équipe** citent les annonces du canal de test privé de CVR telles qu’elles ont été publiées à la sortie des versions. Il n’existe aucun historique officiel des modifications du CCK WASM. Ces annonces constituent la seule trace chronologique.

Les mentions **[vérifié]**, **[non annoncé]** et **[correction]** distinguent les observations issues de l’examen des builds publiés et de la version actuelle du jeu de celles tirées des annonces. En cas de divergence entre une annonce et le contenu du paquet, le contenu fait foi et l’écart est signalé. Les clés des branches Steam sont volontairement omises. Les noms de branche (`WASM`, `NAK`, `feature_wasm`) et les identifiants de build sont conservés.

## Ressources complémentaires [#related]

La page [Conventions de l’API](../api-conventions.md) décrit l’état de l’API à l’issue de ces refontes, la page [Architecture](../architecture.md) présente l’environnement d’exécution actuel et le [validateur](../validator.mdx) permet de vérifier un script de manière interactive par rapport à l’état de référence actuel de l’API exposée.
