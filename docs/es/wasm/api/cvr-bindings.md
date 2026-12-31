---
title: API de CVR
description: "API WASM de ChilloutVR por tipo (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage y más), con firmas y disponibilidad."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "3dac43cd83bc"
---

Los scripts usan estos tipos de ChilloutVR para localizar jugadores, props, avatares y portales, mover al jugador local, enviar mensajes de red y guardar archivos. De cada miembro se indica su firma de C#, qué devuelve o qué hace, en qué tipos de contenido funciona y los detalles que hay que tener en cuenta al llamarlo.

Las tablas corresponden a CCK 4.0.3-Preview.2-WASM (módulo WASM del CCK 0.0.86) con la versión public-scripting del juego del 31 de diciembre de 2026 (ID de compilación 27800895).

## Interpretación de las tablas [#reading-the-tables]

La columna «Disponible en» indica dónde tiene efecto una llamada. «Todos» significa que funciona en scripts de mundo, de prop y de avatar. «Mundo, prop» indica que el miembro realiza una comprobación de acceso. Funciona en mundos y props, pero lanza una excepción en scripts de avatar porque en la versión actual del juego estos scripts carecen del propietario que exige toda comprobación (véase [Contenido propio](index.md#your-own-content)). «Mundo» significa que solo funciona en scripts de mundo. En un prop o un avatar, la llamada compila igualmente, no hace nada y devuelve un valor predeterminado.

Una llamada actúa en el cliente local. Nada de lo que se describe aquí se envía a los demás jugadores salvo que se indique en la fila correspondiente. Sin embargo, los scripts de mundo se ejecutan en todos los clientes de la instancia y los de prop en todos los clientes que permiten su ejecución. Por tanto, una línea que modifica al jugador local (reaparición, teletransporte, velocidad) afecta a cada jugador cuyo cliente la ejecuta. Si solo debe afectar a un jugador, es necesario comprobarlo primero, por ejemplo con `player == LocalPlayer.PlayerObject` en un evento de activación o con `WasmUtils.GetOwnerContext()` en un prop.

`Player`, `Prop`, `Avatar` y los demás objetos son referencias a entidades del juego. Dos referencias al mismo jugador son iguales al compararlas con `==`. Una referencia a algo que ya no existe (un jugador que salió o un prop eliminado) se compara como igual a `null`. Los errores llegan al script como excepciones con el mensaje del juego, según se explica en [Llamadas que fallan en el contexto actual](index.md#when-a-call-does-not-work-where-you-are).

Al principio de cada script se incluyen tanto `using CVR;` como `using WasmScripting;`. `Networking` y `SendType` están en `WasmScripting` cuando Unity compila el script y en `CVR` cuando lo compila el CCK, por lo que el nombre completo de cualquiera de los dos tipos falla en uno de los entornos.

## Player [#player]

`CVR.Player` representa a un jugador de la instancia, sea el local o un jugador remoto.

| Miembro | Resultado o efecto | Disponible en | Notas |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Todos los jugadores de la instancia | Todos | Primero los jugadores remotos y al final el jugador local |
| `static Player[] GetRemotePlayers()` | Todos excepto el jugador local | Todos | |
| `string GetUserId()` | ID de usuario del jugador | Mundo, prop | `00000000-0000-0000-0000-000000000000` salvo que el jugador haya concedido `AccessUserIdentity` al mundo actual, como se explica más abajo |
| `string GetUsername()` | Nombre visible del jugador | Mundo, prop | No requiere un permiso |
| `short GetNetworkId()` | ID del destinatario de los mensajes de red | Todos | Para identificar a un jugador ante otros clientes se envía este ID en lugar del objeto `Player` |
| `GameObject GetGameObject()` | Objeto raíz del jugador | Todos | De solo lectura, ya que no pertenece al contenido donde se ejecuta el script |
| `AvatarPoint GetViewPoint()` | Punto de vista del avatar | Todos | Véase [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Punto del que procede la voz del jugador | Todos | La cabeza, una mano o las caderas, según el padre configurado para la voz en el avatar |
| `float GetInitialHeight()` | Altura de los ojos del avatar tal como se subió, en metros | Todos | 1.8 para un jugador remoto cuyo avatar no está cargado |
| `float GetCurrentHeight()` | Altura actual de los ojos sobre los pies del jugador, en metros | Todos | Varía al agacharse, tumbarse boca abajo o cambiar la escala del avatar |
| `Vector3 GetGravity()` | Gravedad que actúa sobre el jugador | Todos | Incluye las zonas de gravedad |
| `Avatar GetWornAvatar()` | Avatar del jugador | Todos | `null` mientras el avatar de ese jugador no esté cargado en el cliente local, ya sea porque sigue descargándose o procesándose, espera a quien lo lleva, los filtros o la moderación personal lo bloquean u obligan a mostrar su Lookalike, no se pudo cargar o se descargó tras permanecer oculto durante 60 segundos (el valor predeterminado) por la distancia o el límite de avatares visibles. Mientras tanto se muestra su Lookalike, la figura de sustitución o, si el avatar es genérico, el modelo genérico de sustitución. Para el jugador local devuelve `null` mientras se carga el avatar, si falla la carga o el avatar está bloqueado, y durante la vista previa del Lookalike. Antes de la versión 2026.6.0, si el avatar estaba bloqueado o no se podía cargar, devolvía el avatar de sustitución del juego |
| `Prop[] GetSpawnedProps()` | Props que generó el jugador local | Todos | Devuelve los props del jugador local independientemente del jugador sobre el que se haga la llamada. Una entrada es `null` mientras se carga ese prop |
| `void SetOriginPosition(Vector3 targetPos)` | Nada | Mundo, prop | Sin implementar en la versión actual del juego. La llamada lanza una excepción y el script recibe una `WasmRemoteException` con el mensaje "The method or operation is not implemented." Se puede usar `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Nada | Mundo, prop | Sin implementar en la versión actual del juego. La llamada lanza una excepción y el script recibe una `WasmRemoteException` con el mensaje "The method or operation is not implemented." Se puede usar `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` respeta la elección que hizo el jugador para el mundo en el que se encuentra, también en scripts de prop. Justo después de que el jugador acepte el cuadro de diálogo, dentro de `OnWorldPermissionsChanged`, todavía devuelve el ID vacío porque el juego aplica la nueva elección después de llamar a los scripts. El ID se puede leer más tarde, por ejemplo en el siguiente `Update`. Véase [Permisos del mundo](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` es una clase estática que representa al jugador del equipo local. El movimiento y la física se controlan con `LocalPlayer.CharacterController`, que se documenta en [LocalPlayer.CharacterController](character-controller.md).

| Miembro | Resultado o efecto | Disponible en | Notas |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Jugador local como objeto de tipo `Player` | Todos | Se compara con `==` para identificar al jugador local en eventos y listas |
| `static float GetPlaySpaceScale()` | Altura del avatar local dividida entre la altura real del jugador en VR o entre 1.6 m en modo escritorio | Todos | |
| `static Vector3 GetPlaySpaceOffset()` | En VR, desplazamiento del visor respecto al centro del espacio de juego, en el plano del suelo | Todos | `Vector3.zero` en modo escritorio |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Oculta la cabeza del avatar local en la imagen que renderiza `camera` | Mundo, prop | La cámara debe pertenecer al propio contenido. Al pasar `false` se vuelve a mostrar la cabeza |
| `static void Respawn()` | Envía al jugador local a uno de los puntos de aparición del mundo | Mundo, prop | Respeta la regla y el radio de aparición del mundo, levanta al jugador si está sentado, mantiene abiertos los menús y emite `OnPlayerRespawned` |

`Respawn()` y todos los métodos de escritura de `CharacterController` actúan sobre el jugador cuyo cliente ejecuta la línea. En un prop, esto incluye a todos los jugadores cuyos clientes ejecutan su script (de forma predeterminada, quien lo generó y sus amigos). Así, un prop que llama a `LocalPlayer.Respawn()` en `Start` hace reaparecer a todos ellos. Los scripts antiguos que llamen a `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` o `IgnoreCollision` deben usar las versiones de `LocalPlayer.CharacterController`.

## Avatar [#avatar]

`CVR.Avatar` representa un avatar cargado en la instancia. Unity también tiene una clase `Avatar`, por lo que, en un script que incluya tanto `using CVR;` como `using UnityEngine;`, hay que escribir `CVR.Avatar` para evitar el error de compilación CS0104.

| Miembro | Resultado o efecto | Disponible en | Notas |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Todos los avatares cargados, incluido el local | Todos | |
| `static Avatar GetCurrentAvatar()` | En un script de avatar, el avatar en el que se ejecuta | Todos | `null` en scripts de mundo y de prop |
| `Player GetWearer()` | Jugador que lleva el avatar | Todos | `null` si nadie lo lleva |
| `string GetName()` | Nombre del avatar tal como se publicó | Todos | |
| `string GetContentId()` | ID de contenido del avatar | Todos | |
| `GameObject GetRootObject()` | Objeto raíz del avatar | Todos | De solo lectura |
| `Transform GetRootTransform()` | Transformación raíz del avatar | Todos | De solo lectura |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Hace que todos los colisionadores del avatar ignoren esas capas | Mundo, prop | En cualquier avatar, solo en el cliente local. Sustituye las capas excluidas de cada colisionador, incluidos los inactivos |
| `LayerMask GetCollisionExcludeLayers()` | Última máscara establecida mediante esta API | Todos | `0` hasta que se establece un valor. No consulta los colisionadores |
| `void ResetCollisionExcludeLayers()` | Elimina las exclusiones de capas de todos los colisionadores del avatar | Mundo, prop | Deja las exclusiones vacías en lugar de restaurar las que tenía el avatar al subirse |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` representa un punto con seguimiento en el avatar de un jugador. Se obtiene mediante `Player.GetViewPoint()` o `Player.GetVoicePoint()`. Ninguno de sus miembros realiza una comprobación de acceso, así que todos funcionan en scripts de mundo, de prop y de avatar.

| Miembro | Resultado |
| --- | --- |
| `Transform GetPointTransform()` | Transformación del punto en el avatar, o `null` mientras no haya ningún avatar cargado (véase más abajo) |
| `Vector3 GetPointPosition()` | Posición en el espacio del mundo |
| `Vector3 GetLocalPointPosition()` | Posición respecto al objeto del que depende el punto (el hueso de la cabeza para el punto de vista, el hueso padre de la voz para el punto de voz y la raíz del avatar si no es humanoide) |
| `Vector3 GetRelativePointPosition()` | Posición en el espacio del mundo menos la posición de la raíz del avatar (o la del objeto del jugador si no hay avatar cargado), sin aplicar la rotación |
| `Quaternion GetPointRotation()` | Rotación en el espacio del mundo |
| `Quaternion GetLocalPointRotation()` | Rotación respecto al objeto del que depende el punto |
| `Quaternion GetRelativePointRotation()` | Rotación respecto a la raíz del avatar (o al objeto del jugador si no hay avatar cargado) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Ejes del punto en el espacio del mundo |

Al cargar un avatar, el juego sitúa el punto de vista en el hueso de la cabeza, en la posición de vista configurada en el avatar, y lo orienta de modo que su eje hacia delante coincida con el del avatar en reposo. El punto de voz se coloca en el hueso configurado como padre de la voz, en la posición de voz. Ambos se mueven con su hueso, de modo que el punto de vista acompaña la inclinación vertical del hueso de la cabeza hasta donde este se incline. El punto de vista es independiente de la cámara. Para apuntar exactamente donde indica la mira en modo escritorio se usa `Camera.main` (véase [Cámaras de CVR](cvr-camera.md#the-players-view-cameramain)).

En un avatar no humanoide no hay hueso de la cabeza, así que el juego hace que ambos puntos dependan del objeto raíz del avatar, en las posiciones de vista y de voz correspondientes. `GetPointTransform()` sigue devolviendo una transformación, pero el punto solo gira con la raíz del avatar, por lo que su vector hacia delante nunca presenta inclinación vertical.

Mientras el cliente local muestra a un jugador remoto mediante su [Lookalike](/avatars/lookalikes) o la figura de sustitución (porque el avatar se está cargando, está oculto por la distancia, está bloqueado o no se pudo cargar), todos los métodos de lectura excepto `GetPointTransform()` consultan el punto de vista o de voz del modelo de sustitución, que sigue su cabeza. Los valores locales son entonces relativos a la cabeza de dicho modelo. `GetPointTransform()` sigue devolviendo el punto del propio avatar mientras este permanezca cargado aunque esté oculto, y devuelve `null` cuando ya no hay un avatar cargado.

Cuando el avatar del jugador se sincroniza en red como genérico, los demás jugadores ven el modelo genérico de sustitución del juego en lugar de un Lookalike humanoide o de la figura de sustitución, aunque si falla la carga del avatar se sigue mostrando la figura de sustitución roja. Ese modelo genérico carece de punto de vista y de voz, así que los métodos de lectura consultan el punto del avatar oculto mientras siga cargado. En caso contrario, consultan un punto situado 1.6 m por encima del objeto del jugador y con la misma rotación que dicho objeto. Se utiliza ese mismo punto a 1.6 m para un jugador remoto que no tiene avatar cargado, Lookalike ni figura de sustitución.

En el jugador local, tanto la figura de sustitución que lleva mientras se carga el avatar, tras un fallo de carga o si está bloqueado, como el Lookalike durante su vista previa, se configuran como un avatar. Por ello, los puntos y `GetPointTransform()` los siguen. Las transformaciones de estos puntos son ajenas al contenido del script y solo se pueden leer.

## Prop [#prop]

`CVR.Prop` representa un prop generado en la instancia.

| Miembro | Resultado o efecto | Disponible en | Notas |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Todos los props de la instancia | Todos | Una entrada es `null` cuando ese prop no tiene un objeto cargado en el cliente local, por ejemplo durante la descarga o después de que el jugador lo haya ocultado |
| `static Prop GetCurrentProp()` | En un script de prop, el prop en el que se ejecuta | Todos | `null` en scripts de mundo y de avatar |
| `Player GetSpawner()` | Jugador que lo generó | Todos | `null` si ese jugador no está en la instancia |
| `string GetName()` | Nombre del prop tal como se publicó | Todos | |
| `string GetContentId()` | ID de contenido del prop | Todos | |
| `GameObject GetRootObject()` | Objeto raíz del prop | Todos | De solo lectura salvo que pertenezca al propio prop del script |
| `Transform GetRootTransform()` | Transformación raíz del prop | Todos | De solo lectura salvo que pertenezca al propio prop del script |
| `void Destroy()` | Elimina el prop | Mundo, prop | En un prop solo puede llamarlo la copia del jugador que lo generó. La llamada desde cualquier otra copia lanza una excepción. Véase más abajo |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Hace que todos los colisionadores del prop ignoren esas capas | Mundo, prop | En cualquier prop, solo en el cliente local. Sustituye las capas excluidas de cada colisionador |
| `LayerMask GetCollisionExcludeLayers()` | Última máscara establecida mediante esta API | Todos | `0` hasta que se establece un valor |
| `void ResetCollisionExcludeLayers()` | Elimina las exclusiones de capas de todos los colisionadores del prop | Mundo, prop | Deja las exclusiones vacías |

El efecto de `Destroy()` depende de quién generó el prop. Si lo generó el jugador local, se elimina para todos. Los demás props solo se ocultan en el cliente local, como al seleccionar Hide en el menú. Los props que forman parte del mundo o que generó el juego quedan intactos. Dado que un script de mundo se ejecuta en todos los clientes, llamar a `Destroy()` en todos ellos elimina el prop, ya que el cliente de quien lo generó lo elimina para todos.

Este script de prop elimina el propio prop después de un minuto. Solo actúa la copia del jugador que lo generó, ya que es la única que puede llamar a `Destroy()`:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

`CVR.Portal` representa un portal de la instancia. El script recibe los portales en `OnPortalCreated(Portal portal)` y `OnPortalDestroyed(Portal portal)`, según se explica en [Eventos](../events.md).

| Miembro | Resultado o efecto | Disponible en | Notas |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Jugador que colocó el portal | Todos | `null` cuando el portal ya no existe o el jugador no está en la instancia |
| `GameObject RootObject { get; }` | Objeto raíz del portal | Todos | `null` cuando el portal ya no existe |
| `Transform RootTransform { get; }` | Transformación raíz del portal | Todos | `null` cuando el portal ya no existe |
| `Vector3 GetPosition()` | Posición del portal | Todos | `Vector3.zero` cuando el portal ya no existe |
| `Quaternion GetRotation()` | Rotación del portal | Todos | `Quaternion.identity` cuando el portal ya no existe |
| `void SetPosition(Vector3 position)` | Mueve el portal | Mundo, prop | En cualquier portal, solo en el cliente local. La llamada se ignora si el portal ya no existe |
| `void SetRotation(Quaternion rotation)` | Gira el portal | Mundo, prop | Igual que `SetPosition` |
| `bool IsAnchored()` | Si el portal está anclado a un objeto padre | Todos | Normalmente solo es verdadero para los portales colocados en el mundo con el CCK |

A diferencia de los demás tipos, un `Portal` nunca se compara como igual a `null` después de que el portal se cierre. En su lugar se comprueba `portal.RootObject == null`.

## Networking [#networking]

`Networking` envía bytes entre las copias del mismo script en distintos clientes. En [Red](../networking.md) se explican la entrega de mensajes, los límites y los patrones de autoridad.

| Miembro | Resultado o efecto | Disponible en | Notas |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Pone en cola un mensaje dirigido al mismo contenido en otros clientes | Todos | Con un valor de `playerIds` igual a `null` o un arreglo vacío se envía a todos los demás jugadores. Si se pasa una lista, se omiten el ID del jugador local y los ID de jugadores ausentes. Si no queda ninguno, no se envía nada |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Lo mismo, con el envío de `writer.Span` | Todos | Véase [BufferReader y BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Manejador de eventos, `void (Player sender, Span<byte> message)` | Todos | Es un campo de tipo delegado. Los manejadores se añaden con `+=`, ya que `=` sustituye los registrados por otros comportamientos del mismo contenido. El span solo es válido durante la llamada, así que se deben copiar los datos que se necesiten conservar |
| `static bool WillMessageBeDropped(int messageSize)` | Si en ese momento se descartaría un mensaje de ese tamaño | Todos | |
| `static float NetworkCloggedPercentage()` | Proporción del límite de ráfaga de envío que está en uso | Todos | Una fracción de 0 a 1 en lugar de un porcentaje |
| `static int Ping { get; }` | Tiempo de ida y vuelta al servidor del juego, en milisegundos | Todos | |
| `static Player GetInstanceOwner()` | Un objeto que no representa a un jugador real | Todos | Implementación provisional de esta versión, que nunca se compara como igual a ningún jugador. Se puede usar el patrón del ID de red más bajo de [Red](../networking.md) |
| `static long GetServerStartTime()` | `0` | Todos | Implementación provisional de esta versión |
| `static long GetServerUptime()` | Marca de tiempo Unix actual en milisegundos | Todos | Porque la hora de inicio es `0` |

Si un mensaje supera los 8113 bytes o hace que la cola de envío supere los 262144 bytes, se descarta sin generar ningún error. También se descarta todo lo que se envíe mientras el cliente no esté conectado. `SendType` tiene los valores `Unreliable`, `UnreliableSequenced` y `Reliable`. En la versión actual del juego, `UnreliableSequenced` realiza el envío igual que `Unreliable`. Con `loopback: true` también se ejecuta de inmediato el `OnReceiveMessage` local, con el jugador local como remitente y sin pasar por la red.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` permite consultar información sobre el propio script y sobre los objetos. Ninguno de sus miembros realiza comprobaciones de acceso.

| Miembro | Resultado | Notas |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` o `Avatar`, según el tipo de contenido para el que se compiló | Se determina durante la compilación, por lo que no tiene costo durante la ejecución |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` para el contenido propio, `ExternalContent` para los demás objetos y `None` para los recursos de tipo prefab | Se comprueba antes de modificar un objeto que el script no haya creado. Un objeto destruido conserva el valor que tenía, así que primero se comprueba `== null` |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` en el cliente de quien lo generó y `Other` en los demás. Mundo: `Any`. Avatar: `None` en esta versión | Un mundo recibe `Any` en lugar de `Self`, pese a lo que indica el comentario del CCK. En código compartido entre mundos y props se comprueba `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` |

Los valores son `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4. Para el alcance son `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3. Para el propietario son `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` añade `bool IsDestroyed(this object obj)`, que devuelve verdadero cuando el objeto ya no existe. Equivale a la comprobación `obj == null`. Aunque parece posible añadir una clase propia de tipo `WasmBehaviour` mediante `GameObject.AddComponent<T>()`, la llamada lanza una excepción en la versión actual del juego (véase [API no expuesta](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` sí funciona en el juego y detiene todos los scripts del mundo o de esa copia del prop o avatar en el cliente local hasta que se vuelve a cargar el contenido. Solo existe en la API de la build, por lo que la llamada debe ir dentro de `#if CVR_SCRIPTING_ENVIRONMENT` para que Unity pueda compilar (véase [Límites](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` está pensado para describir el mundo actual. Sus tres miembros están enlazados solo para scripts de mundo y ninguno está implementado en la versión actual del juego. La llamada lanza una excepción y el script recibe una `WasmRemoteException` con el mensaje "The method or operation is not implemented." Un bloque `catch (NotImplementedException)` nunca captura esta excepción. Se debe capturar `Exception`.

| Miembro | Resultado previsto |
| --- | --- |
| `static World GetCurrentWorld()` | Mundo actual |
| `string Name { get; }` | Nombre del mundo |
| `string ContentId { get; }` | ID de contenido del mundo |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` oculta props u otros jugadores para el jugador local. Ambos miembros funcionan únicamente en scripts de mundo. En props y avatares no hacen nada. En [Ajustes del mundo](world-settings.md) se describe lo que ve el jugador.

| Miembro | Efecto |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` elimina los props del jugador local, oculta los de los demás y bloquea la generación de props en el cliente local |
| `static void SetPlayerVisibility(bool visibility)` | `false` oculta a todos los demás jugadores en el cliente local |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` solicita al jugador acceso a los ID de usuario y al almacenamiento de archivos. Solo se pueden solicitar permisos desde scripts de mundo. En [Permisos del mundo](../world-permissions.md) se muestra el cuadro de diálogo y se explica dónde se guardan las elecciones del jugador.

| Miembro | Tipo y valor predeterminado | Significado |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` devuelve los ID reales |
| `FileStorageApiAllowed` | `bool`, `false` | Las llamadas a `FileStorage` funcionan |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` puede leer los archivos que el jugador haya colocado en la carpeta de almacenamiento del mundo. En la versión actual del juego también se requiere para crear archivos, como se explica en [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Cuota de almacenamiento en bytes (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Reservado, la versión actual del juego carece de API HTTP |
| `HttpAllowedDomains` | `string[]`, `null` | Reservado. Cada entrada debe comenzar por `https://` o `Request` lanza una excepción |
| `static WorldPermissions CurrentPermissions { get; }` | | Permisos que concedió el jugador, actualizados antes de que se ejecute `OnWorldPermissionsChanged` |
| `static void Request(WorldPermissions permissions)` | | Muestra el cuadro de diálogo como máximo una vez por carga del mundo y solo si la solicitud difiere de la elección anterior del jugador |

La respuesta del jugador llega a `void OnWorldPermissionsChanged(WorldPermissions permissions)`, que se ejecuta en todos los comportamientos del mundo, estén habilitados o no. Si no hace falta el argumento, también funciona `void OnWorldPermissionsChanged()`.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` lee y escribe archivos del mundo actual en el equipo del jugador. Solo funciona en scripts de mundo. Hasta que el jugador conceda el permiso de almacenamiento de archivos, todas las llamadas excepto `GetTotalCapacity()` lanzan una excepción con el mensaje `File Storage API is currently not permitted.` En [Almacenamiento de archivos](../file-storage.md) se explican los nombres, las cuotas y los errores.

| Miembro | Resultado o efecto |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Archivo completo. Lanza una excepción si el archivo no existe, así que primero se comprueba `FileExists` |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` bytes a partir de `offset`, o un archivo vacío si ese intervalo sobrepasa el final |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Sustituye el archivo por `bytes` o lo crea (véase más abajo) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Está pensado para escribir `bytes` en la posición `offset` de un archivo existente. En la versión actual del juego, si `offset` es 0, sobrescribe el principio del archivo y conserva el resto. Con cualquier valor de `offset` mayor que 0 añade `bytes` al final de todo el archivo. Lanza una excepción si todavía no hay un archivo con ese nombre. Para modificar bytes en una posición intermedia se lee el archivo, se cambian los bytes y se vuelve a escribir entero con `WriteFile(string, Span<byte>)` (véase [Almacenamiento de archivos](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Elimina el archivo |
| `static void RenameFile(string oldFileName, string newFileName)` | Cambia el nombre del archivo. No hace nada si falta el archivo original y lanza una excepción si el nombre nuevo ya existe |
| `static bool FileExists(string fileName)` | Si el archivo existe |
| `static string[] GetFiles()` | Nombres de los archivos del mundo |
| `static int GetFileSize(string fileName)` | Tamaño del archivo en disco. En los archivos que escribió el mundo incluye una pequeña cabecera, por lo que supera el tamaño de los datos |
| `static long GetTotalSize()` | Bytes que ocupan los archivos del mundo en disco |
| `static long GetTotalCapacity()` | Cuota concedida por el jugador, en bytes |

En la versión actual del juego, un nombre que aún no corresponde a ningún archivo solo se encuentra si el jugador también ha concedido `FileStorageReadRawFiles`. Sin ese permiso, `WriteFile` y `RenameFile` con un nombre nuevo, así como `ReadFile`, `GetFileSize` o `DeleteFile` con un nombre inexistente, lanzan `ArgumentNullException`. Por tanto, se solicita `FileStorageReadRawFiles` junto con `FileStorageApiAllowed` y se comprueba `FileExists` antes de leer. En [Almacenamiento de archivos](../file-storage.md) se detallan todas las diferencias.

`CVRFile` tiene `int Length` y `Bytes`. `Bytes` es un `Span<byte>` en la build y un `byte[]` en Unity, por lo que se usa como span (`new BufferReader(file.Bytes)`, `file.Bytes.Length`), ya que así compila en ambos entornos.

## CVRInput y otros tipos [#cvrinput-and-the-rest]

`CVR.CVRInput` lee las entradas de movimiento, dirección de la mirada y botones del jugador local, y permite que un script de mundo las sustituya. Se documenta en [Entrada de CVR](cvr-input.md). `CVR.CVRClone` y `CVR.CVRCamera` aparecen en algunas ediciones de la API, pero no se pueden usar en esta versión, como se explica en [API no expuesta](not-exposed.md#in-the-module-but-not-callable) y [Cámaras de CVR](cvr-camera.md).

## Temas relacionados [#related]

En [Referencia de la API](index.md) se explica la regla de contenido propio y qué ocurre cuando falla una llamada. La [Referencia de tipos](/wasm/api/types/) contiene una página por tipo con etiquetas de disponibilidad. En [Permisos](../permissions.md) se detallan las comprobaciones de acceso.
