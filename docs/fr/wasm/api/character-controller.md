---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController lit et règle le déplacement du joueur local : vitesses, frottement, sauts, gravité, forces, téléportation, immobilisation."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

`CVR.LocalPlayer.CharacterController` permet de modifier les déplacements du joueur local, par exemple pour créer des zones de faible gravité, des tremplins et des accélérateurs, téléporter le joueur ou régler la nage et le vol. Cette classe statique compte 138 membres et agit toujours sur le joueur local du client qui exécute l’instruction.

## Disponibilité et joueurs concernés [#where-it-works-and-whom-it-moves]

Tous les accesseurs en lecture (`Get*`, `Is*`, `Was*`, `Has*`, ainsi que `ConstrainVectorToPlane` et `ConstrainDirectionToPlane`) fonctionnent dans les scripts de monde, de prop et d’avatar. Tous les appels qui modifient une valeur (accesseurs en écriture, forces, téléportations, `PauseGroundConstraint`, `Reset`) fonctionnent dans les scripts de monde et de prop, et lèvent une exception dans les scripts d’avatar dans la version actuelle du jeu.

Les appels modifient uniquement le joueur local, mais les scripts de monde s’exécutent sur tous les clients et les scripts de prop sur tous les clients qui les autorisent. Un appel inconditionnel à `SetMaxWalkSpeed(6f)` dans un prop modifie donc les déplacements de chaque joueur dont le client exécute le script du prop, chacun sur son propre client. Le jeu ne réserve pas ces appels au monde ni au joueur qui a fait apparaître le prop. Ajoutez les conditions nécessaires : dans un événement de déclenchement, vérifiez `player == LocalPlayer.PlayerObject` et, dans un prop qui doit agir uniquement sur le joueur qui l’a fait apparaître, vérifiez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (dans un monde, cet appel renvoie `Any` et non `Self`).

Lorsque le joueur quitte le monde, le jeu appelle `Reset()`. Les réglages ne se propagent donc jamais au monde suivant. Dans le monde actuel, ils restent en vigueur jusqu’à leur modification, à un appel à `Reset()` ou à l’exécution d’un accesseur en écriture de `CVRWorld` (voir ci-dessous). Les distances sont exprimées en mètres, les vitesses en mètres par seconde et les durées en secondes, comme dans le reste de Unity.

## Réglages de déplacement du monde [#the-worlds-movement-settings]

