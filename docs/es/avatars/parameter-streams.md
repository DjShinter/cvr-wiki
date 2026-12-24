---
title: "Flujos de parámetros"
description: "Catálogo completo de CVRParameterStreamEntry.Type, con las fuentes de datos que CVRParameterStream puede leer durante la ejecución para escribir en un parámetro del Animator, un búfer de variables, un valor personalizado de coma flotante de un prop o un parámetro del Animator de un avatar."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "964b4ade2b96"
---

El componente `CVRParameterStream` permite incorporar al contenido datos del juego como la hora, el estado del visor, el ping, la velocidad o la salud. Cada entrada del flujo lee una fuente de datos y escribe el resultado en un parámetro del Animator, un `CVRVariableBuffer`, un valor personalizado de coma flotante de un prop o un parámetro del Animator de un avatar. El catálogo reúne todos los valores de la enumeración `CVRParameterStreamEntry.Type` con sus identificadores numéricos, cuya numeración presenta saltos porque Unity los serializa.

## Funcionamiento de una entrada del flujo [#how-a-stream-entry-works]

Los campos de cada entrada definen qué dato se lee, cómo se aplica y dónde se escribe.

| Campo | Función |
|-------|---------|
| `type` | Fuente de datos que se lee, según el catálogo de esta página. |
| `targetType` | `Animator`, `VariableBuffer`, `AvatarAnimator` o `CustomFloat`. |
| `applicationType` | `Override`, `AddToCurrent`, `MultiplyWithStatic`, `Clamp`, `Remap`, `CompareEquals`, etc. |
| `staticValue` (y hasta `staticValue4`) | Operandos que usan los modos de suma, multiplicación, comparación, limitación y conversión de rango. |
| `parameterName`, `target` | Datos que identifican el destino de la escritura. |

`CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` se llama en cada actualización de Unity, con la salvedad de los destinos `VariableBuffer`, que se procesan en cada actualización lenta. El método lee el dato en la variable local `value` (o en `intValue` si la fuente es una semilla), aplica el modo seleccionado y escribe el resultado en el destino.

El comportamiento depende del destino. Con `AvatarAnimator`, solo se escribe si el flujo pertenece al avatar del jugador local. Como la escritura pasa por `PlayerSetup.ChangeAnimatorParam`, se omiten los parámetros básicos y los sincronizados llegan a los demás jugadores, tal como se explica en [Escritura de parámetros](/avatars/parameter-setters/). Con `Animator` se escribe directamente en un `Animator` de Unity y con `CustomFloat` se guarda un valor en `syncValues` del prop.

## Catálogo de fuentes [#source-catalogue]

### Hora [#time]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `0` | `TimeSeconds` | Hora local en segundos desde la medianoche. |
| `10` | `TimeSecondsUtc` | Hora UTC en segundos desde la medianoche. |
| `11` | `DateTimeSecondsUtc` | Tiempo Unix en segundos desde el 1 de enero de 1970 en UTC. |

### Visor, foco y zoom [#headset-focus-zoom]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `20` | `DeviceMode` | `1` en modo VR y `0` en modo escritorio. |
| `30` | `HeadsetOnHead` | `1` mientras el sensor de proximidad del visor esté activado. |
| `31` | `GameFocused` | `1` mientras el foco esté en la ventana del juego. |
| `40` | `ZoomFactor` | Factor de aumento aplicado en ese momento a la mira o al zoom. |
| `50` | `ZoomFactorCurve` | Valor de `ZoomFactor` tras aplicarle una curva. |
| `130` | `TimeSinceHeadsetRemoved` | Tiempo en segundos calculado como `Time.time - HeadsetLastOnHead`. |
| `131` | `TimeSinceGameUnfocused` | Tiempo en segundos calculado como `Time.time - LastFocusChangeTime`. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` si el jugador está ausente (AFK) y `0` en caso contrario. |

### Movimiento ocular y visemas [#vision-eye--viseme]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` / `EyeAngleDownUp` para el ojo izquierdo. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | Ángulos equivalentes del ojo derecho. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` / `blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### Medidas del avatar [#avatar-metrics]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `400` | `AvatarHeight` | Altura del avatar que determina la calibración automática. |
| `401` | `AvatarUpright` | Producto escalar entre los vectores que apuntan hacia arriba en el avatar y en el mundo. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### Estado del jugador local [#local-player-state]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `150` | `LocalWorldDownloadPercentage` | Progreso de la descarga durante la carga, expresado como fracción (`0..1`). |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1`, contando también al jugador local. |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | Tiempo en segundos desde que el jugador entró en el primer mundo de la sesión o en el mundo actual, respectivamente. |
| `210` | `LocalPlayerMuted` | Estado de silencio del micrófono, que tiene en cuenta si se está reproduciendo texto a voz. |
| `220` | `LocalPlayerHudEnabled` | Ajuste `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | Valor de la enumeración `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### Gatillos, agarre y objetos agarrados [#trigger-grip-grabbed-object]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` / `interactRightValue`. El valor de la izquierda solo se obtiene en VR. |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` / `gripRightValue`. El valor de la izquierda solo se obtiene en VR. |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` si el jugador tiene un objeto agarrado con la mano correspondiente. |

