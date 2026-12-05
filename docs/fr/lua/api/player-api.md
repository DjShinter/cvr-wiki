---
title: "PlayerAPI"
description: "La variable globale PlayerAPI et l’objet Player donnent accès aux listes de joueurs, aux paramètres de base d’Animator, aux positions ainsi qu’au déplacement, à la téléportation et au contrôle de l’IK du joueur local."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` répertorie les joueurs de l’instance et vous donne accès à leurs objets [Player](#player). Vous pouvez lire l’identité, les paramètres de base d’Animator et la position de chaque joueur. Pour le joueur local, vous pouvez aussi agir sur le déplacement, la téléportation, le vol, le changement d’avatar et les poids de l’IK. La plupart de ces opérations dépendent du propriétaire du contenu et des paramètres de déplacement du joueur. Pour réagir à l’arrivée ou au départ d’un joueur, consultez les [événements de joueur](./events#player-events).

## Fonctions statiques

| Nom | Description |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Le joueur qui porte ce nom d’utilisateur, ou `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Le joueur qui possède cet identifiant, ou `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Le joueur (local ou distant) le plus proche de `position`. |
| `IsFriendsWith(string userId) : bool` | Indique si cet utilisateur fait partie des amis du joueur local. |

## Propriétés statiques

| Nom | Description |
| --- | --- |
| `LocalPlayer : Player` | Le joueur local. |
| `AllPlayers : List<Player>` | Tous les joueurs, y compris le joueur local. |
| `RemotePlayers : List<Player>` | Tous les joueurs distants. |
| `PlayerCount : int` | Nombre de joueurs, y compris le joueur local. |

## Player

Un objet `Player` représente le joueur local ou un joueur distant. Les membres de cette section fonctionnent dans les deux cas. Si vous avez conservé une référence à un joueur, vérifiez-la avec `IsValid(player)` avant de l’utiliser. Elle devient invalide dès que le joueur quitte l’instance.

### Propriétés

| Nom | Description |
| --- | --- |
| `IsLocal : bool` | Indique s’il s’agit du joueur local. |
| `IsRemote : bool` | Indique s’il s’agit d’un joueur distant. |
| `Username : string` | Nom d’utilisateur du joueur. |
| `UserID : string` | Identifiant du joueur. Utilisez cet identifiant pour reconnaître le joueur de façon fiable. |
| `Avatar : Avatar` | L’objet [Avatar](./avatar-api#avatar) du joueur. |
| `Spawnables : List<Spawnable>` | Props que le joueur a fait apparaître (voir [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Les [paramètres de base](#core-parameters) du joueur. |
| `IsNameplateActive : bool` | Indique si l’étiquette de nom du joueur est affichée, selon le réglage applicable au joueur local ou distant. |

### Paramètres de base

`Player.Core` donne accès en lecture seule aux paramètres de base d’Animator de l’avatar. Le jeu calcule ces valeurs pour animer l’avatar. Elles peuvent donc différer des commandes brutes du joueur. La page [Paramètres d’Animator](/avatars/animator-parameters/) explique comment chaque valeur est calculée.

| Nom | Description |
| --- | --- |
| `Core.MovementX : float` | Valeur du déplacement horizontal, de `-1.0` à `1.0`. |
| `Core.MovementY : float` | Valeur du déplacement vers l’avant, de `-1.0` à `1.0`. |
| `Core.GestureLeft : float` | Geste de la main gauche, de `-1.0` à `6.0`. La plage de `0.0` à `1.0` correspond à la fermeture progressive du poing. Voir les [valeurs des gestes](#gesture-values). |
| `Core.GestureLeftIdx : float` | Valeur du geste de la main gauche arrondie à l’entier le plus proche. |
| `Core.GestureRight : float` | Geste de la main droite, dans la même plage. |
| `Core.GestureRightIdx : float` | Valeur du geste de la main droite arrondie à l’entier le plus proche. |
| `Core.Crouching : bool` | Le joueur est accroupi. |
| `Core.Prone : bool` | Le joueur est allongé à plat ventre. |
| `Core.Flying : bool` | Le joueur vole ou utilise les commandes en apesanteur. |
| `Core.Sitting : bool` | Le joueur est assis. |
| `Core.Swimming : bool` | Le joueur nage. |
| `Core.Grounded : bool` | Le joueur est au sol. Vrai également s’il nage, s’il est assis ou s’il est en pause. |
| `Core.AFK : bool` | Le joueur est absent. Il a retiré son casque VR alors que la détection d’absence est active, ou il a activé manuellement le mode AFK. |
| `Core.Toggle : int` | État de bascule sélectionné, de `0` à `7`. |
| `Core.Emote : int` | Emote à jouer, de `0` (aucune) à `8`. Pour le joueur local, la valeur revient à `0` au plus tard 0,1 s après avoir été définie. |
| `Core.CancelEmote : bool` | Vrai lorsqu’une emote doit s’arrêter, par exemple quand le joueur se déplace. |
| `Core.VisemeIdx : int` | Indice du visème actuel, de `0` à `14`. Voir les [valeurs des visèmes](#viseme-values). |
| `Core.VisemeLoudness : float` | Intensité du visème, de `0.0` à `1.0`. |
| `Core.DistanceTo : float` | Distance au joueur local, en mètres. Vaut toujours `0.0` pour le joueur local. |

:::note[Coming in public-nightly]
Depuis la version 27075534 (2026-12-02), `Core.GestureLeftIdx` et `Core.GestureRightIdx` suivent la valeur arrondie du geste même si le contrôleur de l’avatar ne possède pas de paramètre du même nom. Auparavant, il fallait que ce paramètre existe pour que ces valeurs se mettent à jour. Pour un joueur distant, `Core.CancelEmote` vaut normalement `true` uniquement si une emote est en cours et que le joueur se déplace, et `false` dans les autres cas. Le jeu peut tout de même forcer la valeur à `true` jusqu’à la prochaine mise à jour normale quand l’avatar s’affiche de nouveau ou au moment d’une animation de mort en combat.
:::

#### Valeurs des gestes

Ces valeurs correspondent à l’énumération du CCK `ABI.CCK.Scripts.CVRCommon.GestureIndex` dans `Assembly-CSharp.dll`.

| Valeur | Geste |
| --- | --- |
| `-1` | Main ouverte |
| `0` | Neutre |
| `0` à `1` | Poing (fermeture progressive, `1` correspond au poing fermé) |
| `2` | Pouce levé |
| `3` | Pistolet avec les doigts |
| `4` | Index pointé |
| `5` | Signe de la victoire (signe de paix) |
| `6` | Signe du rock |

La page [Gestes des mains](/avatars/hand-gestures/) explique comment chaque périphérique génère ces valeurs.

#### Valeurs des visèmes

| Indice | Visème | Indice | Visème | Indice | Visème |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position et orientation

| Nom | Description |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Position actuelle du joueur dans le repère du monde. |
| `GetRotation() : Quaternion` | Rotation actuelle du joueur dans le repère du monde. |
| `GetForward(): Vector3` | Vecteur qui pointe vers l’avant du joueur. |

### Point de vue et point d’émission de la voix

| Nom | Description |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Position du point de vue dans le repère du monde. |
| `GetViewPointRotation() : Quaternion` | Rotation du point de vue dans le repère du monde. |
| `GetVoicePointPosition() : Vector3` | Position du point d’émission de la voix dans le repère du monde. |
| `GetVoicePointRotation() : Quaternion` | Rotation du point d’émission de la voix dans le repère du monde. |

### Gravité

| Nom | Description |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Vecteur de gravité qui s’applique actuellement au joueur. |
| `GetGravityDirection() : Vector3` | Direction de la gravité qui s’applique au joueur. |

### Image de profil

`RequestProfileImage` ne renvoie aucune valeur. La méthode lance le téléchargement de l’image et appelle votre fonction à la fin de la requête. L’[exemple sur l’image de profil du joueur et l’image de l’avatar](../examples/player-profile-picture) montre comment l’utiliser.

| Nom | Description |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Demande l’image de profil du joueur. Passez `true` en deuxième argument pour recevoir une `Texture` au lieu d’une `Texture2D`. C’est nécessaire pour `Material.SetTexture`. |
| `callback(texture, userId)` | Fonction appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant du joueur. |

### Étiquette de nom

| Nom | Description |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Position de l’étiquette de nom au-dessus du joueur, dans le repère du monde. |

## Joueur local

Les membres ci-dessous fonctionnent uniquement sur le joueur local. Sur un joueur distant, les lectures renvoient `nil` et les méthodes sont sans effet.

### Conditions d’accès

Deux contrôles s’ajoutent aux [règles de contexte](./context-and-permissions).

Les méthodes réservées au propriétaire (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) exigent que le contexte de propriétaire du script soit local. Elles sont accessibles à tout script de monde, aux scripts d’un avatar pour le joueur qui le porte (`IsWornByMe`) et aux scripts d’un prop pour le joueur qui l’a fait apparaître (`IsSpawnedByMe`). Les autres scripts reçoivent une erreur d’accès.

Tout script peut appeler les méthodes de déplacement (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`). Le jeu applique toutefois ces déplacements uniquement si le réglage du joueur autorise la source du script à le déplacer sans intervention de sa part. Les scripts de monde et les props que le monde fait apparaître sont toujours autorisés. Par défaut, le réglage autorise les scripts d’un avatar que porte le joueur local ou un ami, ainsi que ceux d’un prop que l’un d’eux a fait apparaître. De plus, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` et la plupart des surcharges de `TeleportPlayerTo` ne fonctionnent depuis un avatar ou un prop que si le monde autorise le vol. Si un appel de déplacement depuis votre avatar semble sans effet, commencez par vérifier ces deux réglages.

### Propriétés

| Nom | Description |
| --- | --- |
| `IsAuthenticated : bool` | Indique si le joueur est authentifié. |
| `IsUsingVR : bool` | Indique si le joueur est en VR. |
| `ImmersionDepth : float` | Degré d’immersion du joueur dans l’eau, de `0` (hors de l’eau) à `1` (entièrement immergé). |
| `IsImmobilized : bool` | Indique si le joueur est immobilisé. |
| `IsFlying : bool` | Indique si le joueur vole. |
| `IsFlyingWithNoClip : bool` | Indique si le joueur vole sans collisions. |
| `IsFlightAllowed : bool` | Indique si le monde actuel autorise le vol. |

### Méthodes

| Nom | Description |
| --- | --- |
| `GetHeadingOffset() : float` | Angle entre l’avant de l’espace de jeu et la direction actuelle du joueur. |
| `GetPlaySpaceScale() : float` | Rapport entre la taille de l’avatar et la taille réelle du joueur. |
| `GetPlaySpaceOffset() : Vector3` | Décalage local entre le centre de l’espace de jeu et la position du joueur. |
| `GetControllerVelocity() : Vector3` | Vitesse actuelle du contrôleur de déplacement du joueur. |

### Déplacement

| Nom | Description |
| --- | --- |
| `Respawn() : void` | Fait réapparaître le joueur. Réservée au propriétaire. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Active ou désactive le vol et le mode sans collisions. Réservée au propriétaire. |
| `SetImmobilized(bool isImmobilized) : void` | Immobilise le joueur ou lui rend sa liberté de mouvement. Réservée au propriétaire. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Applique une force au joueur. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Propulse le joueur avec la vitesse indiquée. |
| `ResetAllForces() : void` | Supprime toutes les forces appliquées au joueur. |
| `PauseGroundConstraint() : void` | Suspend le maintien au sol pendant 0,1 s pour permettre au joueur de quitter le sol. |
| `SetControllerVelocity(Vector3 velocity) : void` | Définit la vitesse du contrôleur de déplacement du joueur. |
| `SetPosition(Vector3 worldPosition) : void` | Déplace le joueur sans interpolation, sans le recaler au sol et sans conserver sa vitesse. Pour régler ces options, utilisez la [téléportation](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Fait pivoter le joueur dans les mêmes conditions. |

### Téléportation

| Nom | Description |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Téléporte le joueur à une position et applique, si demandé, un écart de rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Téléporte le joueur à une position avec une rotation exprimée en angles d’Euler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Téléporte le joueur à une position avec la rotation indiquée. Cette surcharge fonctionne même si le monde interdit le vol. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Téléporte le joueur à la position et à l’orientation d’un Transform. |

### Gestion de l’avatar

| Nom | Description |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Charge un avatar pour le joueur local. Renvoie `false` pendant le délai commun de 3 secondes entre deux changements d’avatar. Réservée au propriétaire. |

### Contrôle de l’IK

#### Propriétés

| Nom | Description |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Axe local de l’os de la main gauche, orienté du poignet vers la paume. |
| `IKLeftPalmToThumbAxis : Vector3` | Axe local de l’os de la main gauche, orienté de la paume vers le pouce. |
| `IKRightWristToPalmAxis : Vector3` | Axe équivalent pour la main droite. |
| `IKRightPalmToThumbAxis : Vector3` | Axe équivalent pour la main droite. |

#### Méthodes

Tous les poids vont de `0.0` à `1.0`. Ces méthodes sont réservées au propriétaire.

| Nom | Description |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Poids de la tête dans le système de contrôle du corps. |
| `SetBodyControlPelvisWeight(float value) : void` | Poids du bassin dans le système de contrôle du corps. |
| `SetBodyControlLeftArmWeight(float value) : void` | Poids du bras gauche dans le système de contrôle du corps. |
| `SetBodyControlRightArmWeight(float value) : void` | Poids du bras droit dans le système de contrôle du corps. |
| `SetBodyControlLeftLegWeight(float value) : void` | Poids de la jambe gauche dans le système de contrôle du corps. |
| `SetBodyControlRightLegWeight(float value) : void` | Poids de la jambe droite dans le système de contrôle du corps. |
| `SetBodyControlLocomotionWeight(float value) : void` | Poids de la locomotion dans le système de contrôle du corps. |
