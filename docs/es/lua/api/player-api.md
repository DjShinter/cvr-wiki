---
title: "PlayerAPI"
description: "La variable global PlayerAPI y el objeto Player permiten consultar jugadores, parámetros básicos del Animator y posiciones, además de controlar el movimiento, el teletransporte y la IK del jugador local."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` enumera los jugadores de la instancia y te da acceso a objetos [Player](#player). De cada jugador puedes consultar su identidad, sus parámetros básicos del Animator y sus posiciones. Para el jugador local también puedes controlar el movimiento, el teletransporte, el vuelo, el cambio de avatar y los pesos de IK. La mayoría de estas funciones dependen de quién sea el propietario del contenido y de los ajustes de movimiento del jugador. Para reaccionar a las entradas y salidas de jugadores, consulta los [eventos de jugador](./events#player-events).

## Funciones estáticas

| Nombre | Descripción |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | El jugador con ese nombre de usuario, o `nil` si no se encuentra. |
| `FindPlayerByUserId(string userId) : Player` | El jugador con ese ID de usuario, o `nil` si no se encuentra. |
| `GetClosestPlayer(Vector3 position) : Player` | El jugador local o remoto más cercano a `position`. |
| `IsFriendsWith(string userId) : bool` | Indica si el jugador local tiene a ese usuario como amigo. |

## Propiedades estáticas

| Nombre | Descripción |
| --- | --- |
| `LocalPlayer : Player` | El jugador local. |
| `AllPlayers : List<Player>` | Todos los jugadores, incluido el jugador local. |
| `RemotePlayers : List<Player>` | Todos los jugadores remotos. |
| `PlayerCount : int` | Número de jugadores, incluido el jugador local. |

## Player

Un objeto `Player` puede representar al jugador local o a uno remoto. Los miembros de esta sección funcionan con ambos. Si guardaste una referencia a un jugador, compruébala con `IsValid(player)` antes de usarla. La referencia deja de ser válida cuando el jugador sale de la instancia.

### Propiedades

| Nombre | Descripción |
| --- | --- |
| `IsLocal : bool` | Indica si es el jugador local. |
| `IsRemote : bool` | Indica si es un jugador remoto. |
| `Username : string` | Nombre de usuario del jugador. |
| `UserID : string` | ID de usuario del jugador. Usa este ID para identificarlo. |
| `Avatar : Avatar` | El [Avatar](./avatar-api#avatar) del jugador. |
| `Spawnables : List<Spawnable>` | Objetos que generó el jugador (consulta [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Los [parámetros básicos](#core-parameters) del jugador. |
| `IsNameplateActive : bool` | Indica si se muestra la etiqueta de nombre de este jugador, según el ajuste para el jugador local o los jugadores remotos. |

### Parámetros básicos

`Player.Core` da acceso de solo lectura a los parámetros básicos del Animator del avatar. El juego usa estos valores para animar el avatar y pueden diferir de la entrada directa del jugador. En [Parámetros del Animator](/avatars/animator-parameters/) se explica cómo se obtiene cada valor.

| Nombre | Descripción |
| --- | --- |
| `Core.MovementX : float` | Valor del movimiento lateral, de `-1.0` a `1.0`. |
| `Core.MovementY : float` | Valor del movimiento hacia delante, de `-1.0` a `1.0`. |
| `Core.GestureLeft : float` | Gesto de la mano izquierda, de `-1.0` a `6.0`. El intervalo de `0.0` a `1.0` indica cuánto se cierra el puño. Consulta los [valores de los gestos](#gesture-values). |
| `Core.GestureLeftIdx : float` | Gesto de la mano izquierda redondeado al entero más cercano. |
| `Core.GestureRight : float` | Gesto de la mano derecha, con el mismo intervalo. |
| `Core.GestureRightIdx : float` | Gesto de la mano derecha redondeado al entero más cercano. |
| `Core.Crouching : bool` | Indica si el jugador está agachado. |
| `Core.Prone : bool` | Indica si el jugador está tumbado boca abajo. |
| `Core.Flying : bool` | Indica si el jugador está volando o usa los controles de gravedad cero. |
| `Core.Sitting : bool` | Indica si el jugador está sentado. |
| `Core.Swimming : bool` | Indica si el jugador está nadando. |
| `Core.Grounded : bool` | Indica si el jugador está en el suelo. También se activa si está nadando, sentado o en pausa. |
| `Core.AFK : bool` | Indica si el jugador está ausente. Se activa al quitarse el visor de VR si la detección de AFK está habilitada, o al activar AFK manualmente. |
| `Core.Toggle : int` | Estado seleccionado, de `0` a `7`. |
| `Core.Emote : int` | Emote que se reproduce, de `0` (ninguno) a `8`. En el jugador local vuelve a `0` en un máximo de 0,1 s tras asignarlo. |
| `Core.CancelEmote : bool` | Indica si debe detenerse un emote, por ejemplo cuando el jugador se mueve. |
| `Core.VisemeIdx : int` | Índice del visema actual, de `0` a `14`. Consulta los [valores de los visemas](#viseme-values). |
| `Core.VisemeLoudness : float` | Intensidad del visema, de `0.0` a `1.0`. |
| `Core.DistanceTo : float` | Distancia al jugador local en metros. Para el propio jugador local siempre es `0.0`. |

:::note[Coming in public-nightly]
Desde la compilación 27075534 (2026-12-02), `Core.GestureLeftIdx` y `Core.GestureRightIdx` reflejan el gesto redondeado aunque el controlador del Animator carezca del parámetro correspondiente. Antes solo se actualizaban si el parámetro existía. En los jugadores remotos, `Core.CancelEmote` normalmente vale `true` solo si el jugador se mueve mientras se reproduce un emote, y `false` en los demás casos. El juego puede mantenerlo en `true` hasta la siguiente actualización normal si el avatar vuelve a mostrarse o en torno a una animación de muerte en combate.
:::

#### Valores de los gestos

Estos valores coinciden con los de la enumeración del CCK `ABI.CCK.Scripts.CVRCommon.GestureIndex` en `Assembly-CSharp.dll`.

| Valor | Gesto |
| --- | --- |
| `-1` | Mano abierta |
| `0` | Posición neutra |
| `0` a `1` | Puño (el valor indica cuánto se cierra, con `1` para el puño cerrado del todo) |
| `2` | Pulgar arriba |
| `3` | Pistola con la mano |
| `4` | Señalar con el dedo |
| `5` | Señal de victoria o de paz |
| `6` | Cuernos del rock |

En [Gestos de las manos](/avatars/hand-gestures/) se explica cómo genera estos valores cada dispositivo de entrada.

#### Valores de los visemas

| Índice | Visema | Índice | Visema | Índice | Visema |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Posición y orientación

| Nombre | Descripción |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3`    | Posición actual del jugador en el espacio del mundo. |
| `GetRotation() : Quaternion` | Rotación actual del jugador en el espacio del mundo. |
| `GetForward(): Vector3`      | Vector que indica hacia dónde está orientado el jugador. |

