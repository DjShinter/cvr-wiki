---
title: "Contexto y permisos"
description: "Jugadores que ejecutan un script de Lua de ChilloutVR, qué puede leer y modificar en avatares, props y mundos, y errores cuando una llamada no está permitida."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Cada script de Lua se ejecuta dentro del contenido con el que se subió. En cada llamada, el juego comprueba el tipo de contenido al que pertenece el script (avatar, prop o mundo), si el jugador local es el propietario de ese contenido y si el objeto al que se accede pertenece al contenido del script. Se permite la lectura en casi todos los casos. Las modificaciones se limitan principalmente al contenido del propio script y algunas llamadas exigen que el jugador local sea el propietario. Una llamada no permitida genera un error que detiene el script, por lo que esta página explica sobre todo cómo evitar esas llamadas al escribir un script.

## Jugadores que ejecutan el script [#which-players-run-your-script]

Lua carece de funciones de red, por lo que cada jugador que ejecuta un script lo hace con su propia copia en su computadora. Los jugadores que llegan a ejecutarlo dependen del tipo de contenido y de una casilla del componente `CVR Lua ClientBehaviour`.

| Contenido | Casilla marcada (valor predeterminado) | Casilla desmarcada |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Solo se ejecuta el script en el cliente de quien lleva el avatar. En los demás clientes nunca se inicia. | Cada cliente que carga el avatar ejecuta su propia copia. `IsWornByMe` solo es `true` en el cliente de quien lleva el avatar. |
| Prop ("Run only for Prop's Spawner") | Solo se ejecuta el script en el cliente de quien generó el prop. En los demás clientes se elimina el componente al cargar el prop. | Cada cliente que carga el prop ejecuta su propia copia. `IsSpawnedByMe` solo es `true` en el cliente de quien lo generó. |

Los scripts de mundo no tienen esta casilla, ya que cada jugador del mundo ejecuta su propia copia.

Conviene mantener la casilla marcada salvo cuando todos los clientes que ven el contenido necesiten ejecutar el código, por ejemplo, para animar localmente algo que el Animator del avatar no puede controlar. El CCK muestra una advertencia al desmarcarla en un avatar.

