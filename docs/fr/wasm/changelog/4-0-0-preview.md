---
title: Versions Preview 4.0.0
description: Versions WASM du CCK, de 4.0.0 Preview.11.WASM.1 à Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Ces versions ont été distribuées en test privé, de la première version WASM à la dernière de la série `Preview.27`. Les entrées les plus récentes figurent en bas de page.

## 4.0.0-Preview.11.WASM.1

Première version distribuée au groupe de test privé de WASM.

**Annonce de l’équipe**

Ajout du composant `CVRDataStore`, qui ne dispose d’aucune liaison et sert uniquement aux moddeurs. Ajout de `TimeSinceAFK` à `CVRParameterStream` et de `DisplayGroupDetailPage` à `CVRInteractable`. Le panneau de compilation affiche désormais un aperçu du panorama. La capture des portails a été revue pour les nouveaux panoramas avec profondeur. L’utilisation de la VRAM n’est plus vérifiée pour les mondes.

Correction de la réparation automatique des identifiants réseau en conflit dans `CVRInteractable`. La procédure d’envoi a été ajustée. Le serveur suit désormais l’état de chaque fichier et propose un nouveau point d’entrée qui prend en charge la mise à jour des variables et les envois partiels. En mode test, le contenu est désormais traité avant les événements du cycle de vie. Correction d’une erreur de l’adaptateur LTCGI avec la dernière version de LTCGI.

**WASM**

