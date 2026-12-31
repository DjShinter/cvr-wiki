---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController lee y ajusta el movimiento local: velocidades, fricción, salto, gravedad, fuerzas, teletransporte e inmovilización."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

`CVR.LocalPlayer.CharacterController` permite modificar el movimiento del jugador local para crear zonas de baja gravedad, plataformas de salto, aumentos de velocidad y teletransportes, además de ajustar el vuelo y la natación. Es una clase estática con 138 miembros y siempre actúa sobre el jugador local del cliente que ejecuta la llamada.

## Disponibilidad y jugadores afectados [#where-it-works-and-whom-it-moves]

Todos los métodos de lectura (`Get*`, `Is*`, `Was*`, `Has*`, además de `ConstrainVectorToPlane` y `ConstrainDirectionToPlane`) funcionan en scripts de mundo, prop y avatar. Todos los métodos de modificación (métodos de escritura, fuerzas, teletransportes, `PauseGroundConstraint`, `Reset`) funcionan en scripts de mundo y prop y lanzan una excepción en scripts de avatar en la versión actual del juego.

Las llamadas solo modifican al jugador local. Sin embargo, los scripts de mundo se ejecutan en todos los clientes y los de prop en todos los clientes que permiten su ejecución, de modo que una llamada incondicional a `SetMaxWalkSpeed(6f)` en un prop modifica a cada jugador cuyo cliente ejecuta el script, cada uno en su propio cliente. El juego no restringe estas llamadas al mundo ni a quien generó el prop. El script debe aplicar las condiciones correspondientes. En un evento de activación se compara `player == LocalPlayer.PlayerObject` y, en un prop que solo debe afectar a quien lo generó, se comprueba `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (en un mundo esa llamada devuelve `Any`, no `Self`).

Cuando el jugador sale del mundo, el juego llama a `Reset()`, por lo que los ajustes no se arrastran al siguiente mundo. Dentro del mundo se mantienen hasta que el script los vuelve a modificar, llama a `Reset()` o se ejecuta un método de escritura de `CVRWorld` (véase más adelante). Como en el resto de Unity, las distancias se expresan en metros, las velocidades en metros por segundo y los tiempos en segundos.

## Ajustes de movimiento del mundo [#the-worlds-movement-settings]

El componente `CVRWorld` del mundo escribe algunos de estos mismos valores (véase [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Con Advanced Settings activado, Base Movement Speed fija las velocidades de marcha, natación y vuelo, y Jump Height fija el impulso del salto, que corresponde a la raíz cuadrada del producto de 36 por la altura. La altura predeterminada de 1 da un impulso de 6 y una altura de 2 da aproximadamente 8,5. Sin Advanced Settings, el componente escribe 2 y 6. Los escribe al cargar el mundo y cada vez que un UnityEvent llama a `ApplyMovementSettings` o a un método de escritura de `CVRWorld` como `SetBaseMovementSpeed`, `SetJumpHeight` o `SetGravity`, lo que reemplaza los cuatro valores que haya establecido el script.

`Reset()` restablece los valores predeterminados del juego que figuran en las tablas siguientes, no los de `CVRWorld`. En un mundo con ajustes de movimiento propios, el script debe leer los valores con los métodos de lectura antes de modificarlos y restablecerlos después.

Las velocidades son velocidades base. Mientras el jugador corre, las velocidades de marcha y natación se multiplican por Sprint Multiplier del mundo (2 de forma predeterminada). Al agacharse y tumbarse se aplican los multiplicadores Crouch y Prone (0,5 y 0,3), excepto con el seguimiento de cuerpo completo. Los multiplicadores Strafe e In-Air Movement se aplican al desplazarse lateralmente o estar en el aire. La velocidad de vuelo se multiplica por Fly Multiplier (5 de forma predeterminada, en VR, solo mientras el jugador mantiene pulsado el salto, salvo que haya activado VR Fast Flight) y por otro factor de 2,5 al correr. Así, con los multiplicadores predeterminados, `SetMaxFlySpeed(10f)` permite a un jugador en modo escritorio volar a 50 m/s, o a 125 m/s mientras corre. Si el jugador activa Scale Movement Speed with Avatar Scale en los ajustes del juego, todas las velocidades se multiplican además por `LocalPlayer.GetPlaySpaceScale()`, limitado al intervalo de 0,05 a 1, por lo que el jugador se mueve más despacio con un avatar pequeño.

## Colisionador y apoyo en el suelo [#collider-and-ground]

| Ajuste | Lectura | Escritura | Valor de `Reset()` |
| --- | --- | --- | --- |
| Centro del colisionador | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Tamaño del colisionador | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Centro de movimiento | `Vector3 GetWorldCenter()` | | |
| Cápsula de movimiento | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | No se restablece |
| Límite de pendiente en grados | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Anulación del límite de pendiente | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Altura de escalón | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Margen de apoyo | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Altura adicional del margen de apoyo | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Capas con las que colisiona el jugador | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | No se restablece |
| Mantener al jugador pegado al suelo | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Estado de apoyo en el suelo (solo lectura) | Significado |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Contacto con el suelo ahora o en el paso de movimiento anterior |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Contacto con el suelo dentro del límite de pendiente |
| `bool IsGrounded()`, `bool WasGrounded()` | Apoyo sobre suelo transitable |
| `Vector3 GetLandedVelocity()` | Velocidad en el último aterrizaje |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Estado de la restricción al suelo |

`void PauseGroundConstraint(float seconds = 0.1f)` permite al jugador separarse del suelo durante el tiempo indicado. Se llama justo antes de lanzar o empujar al jugador hacia arriba, ya que de lo contrario el controlador lo mantiene pegado al suelo.

| Restricción a un plano | Significado |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Restringe el movimiento al plano con esa normal, por ejemplo, `Vector3.forward` para una vista lateral |
| `void ResetPlaneConstraint()` | Quita la restricción. `Reset()` también lo hace |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Restricción actual |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Proyectan los vectores del script sobre ese plano |

## Plataformas y objetos sujetos a la física [#platforms-and-physics-objects]

| Ajuste | Lectura | Escritura | Valor de `Reset()` |
| --- | --- | --- | --- |
| Desplazarse con la plataforma bajo los pies | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Girar con la plataforma | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Conservar la velocidad de la plataforma al separarse de ella | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Empujar cuerpos rígidos | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Intensidad del empuje | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)` permite al jugador atravesar un colisionador o volver a colisionar con él.