### Transform [#transform]

Los valores de esta sección proceden del Transform del GameObject asignado a `target`.

| ID | Fuente | Descripción |
|----|--------|-------------|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | Coordenadas de posición en el espacio del mundo. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | Rotación en el espacio del mundo, en ángulos de Euler. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | Coordenadas de posición en el espacio local. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | Rotación en el espacio local, en ángulos de Euler. |

### Volumen de fluido [#fluid-volume]

Con una referencia de tipo `Avatar`, los datos proceden de `BetterBetterCharacterController`, mientras que con una de tipo `Spawnable` proceden del `FluidInfluencer` asociado.

| ID | Fuente | Descripción |
|----|--------|-------------|
| `600` | `FluidVolumeSubmerged` | `1` si el avatar está sumergido hasta los hombros o, en el caso de un prop, si su componente asociado está dentro del fluido. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` / `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | Tiempo en segundos desde que se produjo el evento de entrada. |
| `603` | `FluidVolumeTimeSinceExit` | Tiempo en segundos desde que se produjo el evento de salida. |

### Controles de entrada [#input]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | Valores de entrada de los controles del vehículo. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | Valores sin procesar de `movementVector.x` / `.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | Valores sin procesar de los ejes de la vista. |
| `1120` | `InputJump` | `1` mientras el jugador mantenga pulsado el control de salto. |

### Instancia [#instance]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1400` | `CurrentInstanceType` | Tipo de privacidad de la instancia, según la enumeración `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` cuando la instancia es privada. |
| `1402` | `IsPublicInstance` | `1` para cualquier instancia que no sea privada. |
| `1403` | `IsGroupInstance` | `1` cuando la instancia es de grupo. |

### Rigidbody [#rigidbody]

Los datos de esta sección corresponden al Rigidbody asignado a `stream.rigidBody`.

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | Componentes de la velocidad según los ejes del mundo. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | Velocidad convertida al espacio local con `InverseTransformDirection`. |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | Componentes de la aceleración según los ejes del mundo. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | Aceleración expresada según los ejes locales. |

### Controladores de ruedas [#wheel-controllers]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` si al menos una rueda está en contacto con el suelo. |
| `1720` | `WheelControllerGrounded` | Indica si la rueda correspondiente está en contacto con el suelo. |
| `1721` | `WheelControllerRPM` | Revoluciones por minuto de la rueda correspondiente. |

### Combate [#combat]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1800` | `CurrentHealth` | Lee `CombatSystem.currentHealth` si se trata de un avatar u `objectHealth.currentHealth` si se trata de un prop. |
| `1801` | `CurrentArmor` | Lee el valor de armadura del mismo componente del que se obtiene la salud. |
| `1802` | `CurrentShield` | Lee el valor de escudo del mismo componente del que se obtiene la salud. |

### NavMesh Agent [#navmesh-agent]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` cuando el agente tiene una ruta, según `hasPath`. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` cuando el agente se encuentra en un enlace fuera de la malla. |
| `1904` | `NavMeshAgentOffMeshLinkType` | Tipo del enlace activo, siempre que el enlace sea válido. |

### Otras fuentes [#misc]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `2000` | `LegIsOnGround` | Consulta `CVRLeg.IsFootOnGround()` para indicar si el pie correspondiente está en contacto con el suelo. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### Semillas estables y propiedad [#stable-seeds--ownership]

| ID | Fuente | Descripción |
|----|--------|-------------|
| `90000` | `SeedOwner` | CRC32 del ID de usuario del propietario, que se obtiene de `PlayerDescriptor.ownerId` en un avatar remoto, del `ownerId` local en el avatar local o del `ownerId` del prop. El resultado se guarda como `intValue` para que el modo `Mod` opere con enteros. |
| `90001` | `SeedInstance` | CRC32 del `instanceId` del prop. Esta fuente solo está disponible para props. |
| `90010` | `IsOwner` | `1` cuando el jugador que ve el avatar o el prop es también su propietario. |

### Colores de jugador del propietario [#owner-player-colors]

Estas nueve fuentes leen los canales de los colores de jugador del propietario como valores de `0` a `1`. El propietario se identifica mediante el `PlayerDescriptor.ownerId` del avatar (o el `ownerId` local si no hay uno) o el `ownerId` del prop. Con una referencia de tipo `World`, las fuentes mantienen el valor `0`. Si el propietario no está en la instancia, se usan los colores predeterminados de ChilloutVR.

| ID | Fuente | Descripción |
|----|--------|-------------|
| De `90100` a `90102` | `OwnerPrimaryColorR`, `G`, `B` | Canales del color primario. |
| De `90103` a `90105` | `OwnerSecondaryColorR`, `G`, `B` | Canales del color secundario. |
| De `90106` a `90108` | `OwnerEmissionColorR`, `G`, `B` | Canales del color de emisión. Se usa el color primario si el propietario lo ha elegido como color de emisión y el secundario en caso contrario. |

## Modos de aplicación [#application-modes]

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
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (con aritmética entera para las semillas) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | Usa los cuatro operandos `staticValue*` para limitar primero el valor y después convertirlo al rango de destino. |
