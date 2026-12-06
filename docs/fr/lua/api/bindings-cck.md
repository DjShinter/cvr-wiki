---
title: "Liaisons CCK et RCC"
description: "Référence des composants du CCK et des types de Realistic Car Controller que les modules CVR.CCK et RCC exposent aux scripts Lua de ChilloutVR."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Deux modules permettent aux scripts Lua d’accéder aux composants du CCK et aux véhicules. L’appel à `require("CVR.CCK")` donne accès à 83 types de composants du CCK, à leurs énumérations et à quelques constructeurs, tandis que `require("RCC")` expose 20 types de Realistic Car Controller. Lors du portage d’un ancien script, gardez à l’esprit que la version actuelle du jeu ne donne plus accès à `CVRAvatarPickupMarker`, à `SpawnablePickupMarker` ni à la propriété `ControlPermission` du composant CVR Video Player.

Le [catalogue des liaisons](./bindings) explique comment fonctionnent les enveloppes Lua, tandis que les [pages des composants du CCK](/cck/) décrivent le rôle de chaque composant.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

Les tableaux ci-dessous regroupent par fonction les 83 types du CCK que le module enregistre.

### Avatars et objets saisissables [#avatar--pickup]

| Type exposé | Description |
| --- | --- |
| `CVRAvatar` | Composant racine de l’avatar. Expose `voicePitch`, `voiceGain`, les paramètres de visèmes, `CVRAvatarVisemeMode` et `CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | Entrée de marquage avancé d’un avatar, avec le type et le masque d’étiquettes. |
| `CVRPickupObject` | Composant d’objet saisissable. Expose `gripType`, `maximumGrabDistance`, `autoHold`, `disallowTheft`, `IsPickedUp`, `GrabbedBy`, `HeldBy`, `IsHeldByOther` et `IsGrabbedByMe`. |
| `CVRAttachment` | Fixe un objet à un os ou à un tracker. Expose `AttachmentType`, `BoneType` et `TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | Prise en main et accrochage des props. |

### Advanced Avatar Settings [#advanced-avatar-settings]

| Type exposé | Description |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | Instance du pointeur de menu. |
| `CVRAdvancedAvatarSettingsTrigger` | Zone de déclenchement des AAS et cible du pointeur. |

### Props et état synchronisé sur le réseau [#spawnable--networked-state]

