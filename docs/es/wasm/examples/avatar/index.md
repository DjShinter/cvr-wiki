---
title: Ejemplos de avatar
description: "Qué puede hacer un script de WASM en un avatar en la versión actual del juego, qué limitaciones tiene y cómo trabajar con ellas."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Un script de avatar se ejecuta en todos los clientes que cargan el avatar, incluido el de quien lo lleva. Los módulos de avatar usan el mismo conjunto de enlaces de la API que los objetos generables, así que `FileStorage`, `WorldPermissions`, `WorldSettings` y `World` tienen implementaciones vacías. En la versión actual del juego, la raíz del avatar tampoco recibe un contexto de script, por lo que toda llamada que hace una comprobación de acceso lanza una excepción. Lee la siguiente sección antes de preparar un script para tu avatar.

## Estado actual en 4.0.3-Preview.2-WASM

En la versión actual del juego, `CVRScriptContext` solo asigna contextos a las raíces de tipo `CVRSpawnable` (objeto generable) y `CVRWorld` (mundo). La raíz de un avatar (`CVRAvatar`) recibe `None` para el contexto de objeto y el de propietario. Así, cada enlace de la API que hace una comprobación de acceso lanza `WasmAccessDeniedException`, porque `None` no satisface ningún requisito de propietario, ni siquiera `Any`.

Esto afecta a todos los miembros de Unity excepto `Debug.Log*`, `Object.ToString` y `Object.GetHashCode`. Por ejemplo, `transform.position`, `Time.time` y `GetComponent` lanzan una excepción. También ocurre con las llamadas de CVR que comprueban el acceso, como `Player.GetUsername`, `LocalPlayer.Respawn` y `Avatar.SetCollisionExcludeLayers`. Los objetos que forman parte del avatar quedan fuera del alcance `Self`. Por eso se rechazan escrituras como `GameObject.SetActive` en los propios hijos del avatar, y `WasmUtils.GetOwnerContext()` devuelve `None` en lugar de `Self` u `Other`.

Las llamadas que no hacen comprobaciones de acceso siguen funcionando. Entre ellas están `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, los demás métodos de lectura de `Player`, `Avatar`, `AvatarPoint`, `Prop` y `Portal`, `LocalPlayer.PlayerObject`, los métodos de lectura de `LocalPlayer.CharacterController` y la lectura de `CVRInput`. Puedes identificar a quien lleva el avatar comparando `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject`. Ambas llamadas se hacen sin comprobar el acceso.

Las llamadas a `Networking` se ejecutan, pero su alcance es limitado. El ID de red se obtiene del nombre del objeto raíz. El objeto de jugador de quien lleva el avatar se llama `_PLAYERLOCAL` en su cliente, mientras que los demás lo ven con el ID de usuario de ese jugador. Así, su copia del avatar acaba con un ID distinto al de todas las demás. Los mensajes que envía quien lleva el avatar nunca llegan a las otras copias, y tampoco llegan los que se envían a su copia. En [Red](/wasm/networking/#batching-and-flushing) se explica cómo se usa ese ID.

Cada página de la [Referencia de tipos](/wasm/api/types/) indica qué miembros funcionan en avatares. Prueba tus scripts de avatar en el cliente actual antes de depender de ellos. El resto de esta página y los ejemplos describen el funcionamiento previsto para cuando se asignen contextos a los avatares.

## Funcionamiento previsto de los scripts de avatar

Los scripts de avatar están diseñados para funcionar como se describe a continuación. En la versión actual del juego, las llamadas a la jerarquía que se mencionan aquí lanzan una excepción y `WasmUtils.GetOwnerContext()` devuelve `None` en todos los clientes.

Un script de avatar lee y modifica su propia jerarquía, incluidos `transform`, los objetos hijos de tipo `GameObject` y sus componentes. Responde a eventos del ciclo de vida de Unity (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) y a eventos de activación y colisión de sus propios colisionadores. También puede escuchar eventos del juego como `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (que se dispara cuando cambia el propietario de la instancia, aunque `Networking.GetInstanceOwner()` no devuelve un jugador real en la versión actual) y `OnInputReady`.

