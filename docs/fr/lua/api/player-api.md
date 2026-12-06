---
title: "PlayerAPI"
description: "La variable globale PlayerAPI et les objets Player donnent accès aux listes de joueurs, aux paramètres de base de leur Animator et à leurs positions, ainsi qu’aux commandes de déplacement, de téléportation et de cinématique inverse du joueur local."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` répertorie les joueurs de l’instance sous forme d’objets [Player](#player), qui donnent accès à leur identité, aux paramètres de base de leur Animator et à leurs positions. Pour le joueur local, l’API permet aussi de piloter ses déplacements et son vol, de le téléporter, de changer son avatar et de régler les poids de la cinématique inverse (IK). La plupart de ces opérations dépendent du contexte de propriétaire du script et des réglages de déplacement du joueur. Pour les fonctions de rappel à l’arrivée ou au départ d’un joueur, consultez les [événements de joueur](./events#player-events).

## Fonctions statiques [#static-functions]

| Nom | Description |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Le joueur qui porte ce nom d’utilisateur, ou `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Le joueur qui possède cet identifiant, ou `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Le joueur (local ou distant) le plus proche de `position`. |
| `IsFriendsWith(string userId) : bool` | Indique si cet utilisateur fait partie des amis du joueur local. |

## Propriétés statiques [#static-properties]

| Nom | Description |
| --- | --- |
| `LocalPlayer : Player` | Le joueur local. |
| `AllPlayers : List<Player>` | Tous les joueurs, y compris le joueur local. |
| `RemotePlayers : List<Player>` | Tous les joueurs distants. |
| `PlayerCount : int` | Nombre de joueurs, y compris le joueur local. |

## Player [#player]

Les membres d’un objet `Player` présentés ici s’utilisent aussi bien avec le joueur local qu’avec les joueurs distants. Avant de réutiliser une référence conservée par le script, vérifiez sa validité avec `IsValid(player)`, car elle cesse d’être valide dès que le joueur quitte l’instance.

### Propriétés [#properties]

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

### Paramètres de base [#core-parameters]

`Player.Core` expose en lecture seule les valeurs des paramètres de base de l’Animator. Comme le jeu les calcule pour animer l’avatar, elles peuvent différer des commandes brutes du joueur. La page [Paramètres de l’Animator](/avatars/animator-parameters/) décrit la façon dont le jeu produit chacune de ces valeurs.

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

:::note[À venir dans public-nightly]
Depuis le build 27075534 (2 décembre 2026), `Core.GestureLeftIdx` et `Core.GestureRightIdx` prennent la valeur arrondie du geste même si le contrôleur d’animation de l’avatar ne définit pas de paramètres du même nom, auparavant nécessaires à leur mise à jour. Pour un joueur distant, `Core.CancelEmote` vaut normalement `true` si le joueur se déplace pendant une emote et `false` dans les autres cas. Lorsque l’avatar redevient visible ou dans la période qui entoure une animation de mort au combat, le jeu peut toutefois imposer la valeur `true` jusqu’à la prochaine mise à jour normale du paramètre.
:::

#### Valeurs des gestes [#gesture-values]

Ces valeurs sont celles de l’énumération `ABI.CCK.Scripts.CVRCommon.GestureIndex` du CCK, dans `Assembly-CSharp.dll`.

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

La page [Gestes des mains](/avatars/hand-gestures/) détaille la façon dont ces valeurs sont obtenues selon le périphérique de commande.

#### Valeurs des visèmes [#viseme-values]

| Indice | Visème | Indice | Visème | Indice | Visème |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position et orientation [#position-and-orientation]

| Nom | Description |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Position actuelle du joueur dans le repère du monde. |
| `GetRotation() : Quaternion` | Rotation actuelle du joueur dans le repère du monde. |
| `GetForward(): Vector3` | Vecteur qui pointe vers l’avant du joueur. |

### Point de vue et point vocal [#view-and-voice-points]

| Nom | Description |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Position du point de vue dans le repère du monde. |
| `GetViewPointRotation() : Quaternion` | Rotation du point de vue dans le repère du monde. |
| `GetVoicePointPosition() : Vector3` | Position du point d’émission de la voix dans le repère du monde. |
| `GetVoicePointRotation() : Quaternion` | Rotation du point d’émission de la voix dans le repère du monde. |

### Gravité [#gravity]

| Nom | Description |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Vecteur de gravité qui s’applique actuellement au joueur. |
| `GetGravityDirection() : Vector3` | Direction de la gravité qui s’applique au joueur. |

### Image de profil [#profile-picture]

Comme l’image doit d’abord être téléchargée, `RequestProfileImage` ne renvoie aucune valeur et appelle la fonction de rappel fournie à la fin de la requête. L’exemple [Images de profil et d’avatar](../examples/player-profile-picture) montre le déroulement complet de l’opération.

| Nom | Description |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Demande l’image de profil du joueur. Passez `true` en deuxième argument pour recevoir une `Texture` au lieu d’une `Texture2D`. C’est nécessaire pour `Material.SetTexture`. |
| `callback(texture, userId)` | Fonction appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant du joueur. |

### Étiquette de nom [#nameplate]

| Nom | Description |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Position de l’étiquette de nom au-dessus du joueur, dans le repère du monde. |

## Joueur local [#local-player]

Les membres de cette section s’appliquent uniquement au joueur local. Pour un joueur distant, les accesseurs en lecture renvoient `nil` et les appels de méthode restent sans effet.

### Conditions d’accès [#who-can-call-what]

Aux [règles de contexte](./context-and-permissions) s’ajoutent deux contrôles dont l’application dépend de la méthode appelée.

Les méthodes réservées au propriétaire (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) exigent un contexte de propriétaire local. Cette condition est remplie pour tout script de monde, ainsi que pour les scripts d’un avatar que porte le joueur local (`IsWornByMe`) ou d’un prop qu’il a fait apparaître (`IsSpawnedByMe`). Un appel depuis tout autre script provoque une erreur d’accès.

Tout script peut appeler les méthodes de déplacement (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), mais le jeu n’applique l’appel que si le réglage du joueur autorise le contenu dont provient le script à le déplacer sans son intervention. Les scripts de monde et ceux des props que le monde fait apparaître bénéficient toujours de cette autorisation. Pour les scripts d’avatar et les autres scripts de prop, le réglage autorise par défaut les avatars que porte le joueur local ou l’un de ses amis, ainsi que les props que l’un d’eux a fait apparaître. Dans un script d’avatar ou de prop, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` et la plupart des surcharges de `TeleportPlayerTo` exigent aussi que le monde autorise le vol. Si un appel de déplacement depuis l’avatar local semble sans effet, vérifiez d’abord le réglage du joueur et l’autorisation de vol du monde.

