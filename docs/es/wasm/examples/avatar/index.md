---
title: Ejemplos de avatar
description: "Posibilidades y límites de los scripts de WASM en avatares en la versión actual del juego, con alternativas para las funciones que aún no están disponibles."
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

El script de un avatar se ejecuta en todos los clientes que lo cargan, incluido el de quien lo lleva. Sus módulos usan los mismos enlaces de la API que los de los props, por lo que `FileStorage`, `WorldPermissions`, `WorldSettings` y `World` tienen implementaciones vacías. La limitación principal en la versión actual del juego es que la raíz del avatar carece de contexto de script, así que cualquier llamada que compruebe el acceso lanza una excepción. Antes de preparar un script para un avatar, conviene revisar el apartado siguiente.

## Estado actual en 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

En la versión actual del juego (public-scripting del 8 de diciembre de 2026, ID de compilación 27217775, correspondiente a la versión estable 2026.4.0 con soporte para scripts), `CVRScriptContext` solo asigna contextos a las raíces de tipo `CVRSpawnable` (prop) y `CVRWorld` (mundo). Para la raíz de un avatar (`CVRAvatar`), tanto el contexto de objeto como el de propietario valen `None`. Por eso, todo enlace de la API que compruebe el acceso lanza `WasmAccessDeniedException`, ya que `None` no satisface ningún requisito de propietario, ni siquiera `Any`.

La comprobación afecta a todos los miembros de Unity salvo `Debug.Log*`, `Object.ToString` y `Object.GetHashCode`, de modo que llamadas como `transform.position`, `Time.time` y `GetComponent` lanzan una excepción. Lo mismo ocurre con los miembros de CVR que comprueban el acceso, como `Player.GetUsername`, `LocalPlayer.Respawn` y `Avatar.SetCollisionExcludeLayers`. Los objetos de la jerarquía del avatar no se reconocen como parte del alcance `Self`, así que se rechazan operaciones como `GameObject.SetActive` incluso en los propios objetos hijos del avatar, y `WasmUtils.GetOwnerContext()` devuelve `None` en lugar de `Self` u `Other`.

Siguen funcionando las llamadas que omiten la comprobación de acceso. Es el caso de `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, los demás métodos de lectura de `Player`, `Avatar`, `AvatarPoint`, `Prop` y `Portal`, `LocalPlayer.PlayerObject`, los métodos de lectura de `LocalPlayer.CharacterController` y la lectura de `CVRInput`. Para saber si el jugador local lleva el avatar, se compara el resultado de `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject`, ya que ninguna de las dos llamadas comprueba el acceso.

Las llamadas a `Networking` se ejecutan, pero la comunicación está limitada porque el ID de red se obtiene del nombre del objeto raíz. El objeto de jugador de quien lleva el avatar se llama `_PLAYERLOCAL` en el cliente de ese jugador, mientras que en los demás clientes su nombre es el ID de usuario del jugador. La copia de quien lleva el avatar tiene, por tanto, un ID de red distinto al de todas las demás. Los mensajes enviados desde esa copia nunca llegan a las otras, y los que se le envían tampoco llegan a su destino. En [Red](/wasm/networking/#batching-and-flushing) se explica cómo interviene ese ID en el envío.

La [Referencia de tipos](/wasm/api/types/) indica en cada página qué miembros funcionan en avatares. Antes de depender de un script de avatar, conviene comprobar su funcionamiento en el cliente de la versión actual. El resto de esta página y los ejemplos describen el patrón previsto para cuando los avatares reciban un contexto de script.

## Funcionamiento previsto de los scripts de avatar [#what-avatar-scripts-are-meant-to-do]

El diseño prevé el funcionamiento que se describe a continuación. Por ahora, las llamadas que acceden a la jerarquía del avatar lanzan una excepción y `WasmUtils.GetOwnerContext()` devuelve `None` en todos los clientes.

Un script de avatar lee y modifica elementos de su propia jerarquía, como `transform`, los `GameObject` hijos y sus componentes. Responde a los eventos del ciclo de vida de Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) y a los eventos de activación y colisión de sus propios colisionadores. También puede recibir eventos del juego como `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (que se emite al cambiar el propietario de la instancia, aunque en la versión actual del juego `Networking.GetInstanceOwner()` no devuelve ningún jugador real) y `OnInputReady`.

