---
title: "Flux de paramètres"
description: "Catalogue des sources recensées dans CVRParameterStreamEntry.Type. En jeu, le composant CVRParameterStream peut en transmettre les valeurs à un paramètre de l’Animator, à un tampon de variables, à une valeur flottante personnalisée ou à l’Animator d’un avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

Le composant `CVRParameterStream` permet d’exploiter dans un avatar, un prop ou un monde des données du jeu comme l’heure, l’état du casque, le ping, la vitesse ou les points de vie. Chaque entrée lit une source et écrit le résultat dans un paramètre de l’Animator, dans un `CVRVariableBuffer`, dans une valeur flottante personnalisée d’un prop ou dans un paramètre de l’Animator d’un avatar. Les tableaux donnent toutes les valeurs de l’énumération `CVRParameterStreamEntry.Type` avec leur identifiant numérique. La numérotation reprend les identifiants sérialisés par Unity, d’où les sauts d’une valeur à l’autre.

## Fonctionnement des entrées [#how-a-stream-entry-works]

Les champs de chaque entrée définissent la source, le traitement à appliquer et la destination.

| Champ | Rôle |
|-------|---------|
| `type` | Source à lire, parmi celles du catalogue ci-dessous. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` ou `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals`, etc. |
| `staticValue` (et les champs suivants jusqu’à `staticValue4`) | Opérandes des modes d’addition, de multiplication, de comparaison, de bornage et de conversion de plage. |
| `parameterName`, `target` | Destination. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` s’exécute à chaque mise à jour de Unity, ou seulement lors des mises à jour lentes si la cible est `VariableBuffer`. La méthode récupère la donnée source dans la variable locale `value` (ou `intValue` s’il s’agit d’une graine), puis applique le mode choisi et écrit le résultat.

Avec la cible `AvatarAnimator`, l’écriture n’a lieu que si le flux appartient à l’avatar du joueur local. Elle passe par `PlayerSetup.ChangeAnimatorParam`, qui ignore les paramètres de base et transmet aux autres joueurs les valeurs des paramètres synchronisés (voir la page [Écriture des paramètres](/avatars/parameter-setters/)). Avec `Animator`, le flux écrit directement dans un `Animator` de Unity, tandis qu’avec `CustomFloat`, il écrit une valeur dans les `syncValues` du prop.

## Catalogue des sources [#source-catalogue]

### Temps [#time]

| ID | Source | Description |
|----|--------|-------------|
| `0` | `TimeSeconds` | Secondes écoulées depuis minuit, en heure locale. |
| `10` | `TimeSecondsUtc` | Secondes écoulées depuis minuit UTC. |
| `11` | `DateTimeSecondsUtc` | Secondes écoulées depuis le 1er janvier 1970 à minuit UTC (temps Unix). |

### Casque, état de la fenêtre et zoom [#headset-focus-zoom]

| ID | Source | Description |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` en VR, `0` en mode bureau. |
| `30` | `HeadsetOnHead` | `1` tant que le capteur de proximité est actif. |
| `31` | `GameFocused` | `1` tant que la fenêtre du jeu est active. |
| `40` | `ZoomFactor` | Facteur de zoom ou de grossissement de la lunette de visée. |
| `50` | `ZoomFactorCurve` | Variante de `ZoomFactor` calculée selon une courbe. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`, en secondes. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`, en secondes. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` si le joueur est AFK, sinon `0`. |

### Mouvements des yeux et niveau des visèmes [#vision-eye--viseme]

| ID | Source | Description |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` pour l’œil gauche. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Même principe pour l’œil droit. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Mesures et chargement de l’avatar [#avatar-metrics]

| ID | Source | Description |
|----|--------|-------------|
| `400` | `AvatarHeight` | Taille de l’avatar, calibrée automatiquement. |
| `401` | `AvatarUpright` | Produit scalaire entre le vecteur vertical de l’avatar et celui du monde. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### État du joueur local [#local-player-state]

| ID | Source | Description |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Progression du téléchargement (`0..1`) pendant le chargement. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (joueur local compris). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Secondes écoulées depuis l’arrivée dans le premier monde de la session ou dans le monde actuel, respectivement. |
| `210` | `LocalPlayerMuted` | Indique si le micro est coupé, en tenant compte de la lecture de la synthèse vocale. |
| `220` | `LocalPlayerHudEnabled` | Paramètre `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Valeur de l’énumération `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Gâchettes, préhension et objets saisis [#trigger-grip-grabbed-object]

| ID | Source | Description |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (valeur de gauche réservée à la VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (valeur de gauche réservée à la VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` si le joueur tient un objet. |

### Transform [#transform]

Les valeurs de position et de rotation proviennent du composant Transform du GameObject désigné par `target`.

