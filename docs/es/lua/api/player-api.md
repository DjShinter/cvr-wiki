---
title: "PlayerAPI"
description: "La variable global PlayerAPI y el objeto Player permiten consultar las listas de jugadores, los parámetros básicos del Animator y las posiciones, y controlar el movimiento, el teletransporte y la IK del jugador local."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` enumera los jugadores de la instancia y devuelve objetos [Player](#player) con su identidad, los valores de los parámetros básicos del Animator y sus posiciones. En el caso del jugador local, también permite controlar el movimiento, el teletransporte, el vuelo, el cambio de avatar y los pesos de cinemática inversa (IK). Algunas de estas operaciones están reservadas al propietario del contenido, y el movimiento también depende de los ajustes del jugador. Cada cliente solo puede mover a su jugador local, por lo que un script no puede desplazar a otros jugadores. Los [eventos de jugador](./events#player-events) permiten ejecutar callbacks cuando alguien entra en la instancia o sale de ella.

## Funciones estáticas [#static-functions]

| Nombre | Descripción |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Jugador cuyo nombre de usuario coincide exactamente con el indicado (distingue mayúsculas y minúsculas), o `nil` si no existe. |
| `FindPlayerByUserId(string userId) : Player` | Jugador con el ID de usuario indicado, o `nil` si no existe. |
| `GetClosestPlayer(Vector3 position) : Player` | Jugador (local o remoto) más cercano a `position`, o `nil` si no hay nadie a menos de unos 3 km. |
| `IsFriendsWith(string userId) : bool` | Indica si ese usuario es amigo del jugador local. También devuelve `true` para el ID del propio jugador local. |

## Propiedades estáticas [#static-properties]

| Nombre | Descripción |
| --- | --- |
| `LocalPlayer : Player` | Jugador local. |
| `AllPlayers : List<Player>` | Todos los jugadores, incluido el local. |
| `RemotePlayers : List<Player>` | Todos los jugadores remotos. |
| `PlayerCount : int` | Número de jugadores, incluido el local. |

## Player [#player]

Un objeto `Player` representa al jugador local o a uno remoto, y los miembros de esta sección funcionan en ambos casos. Antes de usar una referencia a un jugador que se haya guardado con anterioridad, conviene comprobarla con `IsValid(player)`, ya que deja de ser válida cuando el jugador sale de la instancia.

### Propiedades [#properties]

| Nombre | Descripción |
| --- | --- |
| `IsLocal : bool` | Indica si corresponde al jugador local. |
| `IsRemote : bool` | Indica si corresponde a un jugador remoto. |
| `Username : string` | Nombre de usuario del jugador. |
| `UserID : string` | ID de usuario del jugador. Para identificarlo, se usa este ID en lugar del nombre de usuario. |
| `Avatar : Avatar` | [Avatar](./avatar-api#avatar) del jugador. |
| `Spawnables : List<Spawnable>` | Props generados por el jugador (véase [Spawnable](./spawnable-api#spawnable)). |
| `Core` | [Parámetros básicos](#core-parameters) del jugador. |
| `IsNameplateActive : bool` | Indica si se muestra la etiqueta de nombre de este jugador, según el ajuste de etiquetas para jugadores locales o remotos. |

### Parámetros básicos [#core-parameters]

`Player.Core` permite consultar los valores de los parámetros básicos del Animator del avatar en modo de solo lectura. El juego determina estos valores para animar el avatar, por lo que pueden diferir de las entradas sin procesar del jugador. La página de [parámetros del Animator](/avatars/animator-parameters/) explica cómo se calcula cada uno.

| Nombre | Descripción |
| --- | --- |
| `Core.MovementX : float` | Valor del movimiento lateral, de `-1.0` a `1.0`. |
| `Core.MovementY : float` | Valor del movimiento en el eje de avance, de `-1.0` a `1.0`. |
| `Core.GestureLeft : float` | Gesto de la mano izquierda, de `-1.0` a `6.0`. Entre `0.0` y `1.0` indica el grado de cierre del puño. Véanse los [valores de los gestos](#gesture-values). |
| `Core.GestureLeftIdx : float` | Gesto de la mano izquierda redondeado al entero más cercano. |
| `Core.GestureRight : float` | Gesto de la mano derecha, con el mismo intervalo de valores. |
| `Core.GestureRightIdx : float` | Gesto de la mano derecha redondeado al entero más cercano. |
| `Core.Crouching : bool` | El jugador está agachado. |
| `Core.Prone : bool` | El jugador está acostado boca abajo. |
| `Core.Flying : bool` | El jugador está volando (o usa los controles de gravedad cero). |
| `Core.Sitting : bool` | El jugador está sentado. |
| `Core.Swimming : bool` | El jugador está nadando. |
| `Core.Grounded : bool` | El jugador está en el suelo (también es verdadero al nadar, al sentarse o durante la pausa). |
| `Core.AFK : bool` | El jugador está ausente (se ha quitado el visor de VR con la detección de AFK activada o ha activado ese estado manualmente). |
| `Core.Toggle : int` | Estado seleccionado de Toggle, de `0` a `7`. |
| `Core.Emote : int` | Emote que se va a reproducir, de `0` (ninguno) a `8`. En el jugador local, vuelve a `0` en un máximo de 0,1 s tras asignarle un valor. |
| `Core.CancelEmote : bool` | Valor verdadero mientras deba interrumpirse un emote, por ejemplo, cuando el jugador se mueve. |
| `Core.VisemeIdx : int` | Índice del visema actual, de `0` a `14`. Véanse los [valores de los visemas](#viseme-values). |
| `Core.VisemeLoudness : float` | Intensidad del visema, de `0.0` a `1.0`. |
| `Core.DistanceTo : float` | Distancia en metros hasta el jugador local. Siempre vale `0.0` para el jugador local. |

`Core.GestureLeftIdx` y `Core.GestureRightIdx` reflejan el gesto redondeado aunque el controlador del avatar carezca de parámetros con esos nombres. En los jugadores remotos, `Core.CancelEmote` normalmente solo vale `true` cuando se reproduce un emote y el jugador se mueve, y vale `false` en los demás casos. Al volver a mostrar el avatar o en torno a una animación de muerte en combate, el juego puede forzar el valor a `true` hasta la siguiente actualización normal. Antes de 2026.4.0, los dos valores `Idx` solo se actualizaban si el controlador los declaraba.

#### Valores de los gestos [#gesture-values]

Estos valores corresponden a la enumeración `ABI.CCK.Scripts.CVRCommon.GestureIndex` del CCK, en `Assembly-CSharp.dll`.

| Valor | Gesto |
| --- | --- |
| `-1` | Mano abierta |
| `0` | Neutro |
| `0` a `1` | Puño (grado de cierre, donde `1` corresponde al puño cerrado por completo) |
| `2` | Pulgar hacia arriba |
| `3` | Mano en forma de pistola |
| `4` | Índice extendido para señalar |
| `5` | Gesto de victoria (paz) |
| `6` | Cuernos del rock |

La página de [gestos de las manos](/avatars/hand-gestures/) explica cómo genera estos valores cada dispositivo de entrada.

#### Valores de los visemas [#viseme-values]

| Índice | Visema | Índice | Visema | Índice | Visema |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Posición y orientación [#position-and-orientation]

| Nombre | Descripción |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Posición actual del jugador en el espacio del mundo. |
| `GetRotation() : Quaternion` | Rotación actual del jugador en el espacio del mundo. |
| `GetForward(): Vector3` | Vector que apunta hacia delante respecto al jugador. |

### Puntos de vista y de voz [#view-and-voice-points]

| Nombre | Descripción |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Posición del punto de vista en el mundo. |
| `GetViewPointRotation() : Quaternion` | Rotación del punto de vista en el mundo. |
| `GetVoicePointPosition() : Vector3` | Posición del punto de voz en el mundo. |
| `GetVoicePointRotation() : Quaternion` | Rotación del punto de voz en el mundo. |

Mientras el cliente local muestre a un jugador remoto con su Lookalike o con la figura de sustitución, estos cuatro métodos consultan los puntos de vista y de voz del modelo de sustitución, de modo que siguen el movimiento de su cabeza.

### Gravedad [#gravity]

| Nombre | Descripción |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Vector de gravedad que actúa actualmente sobre el jugador. |
| `GetGravityDirection() : Vector3` | Dirección de la gravedad que actúa sobre el jugador. |

### Imagen de perfil [#profile-picture]

La imagen requiere una descarga previa, por lo que `RequestProfileImage` no devuelve ningún valor y ejecuta el callback al terminar la solicitud. El [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture) muestra todo el proceso.

| Nombre | Descripción |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Solicita la imagen de perfil del jugador. Con `true` como segundo argumento se recibe una `Texture` en lugar de una `Texture2D` (necesario para usar `Material.SetTexture`). |
| `callback(texture, userId)` | Se llama con la textura (o `nil` si falla la descarga) y el ID de usuario del jugador. |

### Etiqueta de nombre [#nameplate]

| Nombre | Descripción |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posición en el mundo de la etiqueta de nombre situada sobre el jugador. |

## Jugador local [#local-player]

Los miembros que se indican a continuación solo devuelven valores para el jugador local. En un jugador remoto, los métodos de consulta devuelven `nil` y los demás métodos no tienen efecto.

### Permisos por método [#who-can-call-what]

Se aplican dos comprobaciones adicionales a las [reglas de contexto](./context-and-permissions).

Los métodos reservados al propietario (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) solo funcionan cuando el jugador local es propietario del contenido del script. Esto incluye cualquier script de mundo, los scripts de avatar en el cliente de quien lo lleva (`IsWornByMe`) y los scripts de prop en el cliente de quien lo generó (`IsSpawnedByMe`). En cualquier otro contexto, la llamada produce el error `Access to method Respawn denied in a OTHER owner context.` y detiene el script.

Cualquier script puede llamar a los métodos de movimiento (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), pero el juego solo los aplica si el ajuste del jugador *move without user input* permite que el contenido de origen lo mueva. Los scripts de mundo y los de props generados por el mundo siempre tienen permiso. En los scripts de avatar y de prop, el permiso depende de ese ajuste, que de forma predeterminada autoriza el contenido que lleva o ha generado el jugador local o alguno de sus amigos. Además, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` y la mayoría de las sobrecargas de `TeleportPlayerTo` solo funcionan desde avatares y props si el mundo permite el vuelo. Si una llamada de movimiento desde el avatar del jugador local parece no tener efecto, lo primero es comprobar el ajuste de movimiento y el permiso de vuelo del mundo.