### Propriétés [#properties-1]

| Nom | Description |
| --- | --- |
| `IsAuthenticated : bool` | Indique si le joueur est authentifié. |
| `IsUsingVR : bool` | Indique si le joueur est en VR. |
| `ImmersionDepth : float` | Degré d’immersion du joueur dans l’eau, de `0` (hors de l’eau) à `1` (entièrement immergé). |
| `IsImmobilized : bool` | Indique si le joueur est immobilisé. |
| `IsFlying : bool` | Indique si le joueur vole. |
| `IsFlyingWithNoClip : bool` | Indique si le joueur vole sans collisions. |
| `IsFlightAllowed : bool` | Indique si le monde actuel autorise le vol. |

### Méthodes [#methods]

| Nom | Description |
| --- | --- |
| `GetHeadingOffset() : float` | Angle entre l’avant de l’espace de jeu et la direction actuelle du joueur. |
| `GetPlaySpaceScale() : float` | Rapport entre la taille de l’avatar et la taille réelle du joueur. |
| `GetPlaySpaceOffset() : Vector3` | Décalage local entre le centre de l’espace de jeu et la position du joueur. |
| `GetControllerVelocity() : Vector3` | Vitesse actuelle du contrôleur de déplacement du joueur. |

### Déplacement [#movement]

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

### Téléportation [#teleportation]

| Nom | Description |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Téléporte le joueur à une position et applique, si demandé, un écart de rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Téléporte le joueur à une position avec une rotation exprimée en angles d’Euler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Téléporte le joueur à une position avec la rotation indiquée. Cette surcharge fonctionne même si le monde interdit le vol. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Téléporte le joueur à la position et à l’orientation d’un Transform. |

### Gestion de l’avatar [#avatar-management]

| Nom | Description |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Charge un avatar pour le joueur local. Renvoie `false` pendant le délai commun de 3 secondes entre deux changements d’avatar. Réservée au propriétaire. |

### Contrôle de la cinématique inverse [#ik-control]

#### Propriétés [#properties-2]

| Nom | Description |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Axe local de l’os de la main gauche, orienté du poignet vers la paume. |
| `IKLeftPalmToThumbAxis : Vector3` | Axe local de l’os de la main gauche, orienté de la paume vers le pouce. |
| `IKRightWristToPalmAxis : Vector3` | Axe équivalent pour la main droite. |
| `IKRightPalmToThumbAxis : Vector3` | Axe équivalent pour la main droite. |

#### Méthodes [#methods-1]

Ces méthodes, réservées au propriétaire, prennent toutes un poids compris entre `0.0` et `1.0`.

| Nom | Description |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Poids de la tête dans le système de contrôle du corps. |
| `SetBodyControlPelvisWeight(float value) : void` | Poids du bassin dans le système de contrôle du corps. |
| `SetBodyControlLeftArmWeight(float value) : void` | Poids du bras gauche dans le système de contrôle du corps. |
| `SetBodyControlRightArmWeight(float value) : void` | Poids du bras droit dans le système de contrôle du corps. |
| `SetBodyControlLeftLegWeight(float value) : void` | Poids de la jambe gauche dans le système de contrôle du corps. |
| `SetBodyControlRightLegWeight(float value) : void` | Poids de la jambe droite dans le système de contrôle du corps. |
| `SetBodyControlLocomotionWeight(float value) : void` | Poids de la locomotion dans le système de contrôle du corps. |
