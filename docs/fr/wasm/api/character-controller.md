---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController permet à un script WASM de lire et de modifier les paramètres de déplacement, de saut, de gravité et de position du joueur local."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Utilisez `CVR.LocalPlayer.CharacterController` pour modifier les déplacements du joueur local, par exemple dans une zone de faible gravité, sur un tremplin, lors d’une téléportation ou pour lui donner un coup d’accélération. Cette classe statique fournit 138 fonctions hôtes qui couvrent la forme du collider, le contact avec le sol, les réglages de marche, de chute, de vol et de nage, les sauts, les forces, les téléportations et le remplacement de la gravité.

Ces liaisons sont disponibles dans les scripts de monde et de prop. Les méthodes de lecture ne font aucun contrôle d’accès. Les méthodes de modification vérifient uniquement le masque de propriétaire `Any`. Dans cette version, tout script de prop peut donc modifier les déplacements du joueur local. Le jeu rétablit les réglages lorsque le monde se décharge.

## Où trouver cette API

| Couche | Type |
| --- | --- |
| API C# utilisée à la compilation | `CVR.LocalPlayer` |
| Liaisons hôtes du CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Liaisons hôtes du jeu | `LocalPlayerCharacterControllerBindings` |
| Classe d’enveloppe appelée par les liaisons du jeu | `CVRCharacterController` |

Les imports se trouvent dans le module `CVR` et suivent la forme `CharacterController_fn_<Method>_<n>`. Les deux surcharges de `TeleportTo` sont donc `CharacterController_fn_TeleportTo_1` et `CharacterController_fn_TeleportTo_2`.

## Accès

| Type d’appel | Propriétaire | Portée | Effet |
| --- | --- | --- | --- |
| Méthodes de lecture (`Get*`, `Is*`, `Was*`, `Has*`) et `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | aucun | aucune | Disponibles dans tous les scripts |
| Autres appels (méthodes d’écriture, forces, téléportations, `Reset`) | Any | Any | Disponibles dans les scripts de monde et de prop sur tous les clients. Accès refusé aux scripts d’avatar dans cette version |

Les deux éditeurs de liens exposent la classe entière (`BindingManager.BindManualShared`). Le jeu autorise les modifications depuis un script de monde ou depuis toute copie d’un script de prop. Si un prop appelle `SetMaxWalkSpeed`, l’appel s’exécute sur chaque client où le prop est chargé et modifie le contrôleur de chacun de ces joueurs. Pour limiter l’effet au joueur qui a fait apparaître le prop, ajoutez votre propre vérification, par exemple `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

`WorldManager.OnWorldUnloaded` appelle `CVRCharacterController.Reset()` et restaure d’autres éléments de l’état global. Vos réglages sont donc effacés au changement de monde. Vous pouvez également appeler `Reset()` depuis un script.

## Collider et contact avec le sol

| Membres | Notes |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | En lecture seule |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` rétablit la limite de pente à 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` rétablit la valeur à 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` rétablit les valeurs à 0,5 et 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Suspendez le maintien au sol avant de propulser le joueur vers le haut |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` renvoie l’état au pas de simulation précédent |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Limitent les déplacements à un plan |

## Plateformes et interactions physiques

| Membres |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Vitesses et frottements

| Mode | Membres |
| --- | --- |
| Marche | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Chute | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Vol | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Nage | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Réglages de freinage distincts | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Force d’appui au sol | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Lecture de la vitesse | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Sauts

| Membres |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Forces et vitesse

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Passez dans `forceMode` la valeur entière de `UnityEngine.ForceMode`.

## Position, rotation et téléportation

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void OffsetBy(Vector3 offset);
public static void MoveTo(Vector3 position);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

`SignalDiscontinuity()` incrémente le compteur de continuité du joueur local pour empêcher les autres systèmes d’interpoler la position lors d’un déplacement brusque effectué par votre script. `TeleportTo` passe par le mécanisme de téléportation du contrôleur.

## Gravité et immobilisation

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

`alignmentMode` est la valeur entière du mode `GravitySystem.PlayerAlignmentMode` du jeu. Les valeurs sont `0` pour Auto, `1` pour Disabled, `2` pour Instantly et `3` pour Custom, qui utilise `customAlignmentSpeed`.

`SetImmobilized` pose un verrou nommé sur le contrôleur. Les autres systèmes qui immobilisent le joueur conservent ainsi leurs propres verrous.

`Reset()` restaure les valeurs par défaut pour la pente, le franchissement des marches, l’appui sur les rebords, les vitesses, les frottements et les sauts. Il rétablit la gravité et libère le verrou d’immobilisation.

## Exemple

Cette zone de faible gravité modifie le saut et la gravité du joueur qui y entre, uniquement sur son propre client. Elle rétablit les réglages à sa sortie.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(new Vector3(0f, -3f, 0f), 0, 0f);
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.Reset(); // also clears the gravity override
    }
}
```

## Voir aussi

La page [Fonctions hôtes de CVR](cvr-bindings.md) couvre le reste du module `CVR`. La page [Commandes de CVR](cvr-input.md) explique comment piloter les déplacements à l’aide des commandes. Consultez aussi la page [Autorisations](../permissions.md).
