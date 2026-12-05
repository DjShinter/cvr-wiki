---
title: Historique des modifications du CCK WASM
description: Historique complet du CCK WASM de CVR, de la première version de test à 4.0.3-Preview.2-WASM, vérifié à partir des paquets publiés.
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

Vous trouverez ici toutes les versions du CCK WASM de CVR publiées sur la branche de test privé, des versions `Preview.N-WASM.M` et `Release-WASM.M` aux versions `4.0.2 Preview.N` et `4.0.3`, dont la plus récente est `4.0.3-Preview.2-WASM`. La refonte des liaisons dans 4.0.2 Preview.3 rend les contenus déjà compilés incompatibles. Consultez cette entrée avant de mettre à jour le CCK.

Chaque entrée reprend les changements annoncés par l’équipe et l’identifiant de build Steam quand il est connu. Les clés des branches Steam sont masquées. Les noms de branche et les identifiants de build sont conservés. Les mentions **[Vérifié]** et **[Non annoncé]** signalent des observations faites en comparant les paquets aux messages de l’équipe.

## Versions

| Page | Versions couvertes |
| --- | --- |
| [Versions 4.0.3](./4-0-3.md) | 4.0.3-Preview.2-WASM (la plus récente) |
| [Versions 4.0.2](./4-0-2.md) | Preview.1 à Preview.3-Wasm.44 |
| [Versions 4.0.1](./4-0-1.md) | Release-WASM.35 à Release-WASM.38 |
| [Versions Release 4.0.0](./4-0-0-release.md) | Release-WASM.28 à Release-WASM.34 |
| [Versions Preview 4.0.0](./4-0-0-preview.md) | Preview.11.WASM.1 à Preview.27-WASM.27 |

## Principaux changements

