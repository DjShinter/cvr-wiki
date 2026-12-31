---
title: "PlayerAPI"
description: "La variable globale PlayerAPI et les objets Player donnent accès aux listes de joueurs, aux paramètres de base de leur Animator, à leurs positions et aux commandes de déplacement, de téléportation et de cinématique inverse du joueur local."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` répertorie les joueurs de l’instance sous forme d’objets [Player](#player). Pour chaque joueur, ces objets donnent accès à son identité, aux valeurs des paramètres de base de son Animator et à ses positions. Pour le joueur local, ils permettent également de piloter les déplacements, la téléportation, le vol, le changement d’avatar et les poids de la cinématique inverse (IK). Certaines de ces opérations sont réservées au propriétaire du contenu. Les déplacements dépendent aussi des réglages du joueur. Chaque client peut déplacer uniquement son joueur local, ce qui empêche un script de déplacer directement les autres joueurs. Pour les fonctions de rappel à l’arrivée ou au départ d’un joueur, voir les [événements de joueur](./events#player-events).

## Fonctions statiques [#static-functions]

| Nom | Description |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Joueur dont le nom d’utilisateur correspond exactement à celui indiqué (sensible à la casse), ou `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Joueur associé à cet identifiant, ou `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Joueur (local ou distant) le plus proche de `position`, ou `nil` si aucun joueur ne se trouve dans un rayon d’environ 3 km. |
| `IsFriendsWith(string userId) : bool` | Indique si cet utilisateur fait partie des amis du joueur local. Vaut aussi `true` pour l’identifiant du joueur local lui-même. |

## Propriétés statiques [#static-properties]

| Nom | Description |
| --- | --- |
| `LocalPlayer : Player` | Joueur local. |
| `AllPlayers : List<Player>` | Ensemble des joueurs, y compris le joueur local. |
| `RemotePlayers : List<Player>` | Ensemble des joueurs distants. |
| `PlayerCount : int` | Nombre de joueurs, joueur local compris. |

## Player [#player]

Un objet `Player` représente un joueur local ou distant. Les membres de cette section fonctionnent dans les deux cas. Avant de réutiliser une référence à un joueur, vérifiez-la avec `IsValid(player)`. Elle cesse d’être valide lorsque le joueur quitte l’instance.

### Propriétés [#properties]

| Nom | Description |
| --- | --- |
| `IsLocal : bool` | Indique si le joueur est local. |
| `IsRemote : bool` | Indique si le joueur est distant. |
| `Username : string` | Nom d’utilisateur du joueur. |
| `UserID : string` | Identifiant de l’utilisateur. Utilisez-le pour identifier le joueur de manière fiable, indépendamment de son nom d’utilisateur. |
| `Avatar : Avatar` | Objet [Avatar](./avatar-api#avatar) du joueur. |
| `Spawnables : List<Spawnable>` | Props que le joueur a fait apparaître (voir [Spawnable](./spawnable-api#spawnable)). |
| `Core` | [Paramètres de base](#core-parameters) du joueur. |
| `IsNameplateActive : bool` | Indique si l’étiquette de nom est affichée pour ce joueur, selon le réglage des étiquettes de nom locales ou distantes. |

### Paramètres de base [#core-parameters]

`Player.Core` donne accès en lecture seule aux valeurs des paramètres de base de l’Animator de l’avatar. Le jeu les utilise pour animer l’avatar. Elles peuvent donc différer des valeurs d’entrée brutes du joueur. La page [Paramètres de l’Animator](/avatars/animator-parameters/) explique comment chacune est calculée.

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
| `Core.Grounded : bool` | Le joueur est au sol. Vaut également vrai lorsqu’il nage, est assis ou en pause. |
| `Core.AFK : bool` | Le joueur est absent (casque VR retiré avec la détection d’absence active, ou mode AFK activé manuellement). |
| `Core.Toggle : int` | État de bascule sélectionné, de `0` à `7`. |
| `Core.Emote : int` | Emote à jouer, de `0` (aucune) à `8`. Pour le joueur local, la valeur revient à `0` dans les 0,1 s suivant son affectation. |
| `Core.CancelEmote : bool` | Vrai lorsqu’une emote doit s’interrompre, par exemple si le joueur se déplace. |
| `Core.VisemeIdx : int` | Indice du visème actuel, de `0` à `14`. Voir les [valeurs des visèmes](#viseme-values). |
| `Core.VisemeLoudness : float` | Intensité du visème, de `0.0` à `1.0`. |
| `Core.DistanceTo : float` | Distance au joueur local en mètres. Vaut toujours `0.0` pour le joueur local. |

`Core.GestureLeftIdx` et `Core.GestureRightIdx` suivent la valeur arrondie du geste, même si le contrôleur d’animation ne comporte aucun paramètre du même nom. Pour les joueurs distants, `Core.CancelEmote` vaut normalement `true` uniquement lorsqu’un joueur se déplace pendant une emote, et `false` dans les autres cas. Le jeu peut toutefois imposer la valeur `true` jusqu’à la prochaine mise à jour normale lorsque l’avatar redevient visible ou aux alentours d’une animation de mort au combat. Avant la version 2026.4.0, les deux valeurs `Idx` étaient actualisées uniquement si le contrôleur déclarait ces paramètres.

#### Valeurs des gestes [#gesture-values]

Ces valeurs correspondent à celles de l’énumération du CCK `ABI.CCK.Scripts.CVRCommon.GestureIndex` dans `Assembly-CSharp.dll`.

| Valeur | Geste |
| --- | --- |
| `-1` | Main ouverte |
| `0` | Neutre |
| `0` à `1` | Poing (fermeture progressive, `1` correspond au poing complètement fermé) |
| `2` | Pouce levé |
| `3` | Pistolet avec les doigts |
| `4` | Index pointé |
| `5` | Signe de la victoire (signe de paix) |
| `6` | Signe du rock |

La page [Gestes des mains](/avatars/hand-gestures/) explique comment chaque périphérique de commande produit ces valeurs.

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
| `GetForward(): Vector3` | Vecteur orienté vers l’avant du joueur. |

### Point de vue et point vocal [#view-and-voice-points]

| Nom | Description |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Position du point de vue dans le repère du monde. |
| `GetViewPointRotation() : Quaternion` | Rotation du point de vue dans le repère du monde. |
| `GetVoicePointPosition() : Vector3` | Position du point vocal dans le repère du monde. |
| `GetVoicePointRotation() : Quaternion` | Rotation du point vocal dans le repère du monde. |

Lorsqu’un joueur distant apparaît sur le client local sous la forme de son Lookalike ou de la silhouette de secours, ces quatre méthodes renvoient les données du point de vue et du point vocal du modèle de remplacement. Ils suivent donc la tête de ce modèle.

### Gravité [#gravity]

| Nom | Description |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Vecteur de gravité actuellement appliqué au joueur. |
| `GetGravityDirection() : Vector3` | Direction de la gravité appliquée au joueur. |

### Image de profil [#profile-picture]

Le téléchargement de l’image prend du temps. `RequestProfileImage` ne renvoie donc aucune valeur et appelle la fonction fournie une fois la requête terminée. L’exemple [Images de profil et d’avatar](../examples/player-profile-picture) illustre l’ensemble de l’opération.

| Nom | Description |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Demande l’image de profil du joueur. Passez `true` comme deuxième argument pour obtenir une `Texture` au lieu d’une `Texture2D` (nécessaire pour `Material.SetTexture`). |
| `callback(texture, userId)` | Appelée avec la texture (ou `nil` si le téléchargement échoue) et l’identifiant du joueur. |

### Étiquette de nom [#nameplate]

| Nom | Description |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Position de l’étiquette de nom au-dessus du joueur, dans le repère du monde. |

## Joueur local [#local-player]

Les membres suivants renvoient des valeurs uniquement pour le joueur local. Pour un joueur distant, les accesseurs en lecture renvoient `nil` et les méthodes restent sans effet.

### Conditions d’accès [#who-can-call-what]

Deux contrôles s’ajoutent aux [règles de contexte](./context-and-permissions).

Les méthodes réservées au propriétaire (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) fonctionnent uniquement lorsque le joueur local possède le contenu du script. Cela couvre tout script de monde, un script d’avatar sur le client du joueur qui le porte (`IsWornByMe`) et un script de prop sur le client du joueur qui l’a fait apparaître (`IsSpawnedByMe`). Dans tout autre contexte, l’appel provoque l’erreur `Access to method Respawn denied in a OTHER owner context.` et interrompt le script.

Les méthodes de déplacement (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) sont accessibles à tout script, mais le jeu applique leurs effets uniquement si le réglage du joueur concernant les *déplacements sans intervention* autorise le type de contenu dont provient le script. Les scripts de monde et les props que le monde fait apparaître sont toujours autorisés. Pour les scripts d’avatar et de prop, le réglage autorise par défaut les avatars que porte le joueur local ou un ami, ainsi que les props que l’un d’eux a fait apparaître. En outre, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` et la plupart des surcharges de `TeleportPlayerTo` fonctionnent depuis un avatar ou un prop uniquement si le monde autorise le vol. Si une commande de déplacement depuis l’avatar semble sans effet, vérifiez en premier lieu ces deux réglages.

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
| `GetPlaySpaceOffset() : Vector3` | Décalage local du centre de l’espace de jeu à la position du joueur. |
| `GetControllerVelocity() : Vector3` | Vitesse actuelle du contrôleur de déplacement du joueur. |