Correction des tests en Play Mode. `CVRInteractable` peut appeler une méthode WASM. Invoquez `TriggerScriptEvent` sur votre `WasmBehaviour` en lui passant le nom de la méthode. Celle-ci doit porter l’attribut `[ExternallyVisible]`. Le module WASM est désormais téléchargé automatiquement et extrait dans `%APPDATA%` (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` dans les versions suivantes).

**[Vérifié]** La version inclut Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) et les bibliothèques natives pour Windows, Linux, macOS-x64 et macOS-arm64.

## 4.0.0-Preview.11-WASM.2

**Annonce de l’équipe**

Les mondes peuvent de nouveau être testés en local et en Play Mode. Le déchargement des scènes d’origine empêchait ces tests. **WASM.** Un `MenuItem` crée un `WasmBehaviour` à partir d’un modèle de base.

## 4.0.0-Preview.11-WASM.3

**Annonce de l’équipe**

**WASM.** Mise à jour du module pour que le composant Interactable fonctionne.

## 4.0.0-Preview.11-WASM.4

Branche WASM, identifiant de build **20022802**.

**Annonce de l’équipe**

L’exécution de `EnvConfig` est retardée pour éviter un plantage lors d’un changement de plateforme cible au démarrage de l’éditeur. **WASM.** Correction possible d’un défaut d’initialisation de WASM lors de la compilation des mondes, que ce soit en test local ou lors d’un envoi normal.

**[Vérifié]** Rétablissement de l’initialisation de `WasmScriptingBridge`, à laquelle le code des événements fait référence dans les versions suivantes.

## 4.0.0-Preview.11-WASM.5

Branche WASM, identifiant de build **20023329**.

**Annonce de l’équipe**

Les événements `OnBecameVisible` et `OnBecameInvisible` sont désormais reliés au module WASM. Ajout de `LocalPlayer.GetPosition()` et de `GetRotation()`.

## 4.0.0-Preview.11-WASM.6

**Annonce de l’équipe**

Correction d’un défaut de compilation des mondes qui altérait les données des lightmaps de la scène cible. **WASM.** Ajout du composant de description du projet. Prise en charge possible de Linux, encore à tester.

## 4.0.0-Preview.12-WASM.8

D’après les archives, la version 7 n’a jamais été distribuée publiquement.

**Annonce de l’équipe**

**WASM.** Correction de `CCKWasmProjectDescriptor`. Ajoutez-le à la racine de votre contenu pour activer le débogage, forcer l’inclusion de scripts, définir des symboles de préprocesseur ou spécifier le dossier d’un projet externe. Autres correctifs pour la prise en charge de Linux. Ajout de l’option « Verbose Wasm Build ».

## 4.0.0-Preview.12-WASM.9

**Annonce de l’équipe**

**WASM.** Les liaisons ont été régénérées avec la version corrigée de `WasmBinder`. La version du module a été mise à jour.

## 4.0.0-Preview.12-WASM.10

Branche temporaire NAK, identifiant de build **20249206**.

**Annonce de l’équipe**

Ajout de `LocalPlayer.Get/SetVelocity` et des accesseurs `LocalPlayer.Get/Set` pour la position, la rotation et la vitesse.

Correction du générateur de code du sérialiseur. Les composants `WasmBehaviour` définis dans un espace de noms fonctionnent désormais. Le sérialiseur gère les propriétés automatiques d’instance. La compilation des AssetBundle n’échoue plus à cause des « unserializable types » dans la classe miroir générée.

**[Contexte]** Cette version a été distribuée temporairement sur une branche `NAK` à cause d’une régression dans la configuration de compilation de la branche WASM.

## 4.0.0-Preview.12-WASM.12

L’historique passe directement de la version 10 à la version 12.

**Annonce de l’équipe**

Ajout des événements `OnPortalCreated(Portal portal)` et `OnPortalDestroyed(Portal portal)`. Ajout de liaisons pour `CustomRenderTexture`, `Texture2DArray` et `Texture3D`.

L’initialisation de WasmBehaviour, la désérialisation et les appels de méthodes ont été revus et **peuvent désormais se passer de la réflexion** côté module. L’option `Enable Reflection` du composant de description du projet permet de la réactiver si nécessaire.

## 4.0.0-Preview.12-WASM.13

Branche WASM, identifiant de build **20599241**.

**Annonce de l’équipe**

Correction de la sérialisation de `List<Object>` et de `List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14

Branche WASM, identifiant de build **20599241** (réutilisé).

**Annonce de l’équipe**

**Introduction du système d’autorisations.** Certains usages existants ont été volontairement bloqués, comme `Instantiate` sur les props et les avatars. La plupart des incompatibilités étaient involontaires et venaient d’autorisations par défaut encore mal adaptées à certaines liaisons.

Les exceptions levées par les liaisons sont transmises au module invité, qui les lève à son tour, ce qui évite d’arrêter la VM. La sérialisation des structures, jusque-là oubliée, a été ajoutée. Correction du fonctionnement de l’attribut `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15

**Annonce de l’équipe**

Correction d’un échec de sérialisation de `sbyte`. Les attributs réservés à l’éditeur Unity (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`) sont exclus par défaut du module WASM compilé. Pour les inclure, définissez le symbole `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16

Branche WASM, identifiant de build **20913710**.

**Annonce de l’équipe**

Prise en charge de `WasmBehaviour` par `Instantiate`, `AddComponent` et `GetComponent`. Correction de `GetComponent`, qui renvoyait un objet dont le type réel ne correspondait pas à celui du composant récupéré.

**Ajout de l’API `CVRInput`.** WASM dispose de son propre module de commandes. Les scripts du monde ou de votre propre avatar peuvent définir les commandes. `FileStorage` crée désormais ses dossiers de travail.

## 4.0.0-Preview.13-WASM.17

Branche WASM, identifiant de build **20940079**.

**Annonce de l’équipe**

Les commandes VR fonctionnent de nouveau avec le module de commandes WASM. Correction de `FileStorage`, qui renvoyait un fichier avec un pointeur nul.

## 4.0.0-Preview.13-WASM.18

Branche WASM, identifiant de build **21097861**.

**Annonce de l’équipe**

Correction des liaisons de `GraphicsBuffer`, nécessaires aux shaders de calcul. Ajout de liaisons pour `GeometryUtility` et `CVRCamera`. Ajout de symboles de préprocesseur pour les contextes d’exécution des avatars, props et mondes (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**Annonce de l’équipe**

Correction d’un conflit entre l’assembly `Newtonsoft.Json` fournie avec le CCK et d’autres assemblies `Newtonsoft.Json`.

## 4.0.0-Preview.16-WASM.18.1

**Annonce de l’équipe**

Correction de l’envoi de contenu avec les versions Unity 2022.

## 4.0.0-Preview.16-WASM.19

**Annonce de l’équipe**

Ajout de `Unity.Mathematics` au module WASM. Les types sérialisables répartis sur plusieurs déclarations partielles ne font plus échouer le module. Plusieurs opérations fonctionnent désormais sans activer la réflexion.

## 4.0.0-Preview.16-WASM.20

**Annonce de l’équipe**

Les comportements qui héritent indirectement de `WasmBehaviour` fonctionnent désormais. Les correctifs permettant de se passer de la réflexion s’appliquent aussi à `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1