### Puntos de vista y de voz

| Nombre | Descripción |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3`     | Posición del punto de vista en el mundo. |
| `GetViewPointRotation() : Quaternion`  | Rotación del punto de vista en el mundo. |
| `GetVoicePointPosition() : Vector3`    | Posición del punto de voz en el mundo. |
| `GetVoicePointRotation() : Quaternion` | Rotación del punto de voz en el mundo. |

### Gravedad

| Nombre | Descripción |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3`          | Vector de gravedad que afecta al jugador en ese momento. |
| `GetGravityDirection() : Vector3` | Dirección de la gravedad que afecta al jugador. |

### Imagen de perfil

La imagen debe descargarse primero. `RequestProfileImage` llama a tu función cuando termina la solicitud y no devuelve ningún valor. Puedes ver el proceso completo en el [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture).

| Nombre | Descripción |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Solicita la imagen de perfil del jugador. Pasa `true` como segundo argumento para recibir una `Texture` en lugar de una `Texture2D`, como requiere `Material.SetTexture`. |
| `callback(texture, userId)` | Recibe la textura (o `nil` si la descarga falla) y el ID de usuario del jugador. |

### Etiqueta de nombre

| Nombre | Descripción |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posición en el espacio del mundo donde aparece la etiqueta de nombre sobre el jugador. |

## Jugador local

Los miembros de esta sección solo devuelven valores para el jugador local. Si los usas con un jugador remoto, las lecturas devuelven `nil` y los métodos no tienen efecto.

### Permisos por método

Además de las [reglas de contexto](./context-and-permissions), se aplican dos comprobaciones.

Los métodos reservados al propietario (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) requieren que el contexto de propietario del script sea local. Esto incluye cualquier script de mundo, los scripts de un avatar que lleva el jugador local (`IsWornByMe`) y los scripts de un objeto que generó el jugador local (`IsSpawnedByMe`). En los demás scripts, la llamada produce un error de acceso.

