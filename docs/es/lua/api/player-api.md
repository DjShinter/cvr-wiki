---
title: "PlayerAPI"
description: "La variable global PlayerAPI y el objeto Player dan acceso a las listas de jugadores, los parámetros básicos del Animator y las posiciones, además del control del movimiento, el teletransporte y la cinemática inversa del jugador local."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

La variable global `PlayerAPI` enumera los jugadores de la instancia y devuelve objetos [Player](#player), que permiten consultar la identidad, los parámetros básicos del Animator y las posiciones de cada jugador. En el caso del jugador local, también se pueden controlar el movimiento, el teletransporte, el vuelo, el cambio de avatar y los pesos de cinemática inversa (IK), aunque la mayoría de estas operaciones dependen del contexto de propietario y de los ajustes de movimiento del jugador. Los [eventos de jugador](./events#player-events) permiten ejecutar callbacks cuando alguien entra en la instancia o sale de ella.

## Funciones estáticas [#static-functions]

| Nombre | Descripción |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Busca al jugador por su nombre de usuario y devuelve `nil` si no lo encuentra. |
| `FindPlayerByUserId(string userId) : Player` | Busca al jugador por su ID de usuario y devuelve `nil` si no lo encuentra. |
| `GetClosestPlayer(Vector3 position) : Player` | Devuelve el jugador más cercano a `position`, sea local o remoto. |
| `IsFriendsWith(string userId) : bool` | Indica si el usuario figura entre los amigos del jugador local. |

## Propiedades estáticas [#static-properties]

| Nombre | Descripción |
| --- | --- |
| `LocalPlayer : Player` | El jugador del cliente local. |
| `AllPlayers : List<Player>` | Lista de todos los jugadores de la instancia, incluido el jugador local. |
| `RemotePlayers : List<Player>` | Lista de todos los jugadores remotos. |
| `PlayerCount : int` | Número total de jugadores de la instancia, incluido el jugador local. |

## Player [#player]

Los miembros de esta sección funcionan con cualquier objeto `Player`, tanto si representa al jugador local como si representa a uno remoto. Antes de reutilizar una referencia guardada, conviene comprobarla con `IsValid(player)`, ya que deja de ser válida cuando el jugador sale de la instancia.

### Propiedades [#properties]

| Nombre | Descripción |
| --- | --- |
| `IsLocal : bool` | Indica si el objeto representa al jugador local. |
| `IsRemote : bool` | Indica si el objeto representa a un jugador remoto. |
| `Username : string` | Nombre de usuario del jugador. |
| `UserID : string` | ID de usuario. Es el dato que se usa para identificar al jugador en lugar de su nombre de usuario. |
| `Avatar : Avatar` | Objeto [Avatar](./avatar-api#avatar) que representa el avatar que lleva el jugador. |
| `Spawnables : List<Spawnable>` | Props que ha generado el jugador, representados como objetos [Spawnable](./spawnable-api#spawnable). |
| `Core` | Acceso a los [parámetros básicos](#core-parameters) del jugador. |
| `IsNameplateActive : bool` | Indica si se muestra la etiqueta de nombre según el ajuste que corresponda al jugador, sea local o remoto. |

### Parámetros básicos [#core-parameters]

`Player.Core` da acceso de solo lectura a los parámetros básicos del Animator. Como el juego calcula sus valores para animar el avatar, pueden diferir de las entradas sin procesar del jugador. La página de [parámetros del Animator](/avatars/animator-parameters/) explica cómo se obtiene cada valor.

| Nombre | Descripción |
| --- | --- |
| `Core.MovementX : float` | Componente lateral del movimiento, de `-1.0` a `1.0`. |
| `Core.MovementY : float` | Componente del movimiento en el eje de avance, de `-1.0` a `1.0`. |
| `Core.GestureLeft : float` | Valor del gesto de la mano izquierda, de `-1.0` a `6.0`. Entre `0.0` y `1.0`, el valor indica el grado de cierre del puño, como se detalla en los [valores de los gestos](#gesture-values). |
| `Core.GestureLeftIdx : float` | Valor del gesto de la mano izquierda, redondeado al entero más cercano. |
| `Core.GestureRight : float` | Valor del gesto de la mano derecha, en el mismo intervalo que el de la izquierda. |
| `Core.GestureRightIdx : float` | Valor del gesto de la mano derecha, redondeado al entero más cercano. |
| `Core.Crouching : bool` | Indica si el jugador está agachado. |
| `Core.Prone : bool` | Indica si el jugador está acostado boca abajo. |
| `Core.Flying : bool` | Indica si el jugador vuela o utiliza los controles de gravedad cero. |
| `Core.Sitting : bool` | Indica si el jugador está sentado. |
| `Core.Swimming : bool` | Indica si el jugador está nadando. |
| `Core.Grounded : bool` | Indica si el jugador está en el suelo y también se activa al nadar, al sentarse o durante la pausa. |
| `Core.AFK : bool` | Indica si el jugador está ausente, bien porque se ha quitado el visor de VR con la detección de AFK habilitada o porque ha activado ese estado manualmente. |
| `Core.Toggle : int` | Estado seleccionado para el parámetro, de `0` a `7`. |
| `Core.Emote : int` | Emote que se debe reproducir, de `0` (ninguno) a `8`. En el jugador local, el valor vuelve a `0` en un máximo de 0,1 s tras la asignación. |
| `Core.CancelEmote : bool` | Se activa mientras deba detenerse el emote, por ejemplo, si el jugador se mueve. |
| `Core.VisemeIdx : int` | Índice del visema actual dentro del intervalo de `0` a `14`, según la tabla de [valores de los visemas](#viseme-values). |
| `Core.VisemeLoudness : float` | Intensidad del visema en una escala de `0.0` a `1.0`. |
| `Core.DistanceTo : float` | Distancia en metros hasta el jugador local. Si se consulta en el propio jugador local, siempre vale `0.0`. |

:::note[Próximamente en public-nightly]
Desde la compilación 27075534 (2026-12-02), `Core.GestureLeftIdx` y `Core.GestureRightIdx` reflejan el valor redondeado del gesto aunque el controlador del Animator carezca del parámetro correspondiente, cuya presencia antes era necesaria para que se actualizaran. Para un jugador remoto, `Core.CancelEmote` normalmente solo vale `true` si el jugador se mueve mientras se reproduce un emote, y vale `false` en los demás casos. El juego también puede forzar el valor a `true` hasta la siguiente actualización ordinaria al volver a mostrar el avatar o en torno a una animación de muerte en combate.
:::

#### Valores de los gestos [#gesture-values]

La tabla recoge los valores de la enumeración `ABI.CCK.Scripts.CVRCommon.GestureIndex` del CCK, en `Assembly-CSharp.dll`.

| Valor | Gesto |
| --- | --- |
| `-1` | Mano abierta |
| `0` | Posición neutra |
| `0` a `1` | Grado de cierre del puño (`1` corresponde al puño completamente cerrado) |
| `2` | Pulgar hacia arriba |
| `3` | Mano en forma de pistola |
| `4` | Dedo índice extendido para señalar |
| `5` | Gesto de victoria o de paz |
| `6` | Cuernos del rock |

La página de [gestos de las manos](/avatars/hand-gestures/) describe cómo se obtienen estos valores con cada dispositivo de entrada.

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
| `GetPosition() : Vector3`    | Posición actual del jugador en el espacio del mundo. |
| `GetRotation() : Quaternion` | Rotación actual del jugador en el espacio del mundo. |
| `GetForward(): Vector3`      | Vector que apunta hacia delante respecto al jugador. |

### Puntos de vista y de voz [#view-and-voice-points]

| Nombre | Descripción |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3`     | Posición del punto de vista en el espacio del mundo. |
| `GetViewPointRotation() : Quaternion`  | Rotación del punto de vista en el espacio del mundo. |
| `GetVoicePointPosition() : Vector3`    | Posición del punto de voz en el espacio del mundo. |
| `GetVoicePointRotation() : Quaternion` | Rotación del punto de voz en el espacio del mundo. |

### Gravedad [#gravity]

| Nombre | Descripción |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3`          | Vector de la gravedad que actúa en ese momento sobre el jugador. |
| `GetGravityDirection() : Vector3` | Dirección en la que actúa la gravedad sobre el jugador. |

### Imagen de perfil [#profile-picture]

Como primero hay que descargar la imagen, `RequestProfileImage` no devuelve ningún valor y llama al callback cuando termina la solicitud. El [ejemplo de perfil de jugador e imagen de avatar](../examples/player-profile-picture) muestra el proceso completo.

| Nombre | Descripción |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Solicita la imagen de perfil del jugador. Si el segundo argumento es `true`, el callback recibe una `Texture` en vez de una `Texture2D`, para poder usarla con `Material.SetTexture`. |
| `callback(texture, userId)` | Recibe la textura (o `nil` si falla la descarga) y el ID de usuario del jugador. |

### Etiqueta de nombre [#nameplate]

| Nombre | Descripción |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posición que ocupa la etiqueta de nombre sobre el jugador, en el espacio del mundo. |

## Jugador local [#local-player]

Los miembros de esta sección solo devuelven valores para el jugador local, ya que en un jugador remoto las lecturas devuelven `nil` y los métodos no tienen efecto.

### Permisos por método [#who-can-call-what]

El juego realiza dos comprobaciones adicionales a las descritas en las [reglas de contexto](./context-and-permissions).

Los métodos reservados al propietario (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) exigen que el contexto de propietario del script sea local. Cumplen este requisito todos los scripts de mundo, así como los de un avatar que lleva el jugador local (`IsWornByMe`) o los de un prop que ha generado ese jugador (`IsSpawnedByMe`). Si un script no cumple el requisito, la llamada produce un error de acceso.

Cualquier script puede llamar a los métodos de movimiento (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), pero el juego solo aplica el movimiento si el ajuste del jugador *move without user input* autoriza el contenido del que procede la llamada. Los scripts de mundo y los de props generados por el mundo siempre tienen permiso. Para los demás scripts de avatar o de prop, el permiso depende del ajuste, que de forma predeterminada autoriza los avatares que lleva el jugador local o alguno de sus amigos y los props que cualquiera de ellos haya generado. Además, en avatares y props, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` y la mayoría de las sobrecargas de `TeleportPlayerTo` solo surten efecto si el mundo permite el vuelo. Si una llamada de movimiento desde el avatar del jugador local parece no surtir efecto, lo primero es comprobar el ajuste de movimiento y el permiso de vuelo del mundo.

### Propiedades [#properties-1]

| Nombre | Descripción |
| --- | --- |
| `IsAuthenticated : bool` | Indica si el jugador está autenticado. |
| `IsUsingVR : bool` | Indica si el jugador está en modo VR. |
| `ImmersionDepth : float` | Grado de inmersión del jugador, de `0` (fuera del agua) a `1` (totalmente sumergido). |
| `IsImmobilized : bool` | Indica si el jugador está inmovilizado. |
| `IsFlying : bool` | Indica si el jugador está en vuelo. |
| `IsFlyingWithNoClip : bool` | Indica si el jugador vuela sin colisiones. |
| `IsFlightAllowed : bool` | Indica si el mundo actual permite el vuelo. |

### Métodos [#methods]

| Nombre | Descripción |
| --- | --- |
| `GetHeadingOffset() : float` | Ángulo entre la dirección de avance del espacio de juego y la dirección hacia la que está orientado el jugador en ese momento. |
| `GetPlaySpaceScale() : float` | Cociente entre la altura del avatar y la altura real del jugador. |
| `GetPlaySpaceOffset() : Vector3` | Desplazamiento de la posición del jugador respecto al centro del espacio de juego, medido en el espacio local. |
| `GetControllerVelocity() : Vector3` | Velocidad que tiene en ese momento el controlador del jugador. |

### Movimiento [#movement]

| Nombre | Descripción |
| --- | --- |
| `Respawn() : void` | Hace reaparecer al jugador. Método reservado al propietario. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Activa o desactiva el vuelo y el modo sin colisiones. Método reservado al propietario. |
| `SetImmobilized(bool isImmobilized) : void` | Inmoviliza al jugador o le devuelve la movilidad. Método reservado al propietario. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Aplica una fuerza al jugador. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Lanza al jugador con la velocidad especificada. |
| `ResetAllForces() : void` | Anula todas las fuerzas que actúan sobre el jugador. |
| `PauseGroundConstraint() : void` | Desactiva durante 0,1 s la restricción que mantiene al jugador en el suelo para permitir que se separe de él. |
| `SetControllerVelocity(Vector3 velocity) : void` | Establece la velocidad del controlador del jugador. |
| `SetPosition(Vector3 worldPosition) : void` | Desplaza al jugador sin interpolar el movimiento, ajustarlo al suelo ni conservar su velocidad. Los métodos de [teletransporte](#teleportation) permiten controlar esos aspectos. |
| `SetRotation(Quaternion worldRotation) : void` | Gira al jugador con las mismas condiciones que el método anterior. |

### Teletransporte [#teleportation]

| Nombre | Descripción |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teletransporta al jugador a la posición indicada y, de forma opcional, le aplica una diferencia de rotación. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta al jugador a la posición indicada con una rotación expresada en ángulos de Euler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta al jugador a la posición indicada con la rotación especificada, sin comprobar si el mundo permite el vuelo. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teletransporta al jugador a la posición y con la orientación del Transform de destino. |

### Gestión de avatares [#avatar-management]

| Nombre | Descripción |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Carga un avatar para el jugador local y devuelve `false` mientras esté en curso el tiempo de espera compartido de 3 segundos entre cambios de avatar. Método reservado al propietario. |

### Control de IK [#ik-control]

#### Propiedades [#properties-2]

| Nombre | Descripción |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Eje local del hueso de la mano izquierda, orientado de la muñeca a la palma. |
| `IKLeftPalmToThumbAxis : Vector3` | Eje local del hueso de la mano izquierda, orientado de la palma al pulgar. |
| `IKRightWristToPalmAxis : Vector3` | Eje local equivalente en la mano derecha, de la muñeca a la palma. |
| `IKRightPalmToThumbAxis : Vector3` | Eje local equivalente en la mano derecha, de la palma al pulgar. |

#### Métodos [#methods-1]

En el sistema que controla el cuerpo, todos los pesos se expresan en una escala de `0.0` a `1.0`. Los métodos que los ajustan están reservados al propietario.

| Nombre | Descripción |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Ajusta el peso de la cabeza. |
| `SetBodyControlPelvisWeight(float value) : void` | Ajusta el peso de la pelvis. |
| `SetBodyControlLeftArmWeight(float value) : void` | Ajusta el peso del brazo izquierdo. |
| `SetBodyControlRightArmWeight(float value) : void` | Ajusta el peso del brazo derecho. |
| `SetBodyControlLeftLegWeight(float value) : void` | Ajusta el peso de la pierna izquierda. |
| `SetBodyControlRightLegWeight(float value) : void` | Ajusta el peso de la pierna derecha. |
| `SetBodyControlLocomotionWeight(float value) : void` | Ajusta el peso de la locomoción. |