### Déplacement [#movement]

| Nom | Description |
| --- | --- |
| `Respawn() : void` | Fait réapparaître le joueur. Réservée au propriétaire. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Active ou désactive le vol et le mode sans collisions. Réservée au propriétaire. |
| `SetImmobilized(bool isImmobilized) : void` | Immobilise le joueur ou lui rend sa liberté de mouvement. Réservée au propriétaire. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Applique une force au joueur. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Propulse le joueur avec la vitesse indiquée. |
| `ResetAllForces() : void` | Annule toutes les forces exercées sur le joueur. |
| `PauseGroundConstraint() : void` | Suspend le maintien au sol pendant 0,1 s pour permettre au joueur de quitter le sol. |
| `SetControllerVelocity(Vector3 velocity) : void` | Définit la vitesse du contrôleur de déplacement du joueur. |
| `SetPosition(Vector3 worldPosition) : void` | Déplace le joueur sans interpolation, sans recalage au sol ni conservation de sa vitesse. Pour régler ces options, utilisez la [téléportation](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Fait pivoter le joueur dans les mêmes conditions. |

### Téléportation [#teleportation]

| Nom | Description |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Téléporte le joueur à une position, avec la possibilité d’appliquer un écart de rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Téléporte le joueur à une position et selon une rotation exprimée en angles d’Euler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Téléporte le joueur à une position selon la rotation indiquée. Cette surcharge fonctionne même si le monde interdit le vol. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Téléporte le joueur à la position et à l’orientation d’un Transform. |

### Gestion de l’avatar [#avatar-management]

| Nom | Description |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Charge un avatar pour le joueur local. Renvoie `false` pendant le délai commun de 3 secondes entre deux changements d’avatar. Réservée au propriétaire. |

### Contrôle de la cinématique inverse [#ik-control]

#### Propriétés [#properties-2]

| Nom | Description |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Axe local de l’os de la main gauche, du poignet vers la paume. |
| `IKLeftPalmToThumbAxis : Vector3` | Axe local de l’os de la main gauche, de la paume vers le pouce. |
| `IKRightWristToPalmAxis : Vector3` | Axe correspondant pour la main droite. |
| `IKRightPalmToThumbAxis : Vector3` | Axe correspondant pour la main droite. |

#### Méthodes [#methods-1]

Tous les poids sont compris entre `0.0` et `1.0`. Ces méthodes sont toutes réservées au propriétaire.

| Nom | Description |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Poids de la tête dans le système de contrôle du corps. |
| `SetBodyControlPelvisWeight(float value) : void` | Poids du bassin dans le système de contrôle du corps. |
| `SetBodyControlLeftArmWeight(float value) : void` | Poids du bras gauche dans le système de contrôle du corps. |
| `SetBodyControlRightArmWeight(float value) : void` | Poids du bras droit dans le système de contrôle du corps. |
| `SetBodyControlLeftLegWeight(float value) : void` | Poids de la jambe gauche dans le système de contrôle du corps. |
| `SetBodyControlRightLegWeight(float value) : void` | Poids de la jambe droite dans le système de contrôle du corps. |
| `SetBodyControlLocomotionWeight(float value) : void` | Poids de la locomotion dans le système de contrôle du corps. |