Puedes llamar a los métodos de movimiento (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) desde cualquier script, pero el juego solo aplica el movimiento si el ajuste del jugador *move without user input* permite el contenido del que procede la llamada. Los scripts de mundo y los objetos que genera el mundo siempre tienen permiso. Para los scripts de avatar y de objeto generable, el permiso depende de ese ajuste. De forma predeterminada, se permite el contenido que lleva o genera el jugador local o alguno de sus amigos. Además, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` y la mayoría de las sobrecargas de `TeleportPlayerTo` solo surten efecto desde avatares y objetos generables si el mundo permite volar. Si una llamada de movimiento desde tu avatar parece no tener efecto, revisa primero esos dos ajustes.

### Propiedades

| Nombre | Descripción |
| --- | --- |
| `IsAuthenticated : bool` | Indica si el jugador se ha autenticado. |
| `IsUsingVR : bool` | Indica si el jugador está en VR. |
| `ImmersionDepth : float` | Grado de inmersión en el agua, de `0` (fuera del agua) a `1` (totalmente sumergido). |
| `IsImmobilized : bool` | Indica si el jugador está inmovilizado. |
| `IsFlying : bool` | Indica si el jugador está volando. |
| `IsFlyingWithNoClip : bool` | Indica si el jugador está volando sin colisiones. |
| `IsFlightAllowed : bool` | Indica si el mundo actual permite volar. |

### Métodos

| Nombre | Descripción |
| --- | --- |
| `GetHeadingOffset() : float` | Ángulo entre la dirección frontal del espacio de juego y la dirección frontal actual del jugador. |
| `GetPlaySpaceScale() : float` | Relación entre la altura del avatar y la altura real del jugador. |
| `GetPlaySpaceOffset() : Vector3` | Desplazamiento local desde el centro del espacio de juego hasta la posición del jugador. |
| `GetControllerVelocity() : Vector3` | Velocidad actual del controlador del jugador. |

### Movimiento

| Nombre | Descripción |
| --- | --- |
| `Respawn() : void` | Hace reaparecer al jugador. Solo para el propietario. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Activa o desactiva el vuelo y el modo sin colisiones. Solo para el propietario. |
| `SetImmobilized(bool isImmobilized) : void` | Inmoviliza o libera al jugador. Solo para el propietario. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Aplica una fuerza al jugador. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Lanza al jugador con la velocidad indicada. |
| `ResetAllForces() : void` | Elimina todas las fuerzas que actúan sobre el jugador. |
| `PauseGroundConstraint() : void` | Suspende la restricción que mantiene al jugador en el suelo durante 0,1 s para que pueda separarse de él. |
| `SetControllerVelocity(Vector3 velocity) : void` | Fija la velocidad del controlador del jugador. |
| `SetPosition(Vector3 worldPosition) : void` | Mueve al jugador sin interpolar, sin ajustarlo al suelo y sin conservar su velocidad. Para controlar estos aspectos, usa el [teletransporte](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Gira al jugador con las mismas condiciones. |

### Teletransporte

| Nombre | Descripción |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teletransporta al jugador a una posición y permite aplicar una diferencia de rotación. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta al jugador a una posición y le aplica una rotación en ángulos de Euler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta al jugador a una posición con la rotación indicada. Esta sobrecarga omite la comprobación de si el mundo permite volar. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta al jugador a la posición y orientación de una transformación. |

### Gestión de avatares

| Nombre | Descripción |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Carga un avatar para el jugador local. Devuelve `false` durante la espera compartida de 3 segundos entre cambios de avatar. Solo para el propietario. |

### Control de IK

#### Propiedades

| Nombre | Descripción |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Eje local del hueso de la mano izquierda que apunta de la muñeca hacia la palma. |
| `IKLeftPalmToThumbAxis : Vector3` | Eje local del hueso de la mano izquierda que apunta de la palma hacia el pulgar. |
| `IKRightWristToPalmAxis : Vector3` | Eje equivalente de la mano derecha. |
| `IKRightPalmToThumbAxis : Vector3` | Eje equivalente de la mano derecha. |

#### Métodos

Todos los pesos van de `0.0` a `1.0`. Solo el propietario puede llamar a estos métodos.

| Nombre | Descripción |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Peso de la cabeza en el sistema corporal. |
| `SetBodyControlPelvisWeight(float value) : void` | Peso de la pelvis en el sistema corporal. |
| `SetBodyControlLeftArmWeight(float value) : void` | Peso del brazo izquierdo en el sistema corporal. |
| `SetBodyControlRightArmWeight(float value) : void` | Peso del brazo derecho en el sistema corporal. |
| `SetBodyControlLeftLegWeight(float value) : void` | Peso de la pierna izquierda en el sistema corporal. |
| `SetBodyControlRightLegWeight(float value) : void` | Peso de la pierna derecha en el sistema corporal. |
| `SetBodyControlLocomotionWeight(float value) : void` | Peso de la locomoción en el sistema corporal. |