| ID | Source | Description |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Position dans le repère du monde. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Angles d’Euler dans le repère du monde. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Position dans le repère local. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Angles d’Euler dans le repère local. |

### Volume de fluide [#fluid-volume]

La référence détermine où lire les données d’immersion. Avec `Avatar`, ces sources consultent `BetterBetterCharacterController` et, avec `Spawnable`, elles consultent le `FluidInfluencer` associé.

| ID | Source | Description |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` si l’avatar est immergé jusqu’aux épaules ou si le FluidInfluencer est dans le fluide, selon la référence. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Secondes écoulées depuis l’événement d’entrée. |
| `603` | `FluidVolumeTimeSinceExit` | Secondes écoulées depuis l’événement de sortie. |

### Commandes [#input]

| ID | Source | Description |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Commandes du véhicule. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Valeurs brutes de `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Valeur brute de l’axe de visée. |
| `1120` | `InputJump` | `1` tant que la commande de saut est maintenue. |

### Instance [#instance]

| ID | Source | Description |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Valeur de l’énumération `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` si l’instance est privée. |
| `1402` | `IsPublicInstance` | `1` si l’instance n’est pas privée. |
| `1403` | `IsGroupInstance` | `1` pour une instance de groupe. |

### Rigidbody [#rigidbody]

Les valeurs de vitesse et d’accélération proviennent du composant Rigidbody référencé dans `stream.rigidBody`.

| ID | Source | Description |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Composantes de la vitesse dans le repère du monde. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Vitesse dans le repère local (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Composantes de l’accélération dans le repère du monde. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Accélération dans le repère local. |

### Contrôleurs de roues [#wheel-controllers]

| ID | Source | Description |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` si au moins une roue touche le sol. |
| `1720` | `WheelControllerGrounded` | Indique si la roue touche le sol. |
| `1721` | `WheelControllerRPM` | Vitesse de rotation de la roue en tours par minute. |

### Combat [#combat]

| ID | Source | Description |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` (avatar) ou `objectHealth.currentHealth` (objet que vous pouvez faire apparaître). |
| `1801` | `CurrentArmor` | Même principe pour l’armure. |
| `1802` | `CurrentShield` | Même principe pour le bouclier. |

### Agent NavMesh [#navmesh-agent]

| ID | Source | Description |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` si `hasPath` est vrai. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` si l’agent est sur une liaison hors du NavMesh. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Type de liaison active, si elle est valide. |

### Autres sources [#misc]

| ID | Source | Description |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Indique si le pied touche le sol, via `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Graines stables et identité du propriétaire [#stable-seeds--ownership]

| ID | Source | Description |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 de l’identifiant du propriétaire (`PlayerDescriptor.ownerId` pour un avatar distant, `ownerId` local pour l’avatar local, `ownerId` de l’objet s’il s’agit d’un objet que vous pouvez faire apparaître). Le résultat est stocké dans `intValue` pour que le mode `Mod` utilise un calcul entier. |
| `90001` | `SeedInstance` | CRC32 de l’`instanceId` de l’objet. Réservé aux objets que vous pouvez faire apparaître. |
| `90010` | `IsOwner` | `1` si le joueur qui voit l’avatar ou l’objet en est le propriétaire. |

:::note[À venir dans public-nightly]
Depuis le build 27128313 du 3 décembre 2026, neuf sources supplémentaires donnent les couleurs du joueur propriétaire, avec une valeur comprise entre `0` et `1` pour chaque canal. Les canaux de la couleur principale correspondent à `OwnerPrimaryColorR`, `G` et `B` (`90100` à `90102`), ceux de la couleur secondaire à `OwnerSecondaryColorR`, `G` et `B` (`90103` à `90105`) et ceux de la couleur d’émission à `OwnerEmissionColorR`, `G` et `B` (`90106` à `90108`). Le jeu identifie le propriétaire par le champ `PlayerDescriptor.ownerId` de l’avatar, par l’identifiant local `ownerId` si ce champ n’est pas renseigné, ou par le champ `ownerId` du prop. La couleur d’émission reprend la couleur principale si le propriétaire a choisi de l’utiliser à cet effet, et la couleur secondaire dans le cas contraire. Avec une référence `World`, les neuf valeurs restent à `0`. Lorsque le propriétaire est absent de l’instance, les sources renvoient les couleurs par défaut de ChilloutVR.
:::

## Modes d’application [#application-modes]

| ID | Mode | Effet |
|----|------|--------|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91` / `101` / `111` / `121` / `131` | `CompareLessThen` / `CompareLessThenEquals` / `CompareEquals` / `CompareMoreThenEquals` / `CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (calcul entier pour les graines) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Borne la valeur, puis la convertit dans la plage de sortie en utilisant les quatre opérandes `staticValue*`. |
