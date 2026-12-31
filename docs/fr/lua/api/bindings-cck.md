---
title: "Liaisons CCK et RCC"
description: "Composants du CCK et types de Realistic Car Controller accessibles en Lua dans ChilloutVR via les modules CVR.CCK et RCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Deux modules permettent aux scripts Lua d’accéder aux composants du CCK et aux véhicules. L’appel à `require("CVR.CCK")` expose 83 types de composants du CCK, leurs énumérations et quelques constructeurs, tandis que `require("RCC")` expose 20 types de Realistic Car Controller. Lors du portage d’un ancien script, tenez compte du fait que `CVRAvatarPickupMarker`, `SpawnablePickupMarker` et la propriété `ControlPermission` du lecteur vidéo ne sont plus accessibles dans la version actuelle du jeu.

Chaque ligne des tableaux ci-dessous présente les principaux membres ou le rôle d’un type. Le [catalogue des liaisons](./bindings) explique le fonctionnement des types Unity et CCK en Lua, tandis que les [pages des composants du CCK](/cck/) décrivent chaque composant. Un script peut lire tout composant auquel il a accès. La modification d’un champ et l’appel de la plupart des méthodes exigent que le composant appartienne au même contenu que le script. Certaines méthodes font exception et fonctionnent sur les composants de n’importe quel propriétaire, par exemple `CVRSpawnable.SetValue`, la plupart des méthodes de `CVRPickupObject` (`ForcePickup`, `ForceRelease`, `ResetLocation`, `SetAutoHold`, les méthodes d’écriture des paramètres de réapparition, `UseDown` et `UseUp`), `CVRAttachment.DeAttach`, les méthodes de dégâts de `Health`, `ObjectHealth` et `CombatSystem`, `CVRAudioDriver.PlaySound`, ainsi que `CallGlobalFunction`, `Crash` et `Destroy` sur un `CVRLuaClientBehaviour`. Les scripts d’autres contenus peuvent eux aussi appeler ces méthodes sur un prop. Prévoyez donc ces appels externes pour éviter qu’ils ne perturbent son fonctionnement.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Les 83 types du CCK exposés par le module sont regroupés ci-dessous par fonction. Quelques-uns sont réservés aux scripts de monde, à savoir `CVRVideoPlayer` et ses listes de lecture, ainsi que `CVRVariableBuffer`.

### Avatars et objets saisissables [#avatar--pickup]

| Type | Description |
| --- | --- |
| `CVRAvatar` | Composant racine de l’avatar : `viewPosition`, `voicePosition`, `voiceParent`, `useVisemeLipsync`, `visemeMode`, réglages du clignement et des mouvements oculaires, `WornByMe`, `WornByFriend`, `GetViewWorldPosition`, `GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | Entrée du marquage avancé d’un avatar (type et masque d’étiquettes). |
| `CVRPickupObject` | Composant d’objet saisissable : `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther`, `IsGrabbedByMe`, `ControllerRay`. |
| `CVRAttachment` | Fixation d’un objet à un os ou à un tracker : `attachmentType`, `boneType`, `trackerType`, `IsAttached`, `Attach`, `DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Gestion de la saisie et de l’accrochage des props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Type | Description |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instance du pointeur de menu. |
| `CVRAdvancedAvatarSettingsTrigger` | Zone de déclenchement des AAS servant de cible au pointeur. |

### Props et état synchronisé sur le réseau [#spawnable--networked-state]