### Propiedades [#properties-1]

| Nombre | Descripción |
| --- | --- |
| `IsAuthenticated : bool` | Indica si el jugador está autenticado. |
| `IsUsingVR : bool` | Indica si el jugador está en modo VR. |
| `ImmersionDepth : float` | Grado de inmersión del jugador en el agua, de `0` (sin sumergir) a `1` (totalmente sumergido). |
| `IsImmobilized : bool` | Indica si el jugador está inmovilizado. |
| `IsFlying : bool` | Indica si el jugador está volando. |
| `IsFlyingWithNoClip : bool` | Indica si el jugador vuela sin colisiones. |
| `IsFlightAllowed : bool` | Indica si el mundo actual permite el vuelo. |

### Métodos [#methods]

| Nombre | Descripción |
| --- | --- |
| `GetHeadingOffset() : float` | Ángulo entre la dirección de avance del espacio de juego y la dirección de avance actual del jugador. |
| `GetPlaySpaceScale() : float` | Relación entre la altura del avatar y la altura real del jugador. |
| `GetPlaySpaceOffset() : Vector3` | Desplazamiento local desde el centro del espacio de juego hasta la posición del jugador. |
| `GetControllerVelocity() : Vector3` | Velocidad actual del controlador del jugador. |

### Movimiento [#movement]