Los jugadores también pueden bloquear scripts. En los ajustes del filtro de contenido del juego hay un filtro Scripts para avatares y otro para props. De forma predeterminada, ambos solo permiten ejecutar scripts de contenido que lleva o ha generado un amigo. Los avatares y props del propio jugador también cuentan como contenido de un amigo. Cuando un jugador fuerza la visualización de un avatar mediante la moderación personal (Force Show en Avatar Visibility, en la lista de jugadores del Quick Menu), los scripts del avatar se ejecutan aunque el filtro los bloqueara. Forzar la visualización de un prop no tiene ese efecto. Estos filtros no afectan a los scripts de mundo. En [Filtrado de contenido](/cck/content-filtering#filter-settings) se enumeran los valores de los filtros.

Cuando se bloquea un script, el jugador no ve ningún mensaje. El script simplemente nunca se inicia. Además, los scripts solo se ejecutan en las ramas de Steam public-scripting y public-nightly, que requieren activación voluntaria. La rama predeterminada public elimina los componentes de Lua de todo el contenido. Los avatares y props deben conservar un aspecto y funcionamiento aceptables cuando no se ejecuten sus scripts.

Lua no permite enviar mensajes entre jugadores, pero sí mostrar el mismo resultado a todos. Para ello, se mantiene la casilla marcada de modo que solo la copia del propietario tome las decisiones, y se hacen desde esa copia cambios que el juego ya sincroniza. En un prop, el movimiento de la raíz (el objeto con `CVR Spawnable`) o de un objeto hijo configurado con sincronización secundaria llega a todos los jugadores. `SetValue(index, value)` en el `CVR Spawnable` del prop modifica uno de sus valores sincronizados (el índice `0` corresponde al primero del Inspector y el módulo `CVR.CCK` debe cargarse antes de buscar el componente). El parámetro del Animator que controla ese valor cambia para todos. En un avatar, `SetParameter` aplicado al avatar del jugador que lo lleva modifica un parámetro sincronizado para todos los jugadores, al igual que el menú ([AvatarAPI](./avatar-api#animator-parameters)).

## Lectura y modificación de objetos [#reading-and-changing-objects]

Un script puede leer casi cualquier objeto al que tenga acceso, incluido el avatar de otro jugador, un prop generado por otra persona, objetos del mundo y los resultados del lanzamiento de un rayo. Salvo por algunos métodos que se indican debajo de la tabla, solo puede modificar los objetos que pertenecen a su propio contenido.

| Ubicación del script | Objetos que puede modificar |
| --- | --- |
| Avatar | Todo lo que se encuentra bajo la raíz del avatar. |
| Prop | Todo lo que se encuentra bajo la raíz del prop (el objeto con `CVR Spawnable`). |
| Mundo | Los objetos de la escena del mundo. |

Cualquier escritura de una propiedad de un objeto externo al contenido del script genera un error, al igual que la mayoría de los métodos que modifican algo, como `SetActive`, los métodos de `Transform` y los métodos de escritura de `Animator`. Algunos métodos omiten esa comprobación y funcionan en cualquier objeto accesible para el script. Entre ellos están `Rigidbody.AddForce` y los demás métodos de aplicación de fuerzas, `AudioSource.Play` y `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, `SetText` en texto de TextMeshPro, `SetParameter` en cualquier avatar ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, la mayoría de los métodos de `CVRPickupObject`, `CVRAttachment.DeAttach`, y `CallGlobalFunction`, `Crash` y `Destroy` en el componente `CVR Lua ClientBehaviour` de otro script ([Comportamiento de Lua](./lua-behaviour)). Los scripts de otros contenidos también pueden invocar estos métodos en los objetos del contenido propio, por lo que es importante que este siga funcionando cuando lo hagan. Los objetos creados desde el código con `UnityEngine.GameObject("name")` se eliminan junto con el contenido del script, pero se sitúan en la raíz de la escena y fuera de la jerarquía de dicho contenido, por lo que los scripts de avatar o prop también los consideran externos.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

La misma regla se aplica a [Bound Objects](./globals#bound-objects). Si una entrada apunta a un objeto externo al contenido del script, se recibe como `nil` y el registro del script indica el motivo. Solo es posible vincular prefabs en scripts de mundo.

## Llamadas reservadas al propietario [#calls-that-need-the-owner]

El propietario de un avatar es quien lo lleva y el de un prop es quien lo generó. Los scripts de mundo siempre se ejecutan con permisos de propietario. Con la casilla de ejecución marcada, solo el propietario ejecuta el script, por lo que estas restricciones importan al desmarcarla.

| Llamada | Quién puede invocarla |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | El propietario. Véase [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` y los demás pesos de `SetBodyControl*` | El propietario. |
| `Storage.Private`, y `Set*` y `Clear()` en cualquiera de los dos almacenes | El propietario. Todos pueden leer `Storage.Public`. Véase [Almacenamiento](./storage). |

Las llamadas de movimiento como `TeleportPlayerTo`, `AddForce` y `SetPosition` no requieren permisos de propietario, pero el juego solo las aplica cuando lo permiten el ajuste de movimiento del propio jugador y el mundo. En [Permisos por método](./player-api#who-can-call-what) se describen las reglas.

## Llamadas exclusivas de un tipo de contenido [#calls-that-only-work-on-one-content-type]

La mayoría de la API funciona por igual en scripts de avatar, prop y mundo. Los siguientes miembros tienen restricciones según el tipo de contenido.

| Solo en | Miembros |
| --- | --- |
| Scripts de mundo | Creación de mallas (`UnityEngine.Mesh()` o `UnityEngine.NewMesh()`) y todos los miembros de `Mesh` y `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` y `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, el componente `CVRVideoPlayer` del CCK con sus listas de reproducción, `CVRVariableBuffer` y la interfaz de acceso a `RCC`. |
| Scripts de avatar | `AvatarAPI.CurrentAvatar` y `UnityEngine.AudioRenderer` (solo para quien lleva el avatar). |

Invocar alguno de estos miembros desde un tipo de contenido incompatible genera un error que identifica ese tipo, como `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Llamadas denegadas [#when-a-call-is-denied]

Una llamada denegada genera un error de Lua cuyo mensaje indica qué comprobación falló.

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

El error interrumpe el evento desde el que se hizo la llamada y detiene por completo el script. El juego registra `Script Runtime Exception (Deferred): ...` seguido del mensaje y la línea, y deshabilita el componente. El script permanece detenido hasta que se vuelve a cargar el contenido. Los scripts no pueden capturar errores porque `pcall` y `xpcall` no están disponibles, así que es necesario comprobar los permisos antes de hacer la llamada. Justo antes del error, el juego también escribe en el registro una línea que empieza por `<CVRLuaContext` y muestra el tipo de contenido y el contexto de propietario con los que se ejecutaba el script.

| Texto del mensaje | Significado | Solución |
| --- | --- | --- |
| `AVATAR`, `PROP` o `WORLD object context` | El miembro no funciona en este tipo de contenido. | Consultar la tabla anterior o trasladar el código a un contenido del tipo adecuado. Si el script se reutiliza, comprobar primero `RunningInAvatar`, `RunningInProp` o `RunningInWorld`. |
| `OTHER owner context` | El cliente no corresponde a quien lleva el avatar o generó el prop. | Salir de la función antes de la llamada salvo que `IsWornByMe` o `IsSpawnedByMe` sea verdadero, o mantener marcada la casilla de ejecución. |
| `EXTERNAL_CONTENT scope context` | El objeto pertenece a otro avatar, prop o al mundo. | Limitarse a leer el objeto y modificar los que pertenecen al contenido del script. |
| `INTERNAL scope context` | El objeto pertenece al propio juego, como el rig del jugador o los menús. | Usar las API del juego (`PlayerAPI`, `AvatarAPI`) para acceder a esas funciones. |
| `NONE scope context` | El objeto es un recurso de prefab y no un objeto de la escena. | Lua no permite leer ni modificar un recurso de prefab. Todos sus miembros generan este error. Un script de mundo puede vincular el prefab, pasarlo a `GameObject.Instantiate` y trabajar con la copia. |

## Comprobaciones en código compartido [#guarding-shared-code]

Si un script puede ejecutarse en los clientes de quienes ven el contenido o se reutiliza en varios tipos de contenido, antes de invocar miembros reservados al propietario o a un tipo de contenido concreto conviene comprobar el contexto.

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

La carga de `UnityEngine` permite al juego pasar el colisionador a `OnTriggerEnter` ([Eventos](./events#how-the-game-finds-your-functions)), y la comprobación de la capa evita que el contacto con los colisionadores de otros jugadores o props haga reaparecer al jugador local.

Estas comprobaciones se ejecutan en la computadora de cada jugador. Determinan lo que hace el script en ese cliente, pero no controlan lo que los jugadores tienen permitido hacer en la instancia. En [Seguridad](../security) se explica qué implica esta distinción para las acciones importantes.

## Referencias relacionadas [#related]

En [Variables globales](./globals) se enumeran los indicadores de contexto, en [Eventos](./events) las funciones que invoca el juego y en el [Catálogo de enlaces de la API](./bindings) los tipos accesibles desde Lua. Los scripts de WASM usan un modelo similar, descrito en la página de [Permisos](/wasm/permissions) de WASM.
