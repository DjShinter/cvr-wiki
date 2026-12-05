---
title: "Flujos de parámetros"
description: "Catálogo de todos los valores de CVRParameterStreamEntry.Type y de las fuentes que CVRParameterStream puede enviar durante la ejecución a un parámetro del Animator, un búfer de variables, un valor de coma flotante personalizado o el Animator de un avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

El componente `CVRParameterStream` transmite a tu contenido datos del juego como la hora, el estado del visor, el ping, la velocidad o la salud. Cada entrada lee una de las fuentes de abajo y escribe el resultado en un parámetro del Animator, un `CVRVariableBuffer`, un valor de coma flotante personalizado de un objeto generable o un parámetro del Animator de un avatar. Las tablas recogen todos los valores de la enumeración `CVRParameterStreamEntry.Type` con sus ID numéricos. Unity serializa esos ID, por eso la numeración tiene saltos.

## Cómo funciona una entrada del flujo

Cada entrada tiene estos campos.

| Campo | Función |
|-------|---------|
| `type` | Fuente de datos que se va a leer (consulta la tabla de abajo). |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` o `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals`, etc. |
| `staticValue` (y hasta `staticValue4`) | Operandos para los modos de suma, multiplicación, comparación, limitación y reasignación de rango. |
| `parameterName`, `target` | El destino. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` se ejecuta en cada actualización de Unity (o en cada actualización lenta si el destino es `VariableBuffer`). Guarda el valor de la fuente en la variable local `value` (o `intValue` si la fuente es una semilla), aplica el modo elegido y escribe el resultado.

Cada destino tiene su propio comportamiento. `AvatarAnimator` solo escribe si el flujo pertenece al avatar del jugador local. La escritura pasa por `PlayerSetup.ChangeAnimatorParam`, por lo que se ignoran los parámetros básicos y los parámetros sincronizados llegan a los demás jugadores (consulta [Escritura de parámetros](/avatars/parameter-setters/)). `Animator` escribe directamente en un `Animator` de Unity y `CustomFloat` escribe un valor en `syncValues` del objeto generable.

## Catálogo de fuentes

### Hora

| ID | Fuente | Descripción |
|----|--------|-------------|
| `0` | `TimeSeconds` | Segundos transcurridos desde la medianoche local. |
| `10` | `TimeSecondsUtc` | Segundos transcurridos desde la medianoche UTC. |
| `11` | `DateTimeSecondsUtc` | Segundos transcurridos desde el 1970-01-01 en UTC (tiempo Unix). |

### Visor, foco y zoom

| ID | Fuente | Descripción |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` en VR, `0` en modo de escritorio. |
| `30` | `HeadsetOnHead` | `1` mientras el sensor de proximidad esté activado. |
| `31` | `GameFocused` | `1` mientras la ventana del juego tenga el foco. |
| `40` | `ZoomFactor` | Factor de aumento actual de la mira o del zoom. |
| `50` | `ZoomFactorCurve` | Variante de `ZoomFactor` ajustada mediante una curva. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead`, en segundos. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime`, en segundos. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` mientras el jugador esté ausente (AFK). En los demás casos, `0`. |

### Movimiento de los ojos y visemas

| ID | Fuente | Descripción |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` para el ojo izquierdo. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Los mismos ángulos para el ojo derecho. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Medidas del avatar

| ID | Fuente | Descripción |
|----|--------|-------------|
| `400` | `AvatarHeight` | Altura del avatar calibrada automáticamente. |
| `401` | `AvatarUpright` | Producto escalar del vector vertical del avatar con el vector vertical del mundo. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Estado del jugador local

| ID | Fuente | Descripción |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Fracción descargada (`0..1`) durante la carga. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1` (incluye al jugador local). |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Segundos transcurridos desde la primera entrada a un mundo en la sesión o desde la entrada al mundo actual, respectivamente. |
| `210` | `LocalPlayerMuted` | Indica si el micrófono está silenciado. Tiene en cuenta la reproducción de texto a voz. |
| `220` | `LocalPlayerHudEnabled` | Ajuste `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Valor de la enumeración `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Gatillo, agarre y objeto en la mano