Le composant `CVRWorld` du monde modifie certaines de ces mêmes valeurs (voir [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Lorsque Advanced Settings est activé, Base Movement Speed règle les vitesses de marche, de nage et de vol, tandis que Jump Height règle l’impulsion de saut, égale à la racine carrée de 36 fois la hauteur. La hauteur par défaut de 1 donne une impulsion de 6, et une hauteur de 2 donne environ 8,5. Sans Advanced Settings, le composant écrit 2 et 6. Il écrit ces valeurs au chargement du monde, puis chaque fois qu’un UnityEvent appelle `ApplyMovementSettings` ou un accesseur en écriture de `CVRWorld`, comme `SetBaseMovementSpeed`, `SetJumpHeight` ou `SetGravity`. Ces appels remplacent donc les quatre valeurs éventuellement définies par le script.

`Reset()` rétablit les valeurs par défaut du jeu indiquées dans les tableaux ci-dessous, indépendamment des réglages de `CVRWorld`. Dans un monde doté de réglages de déplacement propres, lisez les valeurs avec les accesseurs en lecture avant de les modifier, puis rétablissez-les explicitement.

Les vitesses indiquées sont des vitesses de base. Pendant un sprint, les vitesses de marche et de nage sont multipliées par le Sprint Multiplier du monde (2 par défaut). En position accroupie ou allongée, les multiplicateurs Crouch et Prone (0,5 et 0,3) s’appliquent à la place, sauf en suivi du corps entier. Les multiplicateurs Strafe et In-Air Movement s’appliquent pendant les déplacements latéraux et dans les airs. La vitesse de vol est multipliée par Fly Multiplier (5 par défaut, en VR uniquement tant que le joueur maintient la commande de saut, sauf s’il a activé VR Fast Flight), puis encore par 2,5 pendant un sprint. Avec les multiplicateurs par défaut, `SetMaxFlySpeed(10f)` permet donc à un joueur en mode bureau de voler à 50 m/s, ou à 125 m/s en sprintant. Si le joueur active Scale Movement Speed with Avatar Scale dans les paramètres du jeu, toutes ses vitesses sont également multipliées par `LocalPlayer.GetPlaySpaceScale()`, dont la valeur est limitée à l’intervalle de 0,05 à 1. Il se déplace donc plus lentement avec un petit avatar.

## Collider et contact avec le sol [#collider-and-ground]

| Réglage | Lecture | Écriture | Valeur rétablie par `Reset()` |
| --- | --- | --- | --- |
| Centre du collider | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Dimensions du collider | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Centre de déplacement | `Vector3 GetWorldCenter()` | | |
| Capsule de déplacement | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | non réinitialisé |
| Limite de pente en degrés | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Forçage de la limite de pente | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Hauteur de marche | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Marge d’appui sur un rebord | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Hauteur supplémentaire d’appui sur un rebord | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Calques avec lesquels le joueur entre en collision | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | non réinitialisé |
| Maintien du joueur au sol | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| État du contact au sol (lecture seule) | Signification |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Contact avec le sol au pas de déplacement actuel ou au précédent |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Contact avec un sol dont la pente respecte la limite |
| `bool IsGrounded()`, `bool WasGrounded()` | Appui sur un sol praticable |
| `Vector3 GetLandedVelocity()` | Vitesse au dernier atterrissage |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | État de la contrainte de maintien au sol |

`void PauseGroundConstraint(float seconds = 0.1f)` permet au joueur de quitter le sol pendant la durée indiquée. Appelez cette méthode juste avant de propulser le joueur vers le haut ou de lui appliquer une poussée ascendante, sinon le contrôleur le maintient au sol.

| Contrainte de déplacement dans un plan | Signification |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Limite les déplacements au plan défini par cette normale, par exemple `Vector3.forward` pour une vue de côté |
| `void ResetPlaneConstraint()` | Supprime la contrainte. `Reset()` fait de même |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Contrainte actuelle |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Projettent les vecteurs du script sur ce plan |

## Plateformes et interactions physiques [#platforms-and-physics-objects]

| Réglage | Lecture | Écriture | Valeur rétablie par `Reset()` |
| --- | --- | --- | --- |
| Suivi du déplacement de la plateforme sous les pieds | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Suivi de la rotation de la plateforme | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Conservation de la vitesse de la plateforme en la quittant | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Poussée des corps rigides | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Intensité de la poussée | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` permet au joueur de traverser un collider donné ou de rétablir les collisions avec celui-ci.

## Vitesses et frottements [#speeds-and-friction]

| Réglage | Lecture | Écriture | Valeur rétablie par `Reset()` |
| --- | --- | --- | --- |
| Vitesse de marche | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Vitesse de marche analogique minimale | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Accélération | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Freinage pendant la marche | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Frottement au sol | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Vitesse maximale de chute | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Freinage pendant la chute | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Frottement latéral pendant la chute | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Contrôle en l’air | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Vitesse de vol | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Freinage pendant le vol | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Frottement en vol | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Vitesse de nage | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Freinage pendant la nage | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Frottement pendant la nage | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Flottabilité | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Utilisation d’un frottement de freinage distinct | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Frottement de freinage | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Utilisation d’une décélération de freinage distincte | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Décélération de freinage | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Force d’appui sur la surface sous les pieds du joueur | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Intensité de cette force d’appui | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

Les méthodes `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` et `float GetFallingTime()` permettent de consulter les déplacements en cours.

## Sauts [#jumping]

| Réglage | Lecture | Écriture | Valeur rétablie par `Reset()` |
| --- | --- | --- | --- |
| Autorisation de sauter | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Nombre de sauts avant l’atterrissage | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Impulsion de saut | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Durée maximale de maintien de la commande pour gagner en hauteur | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Délai maximal de prise en compte du saut avant l’atterrissage | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Délai maximal de prise en compte du saut après avoir quitté le sol | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` et `int GetJumpCurrentCount()` renseignent sur le saut en cours. Pour permettre au joueur d’effectuer un double saut, appelez `SetJumpMaxCount(2)`.

## Forces et vitesse [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Passez `forceMode` sous forme d’une valeur de `UnityEngine.ForceMode` convertie en `int` : `(int)ForceMode.Force` vaut 0, `Impulse` vaut 1, `VelocityChange` vaut 2 et `Acceleration` vaut 5. `LaunchCharacter` ajoute `launchVelocity` à la vitesse du joueur. Chaque indicateur, lorsqu’il est activé, remplace la composante correspondante de la vitesse (verticale ou latérale) au lieu de l’additionner.

Ce tremplin, un script de monde placé sur un collider de déclenchement, propulse chaque joueur qui y entre sur son propre client :

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class JumpPad : WasmBehaviour
{
    public float launchSpeed = 12f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject) return;
        // Let go of the ground first, or the controller snaps the player back down.
        LocalPlayer.CharacterController.PauseGroundConstraint(0.2f);
        LocalPlayer.CharacterController.LaunchCharacter(transform.up * launchSpeed, true, false);
    }
}
```

## Position, rotation et téléportation [#position-rotation-and-teleport]

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void MoveTo(Vector3 position);
public static void OffsetBy(Vector3 offset);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`GetPosition()` renvoie la position du joueur. En mode bureau, c’est la position de l’objet du joueur. En VR, c’est le point au sol sous le casque. `GetRotation()` renvoie la rotation de l’objet du joueur en mode bureau et l’orientation du casque en VR.

| Appel | Rôle |
| --- | --- |
| `TeleportTo` | Place le joueur à `position`, annule les forces et le lien avec la plateforme sur laquelle il se tenait, puis remet la vitesse à zéro sauf si `preserveVelocity` vaut true. `updateGround` détecte le sol au nouvel emplacement. Avec `interpolate: false`, les autres joueurs voient le déplacement instantanément. Avec `true`, la surcharge sans rotation leur montre un déplacement interpolé, tandis que celle avec rotation provoque toujours un déplacement instantané |
| `MoveTo`, `OffsetBy` | Déplacent le joueur jusqu’à `position` ou de `offset`, en conservant sa vitesse |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Modifient directement le contrôleur, sans la correction VR effectuée par `TeleportTo` et `MoveTo`. En VR, la position finale du joueur présente donc un écart correspondant au décalage de son espace de jeu |
| `SignalDiscontinuity()` | Indique aux clients des autres joueurs de ne pas interpoler un déplacement instantané effectué par un autre moyen |

`TeleportTo`, `MoveTo` et `OffsetBy` refusent une cible située à plus de 50 000 m de l’origine du monde ou qui n’est pas un nombre valide. Le jeu inscrit alors `Attempted to teleport further than the maximum allowed bounds.` ou `Attempted to move player further than the maximum allowed bounds.` dans le journal sans déplacer le joueur.

## Gravité et immobilisation [#gravity-and-immobilize]

```csharp
public static bool HasOverrideGravity();
public static Vector3 GetOverrideGravity();
public static int GetOverrideGravityAlignmentMode();
public static void SetOverrideGravity(Vector3 gravity, int alignmentMode, float customAlignmentSpeed);
public static void ResetOverrideGravity();
public static int GetImmobilize();
public static void SetImmobilized(bool isImmobilized);
public static void Reset();
```

`SetOverrideGravity` remplace la gravité ressentie par le joueur, y compris celle des zones de gravité, jusqu’à un appel à `ResetOverrideGravity()`. `alignmentMode` détermine comment le joueur se réoriente en fonction de cette gravité : `0` automatiquement, `1` jamais, `2` instantanément, `3` à la vitesse `customAlignmentSpeed`.

`SetImmobilized(true)` maintient le joueur sur place au moyen d’un verrou qui s’ajoute aux autres mécanismes d’immobilisation du jeu sans prendre le dessus sur eux. Tous les scripts du client partagent ce même verrou, ceux du monde comme ceux de chaque prop chargé. Un appel à `SetImmobilized(false)` ou à `Reset()` depuis n’importe lequel de ces scripts libère le verrou. Un prop peut donc libérer un joueur immobilisé par le monde. `GetImmobilize()` renvoie `1` lorsque ce verrou est actif, `2` lorsque seul un autre mécanisme immobilise le joueur, et `0` lorsqu’aucun mécanisme ne le retient. Si le monde doit maintenir un joueur immobile, vérifiez `GetImmobilize()` et réactivez le verrou.

`Reset()` rétablit les valeurs des tableaux ci-dessus, annule le remplacement de la gravité et la contrainte de déplacement dans un plan, puis libère le verrou d’immobilisation partagé par les scripts. La capsule de déplacement et les calques de collision restent tels quels.

## Exemple [#example]

Cette zone de faible gravité, un script de monde placé sur un collider de déclenchement, modifie le saut et la gravité de chaque joueur qui y entre, sur son propre client, puis les rétablit à sa sortie :

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;
    public Vector3 gravity = new Vector3(0f, -3f, 0f);

    float savedJumpImpulse;
    bool inside;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || inside) return;   // each client only changes its own player
        inside = true;
        savedJumpImpulse = LocalPlayer.CharacterController.GetJumpImpulse();   // what CVRWorld or another script set
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(gravity, 0, 0f);   // 0 = Auto alignment
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !inside) return;
        inside = false;
        LocalPlayer.CharacterController.SetJumpImpulse(savedJumpImpulse);   // put back the value from before
        LocalPlayer.CharacterController.ResetOverrideGravity();
    }
}
```

Essayez la zone avec Build & Test. Un monde lancé avec Build & Test place le joueur seul dans une instance de test locale. Pour vérifier qu’un deuxième joueur est affecté uniquement lorsqu’il entre lui-même dans la zone, envoyez le monde et rejoignez la même instance depuis un deuxième client.

## Pages associées [#related]

L’[API de CVR](cvr-bindings.md#localplayer) décrit les autres membres de `LocalPlayer`, dont `Respawn()`. [CVR Input](cvr-input.md) permet de piloter les déplacements par les commandes du joueur plutôt que par le contrôleur, et la page [Événements](../events.md) recense les événements de déclenchement.