| Type | Description |
| --- | --- |
| `CVRSpawnable` | Composant racine du prop : `syncValues`, `subSyncs`, `SetValue`, `IsMine`, `SpawnedByMe`, `ownerId`, `propPrivacy`, `spawnableType`, `Delete`. Sur le prop auquel appartient le script, `Delete()` le supprime pour tout le monde si l’appel provient du client du joueur qui l’a fait apparaître. Sur les autres clients, il ne fait que le masquer localement. `ForceUpdate` et `SetSyncTickRate` permettent encore le chargement des anciens scripts, mais restent sans effet. |
| `CVRSpawnableValue` | Valeur synchronisée d’un prop. |
| `CVRSpawnableMenuValue` | Valeur d’un prop associée à un menu (créée via `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | Synchronisation secondaire d’un Transform de prop (créée via `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | Zone de déclenchement d’un prop. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synchronisation de la position, de la rotation, de l’état d’activation et du joueur qui tient un objet du monde pour tous les joueurs de l’instance. Voir [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Transmission de valeurs du jeu, comme le temps, les commandes ou les données de suivi, vers les paramètres de l’Animator, des tampons de variables ou des valeurs synchronisées. Voir [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | Valeur flottante que d’autres composants du CCK peuvent lire et modifier : `value`, `defaultValue`, `SetValue`. Réservé aux scripts de monde. |

### Pilotes [#drivers]

| Type | Description |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | `AnimatorDriver` est le comportement d’état qui modifie les paramètres de l’Animator à l’entrée ou à la sortie d’un état. `CVRAnimatorDriver` recopie des valeurs animées dans les paramètres d’autres Animator. Voir [Animator Driver](/cck/state-behaviours/animator-driver) et [CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | Comportement d’état qui active ou désactive l’IK du joueur local pour une partie du corps. Voir [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | `CVRAudioDriver` change le clip lu par un composant AudioSource (`PlaySound`, `PlayNext`, `PlayPrev`). `CVRAudioMaterialParser` transmet des données audio aux paramètres de shader. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Modification des propriétés de matériau et de shader à partir de valeurs animées, de la vitesse de l’objet ou de valeurs globales. |
| `CVRCustomRenderTextureUpdater` | Actualisation d’une Custom Render Texture (CRT). |

Le type `CVRCustomRenderTextureUpdater` possède la propriété `updatePeriod : float`, qui indique l’intervalle en secondes entre deux mises à jour (`0` entraîne une mise à jour à chaque image). Tout script peut la lire, mais seuls les scripts du même contenu que le composant peuvent la modifier. Voir [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### Interaction [#interaction]

| Type | Description |
| --- | --- |
| `CVRInteractable` | Rend un objet interactif. `CustomTrigger()` déclenche les actions du déclencheur personnalisé et `CustomTriggerAtIndex(int)` déclenche une seule action selon son indice. |
| `CVRInteractableAction` | Action associable à une commande (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Données typées de l’opération d’une action (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zones liées aux états de bascule. |
| `CVRAction` | Composant servant de marqueur d’action. |
| `CVRPointer` | Composant de pointeur pour les menus et les interactions. |
| `Interactable` | Type de base de `CVRInteractable`, dont un objet `CVRInteractable` hérite les membres en lecture seule suivants. `IsHovering` et `IsInteracting` indiquent respectivement si le joueur local pointe vers l’objet ou maintient la commande d’interaction sur celui-ci. `HoveringController` et `InteractingController` renvoient le [`ControllerRay`](./bindings#cvr) du joueur local à l’origine de l’action (un objet vide en son absence, d’où la nécessité de vérifier d’abord `IsHovering` ou `IsInteracting`). `HoveringControllers` et `InteractingControllers` dressent la liste de tous les rayons correspondants. `IsInteractable` indique si le bouton d’interaction fonctionne sur l’objet, `CanInteract` si l’objet est actuellement disponible pour une interaction, `AllowMultipleInteractions` si plusieurs rayons peuvent interagir avec lui simultanément (jamais avec un `CVRInteractable`) et `IsInteractableWithinRange(position)` si la position `position` est assez proche pour permettre l’interaction. |

### Mondes et instances [#world--instance]

| Type | Description |
| --- | --- |
| `CVRBuilderSpawnable` | Enregistrement d’un objet pouvant apparaître depuis le monde. |
| `CVRDataStore` | Composant de stockage des données du monde. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Contraintes et niveaux de détail (LOD) en fonction de la distance. |
| `CVRMovementParent` | Utilisation d’un Transform comme parent de déplacement du joueur. |
| `CVRNavController` | Pilotage de la navigation de l’IA sur un maillage de navigation. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Catalogues et bibliothèques d’objets du monde. |
| `CVRMirror` | Composant de miroir. |
| `CVRPortalMarker` | Marqueur de destination d’un portail. |
| `CVRSkyboxManipulator` | Pilotage de la skybox en jeu. |
| `CVRCameraHelper` | Fonctions liées au volume de vision de la caméra. |
| `CVRBlitter` | Copie de textures de rendu. |
| `CVRSharedPhysicsController` | Contrôleur de la scène physique partagée. |
| `FluidVolume` | Volume de fluide dans lequel les joueurs peuvent nager. |
| `GravityZone` | Modification de la gravité à l’intérieur d’une zone. |
| `GameInstanceController` | Contrôleur propre à chaque instance. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interface du tableau des scores. |
| `ControlPoint` | Objectif de type point de capture. |

### Retour haptique et suivi du visage [#haptics--face-tracking]

| Type | Description |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Zones haptiques. |
| `CVRFaceTracking` | Accès aux paramètres de suivi du visage. |
| `CVRParticleSound` | Lecture d’un son lors d’une collision de particules. |

Le type `CVRFaceTracking` expose les membres suivants en plus des champs habituels du composant. Tout script peut les lire, mais la modification des deux propriétés `PauseBuiltIn` exige que le composant appartienne au même contenu que le script. La page [CVR Face Tracking](/cck/components/cvr-face-tracking) détaille leur rôle.

| Membre | Description |
| --- | --- |
| `PauseBuiltInBlinking : bool` | En lecture et en écriture. Indique si le composant peut suspendre le clignement automatique lorsqu’il configure une correspondance pour une expression de fermeture des yeux. |
| `PauseBuiltInGaze : bool` | En lecture et en écriture. Indique si le composant peut suspendre les mouvements oculaires intégrés lorsqu’il configure une correspondance pour une expression de direction du regard. |
| `AnySyncExpressions(components) : bool, bool, bool` | Méthode statique accessible via `CCK.CVRFaceTracking.AnySyncExpressions`. Elle exige une liste C# de composants de suivi du visage que Lua ne peut pas construire. Le passage d’une table de composants obtenus avec `GetComponent` provoque une erreur. Cette méthode est donc inutilisable en Lua dans la version actuelle du jeu. |

Pour porter un script écrit pour les versions nocturnes antérieures à la version 2026.4.0, retirez `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions`, `AnyBlinkingOverride` et `AnyGazeOverride`. Ces membres ont été retirés avant la publication de la version stable.

### Combat et dégâts [#combat--damage]

| Type | Description |
| --- | --- |
| `CombatSystem` | Règles de combat du monde : points de vie, armure, bouclier et réapparition du joueur local. Voir [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | Événements de dégâts. |
| `Health`, `ObjectHealth` | Composants de points de vie. |
| `GunController` | Contrôleur d’arme à feu. |
| `ForceApplicator` | Application d’une force de poussée ou de recul. |
| `PhysicsInfluencer` | Influence physique propre à un objet. |

### Vidéo [#video]

| Type | Description |
| --- | --- |
| `CVRVideoPlayer` | Réservé aux scripts de monde. Lecteur vidéo : `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist`, `CurrentPlaylistVideo`, `PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Réservés aux scripts de monde. Listes de lecture et leurs entrées. |

### Shaders [#shaders]

| Type | Description |
| --- | --- |
| `PlayerMaterialParser` | Lecture des valeurs globales de shader propres à chaque joueur. |

### Intégration des scripts Lua [#scripting-bridge]

| Type | Description |
| --- | --- |
| `CVRBaseLuaBehaviour` | Classe de base de tous les comportements Lua de CVR. Voir [Comportement Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Comportement Lua côté client sur les props et les avatars. |
| `CVRBaseLuaBehaviour.BoundObject` | Entrée de Bound Objects (nom et référence). |
| `CVRAssetInfo` | `AssetType`, GUID et informations d’envoi sur la racine de la ressource. |

### Énumérations du CCK [#cck-enums]

Le module expose aussi les énumérations du CCK, ce qui permet d’accéder directement à `CCK.PropPrivacy.owner` (l’autre valeur est `CCK.PropPrivacy.everyone`). Les énumérations disponibles sont `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` et `Type` (`CVRMaterialDriverTask.Type`).

### Création d’objets du CCK [#creating-cck-objects]

La plupart des types du CCK s’obtiennent à partir d’objets présents dans la scène. Quelques-uns peuvent aussi être instanciés directement depuis Lua :

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller) [#rcc-realistic-car-controller]

```lua
RCC = require("RCC")
```

| Type | Description |
| --- | --- |
| `RCC` | Façade principale. Sa création et l’accès à ses membres statiques sont réservés aux scripts de monde. |
| `RCC_CarControllerV3` | Contrôleur de véhicule : accélérateur, frein, direction, rapport engagé, paramètres audio et dégâts aux roues. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Structure de configuration des sous-pas de simulation physique. |
| `RCC_CarControllerV3.Gear` | Structure contenant le rapport de transmission pour une vitesse. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigs de caméra pour véhicules. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Éléments visuels de véhicules. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | État global et configuration globale de RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Éléments à placer dans le monde pour la gestion des véhicules. |
| `RCC_Inputs` | Structure des commandes (accélérateur, frein, direction, frein à main, embrayage). |

Les énumérations du module sont `AudioType`, `IndicatorsOn`, `WheelDamage` et `WheelType`, toutes déclarées dans `RCC_CarControllerV3`.