| ID | Fuente | Descripción |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue` (el valor izquierdo solo está disponible en VR). |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue` (el valor izquierdo solo está disponible en VR). |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` si el jugador sostiene un objeto con esa mano. |

### Transform

Estas fuentes leen el Transform del GameObject indicado en `target`.

| ID | Fuente | Descripción |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Posición en el espacio del mundo. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Ángulos de Euler en el espacio del mundo. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Posición local. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Ángulos de Euler locales. |

### Volumen de fluido

Con una referencia `Avatar`, estas fuentes leen `BetterBetterCharacterController`. Con una referencia `Spawnable`, leen el `FluidInfluencer` vinculado.

| ID | Fuente | Descripción |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` si el avatar está sumergido hasta los hombros o si el componente está dentro del fluido. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Segundos desde el evento de entrada. |
| `603` | `FluidVolumeTimeSinceExit` | Segundos desde el evento de salida. |

### Entrada

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Entradas de los controles del vehículo. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Valores de `movementVector.x` / `.z` sin procesar. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Ejes de la vista sin procesar. |
| `1120` | `InputJump` | `1` mientras mantengas pulsado el control de salto. |

### Instancia

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Valor de la enumeración `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` si la instancia es privada. |
| `1402` | `IsPublicInstance` | `1` si la instancia no es privada. |
| `1403` | `IsGroupInstance` | `1` si es una instancia de grupo. |

### Rigidbody

Estas fuentes leen el Rigidbody vinculado en `stream.rigidBody`.

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Componentes de la velocidad en el espacio del mundo. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Velocidad en el espacio local (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Componentes de la aceleración en el espacio del mundo. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Aceleración en el espacio local. |

### Controladores de ruedas

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` si alguna rueda toca el suelo. |
| `1720` | `WheelControllerGrounded` | Indica si esa rueda toca el suelo. |
| `1721` | `WheelControllerRPM` | Revoluciones por minuto de esa rueda. |

### Combate

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` para avatares u `objectHealth.currentHealth` para objetos generables. |
| `1801` | `CurrentArmor` | Se lee igual que la salud, pero devuelve la armadura. |
| `1802` | `CurrentShield` | Se lee igual que la salud, pero devuelve el escudo. |

### Agente de NavMesh

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` si `hasPath` es verdadero. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` si el agente está en un Off Mesh Link. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Tipo de enlace activo, si es válido. |

### Otras fuentes

| ID | Fuente | Descripción |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Indica si el pie correspondiente toca el suelo mediante `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Semillas estables y propiedad

| ID | Fuente | Descripción |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 del ID de usuario del propietario. Para un avatar remoto, usa `PlayerDescriptor.ownerId`. Para el avatar local, usa el `ownerId` local. Para un objeto generable, usa su `ownerId`. Se guarda como `intValue` para que el modo `Mod` opere con enteros. |
| `90001` | `SeedInstance` | CRC32 del `instanceId` del objeto generable. Solo se aplica a objetos generables. |
| `90010` | `IsOwner` | `1` si el jugador que ve el contenido es el propietario del avatar o del objeto generable. |

:::note[Coming in public-nightly]
Desde la versión 27128313 (2026-12-03), nueve fuentes más leen los colores del propietario como valores de `0` a `1` por canal. Son `OwnerPrimaryColorR`, `G` y `B` (de `90100` a `90102`), `OwnerSecondaryColorR`, `G` y `B` (de `90103` a `90105`) y `OwnerEmissionColorR`, `G` y `B` (de `90106` a `90108`). El propietario se identifica mediante `PlayerDescriptor.ownerId` en un avatar (o el `ownerId` local si falta ese dato) o mediante el `ownerId` del objeto generable. Si el propietario ha elegido usar su color primario para la emisión, se usa ese color. En caso contrario, se usa el secundario. Con una referencia `World`, estas fuentes se mantienen en `0`. Si el propietario no está en la instancia, devuelven los colores predeterminados de ChilloutVR.
:::

## Modos de aplicación

| ID | Modo | Efecto |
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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (opera con enteros si la fuente es una semilla) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Limita el valor y luego lo reasigna a otro rango con los cuatro operandos `staticValue*`. |