**Annonce de l’équipe**

Rétablissement des événements de jeu.

## 4.0.0-Preview.16-WASM.20.2

**Annonce de l’équipe**

Rétablissement de tous les événements de `WasmBehaviour`.

## 4.0.0-Preview.16-WASM.21

**Annonce de l’équipe**

La sérialisation a été revue et des tests permettent de détecter les régressions. Les événements `UnityEvent` des composants `WasmBehaviour` sont désormais sérialisés. Vous pouvez les utiliser **uniquement dans votre propre code** pour préparer des prefabs prêts à glisser dans une scène, que d’autres créateurs peuvent configurer sans connaître WASM. Les méthodes `GetComponent` qui nécessitaient encore la réflexion fonctionnent désormais sans elle.

## 4.0.0-Preview.22-WASM.22

Branche WASM, identifiant de build **22346714**.

**Annonce de l’équipe**

Ajout des événements de `ISerializableCallbackReceiver` (OnBeforeSerialize et OnAfterDeserialize).

**Ajout de l’API `WorldPermissions`.** Consultez les autorisations actuelles et demandez à les modifier une fois par session. Ajout de l’événement WasmBehaviour `OnWorldPermissionsChanged`. **`UserId` et `Username` nécessitent l’autorisation User Identity.** Le stockage de fichiers dépend des autorisations File Storage, Read Raw Files et File Storage Limit. Les fichiers du monde sont désormais stockés dans `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. Une interface permet de consulter les autorisations du monde dans le menu World Details, sous Permissions. Les mondes peuvent afficher une demande une fois par session via `WorldPermissions.RequestPermissions(...)`.

Les joueurs sur le réseau sont désormais identifiés par l’identifiant client DarkRift plutôt que par l’empreinte de leur GUID de joueur. La gestion des références par le gestionnaire d’accès WASM a été revue. **La VM est désormais limitée par l’interruption par époque de Wasmtime**, ce qui améliore les performances par rapport au compteur d’instructions précédent. La sérialisation a été simplifiée et les nombres codés en dur ont été supprimés.

## 4.0.0-Preview.27-WASM.23

Branche `feature_wasm`, identifiant de build **22724834**.

**Annonce de l’équipe**

Trois nouvelles méthodes de l’API **Prop** sont accessibles aux mondes. Il s’agit de `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` et `ResetCollisionExcludeLayers()`. Ces méthodes ont aussi été compilées pour les avatars, dont les liaisons ne fonctionnent pas encore correctement.

## 4.0.0-Preview.27-WASM.24

Branche `feature_wasm`, identifiant de build **22727107**.

**Annonce de l’équipe**

**Ajout de l’API `WasmUtils`**

| Signature |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Quand une liaison lève une exception, le journal Unity indique la classe de liaison. Vous pouvez donc localiser l’erreur sans entourer chaque appel du module invité d’un try/catch.

## 4.0.0-Preview.27-WASM.25

Branche `feature_wasm`, identifiant de build **22791065**.

**Annonce de l’équipe**

Nouveaux membres de **LocalPlayer**, réservés aux mondes.

| Membre | Remarques |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Appelle `Physics.IgnoreCollision` pour tous les colliders du joueur. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Le système qui masque la tête du joueur local intervient quand la caméra passée en argument déclenche `OnPreCull`. |
| `Respawn()` | Aucune. |

La nouvelle API **WorldSettings**, réservée aux mondes, ajoute `SetPropVisibility(bool)` et `SetPlayerVisibility(bool)`, qui ont le même effet que `CVRWorld.SetPlayerPropVisibility` et `SetPlayerRemotePlayerVisibility`. Les méthodes sans implémentation `CanUseFileStorage` et `RequestUseFileStorage` ont été retirées de `FileStorage`.

**[Vérifié]** L’adaptateur `FileStorage` du CCK actuel ne fournit plus les méthodes `CanUseFileStorage` et `RequestUseFileStorage`. Appelez `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` et vérifiez `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` dans `OnWorldPermissionsChanged` avant d’accéder au stockage.

## 4.0.0-Preview.27-WASM.26

Branche `feature_wasm`, identifiant de build **22792582**.

**Annonce de l’équipe**

| API | Membre | Remarques |
| --- | --- | --- |
| **LocalPlayer** (réservée aux mondes) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Plus efficace et plus prévisible que deux appels successifs à `SetPosition` et à `SetRotation`. Passez `updateGround = true` pour recalculer l’appui au sol ou le rattachement à la plateforme. |
| **LocalPlayer** (réservée aux mondes) | `SignalDiscontinuity()` | Appelez cette méthode après avoir déplacé le joueur. La physique de l’avatar et l’interpolation côté distant ignorent le déplacement intermédiaire. Le changement de position est instantané pour le joueur local comme pour les joueurs distants. |
| **Networking** | `long GetServerStartTime()` | Horodatage Unix du démarrage du serveur, en millisecondes. |
| **Networking** | `long GetServerUptime()` | Temps écoulé depuis le démarrage du serveur, en millisecondes. |

## 4.0.0-Preview.27-WASM.27

Branche `feature_wasm`, identifiant de build **22810120**.

> *« Cette version introduit plusieurs changements incompatibles dans les API existantes. Comme annoncé, nous en sommes encore au début de la conception et du développement. Ces changements seront donc assez fréquents. Lorsqu’une API change, il faut généralement adapter le code et le recompiler. »*

**Changement incompatible. Les propriétés deviennent des méthodes `Get*()`.** L’équipe souhaite rendre visible le coût de conversion des données entre l’hôte et le module invité. Cette convention s’applique uniquement aux API fournies par CVR. L’équipe envisage aussi d’ajouter le suffixe `Api` à toutes ces API (par exemple `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`) pour éviter les conflits de noms avec `UnityEngine.Avatar` et le composant `CVRAvatar`.

**Modifications de Prop**

| Avant | Après |
| --- | --- |
| Propriété `Spawner` | `GetSpawner()` |
| Propriété `RootObject` | `GetRootObject()` |
| Propriété `RootTransform` | `GetRootTransform()` |
| Propriété `Name` | `GetName()` |
| Propriété `ContentId` | `GetContentId()` |

**Modifications de Player**

| Avant | Après |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Modifications d’Avatar**

| Avant | Après |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

L’API **Avatar** reçoit aussi `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` et `ResetCollisionExcludeLayers()`.

L’API `CVR.Avatar` et ses liaisons sont désormais opérationnelles (par exemple `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). Les contrôles de durée de vie fonctionnent à nouveau après la refonte de la gestion des références par le gestionnaire d’accès. **`Username` n’est plus soumis à l’autorisation de monde User Identity.** `GetUsername()` est désormais accessible sans `AccessUserIdentity`, qui reste obligatoire pour `GetUserId()`. Les liaisons d’Avatar, de Prop et de Player utilisent maintenant le mécanisme de transfert des exceptions. Quand une liaison lève une exception, le journal indique sa classe.
