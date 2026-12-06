---
title: LocalPlayer.CharacterController
description: "Con CVR.LocalPlayer.CharacterController, los scripts de WASM pueden consultar y ajustar el movimiento, el salto, la gravedad y la posición del jugador local."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

`CVR.LocalPlayer.CharacterController` permite modificar el movimiento del jugador local para crear, por ejemplo, zonas de baja gravedad, plataformas de salto, teletransportes o aumentos de velocidad. Esta clase estática reúne 138 funciones del anfitrión para consultar y ajustar la forma del colisionador, el apoyo en el suelo, la marcha, la caída, el vuelo, la natación, los saltos y las fuerzas, además de teletransportar al jugador y aplicar una gravedad personalizada.

La clase está disponible tanto en scripts de mundo como de prop. Los métodos de lectura se ejecutan sin comprobación de acceso y los de modificación solo comprueban la máscara de propietario `Any`, por lo que, en esta versión, cualquier script de prop puede cambiar el movimiento del jugador local. Al descargar el mundo, se restablecen todos los ajustes.

## Ubicación en la API [#where-it-lives]

| Capa | Tipo |
| --- | --- |
| API de C# usada para compilar los scripts | `CVR.LocalPlayer` |
| Enlaces del anfitrión en el CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Enlaces del anfitrión en el juego | `LocalPlayerCharacterControllerBindings` |
| Clase envolvente del juego que invocan los enlaces | `CVRCharacterController` |

El módulo `CVR` contiene las importaciones, cuyos nombres siguen el patrón `CharacterController_fn_<Method>_<n>`. Así, las dos sobrecargas de `TeleportTo` se importan como `CharacterController_fn_TeleportTo_1` y `CharacterController_fn_TeleportTo_2`.

## Acceso [#access]

| Tipo | Propietario | Alcance | Efecto |
| --- | --- | --- | --- |
| Métodos de lectura (`Get*`, `Is*`, `Was*`, `Has*`) y `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | ninguno | ninguno | Disponibles desde cualquier script |
| Demás métodos (escritura, fuerzas, teletransportes y `Reset`) | Any | Any | Disponibles para scripts de mundo y de prop en todos los clientes. En esta versión, las llamadas desde scripts de avatar se deniegan |

Ambos enlazadores incluyen la clase completa (`BindingManager.BindManualShared`) y, en esta versión del juego, los métodos de modificación se pueden llamar desde scripts de mundo y de prop, incluso en clientes distintos del de quien generó el prop. Así, si un script de prop llama a `SetMaxWalkSpeed`, cada cliente que tenga cargado el prop ejecuta la llamada y modifica el controlador del personaje del jugador local. Para limitar el efecto al jugador que generó el prop, el script debe aplicar una condición a la llamada, por ejemplo, `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Al descargar el mundo, `WorldManager.OnWorldUnloaded` llama a `CVRCharacterController.Reset()` y restablece otros valores globales, con lo que los ajustes del controlador no se arrastran al siguiente mundo. Los propios scripts también pueden llamar a `Reset()`.

## Colisionador y apoyo en el suelo [#collider-and-grounding]

| Miembros | Notas |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Solo lectura |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` vuelve a fijar el límite de pendiente en 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` vuelve a fijar la altura de escalón en 0.3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` recupera los valores 0.5 y 0.4, respectivamente |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | La restricción al suelo se pausa antes de impulsar al jugador hacia arriba |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | Los métodos `Was*` consultan el estado del paso anterior de la simulación |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Permiten limitar el movimiento a un plano |

## Plataformas e interacción física [#platforms-and-physics-interaction]

| Miembros |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Velocidades y fricción [#speeds-and-friction]

| Modo | Miembros |
| --- | --- |
| Marcha | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Caída | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Vuelo | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Natación | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Ajustes específicos de frenado | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Fuerza descendente al estar de pie | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Lectura de velocidad | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Saltos [#jumping]

| Miembros |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Fuerzas y velocidad [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

El parámetro `forceMode` recibe el valor entero correspondiente de `UnityEngine.ForceMode`.

## Posición, rotación y teletransporte [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` incrementa la versión de continuidad del jugador local para que otros sistemas no interpolen entre la posición anterior y la nueva cuando esta se cambia manualmente de forma abrupta. `TeleportTo` realiza el desplazamiento mediante el mecanismo de teletransporte del propio controlador.

## Gravedad e inmovilización [#gravity-and-immobilize]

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

El parámetro `alignmentMode` recibe el valor entero del modo de alineación definido por el juego en `GravitySystem.PlayerAlignmentMode` (`0` Auto, `1` Disabled, `2` Instantly y `3` Custom, que usa `customAlignmentSpeed`).

`SetImmobilized` adquiere un bloqueo con nombre en el controlador, por lo que puede inmovilizar al jugador sin anular los bloqueos de otros sistemas.

`Reset()` recupera los valores predeterminados del límite de pendiente, la altura de escalón, el margen de apoyo, la velocidad, la fricción y el salto, además de quitar la gravedad personalizada y liberar el bloqueo de inmovilización.

## Ejemplo [#example]

Esta zona de baja gravedad modifica el salto y la gravedad de quien entra, únicamente en el cliente de ese jugador, y restablece los ajustes cuando sale.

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

## Temas relacionados [#related]

En [Funciones del anfitrión de CVR](cvr-bindings.md) se documenta el resto del módulo `CVR`. El movimiento también se puede dirigir mediante las entradas del jugador, sin modificar el controlador, como se describe en [Entrada de CVR](cvr-input.md). Las reglas de acceso se explican en [Permisos](../permissions.md).
