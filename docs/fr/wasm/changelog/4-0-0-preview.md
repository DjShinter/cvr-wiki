---
title: Préversions 4.0.0
description: Historique des préversions WASM du CCK 4.0.0, de Preview.11.WASM.1 à Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

Les préversions distribuées pour les tests privés sont présentées ici dans l’ordre de leur publication, de la première version WASM à la dernière de la série `Preview.27`.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

Première version mise à la disposition du groupe chargé des tests privés de WASM.

**Annonce de l’équipe**

Le CCK ajoute le composant `CVRDataStore`, dépourvu de liaisons et réservé aux auteurs de mods. Il ajoute également `TimeSinceAFK` à `CVRParameterStream` et `DisplayGroupDetailPage` à `CVRInteractable`. Le panneau de compilation affiche désormais un aperçu du panorama, et la capture des portails a été adaptée aux nouveaux panoramas avec profondeur. La vérification de l’utilisation de la VRAM ne s’applique plus aux mondes.

Dans `CVRInteractable`, la correction automatique des conflits d’identifiants réseau fonctionne de nouveau. Lors d’un envoi, le serveur indique désormais l’état de chaque fichier et fournit un nouveau point d’entrée qui prend en charge les mises à jour des variables et les envois partiels. La refonte du mode test fait passer le traitement du contenu avant les événements du cycle de vie. L’erreur que provoquait l’adaptateur LTCGI avec la dernière version de LTCGI a également été corrigée.

**WASM**