| Nombre | Descripción |
| --- | --- |
| `Respawn() : void` | Hace reaparecer al jugador. Reservado al propietario. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Activa o desactiva el vuelo y el modo sin colisiones. Reservado al propietario. |
| `SetImmobilized(bool isImmobilized) : void` | Inmoviliza al jugador o le permite volver a moverse. Reservado al propietario. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Aplica una fuerza al jugador. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Lanza al jugador con una velocidad determinada. |
| `ResetAllForces() : void` | Elimina todas las fuerzas que actúan sobre el jugador. |
| `PauseGroundConstraint() : void` | Libera durante 0,1 s la restricción que sujeta al jugador al suelo para permitir que se separe de él. |
| `SetControllerVelocity(Vector3 velocity) : void` | Establece la velocidad del controlador del jugador. |
| `SetPosition(Vector3 worldPosition) : void` | Mueve al jugador sin interpolar, ajustar su posición al suelo ni conservar su velocidad. Los métodos de [teletransporte](#teleportation) permiten controlar esos aspectos. |
| `SetRotation(Quaternion worldRotation) : void` | Gira al jugador bajo las mismas condiciones. |

### Teletransporte [#teleportation]

| Nombre | Descripción |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teletransporta al jugador a una posición y permite aplicar una diferencia de rotación. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta al jugador a una posición y con una rotación en ángulos de Euler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta al jugador a una posición y con una rotación. Esta sobrecarga omite la comprobación del permiso de vuelo del mundo. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta al jugador a la posición y con la orientación de un Transform. |

### Gestión de avatares [#avatar-management]

| Nombre | Descripción |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Carga un avatar para el jugador local. Devuelve `false` si aún no ha transcurrido el tiempo de espera compartido de 3 segundos entre cambios de avatar. Reservado al propietario. |

### Control de IK [#ik-control]

#### Propiedades [#properties-2]

| Nombre | Descripción |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Eje local del hueso de la mano izquierda que apunta desde la muñeca hacia la palma. |
| `IKLeftPalmToThumbAxis : Vector3` | Eje local del hueso de la mano izquierda que apunta desde la palma hacia el pulgar. |
| `IKRightWristToPalmAxis : Vector3` | Eje equivalente de la mano derecha. |
| `IKRightPalmToThumbAxis : Vector3` | Eje equivalente de la mano derecha. |

#### Métodos [#methods-1]

Todos los pesos abarcan de `0.0` a `1.0`, y estos métodos están reservados al propietario.

| Nombre | Descripción |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Peso de la cabeza en el sistema de control del cuerpo. |
| `SetBodyControlPelvisWeight(float value) : void` | Peso de la pelvis en el sistema de control del cuerpo. |
| `SetBodyControlLeftArmWeight(float value) : void` | Peso del brazo izquierdo en el sistema de control del cuerpo. |
| `SetBodyControlRightArmWeight(float value) : void` | Peso del brazo derecho en el sistema de control del cuerpo. |
| `SetBodyControlLeftLegWeight(float value) : void` | Peso de la pierna izquierda en el sistema de control del cuerpo. |
| `SetBodyControlRightLegWeight(float value) : void` | Peso de la pierna derecha en el sistema de control del cuerpo. |
| `SetBodyControlLocomotionWeight(float value) : void` | Peso de la locomoción en el sistema de control del cuerpo. |