| Type exposé | Description |
| --- | --- |
| `CVRSpawnable` | Composant racine du prop. Expose `props`, `subSyncs`, les métadonnées d’apparition, `SpawnableType` et `PropPrivacy`. |
| `CVRSpawnableValue` | Valeur synchronisée sur un objet que vous pouvez faire apparaître. |
| `CVRSpawnableMenuValue` | Valeur d’un prop associée à un menu. Créez-la avec `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | Synchronisation secondaire d’un Transform du prop. Créez-la avec `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | Zone de déclenchement sur un objet que vous pouvez faire apparaître. |
| `CVRObjectSync`, `CVRObjectSyncTask` | Synchronisation réseau d’un objet et tâche qui la pilote (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | Paramètres transmis sur le réseau (`ReferenceType`). |
| `CVRVariableBuffer` | Tampon de variables partagé entre scripts. |

### Pilotes [#drivers]

| Type exposé | Description |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | Pilotent les paramètres d’Animator à partir de données du CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | Zones qui activent ou désactivent la cinématique inverse du corps (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | Pilotage de matériaux à partir de données audio (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | Pilotage des matériaux et des shaders en jeu (`Type`). |
| `CVRCustomRenderTextureUpdater` | Actualise une Custom Render Texture (CRT). |

:::note[À venir dans public-nightly]
Depuis le build 27128313 (2026-12-03), l’enveloppe de `CVRCustomRenderTextureUpdater` expose la propriété `updatePeriod : float`, qui fixe le nombre de secondes entre deux mises à jour de la texture. Une valeur de `0` entraîne une mise à jour à chaque image. Les scripts d’avatar, de prop et de monde peuvent lire cette propriété quel que soit le propriétaire du composant. Les scripts d’événement n’y ont pas accès. L’écriture est limitée aux composants qui appartiennent au même contenu que le script (portée `SELF`). La page du composant [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) décrit ce réglage.
:::

### Interaction [#interaction]

| Type exposé | Description |
| --- | --- |
| `CVRInteractable` | Rend un objet interactif. `CustomTrigger()` lance les actions du déclencheur personnalisé. `CustomTriggerAtIndex(int)` lance l’action à l’indice indiqué. |
| `CVRInteractableAction` | Action à laquelle vous pouvez associer une commande (`ActionRegister`, `ExecutionType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | Données typées qui décrivent l’opération d’une action (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | Zones associées à des états de bascule. |
| `CVRAction` | Composant servant de marqueur d’action. |
| `CVRPointer` | Composant de pointeur pour les menus et les interactions. |
| `Interactable` | Classe de base des éléments interactifs dans `ABI_RC.Core.InteractionSystem.Base`. |

### Mondes et instances [#world--instance]

| Type exposé | Description |
| --- | --- |
| `CVRBuilderSpawnable` | Enregistre un objet que vous pouvez faire apparaître depuis le monde. |
| `CVRDataStore` | Composant de stockage des données du monde. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | Contraintes et niveaux de détail (LOD) selon la distance. |
| `CVRMovementParent` | Utilise un Transform comme repère parent pour les déplacements du joueur. |
| `CVRNavController` | Pilote la navigation des agents sur le maillage de navigation. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | Catalogues et bibliothèques d’objets du monde. |
| `CVRMirror` | Composant de miroir. |
| `CVRPortalMarker` | Marque la destination d’un portail. |
| `CVRSkyboxManipulator` | Contrôle la skybox en jeu. |
| `CVRCameraHelper` | Fonctions liées au volume de vision de la caméra. |
| `CVRBlitter` | Copie des textures de rendu. |
| `CVRSharedPhysicsController` | Contrôleur de la scène physique partagée. |
| `FluidVolume` | Volume de fluide dans lequel vous pouvez nager. |
| `GravityZone` | Remplace la gravité à l’intérieur d’une zone. |
| `GameInstanceController` | Contrôleur propre à chaque instance. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | Interface du tableau des scores. |
| `ControlPoint` | Objectif de type point de capture. |

### Retour haptique et suivi du visage [#haptics--face-tracking]

| Type exposé | Description |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | Zones haptiques. |
| `CVRFaceTracking` | Accès aux paramètres de suivi du visage. |
| `CVRParticleSound` | Joue un son lors d’une collision de particules. |

:::note[À venir dans public-nightly]
Les membres du tableau ci-dessous sont disponibles dans l’enveloppe de `CVRFaceTracking` depuis le build 27075534 (2026-12-02). En lecture, ils obéissent aux mêmes règles que les propriétés déjà exposées. Les scripts d’avatar, de prop et de monde y ont accès quel que soit le propriétaire du composant, et les scripts d’événement en sont exclus. L’écriture des deux propriétés `PauseBuiltIn` est réservée aux composants qui appartiennent au même contenu que le script (portée `SELF`). La méthode statique est accessible depuis `CCK.CVRFaceTracking`. La page du composant [CVR Face Tracking](/cck/components/cvr-face-tracking) précise le rôle de ces membres.

| Membre | Description |
| --- | --- |
| `PauseBuiltInBlinking : bool` | En lecture et en écriture. Autorise le composant à suspendre le clignement intégré lorsqu’il applique une expression de fermeture des yeux. |
| `PauseBuiltInGaze : bool` | En lecture et en écriture. Autorise le composant à suspendre le mouvement intégré des yeux lorsqu’il applique une expression liée à la direction du regard. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | Méthode statique. Renvoie vrai si, lors de sa dernière mise à jour locale, au moins un composant actif de la liste dont le suivi du visage est activé a traité les yeux (`FaceMesh` renseigné, mode Unified Expressions) alors que des données de suivi oculaire étaient disponibles, ou a traité la bouche (dans l’un ou l’autre mode) alors que des données de suivi de la bouche étaient disponibles. `eyes` et `mouth` indiquent quelles parties du visage ont été traitées. Les copies distantes sont exclues. |

Le build 27128313 (2026-12-03) supprime les autres membres introduits par le build 27075534, à savoir `IsLocal`, `OverridesBlinking`, `OverridesGaze`, `SyncUpdatedEyeExpressions`, `SyncUpdatedMouthExpressions` et les membres statiques `AnyBlinkingOverride` et `AnyGazeOverride`. Si un script s’appuie sur ces membres dans le build nocturne précédent, supprimez les références correspondantes.
:::

### Combat et dégâts [#combat--damage]

| Type exposé | Description |
| --- | --- |
| `CombatSystem` | Règles de combat (`RespawnBehavior`). |
| `Damage`, `DamageHit` | Événements de dégâts. |
| `Health`, `ObjectHealth` | Composants de points de vie. |
| `GunController` | Contrôleur d’arme à feu. |
| `ForceApplicator` | Applique une force pour pousser ou repousser. |
| `PhysicsInfluencer` | Applique une influence physique à un objet. |

### Vidéo [#video]

| Type exposé | Description |
| --- | --- |
| `CVRVideoPlayer` | Lecteur vidéo. Expose `Play`, `Pause`, `Next`, `Previous`, `SetVideo`, `SetTime`, `IsPlaying`, `CurrentPlaylist` et `CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | Lecture de listes de lecture. |

### Shaders [#shaders]

| Type exposé | Description |
| --- | --- |
| `PlayerMaterialParser` | Lit les valeurs des variables globales de shader propres à chaque joueur. |

### Intégration des scripts Lua [#scripting-bridge]

| Type exposé | Description |
| --- | --- |
| `CVRBaseLuaBehaviour` | Classe de base des comportements Lua de CVR. Voir [Comportement Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | Comportement Lua exécuté côté client sur un prop ou un avatar. |
| `CVRBaseLuaBehaviour.BoundObject` | Structure représentant une ligne de `BoundObjects` (nom et référence). |
| `CVRAssetInfo` | Expose `AssetType`, le GUID et les informations d’envoi sur l’objet racine de la ressource. |

### Énumérations du module CCK (accès sans instance d’enveloppe) [#cck-module-enums-accessed-without-a-wrapper-instance]

`CVR_CCKLuaModule` enregistre ces énumérations avec `UserData.CreateStatic`, ce qui permet aux scripts d’accéder directement à une valeur comme `CCK.PropPrivacy.Private`. Cet enregistrement concerne `ActionRegister`, `ActionType`, `AnimatorType`, `AssetType`, `AttachmentType`, `AudioDataType`, `BodyMask`, `BoneType`, `CVRAvatarVisemeMode`, `CVRAvatarVoiceParent`, `ExecutionType`, `GripType`, `InteractionFilter`, `InteractionInput`, `InteractionInputModifier`, `PlayerState`, `PropPrivacy`, `ReferenceType`, `RespawnBehavior`, `SpawnableType`, `Tags`, `TaskType`, `TrackerType` et `Type` (`CVRMaterialDriverTask.Type`).

### Constructeurs du module CCK [#cck-module-constructors]

Pour la plupart des types du CCK, les scripts récupèrent des instances déjà présentes dans la scène. Les constructeurs ci-dessous permettent aussi de créer des instances de certains types directement depuis Lua.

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

| Type exposé | Description |
| --- | --- |
| `RCC` | Façade principale du module. |
| `RCC_CarControllerV3` | Contrôleur de véhicule. Gère l’accélérateur, le frein, la direction, le rapport engagé, les paramètres audio et les dégâts aux roues. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | Structure de configuration des sous-pas de simulation physique. |
| `RCC_CarControllerV3.Gear` | Structure du rapport de transmission pour une vitesse. |
| `RCC_Camera`, `RCC_CinematicCamera` | Rigs de caméra pour les véhicules. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | Éléments visuels du véhicule. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | État et configuration de RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | Éléments à placer dans le monde pour la gestion des véhicules. |
| `RCC_Inputs` | Structure des commandes (accélérateur, frein, direction, frein à main, embrayage). |

Les quatre énumérations du module, `AudioType`, `IndicatorsOn`, `WheelDamage` et `WheelType`, sont toutes déclarées dans `RCC_CarControllerV3`.
