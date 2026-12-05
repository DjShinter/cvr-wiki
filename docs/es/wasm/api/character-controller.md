---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController permite que un script de WASM consulte y ajuste el movimiento, el salto, la gravedad y la posición del jugador local."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Usa `CVR.LocalPlayer.CharacterController` para cambiar cómo se mueve el jugador local, por ejemplo, para crear zonas de baja gravedad, plataformas de salto, teletransportes o aumentos de velocidad. Es una clase estática con 138 funciones del anfitrión que cubren la forma del colisionador, el apoyo en el suelo, los ajustes de marcha, caída, vuelo y nado, los saltos, las fuerzas, el teletransporte y la gravedad personalizada.

La clase está enlazada tanto para scripts de mundo como de objetos generables. Los métodos de lectura omiten la comprobación de acceso y los de modificación solo comprueban el propietario `Any`. En esta versión, cualquier script de un objeto generable puede cambiar el movimiento del jugador local. Todos los ajustes se restablecen cuando se descarga el mundo.

## Ubicación en la API

| Capa | Tipo |
| --- | --- |
| API de C# contra la que compilas | `CVR.LocalPlayer` |
| Enlaces del anfitrión en el CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Enlaces del anfitrión en el juego | `LocalPlayerCharacterControllerBindings` |
| Clase envolvente del juego a la que llaman los enlaces | `CVRCharacterController` |

Las importaciones están en el módulo `CVR` y siguen el patrón `CharacterController_fn_<Method>_<n>`. Las dos sobrecargas de `TeleportTo` se llaman `CharacterController_fn_TeleportTo_1` y `CharacterController_fn_TeleportTo_2`.

## Acceso

| Tipo | Propietario | Alcance | Efecto |
| --- | --- | --- | --- |
| Métodos de lectura (`Get*`, `Is*`, `Was*`, `Has*`) y `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | ninguno | ninguno | Funcionan desde cualquier script |
| Resto de métodos (escritura, fuerzas, teletransportes y `Reset`) | Any | Any | Funcionan desde scripts de mundo y de objetos generables en todos los clientes. En esta versión se deniega el acceso desde scripts de avatar |

Los dos enlazadores incluyen la clase completa (`BindingManager.BindManualShared`). En esta versión del juego, los métodos de modificación también se ejecutan en clientes distintos del de quien generó el objeto. Si un script de un objeto generable llama a `SetMaxWalkSpeed`, se ejecuta en cada cliente que tenga cargado el objeto y cambia el controlador local de cada jugador. Para que solo afecte a quien lo generó, añade tu propia condición antes de la llamada, por ejemplo, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

`WorldManager.OnWorldUnloaded` llama a `CVRCharacterController.Reset()` y también restablece otros valores globales. Así tus ajustes se quedan en el mundo en que los aplicaste. Los scripts también pueden llamar a `Reset()`.

## Colisionador y apoyo en el suelo

| Miembros | Notas |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Solo lectura |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` devuelve el límite de pendiente a 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` restablece el valor 0.3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` restablece los valores 0.5 y 0.4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Pausa la restricción antes de lanzar al jugador hacia arriba |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` consulta el paso anterior de la simulación |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Restringen el movimiento a un plano |

## Plataformas e interacción física

| Miembros |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Velocidades y fricción

| Modo | Miembros |
| --- | --- |
| Marcha | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Caída | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Vuelo | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Nado | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Ajustes específicos de frenado | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Fuerza sobre el suelo al estar de pie | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Lectura de velocidad | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Saltos

| Miembros |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Fuerzas y velocidad

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Pasa a `forceMode` el valor entero de `UnityEngine.ForceMode`.

## Posición, rotación y teletransporte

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

`SignalDiscontinuity()` incrementa la versión de continuidad del jugador local para que los demás sistemas dejen de interpolar cuando cambias su posición de golpe. `TeleportTo` usa el mecanismo de teletransporte del propio controlador.

## Gravedad e inmovilización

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

`alignmentMode` es el valor entero de `GravitySystem.PlayerAlignmentMode` en el juego. Los modos son `0` Auto, `1` Disabled, `2` Instantly y `3` Custom (este último usa `customAlignmentSpeed`).

`SetImmobilized` adquiere un bloqueo con nombre en el controlador. Así puede coexistir con otros sistemas que también inmovilizan al jugador.

`Reset()` restablece los valores predeterminados de pendiente, altura de escalón, margen de apoyo, velocidad, fricción y salto. También quita la gravedad personalizada y libera el bloqueo de inmovilización.

## Ejemplo

Esta zona de baja gravedad cambia el salto y la gravedad del jugador que entra, solo en su propio cliente. Los ajustes se restablecen cuando sale.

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

## Temas relacionados

En [Funciones del anfitrión de CVR](cvr-bindings.md) se documenta el resto del módulo `CVR`. [Entrada de CVR](cvr-input.md) permite dirigir el movimiento a través de las entradas sin modificar el controlador. Consulta también [Permisos](../permissions.md).
