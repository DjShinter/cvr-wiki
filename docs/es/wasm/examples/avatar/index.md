---
title: Ejemplos de avatar
description: "Posibilidades y límites de los scripts de WASM en avatares en la versión actual del juego, con alternativas para las funciones que aún no están disponibles."
tags: [wasm, examples, avatar]
sourceHash: "59af78422ee4"
---

Un script de avatar se ejecuta en todos los clientes que cargan el avatar y permiten sus scripts, incluido el de quien lo lleva. De forma predeterminada, el filtro de contenido Scripts solo permite ejecutarlo cuando quien lleva el avatar es el propio jugador del cliente o uno de sus amigos, salvo que se fuerce la visualización del avatar (véase [Quién ejecuta el código](/wasm/runtime-lifecycle#who-runs-your-code)). En la versión actual del juego, las posibilidades de los scripts de avatar son escasas, ya que casi todas las llamadas que acceden a un objeto de Unity fallan, incluso en los propios objetos hijos del avatar. Conviene consultar el siguiente apartado antes de desarrollar un script de avatar, pues normalmente es preferible colocarlo en un prop acoplado al avatar.

## Funciones disponibles actualmente en avatares [#what-runs-on-an-avatar-today]

En la versión actual del juego (public-scripting 27800895), el juego considera que los scripts de avatar carecen de propietario y que todos los objetos, incluidos sus propios objetos hijos, pertenecen a otro contenido. En consecuencia, toda llamada que lee o modifica un objeto de Unity lanza una excepción. Esto afecta a `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` y casi todos los demás miembros de Unity, además de llamadas de CVR como `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` y los métodos de escritura de `LocalPlayer.CharacterController`. El mensaje de la excepción indica el miembro y el motivo, por ejemplo `requires Any owner context, this script runs as None.` al leer o `requires Self scope, the target object is ExternalContent.` al escribir. El mismo texto aparece en el registro del juego.

Estas llamadas siguen funcionando:

| Funciones disponibles en avatares | Notas |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Escriben en el registro del juego. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` y los demás métodos de lectura de `Player`, `Avatar`, `AvatarPoint`, `Prop` y `Portal` | Incluye `Player.GetAllPlayers`, `GetRemotePlayers` y `GetNetworkId`. Quedan fuera `GetUsername` y `GetUserId`. |
| `LocalPlayer.PlayerObject` y los métodos de lectura de `LocalPlayer.CharacterController` | Los métodos de escritura lanzan una excepción. |
| Lectura de `CVRInput` | Siempre corresponde a las entradas del jugador del cliente en que se ejecuta el script. |
| `Networking.SendMessage` y `Networking.OnReceiveMessage` | Se ejecutan, con la limitación que se explica más adelante. |
| `WasmUtils.GetObjectContext()` | Devuelve `Avatar`. El valor queda fijado cuando el CCK compila el script. |
| `WasmUtils.GetOwnerContext()` | Devuelve `None` en todos los clientes, por lo que no permite distinguir a quien lleva el avatar de quien lo ve. |

Para identificar a quien lleva el avatar, se compara `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject`. Ambas llamadas funcionan en avatares.

La comunicación en red es limitada. La copia del avatar de quien lo lleva y las copias presentes en los clientes de los demás jugadores no se reconocen entre sí como copias del mismo objeto. Por eso los mensajes que envía la copia de quien lleva el avatar nunca llegan a las demás y los mensajes destinados a esa copia tampoco llegan a su destino. Las copias presentes en los clientes de dos jugadores que ven el avatar sí pueden comunicarse entre ellas. En [Red](/wasm/networking/#batching-and-flushing) se explica cómo se identifican las copias correspondientes.

Cada página de la [Referencia de tipos](/wasm/api/types/) indica qué miembros funcionan en avatares. Los scripts de avatar se deben probar en el propio juego, además de las pruebas que se hagan en el editor.

## Funcionamiento previsto de los scripts de avatar [#what-avatar-scripts-are-meant-to-do]

El módulo del CCK contempla scripts de avatar que distinguen a quien lleva el avatar (`Self`) de quienes lo ven (`Other`) y modifican objetos de su propio avatar. La versión actual del juego aún no proporciona ese contexto a los scripts de avatar, por lo que conviene implementar las funciones visibles o sincronizadas en red mediante un prop y limitar los scripts de avatar a las llamadas de la tabla anterior.

## Operaciones no disponibles en scripts de avatar [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` y `World` son exclusivos de mundos. En un avatar, las llamadas compilan, pero no tienen efecto y devuelven valores predeterminados. `OnWorldPermissionsChanged` nunca se ejecuta en las copias del avatar de otros jugadores. En la versión actual del juego, la copia de quien lo lleva sí recibe las decisiones relativas a los permisos del mundo, aunque sigue sin poder solicitar permisos ni usar `FileStorage` (véase [Permisos del mundo](/wasm/world-permissions/#props-and-avatars)). Lo mismo ocurre con la creación de objetos (`Instantiate`, `AddComponent`, `new GameObject()` y similares) y con los tipos de Unity exclusivos de mundos, como `Graphics`, `ComputeShader` e `Input`. Cualquier otra operación que acceda a un objeto de Unity lanza una excepción, como se describe antes, por lo que los scripts de avatar deben limitarse a las llamadas de la tabla.

No existe una API de almacenamiento para avatares, así que el estado solo se conserva mientras el avatar está cargado. Ningún script recibe llamadas a `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` ni `OnGUI` (en [Eventos](/wasm/events/) se enumeran los eventos que se pueden manejar).

## Alternativas ante estas limitaciones [#working-with-these-limits]

Para mostrar y ocultar objetos basta con Advanced Settings del avatar, sin necesidad de un script. El juego sincroniza el estado para todos los que ven el avatar.

Las funciones visibles o sincronizadas en red se gestionan mejor desde un prop que se lleva acoplado al avatar mediante un `CVR Attachment`. En un prop, `SetActive` funciona en sus propios objetos hijos en todos los clientes que ejecutan el script, `WasmUtils.GetOwnerContext()` permite identificar a quien lo generó y los mensajes llegan a todas las copias del script. Así funciona el ejemplo [Visibilidad de los accesorios del avatar](/wasm/examples/avatar/accessory-toggle/).

Si se conserva un script en el avatar, hay que tener en cuenta que se ejecuta en todos los clientes que lo permiten. Las operaciones que deben ocurrir una sola vez se condicionan a la comprobación anterior de quién lleva el avatar. También se actúa sobre `CVRInput` únicamente en el cliente de quien lo lleva, ya que en otro cliente refleja las entradas del jugador que lo ve.

## Pruebas [#test-it]

Para probar el avatar, se sube (o se usa Build & Test en el CCK, que solo lo carga en el propio cliente), se equipa y se abre el registro del juego como se explica en [Registros del juego](/logs/). Cada llamada que falla deja allí una línea con la excepción. Para comprobar lo que reciben los demás jugadores, se entra en una instancia con un segundo cliente, ya que el script se ejecuta por separado en cada uno. El cliente de un amigo muestra una copia remota del script. El de un jugador que no es amigo muestra lo que recibe la mayoría de los jugadores que ven el avatar, es decir, ninguna copia del script con el filtro Scripts predeterminado.

## Ejemplo de esta sección [#example-in-this-section]

[Visibilidad de los accesorios del avatar](/wasm/examples/avatar/accessory-toggle/) muestra cómo alternar accesorios en la versión actual del juego, mediante una opción Toggle en Advanced Settings que no requiere script o un prop acoplado al avatar cuyo script sincroniza la selección entre los clientes que lo ejecutan.

## Páginas relacionadas [#related]

[Permisos](/wasm/permissions/) describe el modelo de acceso, [Red](/wasm/networking/) explica la comunicación entre clientes y [CVR Input](/wasm/api/cvr-input/) detalla las reglas de lectura y escritura de entradas.