Les tests en Play Mode fonctionnent de nouveau. Pour appeler une méthode WASM depuis `CVRInteractable`, utilisez `TriggerScriptEvent` sur le composant `WasmBehaviour` en lui passant le nom d’une méthode portant l’attribut `[ExternallyVisible]`. Le CCK télécharge et extrait désormais automatiquement le module WASM dans `%APPDATA%` (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/` dans les versions suivantes).

**[Vérifié]** Le paquet fournit Wasmtime 22.0.0 (`Packages/Wasmtime.22.0.0/`) avec ses bibliothèques natives pour Windows, Linux, macOS-x64 et macOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**Annonce de l’équipe**

Le déchargement des scènes d’origine ne bloque plus les tests de mondes, qui fonctionnent de nouveau en local et en Play Mode. **WASM.** Une commande de menu définie par `MenuItem` permet de créer un `WasmBehaviour` à partir d’un modèle de base.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**Annonce de l’équipe**

**WASM.** La mise à jour du module rétablit le fonctionnement du composant Interactable.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

Branche WASM, identifiant de build **20022802**.

**Annonce de l’équipe**

`EnvConfig` s’exécute plus tard afin d’éviter un plantage si la plateforme cible change au démarrage de l’éditeur. **WASM.** Un correctif pourrait résoudre le défaut d’initialisation de WASM à la compilation d’un monde, aussi bien pour les tests en local que pour les envois ordinaires.

**[Vérifié]** L’initialisation de `WasmScriptingBridge` est rétablie. Le code de gestion des événements y fait référence dans les versions suivantes.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

Branche WASM, identifiant de build **20023329**.

**Annonce de l’équipe**

Le module WASM reçoit désormais les événements `OnBecameVisible` et `OnBecameInvisible`. La version ajoute aussi `LocalPlayer.GetPosition()` et `GetRotation()`.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**Annonce de l’équipe**

La compilation des mondes n’endommage plus les données des lightmaps de la scène cible. **WASM.** Cette version introduit le composant de description du projet. La prise en charge de Linux est possible, mais reste à confirmer faute de tests.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

La série saute le numéro 7, dont les archives ne recensent aucune diffusion publique.

**Annonce de l’équipe**

**WASM.** Le composant `CCKWasmProjectDescriptor` a été corrigé. Ajoutez-le au GameObject racine du contenu pour accéder à l’option de débogage, imposer l’inclusion de certains scripts, définir les symboles de préprocesseur du projet ou choisir le dossier d’un projet externe. Cette version apporte aussi d’autres correctifs pour Linux et ajoute l’option « Verbose Wasm Build ».

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**Annonce de l’équipe**

**WASM.** Les liaisons ont été régénérées avec la version corrigée de `WasmBinder`, et le module a changé de version.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

Branche NAK utilisée temporairement, identifiant de build **20249206**.

**Annonce de l’équipe**

Cette version ajoute `LocalPlayer.Get/SetVelocity` ainsi que les accesseurs `LocalPlayer.Get/Set` de la position, de la rotation et de la vitesse.

Les correctifs du générateur de code source du sérialiseur rétablissent le fonctionnement des composants `WasmBehaviour` déclarés dans un espace de noms et corrigent le traitement des propriétés automatiques d’instance. La présence de types non sérialisables dans la classe miroir générée ne fait plus échouer la compilation des AssetBundles.

**[Contexte]** Une régression dans la configuration de compilation de la branche WASM a conduit à diffuser provisoirement cette version sur une branche `NAK`.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

La série passe directement du numéro 10 au numéro 12.

**Annonce de l’équipe**

Cette version introduit les événements `OnPortalCreated(Portal portal)` et `OnPortalDestroyed(Portal portal)`, ainsi que des liaisons pour `CustomRenderTexture`, `Texture2DArray` et `Texture3D`.

La refonte de l’initialisation des composants WasmBehaviour, de la désérialisation et des appels de méthodes **supprime le recours obligatoire à la réflexion** côté module. L’option `Enable Reflection` du composant de description du projet permet de l’activer au besoin.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

Branche WASM, identifiant de build **20599241**.

**Annonce de l’équipe**

Les listes de type `List<Object>` et `List<WasmBehaviour>` sont désormais sérialisées correctement.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

Branche WASM, même identifiant de build que la version précédente (**20599241**).

**Annonce de l’équipe**

**Introduction du système d’autorisations.** Certaines incompatibilités sont voulues, comme le blocage de `Instantiate` pour les props et les avatars. La plupart tiennent toutefois au fait que les autorisations par défaut ne conviennent pas encore à toutes les liaisons.

Lorsqu’une liaison lève une exception, celle-ci est désormais transmise au module invité et levée de nouveau dans ce module, sans interrompre la VM. Cette version ajoute la sérialisation des structures, qui avait été omise, et corrige le fonctionnement de l’attribut `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**Annonce de l’équipe**

La sérialisation de `sbyte` fonctionne désormais. Le module WASM compilé exclut par défaut les attributs réservés à l’éditeur Unity (`ColorUsage`, `HideInInspector`, `Property`, `Space`, `Tooltip`, `Header`). Pour les conserver dans le module, définissez le symbole de préprocesseur `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

Branche WASM, identifiant de build **20913710**.

**Annonce de l’équipe**

`WasmBehaviour` est pris en charge par `Instantiate`, `AddComponent` et `GetComponent`. Un correctif rétablit la correspondance entre le type réel de l’objet renvoyé par `GetComponent` et celui du composant récupéré.

**Nouvelle API `CVRInput`.** WASM dispose de son propre module de gestion des commandes du joueur, grâce auquel les scripts de monde et ceux de l’avatar du joueur local peuvent définir ces commandes. Un autre correctif permet à `FileStorage` de créer ses dossiers de travail.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

Branche WASM, identifiant de build **20940079**.

**Annonce de l’équipe**

Le module de gestion des commandes WASM prend de nouveau en compte les commandes VR, et `FileStorage` ne renvoie plus de fichier associé à un pointeur nul.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

Branche WASM, identifiant de build **21097861**.

**Annonce de l’équipe**

Cette version corrige les liaisons de `GraphicsBuffer`, dont dépendent les shaders de calcul, et en ajoute pour `GeometryUtility` et `CVRCamera`. De nouveaux symboles de préprocesseur correspondent aux contextes d’exécution des avatars, des props et des mondes (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**Annonce de l’équipe**

L’assembly `Newtonsoft.Json` incluse dans le CCK n’entre plus en conflit avec les autres assemblies `Newtonsoft.Json`.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**Annonce de l’équipe**

L’envoi de contenu fonctionne de nouveau avec les versions 2022 de Unity.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**Annonce de l’équipe**

Le module WASM intègre désormais `Unity.Mathematics` et fonctionne avec les types sérialisables définis par plusieurs déclarations partielles. Plusieurs opérations peuvent aussi s’exécuter sans que la réflexion soit activée.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**Annonce de l’équipe**

La prise en charge de l’héritage s’étend aux comportements qui dérivent indirectement de `WasmBehaviour`, et `Object.Instantiate` bénéficie désormais des correctifs qui permettent de fonctionner sans réflexion.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**Annonce de l’équipe**

Les événements de jeu fonctionnent de nouveau.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**Annonce de l’équipe**

Tous les événements de `WasmBehaviour` fonctionnent de nouveau.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**Annonce de l’équipe**

La sérialisation a été revue et s’appuie désormais sur une infrastructure de test qui permet de repérer les régressions. Les événements `UnityEvent` des composants `WasmBehaviour` sont désormais sérialisés, mais leur usage **se limite au code qui les définit**. Cette fonction sert à préparer des prefabs que d’autres créateurs peuvent glisser dans une scène et raccorder sans utiliser WASM. Les méthodes `GetComponent` qui dépendaient encore de la réflexion bénéficient à leur tour du correctif qui permet de s’en passer.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

Branche WASM, identifiant de build **22346714**.

**Annonce de l’équipe**

Cette version ajoute les événements OnBeforeSerialize et OnAfterDeserialize de `ISerializableCallbackReceiver`.

**Nouvelle API `WorldPermissions`.** Elle permet de consulter les autorisations en vigueur et d’en demander la modification une fois par session. Le composant WasmBehaviour reçoit le nouvel événement `OnWorldPermissionsChanged`. **L’accès à `UserId` et à `Username` dépend de l’autorisation User Identity.** Le stockage de fichiers dépend des autorisations File Storage, Read Raw Files et File Storage Limit, et les fichiers du monde sont désormais stockés dans `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. La nouvelle interface des autorisations du monde est accessible dans le menu World Details, sous Permissions. Un monde peut afficher une demande d’autorisation une fois par session en appelant `WorldPermissions.RequestPermissions(...)`.

L’identification des joueurs sur le réseau repose désormais sur l’identifiant client DarkRift plutôt que sur l’empreinte du GUID du joueur. La gestion des références a été remaniée dans le gestionnaire d’accès WASM. Pour limiter l’exécution de la VM, **l’interruption par époque remplace le budget d’instructions de Wasmtime**, ce qui améliore les performances. La refonte de la sérialisation simplifie son implémentation et élimine les valeurs numériques codées en dur.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

Branche `feature_wasm`, identifiant de build **22724834**.

**Annonce de l’équipe**

Les mondes ont accès à trois nouvelles méthodes de l’API **Prop**, à savoir `SetCollisionExcludeLayers(LayerMask mask)`, `GetCollisionExcludeLayers()` et `ResetCollisionExcludeLayers()`. Ces méthodes ont aussi été compilées pour les avatars, mais leurs liaisons ne fonctionnent pas encore correctement.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

Branche `feature_wasm`, identifiant de build **22727107**.

**Annonce de l’équipe**

**Nouvelle API `WasmUtils`**

| Signature |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

Lorsqu’une liaison lève une exception, le journal Unity indique désormais la classe de liaison, ce qui évite de placer chaque appel du module invité dans un bloc try/catch.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

Branche `feature_wasm`, identifiant de build **22791065**.

**Annonce de l’équipe**

Nouveaux membres de l’API **LocalPlayer** accessibles uniquement aux mondes.

| Membre | Remarques |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | Appelle `Physics.IgnoreCollision` pour tous les colliders du joueur. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | Le système qui masque la tête du joueur local intervient quand la caméra passée en argument déclenche `OnPreCull`. |
| `Respawn()` | Aucune. |

Réservée aux mondes, la nouvelle API **WorldSettings** expose `SetPropVisibility(bool)` et `SetPlayerVisibility(bool)`, qui ont le même effet que `CVRWorld.SetPlayerPropVisibility` et `SetPlayerRemotePlayerVisibility`. Les méthodes vides `CanUseFileStorage` et `RequestUseFileStorage` ont disparu de `FileStorage`.

**[Vérifié]** L’adaptateur `FileStorage` du CCK ne contient plus les méthodes `CanUseFileStorage` et `RequestUseFileStorage`. Demandez l’autorisation d’accéder au stockage avec `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })`, puis vérifiez `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` dans `OnWorldPermissionsChanged` avant d’accéder au stockage.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

Branche `feature_wasm`, identifiant de build **22792582**.

**Annonce de l’équipe**

| API | Membre | Remarques |
| --- | --- | --- |
| **LocalPlayer** (réservée aux mondes) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | Plus efficace et plus prévisible que deux appels successifs à `SetPosition` et à `SetRotation`. Passez `updateGround = true` pour recalculer l’appui au sol ou le rattachement à la plateforme. |
| **LocalPlayer** (réservée aux mondes) | `SignalDiscontinuity()` | Appelez cette méthode après avoir déplacé le joueur. La physique de l’avatar et l’interpolation côté distant ignorent le déplacement intermédiaire. Le changement de position est instantané pour le joueur local comme pour les joueurs distants. |
| **Networking** | `long GetServerStartTime()` | Horodatage Unix du démarrage du serveur, en millisecondes. |
| **Networking** | `long GetServerUptime()` | Temps écoulé depuis le démarrage du serveur, en millisecondes. |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

Branche `feature_wasm`, identifiant de build **22810120**.

> *« Cette version apporte plusieurs changements incompatibles aux API existantes. Comme nous l’avons déjà indiqué, le projet en est encore aux premières phases de conception et de développement, de sorte que ces changements seront assez fréquents. Lorsqu’une API évolue, il faut généralement adapter le code et le recompiler. »*

**Changement incompatible lié au remplacement des propriétés par des méthodes `Get*()`.** Selon l’équipe, ces appels rendent plus visible le coût de la conversion des données entre l’hôte et le module invité. La convention s’applique aux seules API fournies par CVR, tandis que les API d’UnityEngine et des bibliothèques conservent leurs conventions. L’équipe étudie aussi l’ajout du suffixe `Api` à toutes les API de CVR (par exemple `PlayerApi`, `AvatarApi`, `PropApi`, `PortalApi`, `CloneApi`) pour éviter les conflits de noms avec `UnityEngine.Avatar` et le composant `CVRAvatar`.

**Refonte de l’API Prop**

| Avant | Après |
| --- | --- |
| Propriété `Spawner` | `GetSpawner()` |
| Propriété `RootObject` | `GetRootObject()` |
| Propriété `RootTransform` | `GetRootTransform()` |
| Propriété `Name` | `GetName()` |
| Propriété `ContentId` | `GetContentId()` |

**Refonte de l’API Player**

| Avant | Après |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Refonte de l’API Avatar**

| Avant | Après |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

Les méthodes `SetCollisionExcludeLayers(LayerMask)`, `GetCollisionExcludeLayers()` et `ResetCollisionExcludeLayers()` complètent l’API **Avatar**.

L’API `CVR.Avatar` et ses liaisons sont désormais opérationnelles, comme dans l’instruction `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. Les contrôles de durée de vie ont été rétablis après une régression introduite par la refonte du traitement des références dans le gestionnaire d’accès. **L’accès à `Username` ne dépend plus de l’autorisation User Identity du monde.** `GetUsername()` est accessible sans `AccessUserIdentity`, qui reste obligatoire pour `GetUserId()`. Le mécanisme de transfert des exceptions s’applique aussi aux liaisons d’Avatar, de Prop et de Player. Le journal indique désormais la classe de la liaison qui a levé l’exception.