Para distinguir a quien lleva el avatar de los demás, la llamada prevista es `WasmUtils.GetOwnerContext()`, que debería devolver `Self` en el cliente de quien lo lleva y `Other` en los clientes que lo ven. El script envía y recibe mensajes de red con `WasmScripting.Networking`. En la versión actual del juego, esa API no conecta la copia de quien lleva el avatar con las demás. El script lee las entradas con `CVR.CVRInput`. Los valores siempre corresponden al usuario local y las escrituras mediante `CVRInput.Set*` solo surten efecto en las VM de mundo.

## Qué queda fuera del alcance de los scripts de avatar

Los avatares no tienen enlaces para `FileStorage`, `WorldPermissions`, `WorldSettings` ni `World`. Las llamadas a esas API no hacen nada ni generan avisos. Tampoco están disponibles los tipos de Unity exclusivos de mundos (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`).

Un script de avatar tampoco puede cambiar objetos fuera de la raíz del propio avatar, porque no supera la comprobación de alcance. El evento `OnWorldPermissionsChanged` se dispara únicamente en las VM de mundo.

## Cómo trabajar con estas limitaciones

En la versión actual del juego, `WasmUtils.GetOwnerContext()` devuelve `None` en un avatar, así que una condición `== Self` nunca se cumple. Para saber si el jugador local lleva el avatar, compara `Avatar.GetCurrentAvatar().GetWearer()` con `LocalPlayer.PlayerObject` una sola vez en `Start` y guarda el resultado para usarlo después.

Si el script cambia algo visible o sincroniza datos por la red, ponlo en un objeto generable. Si lo acoplas al avatar con `CVR Attachment`, podrá llamar a `SetActive` en sus propios hijos y sincronizarse entre clientes. Para mostrar u ocultar elementos sin más lógica, puedes usar Advanced Settings del avatar sin escribir un script.

El código que cambia el aspecto se ejecuta en todos los clientes. La lógica que deba ejecutarse una sola vez va en el cliente de quien lleva el avatar. Usa la comprobación anterior para limitar a ese cliente el código costoso o que toma decisiones para todos. Haz lo mismo con la entrada. En un cliente remoto, `CVRInput` refleja las acciones de quien está viendo el avatar. Procesa esas entradas solo en el cliente de quien lo lleva.

Conecta la interfaz a métodos `public` marcados con `[ExternallyVisible]` mediante llamadas persistentes de UnityEvent. Usa `[WasmSerialized]` en los campos privados que guardan valores fijados en el Inspector, como el estado de una opción de tipo Toggle o el índice de un accesorio.

## Errores comunes

Las comprobaciones de alcance impiden que un script de avatar modifique el estado del mundo. Guardar referencias a las transformaciones de otros contenidos tampoco te permite modificarlas. Hasta las lecturas dependen de la máscara de alcance de cada enlace de la API.

Los avatares carecen de API de almacenamiento, así que el estado solo se conserva mientras el avatar esté cargado. Los avatares tampoco reciben `OnApplicationQuit`, `OnGUI` ni `OnApplicationFocus`. En [Eventos](/wasm/events/) puedes ver a cuáles puede responder un avatar.

## Ejemplo incluido

[Mostrar y ocultar accesorios](/wasm/examples/avatar/accessory-toggle/) muestra cómo alternar los accesorios en la versión actual del juego. Puedes usar una opción de tipo Toggle en Advanced Settings, que funciona sin script, o un objeto generable con un script que se acopla al avatar y mantiene todas las copias sincronizadas.

## Páginas relacionadas

[Permisos](/wasm/permissions/) explica el modelo de acceso, [Red](/wasm/networking/) explica cómo comunicarte con otros clientes y [CVR Input](/wasm/api/cvr-input/) detalla las reglas para leer y escribir entradas.