Para saber si el jugador local lleva el avatar, está previsto que `WasmUtils.GetOwnerContext()` devuelva `Self` en el cliente de quien lo lleva y `Other` en los clientes remotos que lo cargan. El script envía y recibe mensajes de red con `WasmScripting.Networking`, aunque en la versión actual del juego esa API no comunica la copia de quien lleva el avatar con las demás. Las entradas que el script lee con `CVR.CVRInput` siempre proceden del jugador local, y las escrituras mediante `CVRInput.Set*` solo surten efecto en las VM de mundo.

## Operaciones no disponibles en scripts de avatar [#what-avatar-scripts-cannot-do]

Los avatares carecen de enlaces para `FileStorage`, `WorldPermissions`, `WorldSettings` y `World`, por lo que las llamadas a esas API no tienen efecto ni generan avisos. Los tipos de Unity exclusivos de mundos (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) tampoco están disponibles. La única sobrecarga de `Graphics.DrawMeshInstanced` que incluye el enlazador de props y el miembro `RenderParams.lightProbeProxyVolume` comprueban el acceso. Por eso, en avatares lanzan una excepción, al igual que los nombres de Unity 2022 que ahora funcionan en props, como `Rigidbody.velocity` y `PhysicMaterial`.

La comprobación de alcance impide que el script modifique objetos fuera de la raíz de su avatar. Tampoco recibe nunca `OnWorldPermissionsChanged`, ya que ese evento solo se emite en las VM de mundo.

## Alternativas para scripts de avatar [#working-with-these-limits]

En la versión actual del juego, `WasmUtils.GetOwnerContext()` devuelve `None` en los avatares, de modo que una condición `== Self` nunca se cumple. Para saber si el jugador local lleva el avatar, basta con comparar `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject` una vez en `Start` y guardar el resultado para reutilizarlo.

Los cambios visibles y la sincronización en red se gestionan mejor desde un prop. Si se acopla al avatar con un `CVR Attachment`, el prop puede llamar a `SetActive` en sus propios objetos hijos y sincronizarse entre clientes. Para mostrar u ocultar elementos sin lógica adicional, basta con Advanced Settings del avatar, sin necesidad de un script.

El código que cambia el aspecto se ejecuta en todos los clientes, mientras que la lógica que solo debe ejecutarse una vez corresponde al cliente de quien lleva el avatar. La comprobación anterior permite reservar a ese cliente las operaciones costosas o que requieren autoridad. La misma comprobación se aplica a las entradas, ya que, en un cliente remoto, `CVRInput` refleja los controles del jugador que ve el avatar. Por eso solo se procesan las entradas en el cliente de quien lo lleva.

La interfaz se conecta mediante llamadas persistentes de UnityEvent a métodos `public` marcados con `[ExternallyVisible]`. El atributo `[WasmSerialized]` se aplica a los campos privados que guardan un estado configurado en el Inspector, como el de una opción de tipo Toggle o el índice de un accesorio.

## Errores comunes [#common-mistakes]

Las comprobaciones de alcance impiden que un script de avatar cambie el estado del mundo o modifique las transformaciones de otros contenidos, incluso si conserva referencias a ellas. Hasta el acceso de lectura depende de la máscara de alcance de cada enlace de la API.

Como no hay una API de almacenamiento para avatares, el estado solo se conserva mientras el avatar está cargado. Los scripts de avatar tampoco reciben `OnApplicationQuit`, `OnGUI` ni `OnApplicationFocus`. Los eventos que pueden manejar se enumeran en [Eventos](/wasm/events/).

## Ejemplo incluido [#included-in-this-book]

[Visibilidad de los accesorios del avatar](/wasm/examples/avatar/accessory-toggle/) muestra dos formas de controlar qué accesorios se ven en la versión actual del juego. Una opción Toggle en Advanced Settings funciona sin script, mientras que un prop acoplado al avatar puede usar un script para mantener el estado sincronizado entre todos los clientes.

## Páginas relacionadas [#related]

[Permisos](/wasm/permissions/) describe el modelo de acceso, [Red](/wasm/networking/) explica cómo se comunican los clientes y [CVR Input](/wasm/api/cvr-input/) detalla las reglas de lectura y escritura de entradas.
