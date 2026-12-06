---
title: LocalPlayer.CharacterController
description: "Avec CVR.LocalPlayer.CharacterController, un script WASM peut consulter et modifier les réglages de déplacement, de saut et de gravité du joueur local, ainsi que sa position."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

La classe statique `CVR.LocalPlayer.CharacterController` permet de régler les déplacements du joueur local, par exemple pour créer une zone de faible gravité ou un tremplin, téléporter le joueur ou augmenter sa vitesse. Ses 138 fonctions hôtes couvrent la forme du collider et le contact avec le sol, les réglages de marche, de chute, de vol et de nage, ainsi que les sauts, l’application de forces, la téléportation et le remplacement de la gravité.

Les scripts de monde comme les scripts de prop disposent de ces liaisons. Les méthodes de lecture sont accessibles sans contrôle d’accès. Les méthodes de modification vérifient seulement le masque de propriétaire `Any`, si bien que, dans cette version, tout script de prop peut agir sur les déplacements du joueur local. Le jeu réinitialise l’ensemble au déchargement du monde.

## Types associés [#where-it-lives]

| Couche | Type |
| --- | --- |
| API C# utilisée à la compilation | `CVR.LocalPlayer` |
| Liaisons hôtes du CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Liaisons hôtes du jeu | `LocalPlayerCharacterControllerBindings` |
| Classe d’enveloppe appelée par les liaisons du jeu | `CVRCharacterController` |

Dans le module `CVR`, les noms d’import suivent le modèle `CharacterController_fn_<Method>_<n>`. Les deux surcharges de `TeleportTo` correspondent ainsi aux imports `CharacterController_fn_TeleportTo_1` et `CharacterController_fn_TeleportTo_2`.

## Accès [#access]

| Type d’appel | Propriétaire | Portée | Effet |
| --- | --- | --- | --- |
| Méthodes de lecture (`Get*`, `Is*`, `Was*`, `Has*`) et `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | aucun | aucune | Disponibles dans tous les scripts |
| Autres appels (méthodes d’écriture, forces, téléportations, `Reset`) | Any | Any | Disponibles dans les scripts de monde et de prop sur tous les clients. Accès refusé aux scripts d’avatar dans cette version |

Les deux éditeurs de liens exposent toute la classe (`BindingManager.BindManualShared`), et cette version du jeu autorise les scripts de prop à modifier le contrôleur même sur les clients autres que celui du joueur qui a fait apparaître le prop. Ainsi, lorsqu’un script de prop appelle `SetMaxWalkSpeed`, chaque client où le prop est chargé applique la modification au contrôleur de son joueur local. Pour limiter l’effet au joueur qui a fait apparaître le prop, faites précéder l’appel d’une vérification comme `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Au déchargement du monde, `WorldManager.OnWorldUnloaded` appelle `CVRCharacterController.Reset()` et rétablit d’autres éléments de l’état global, de sorte que les réglages du contrôleur ne se conservent pas d’un monde à l’autre. Un script peut également appeler `Reset()`.

## Collider et contact avec le sol [#collider-and-grounding]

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

## Plateformes et interactions physiques [#platforms-and-physics-interaction]

| Membres |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Vitesses et frottements [#speeds-and-friction]

| Mode | Membres |
| --- | --- |
| Marche | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Chute | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Vol | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Nage | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Réglages de freinage distincts | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Force d’appui au sol | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Lecture de la vitesse | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Sauts [#jumping]

| Membres |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Forces et vitesse [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Pour `forceMode`, passez la valeur entière du mode choisi dans `UnityEngine.ForceMode`.

## Position, rotation et téléportation [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` incrémente le compteur de continuité du joueur local pour que les autres systèmes n’interpolent pas la position de part et d’autre d’un déplacement instantané que le script effectue lui-même. `TeleportTo` utilise le mécanisme de téléportation propre au contrôleur.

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

`alignmentMode` prend la valeur entière du mode choisi dans `GravitySystem.PlayerAlignmentMode`. Dans le jeu, `0` correspond à Auto, `1` à Disabled, `2` à Instantly et `3` à Custom, qui utilise `customAlignmentSpeed`.

`SetImmobilized` utilise un verrou nommé sur le contrôleur, ce qui permet aux autres systèmes qui immobilisent le joueur de conserver leurs propres verrous.

`Reset()` rétablit les réglages par défaut de la pente, du franchissement des marches, de l’appui sur les rebords, des vitesses, des frottements et des sauts. La méthode annule aussi le remplacement de la gravité et libère le verrou d’immobilisation.

## Exemple de zone de faible gravité [#example]

Lorsqu’un joueur entre dans cette zone de faible gravité, le script modifie les réglages de saut et de gravité sur le seul client de ce joueur, puis les rétablit à sa sortie.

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

## Pages associées [#related]

La page [Fonctions hôtes de CVR](cvr-bindings.md) présente le reste du module `CVR`. La page [Commandes de CVR](cvr-input.md) décrit le pilotage des déplacements par les commandes, qui permet de passer par un autre mécanisme que le contrôleur. La page [Autorisations](../permissions.md) détaille les règles d’accès.