## Velocidades y fricción [#speeds-and-friction]

| Ajuste | Lectura | Escritura | Valor de `Reset()` |
| --- | --- | --- | --- |
| Velocidad de marcha | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Velocidad mínima de marcha con entrada analógica | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Aceleración | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Desaceleración al frenar durante la marcha | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Fricción con el suelo | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Límite de velocidad de caída | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Desaceleración al frenar durante la caída | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Fricción lateral durante la caída | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Control en el aire | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Velocidad de vuelo | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Desaceleración al frenar durante el vuelo | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Fricción durante el vuelo | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Velocidad de natación | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Desaceleración al frenar durante la natación | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Fricción durante la natación | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Flotabilidad | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Usar una fricción de frenado independiente | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Fricción de frenado | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Usar una desaceleración de frenado independiente | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Desaceleración de frenado | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Ejercer una fuerza descendente sobre la superficie de apoyo del jugador | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Intensidad de la fuerza descendente | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

El movimiento actual se puede consultar con `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` y `float GetFallingTime()`.

## Saltos [#jumping]

| Ajuste | Lectura | Escritura | Valor de `Reset()` |
| --- | --- | --- | --- |
| Saltos permitidos | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Saltos antes de aterrizar | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Impulso del salto | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Tiempo máximo que se puede mantener pulsado el salto para ganar altura | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Intervalo anterior al aterrizaje en el que ya se acepta la pulsación de salto | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Intervalo posterior a la separación del suelo en el que aún se acepta la pulsación de salto | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` e `int GetJumpCurrentCount()` informan del salto en curso. Para permitir un salto doble, se llama a `SetJumpMaxCount(2)`.

## Fuerzas y velocidad [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

El parámetro `forceMode` recibe un valor de `UnityEngine.ForceMode` convertido a `int`. `(int)ForceMode.Force` corresponde a 0, `Impulse` a 1, `VelocityChange` a 2 y `Acceleration` a 5. `LaunchCharacter` suma `launchVelocity` a la velocidad del jugador, y cada indicador permite sustituir la componente correspondiente de la velocidad (vertical o lateral) en lugar de sumarla.

Esta plataforma de salto, que usa un script de mundo en un colisionador de activación, impulsa a quien la pisa en el cliente de ese jugador.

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

## Posición, rotación y teletransporte [#position-rotation-and-teleport]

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

`GetPosition()` devuelve la posición del jugador, que en modo escritorio corresponde al objeto del jugador y en VR al punto del suelo situado debajo del visor. `GetRotation()` devuelve la rotación del objeto del jugador en modo escritorio y la orientación del visor en VR.

| Llamada | Función |
| --- | --- |
| `TeleportTo` | Sitúa al jugador en `position`, elimina las fuerzas y la referencia a la plataforma sobre la que estaba, y pone la velocidad a cero salvo que `preserveVelocity` sea true. `updateGround` busca el suelo en la nueva posición. Con `interpolate: false`, los demás jugadores ven un cambio de posición instantáneo. Con `true`, la sobrecarga sin rotación permite que vean un desplazamiento suavizado, mientras que con la sobrecarga que incluye la rotación siempre ven un cambio instantáneo |
| `MoveTo`, `OffsetBy` | Desplazan al jugador a `position` o aplican el desplazamiento `offset` y conservan la velocidad |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Modifican directamente el controlador, sin la corrección para VR que aplican `TeleportTo` y `MoveTo`, por lo que en VR la posición final del jugador difiere de la prevista en el desplazamiento de su espacio de juego |
| `SignalDiscontinuity()` | Indica a los clientes de los demás jugadores que no suavicen un cambio brusco de posición realizado por otros medios |

`TeleportTo`, `MoveTo` y `OffsetBy` rechazan destinos a más de 50 000 m del origen del mundo o con un valor que no sea un número, y escriben `Attempted to teleport further than the maximum allowed bounds.` o `Attempted to move player further than the maximum allowed bounds.` en el registro en lugar de desplazar al jugador.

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

`SetOverrideGravity` sustituye la gravedad que experimenta el jugador, incluidas las zonas de gravedad, hasta que se llama a `ResetOverrideGravity()`. `alignmentMode` determina cómo gira el jugador para alinearse con ella: `0` automáticamente, `1` nunca, `2` de forma instantánea, `3` a la velocidad `customAlignmentSpeed`.

`SetImmobilized(true)` mantiene al jugador en el sitio mediante un bloqueo que coexiste con los demás motivos de inmovilización del juego, sin anularlos. Todos los scripts de este cliente, tanto los del mundo como los de cada prop cargado, comparten ese bloqueo. Cualquier llamada a `SetImmobilized(false)` o a `Reset()` desde uno de ellos lo libera, de modo que un prop puede liberar a un jugador inmovilizado por el mundo. `GetImmobilize()` devuelve `1` mientras ese bloqueo está activo, `2` cuando solo otro mecanismo inmoviliza al jugador y `0` cuando ninguno lo inmoviliza. Si el mundo necesita mantener inmovilizado al jugador, el script debe comprobar `GetImmobilize()` y volver a activar el bloqueo.

`Reset()` escribe los valores de las tablas anteriores, quita la gravedad personalizada y la restricción a un plano, y libera el bloqueo de inmovilización compartido por los scripts. La cápsula de movimiento y las capas de colisión conservan sus valores.

## Ejemplo [#example]

Esta zona de baja gravedad, que usa un script de mundo en un colisionador de activación, cambia el salto y la gravedad de quien entra, en el cliente de ese mismo jugador, y recupera los valores al salir.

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

La zona se puede probar con Build & Test. Un mundo de Build & Test sitúa al jugador solo en una instancia de prueba local. Para comprobar que un segundo jugador solo se ve afectado cuando entra en la zona, es necesario subir el mundo y entrar en la misma instancia desde un segundo cliente.

## Temas relacionados [#related]

La [API de CVR](cvr-bindings.md#localplayer) recoge el resto de `LocalPlayer`, incluido `Respawn()`. La [entrada de CVR](cvr-input.md) permite controlar el movimiento mediante las entradas en lugar del controlador, y en [Eventos](../events.md) se enumeran los eventos de activación.