| Version | Identifiant de build | Changement |
| --- | --- | --- |
| Preview.11.WASM.1 | Aucun | Première version. Téléchargement automatique du module Wasm et appel de méthodes WASM via `[ExternallyVisible]`. |
| Preview.11-WASM.2 | Aucun | Tests locaux et correction des tests en Play Mode. Ajout d’une entrée de menu pour créer un WasmBehaviour. |
| Preview.11-WASM.3 | Aucun | Les appels de méthode entre les éléments interactifs et WASM fonctionnent. |
| Preview.11-WASM.4 | 20022802 | Intégration des changements de develop et correction de l’initialisation de `WasmScriptingBridge`. |
| Preview.11-WASM.5 | 20023329 | Raccordement des événements `OnBecameVisible/Invisible`. Ajout de `GetPosition/GetRotation` à LocalPlayer. |
| Preview.11-WASM.6 | Aucun | La compilation des mondes ne corrompt plus les données de lightmap. Ajout d’un descripteur de projet et prise en charge possible de Linux. |
| Preview.12-WASM.8 | Aucun | Ajout du composant `CCKWasmProjectDescriptor` et d’une option pour détailler la sortie de compilation Wasm. |
| Preview.12-WASM.9 | Aucun | Régénération des liaisons. |
| Preview.12-WASM.10 | (NAK 20249206) | Accès aux propriétés de LocalPlayer via `Get/Set`. Corrections du générateur de code source. |
| Preview.12-WASM.12 | Aucun | Événements de portail et liaisons de `CustomRenderTexture`, `Texture2DArray` et `Texture3D`. Initialisation de WasmBehaviour sans réflexion. |
| Preview.12-WASM.13 | 20599241 | Correction de la sérialisation de `List<Object>` et de `List<WasmBehaviour>`. |
| Preview.12-WASM.14 | 20599241 | **Introduction du système d’autorisations.** Transmission des exceptions de liaison à la VM et sérialisation des structures. |
| Preview.12-WASM.15 | Aucun | Les attributs d’éditeur sont exclus du module WASM, sauf si le symbole `UNITY_EDITOR_ATTRIBUTES` est défini. |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` prend en charge `Instantiate`, `AddComponent` et `GetComponent`. API CVR Input et création du dossier FileStorage. |
| Preview.13-WASM.17 | 20940079 | Correction des commandes VR et d’un pointeur de fichier nul dans FileStorage. |
| Preview.13-WASM.18 | 21097861 | Liaisons de `GraphicsBuffer`, `GeometryUtility` et `CVRCamera`. Symboles de préprocesseur selon le contexte de contenu. |
| Preview.13-WASM.18.1 | Aucun | Correction d’un conflit d’assembly Newtonsoft.Json. |
| Preview.16-WASM.18.1 | Aucun | Correction de l’envoi de contenu avec Unity 2022. |
| Preview.16-WASM.19 | Aucun | Ajout de `Unity.Mathematics`. Types sérialisables répartis sur plusieurs déclarations partielles. Comportements sans réflexion. |
| Preview.16-WASM.20 | Aucun | Chaînes d’héritage jusqu’à WasmBehaviour et corrections de `Object.Instantiate` sans réflexion. |
| Preview.16-WASM.20.1 | Aucun | Correction des événements du jeu. |
| Preview.16-WASM.20.2 | Aucun | Correction de tous les événements WasmBehaviour. |
| Preview.16-WASM.21 | Aucun | Refonte de la sérialisation et ajout d’un cadre de test. Sérialisation de UnityEvent sur les WasmBehaviours. |
| Preview.22-WASM.22 | 22346714 | **API `WorldPermissions`.** Autorisation d’accès à l’identité pour Username et UserId. Refonte du gestionnaire de références. Remplacement du budget d’instructions par l’interruption par époque. |
| Preview.27-WASM.23 | 22724834 | API des calques exclus des collisions pour les props. |
| Preview.27-WASM.24 | 22727107 | API `WasmUtils` pour interroger le contexte. Journalisation des exceptions de liaison côté Unity. |
| Preview.27-WASM.25 | 22791065 | Ajout de `IgnoreCollision`, `SetHeadHiddenCamera` et `Respawn` à LocalPlayer. API WorldSettings. Retrait des implémentations vides inutilisées des autorisations FileStorage. |
| Preview.27-WASM.26 | 22792582 | Ajout de `SetPositionAndRotation` et `SignalDiscontinuity` à LocalPlayer. Méthodes d’accès à l’heure du serveur dans Networking. |
| Preview.27-WASM.27 | 22810120 | **Changement incompatible.** Les propriétés des API CVR deviennent des méthodes `Get*()`. Les liaisons de `CVR.Avatar` sont actives. Username ne nécessite plus l’autorisation d’accès à l’identité. |
| Release-WASM.28 | Aucun | **Premier CCK WASM portant la mention Release.** Toutes les exceptions sont enveloppées dans `ScriptException`, avec le fichier source, le numéro et un aperçu de la ligne en cause, ainsi que la pile d’appels par image. Le module d’exécution passe de 0.0.65 à 0.0.66. |
| Release-WASM.29 | Aucun | Correction de la gestion des exceptions dans les projets volumineux. Le module d’exécution passe de 0.0.66 à 0.0.67. |
| Release-WASM.30 | Aucun | Correction des types mathématiques de Unity. Le module d’exécution passe de 0.0.67 à 0.0.68. |
| Release-WASM.31 | 23402374 | **Premier changement de l’API exposée depuis .28.** Liaisons de `JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit` et de l’attribut `RequireComponent`. Refonte de la redirection des événements Unity vers les propriétés du Behaviour cible. Le module d’exécution passe de 0.0.68 à 0.0.71. |
| Release-WASM.32 | Aucun | **La version de base du CCK passe de 4.0.0 à 4.0.1.** Le sérialiseur gère les faux nuls de Unity et les références passent par une enveloppe `.Value`. Nouveau générateur de noms de fichiers de préversion (`PreviewNumber`). Correction du libellé de `CVRLineRendererHelper` dans l’attribut `[AddComponentMenu]`. Le module d’exécution passe de 0.0.71 à 0.0.72. |
| Release-WASM.33 | Aucun | **Correctif.** Dans le sérialiseur, le `return` au premier élément nul devient un `continue`. Les listes étaient tronquées à cet élément et les données sauvegardées étaient corrompues sans avertissement. Le processeur de compilation présérialise chaque `WasmBehaviour` une seule fois dans un dictionnaire, au lieu de le faire séparément pour chaque cible. Le changement concerne uniquement l’éditeur du CCK. Le module d’exécution reste en version 0.0.72. |
| Release-WASM.34 | Aucun | Les références à `AnimationCurve` et `Gradient` sont conservées lors de la sérialisation de `WasmBehaviour`. Le module d’exécution passe de 0.0.72 à 0.0.73. |
| Release-WASM.35 | Aucun | Le nom du fichier passe à `4.0.1`. Le processeur de compilation conserve le composant d’origine jusqu’à la réaffectation des références. Correction de l’indice des champs UnityEvent. |
| Release-WASM.36 | Aucun | **Changement incompatible dans le code source.** Les membres de déplacement de `LocalPlayer` passent dans la nouvelle API `LocalPlayer.CharacterController` (environ 140 membres). Module d’exécution 0.0.75. |
| Release-WASM.38 | Aucun | **Changement incompatible dans le code source.** `BufferReaderWriter` est scindé en `BufferReader` et `BufferWriter`, avec un nouveau format de données réseau. Le budget réseau est multiplié par quatre. Ajout des rappels de rendu des caméras et suppression de `GetComponent(string)`. Module d’exécution 0.0.81. |
| 4.0.2 Preview.1 | 24425111 | CCK 4.0.2, avec `CCK_WASM_` dans le nom du fichier. Liaisons des menus déroulants et champs de saisie TMP, et de `Selectable`, `Slider` et `Toggle` pour UGUI. Suppression des anciennes fonctions hôtes `LocalPlayer`. Ajout de `CVRContentPlacard` et renforcement des contrôles de FileStorage. |
| 4.0.2 Preview.2 | 25082814 | Changements limités au CCK. Vous pouvez compiler les mondes sans le mode de sérialisation Force Text. Les données d’éclairage des scènes binaires peuvent être clonées. |
| 4.0.2 Preview.3 | 25084587 | **Changement incompatible avec la refonte des liaisons.** Éditeurs de liens distincts pour les mondes et les props, renommage de toutes les fonctions hôtes, chaînes UTF-8, références avec numéro de version, budget de temps de calcul, garde-fous et liaison Wasmtime compilée par CVR. Recompilez les contenus déjà envoyés. |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **Changement incompatible pour les props.** `GameObject.AddComponent` devient réservé aux mondes. `RenderParams` revient pour les mondes. Correction de `TriggerScriptEvent` avec un argument objet. Module d’exécution 0.0.86. |
| 4.0.3-Preview.2-WASM | Non consigné | CCK 4.0.3 avec les mêmes liaisons. Entrées d’expression et validation du suivi du visage, contrôle d’Update Mode sur l’Animator, nouveaux types de Parameter Stream et meilleure détection des erreurs de compilation WASM. Refonte de FileStorage dans le CCK uniquement. Le module d’exécution reste en version 0.0.86. |

Toutes les versions `Preview.27-WASM.2x` sont sorties sur la branche Steam `feature_wasm`. Les versions antérieures précèdent le regroupement sur cette branche. `Release-WASM.28` abandonne pour la première fois le préfixe `Preview.N` dans le nom du fichier (`CCK_4.0.0_Release-WASM.28.unitypackage`). Le nom perd la mention de préversion alors que les API sont encore en cours de conception. À partir de Release-WASM.35, le nom de fichier comporte `4.0.1`. La série 4.0.2 reprend les noms de préversion avec `CCK_WASM_4.0.2_Preview.N.unitypackage`, puis `CCK_4.0.2_Preview.3-Wasm.44.unitypackage`. L’équipe n’a publié aucun historique à partir de Release-WASM.34. Les entrées correspondantes reposent donc entièrement sur le contenu des paquets. L’archive ne contient aucun paquet `Release-WASM.37`.

## Versions du client sans nouveau CCK

Ces versions du client `feature_wasm` ont été annoncées sans nouveau paquet CCK. La colonne CCK indique le paquet prévu pour chacune.

| Date de publication | Identifiant de build | CCK | Changement |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | Journal d’initialisation de WasmVM plus lisible. Chargement expérimental des modules depuis le cache sous Wine et Proton. Si un WasmBehaviour ne peut pas être instancié, seul ce comportement est désactivé. |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Sérialisation des tableaux, des listes, des énumérations et des WasmBehaviours comme dans Unity. Les WasmBehaviours doivent désormais être `partial` et être recompilés. |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | Correction de l’ajout incorrect du joueur local par `GetAllPlayers`. |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | Chaque appel à `Object.Instantiate` applique désormais le filtrage des composants et des UnityEvent. |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | Correction d’un fort ralentissement quand le système de contextes de script crée des enveloppes pour des milliers de composants. |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | La portée des objets passés en paramètres aux méthodes est désormais vérifiée. |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | Les objets Unity créés en jeu (par un constructeur ou `Object.Instantiate`) sont détruits avec le contenu. Une seconde version publiée le même jour en fait autant pour `.materials` et `.mesh`. |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | Possibilité de remplacer les autorisations de liaison par membre. Correction des liaisons de `GetComponent` dans le contexte de propriétaire Any. Les liaisons en lecture seule de `Transform` et de `Camera` sont ouvertes à la portée Any. |
| 2026-05-15 | 23246067 | Release-WASM.30 | Synchronisation avec la dernière version nocturne. |
| 2026-05-25 | 23391138 | Release-WASM.30 | Synchronisation avec la dernière version nocturne et recherche plus rapide de l’indice d’un objet dans la VM. |
| 2026-06-19 | 23814647 | Release-WASM.34 | Synchronisation avec la dernière version stable. |
| 2026-06-30 | 23975742 | Release-WASM.34 | Synchronisation avec la dernière version stable. |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | Synchronisation avec la branche publique de scripts. |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | Compilation avec GS2. Vous ne pouvez pas rejoindre les joueurs sur une autre branche. |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | Recompilation avec les derniers changements de develop (GS2). Affichage de l’écran de démarrage de Unity. |
| 2026-11-24 | Non publié | 4.0.2 Preview.3-Wasm.44 | Synchronisation avec `public-scripting` pour GS2. Recompilez le contenu créé avant la refonte des liaisons en 4.0.2. |
| 2026-11-27 | Non publié | 4.0.2 Preview.3-Wasm.44 | Synchronisation avec la dernière version nocturne. Liaisons WASM Unity 2022 temporaires pour les API retirées lors de la mise à niveau du client vers Unity 6. |

## Notes

Les passages **Annonce de l’équipe** reprennent les annonces publiées dans le canal de test privé de CVR à la sortie des versions. Ces messages constituent le seul historique chronologique du CCK WASM, faute de fichier officiel qui répertorie les changements.

Les mentions **[Vérifié]**, **[Non annoncé]** et **[Correction]** signalent des observations issues de l’examen des paquets publiés et de la version actuelle du jeu. En cas d’écart avec une annonce, l’entrée indique ce que contient le paquet et signale la différence. Les clés des branches Steam sont volontairement omises. Les noms de branche (`WASM`, `NAK`, `feature_wasm`) et les identifiants de build sont conservés.

## Voir aussi

Les [conventions de l’API](../api-conventions.md) décrivent l’API issue de ces refontes. La page [Architecture](../architecture.md) présente l’environnement d’exécution actuel. Le [validateur](../validator.mdx) permet de vérifier vos scripts avec l’état actuel de l’API exposée.
