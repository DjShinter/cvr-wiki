---
title: Referencia de la API
description: Qué puede llamar un script de WASM de CVR, cómo se nombran sus importaciones y qué enlaces están disponibles en mundos, objetos generables y avatares.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

Un script de C# puede llamar a tipos de Unity y a un conjunto reducido de tipos de CVR (`CVR.Player`, `CVR.Prop`, `WasmScripting.Networking`, ...). Cada llamada se compila como una importación de WASM y el juego la resuelve con el enlazador que corresponda al contenido. Los scripts de mundo usan el enlazador de mundos. Los de objetos generables y avatares usan el de objetos generables. El de mundos incluye todos los enlaces del otro y añade la creación de objetos, el acceso al estado global de renderizado y física, las operaciones de cómputo, `Input` y las API World, WorldSettings, WorldPermissions y FileStorage.

Esta sección corresponde a CCK 4.0.3-Preview.2-WASM (módulo WASM 0.0.86) con la versión public-scripting 2026-11-28 del juego (ID de compilación 27001621).

## Páginas de esta sección

| Página | Contenido |
| --- | --- |
| [Enlaces de la API](bindings-surface.mdx) | Todos los tipos de Unity enlazados, por espacio de nombres, con su disponibilidad en mundos y objetos generables |
| [Funciones del anfitrión de CVR](cvr-bindings.md) | Todas las importaciones del módulo `CVR`, agrupadas por API, con sus comprobaciones de acceso |
| [LocalPlayer.CharacterController](character-controller.md) | Movimiento, gravedad, salto y teletransporte del jugador local |
| [API de UnityEngine](unity-surface.md) | Guía práctica de los tipos de Unity que más vas a usar |
| [API no expuesta](not-exposed.md) | Qué queda fuera del entorno aislado y qué puedes usar en su lugar |
| [Atributos disponibles](available-attributes.md) | Atributos que reconocen las herramientas de WASM |
| [BufferReader y BufferWriter](buffer-reader-writer.md) | Funciones auxiliares para empaquetar datos binarios en mensajes de red y bloques de datos para archivos |
| [Entrada de CVR](cvr-input.md) | Lectura y sustitución de las entradas del jugador local con `CVR.CVRInput` |
| [Cámaras de CVR](cvr-camera.md) | Implementaciones vacías de `CVR.CVRCamera` y su estado en esta versión |
| [Ajustes del mundo](world-settings.md) | Visibilidad local de objetos generables y jugadores con `CVR.WorldSettings` |

## Cómo llega una llamada al juego

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

Al compilar, tu script usa los adaptadores del módulo WASM del CCK. Estos convierten cada miembro de Unity o CVR en una importación de WASM, por ejemplo, en el módulo `UnityEngine` con el nombre `Transform_set_position_1`. En el juego, un delegado del anfitrión registrado en el enlazador de mundos o de objetos generables atiende la importación. El delegado ejecuta `WasmAccessManager.CheckAccess` para comprobar el propietario, el alcance requerido y el alcance del destino, y después llama al miembro de Unity o CVR.

El CCK descarga al compilar el módulo WASM que contiene los adaptadores que usa tu script. Del lado del anfitrión se genera una clase `WasmScripting.Bindings.<Namespace>.<Type>Links` por cada tipo, por ejemplo, `WasmScripting.Bindings.UnityEngine.TransformLinks`. Tanto el CCK como el juego incluyen una copia en `Assembly-CSharp.dll`. Algunos enlaces de Unity se escriben a mano en `WasmScripting.Bindings.Manual`. Las API de CVR se definen en clases de enlace como `WasmScripting.PlayerBindings`.

## Nombres de las importaciones

El nombre del módulo de WASM de cada importación coincide con el espacio de nombres de C# del tipo enlazado. Los módulos son `UnityEngine`, `UnityEngine.AI`, `UnityEngine.Animations`, `UnityEngine.EventSystems`, `UnityEngine.Playables`, `UnityEngine.Rendering`, `UnityEngine.UI`, `Unity.AI.Navigation`, `TMPro` y, para las API de CVR, `CVR`. El nombre de cada importación sigue el patrón de la tabla.

| Patrón | Ejemplo | Significado |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | Método. `<n>` indica el número de sobrecarga |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | Método de lectura de una propiedad |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | Método de escritura de una propiedad |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | Constructor |

En los tipos anidados se usa un guion bajo (`ParticleSystem_MainModule`). Los adaptadores asignan estos nombres automáticamente. Los verás al leer un registro de compilación, un mensaje de error de ejecución de WASM o los [datos de los enlaces de la API](bindings-surface.mdx).

## Enlazadores de mundos y de objetos generables

Al iniciarse, `WasmManager` crea dos objetos `Linker` que comparten el mismo `Engine`. `BindingManager.BindWorld` registra los enlaces del enlazador de mundos y `BindingManager.BindProp` registra los del enlazador de objetos generables. Cuando se carga el contenido, `WasmScriptingBridge` instancia el módulo del mundo con `WasmManager.WorldLinker` y cada módulo de avatar u objeto generable con `WasmManager.PropLinker`.

| Grupo de enlaces | Scripts de mundo | Scripts de objetos generables | Scripts de avatar |
| --- | --- | --- | --- |
| Enlaces generados de Unity (la mayoría de los tipos) | Sí | Sí, sujeto a la comprobación de acceso | Lanzan una excepción (consulta la nota) |
| `Input`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `AvatarBuilder`, los constructores de `RenderParams` y todas las llamadas a `Graphics` | Sí | No (implementaciones vacías) | No (implementaciones vacías) |
| Miembros exclusivos de mundos en tipos compartidos (constructores de objetos, métodos de escritura de estado global, renderizado directo) | Sí | No (implementaciones vacías) | No (implementaciones vacías) |
| `Object.Instantiate`, `GameObject.AddComponent` (enlaces manuales) | Sí | No (implementaciones vacías) | No (implementaciones vacías) |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` (enlaces manuales sin comprobación de acceso) | Sí | Sí | Sí |
| `Object.Destroy`, `GameObject.GetComponent*` (enlaces manuales) | Sí | Sí, sujeto a la comprobación de acceso | Lanzan una excepción |
| `CVR` (Player, Avatar, AvatarPoint, LocalPlayer, LocalPlayer.CharacterController, Networking, Portal, Prop, WasmUtils) | Sí | Sí | Sí (consulta la nota) |
| `CVR` (World, WorldSettings, WorldPermissions, FileStorage) | Sí (todos los miembros de `World` lanzan `NotImplementedException`) | No (implementaciones vacías) | No (implementaciones vacías) |

Los miembros de tipos compartidos reservados a mundos incluyen los que crean objetos de Unity o cambian el estado global. Entre ellos están `new GameObject()`, `new Material()`, `new Mesh()`, `new Texture2D()`, `new RenderTexture()`, `new AnimationClip()`, `RenderTexture.GetTemporary`, `Sprite.Create`, todos los métodos de escritura de `RenderSettings`, `Shader.SetGlobal*`, `Physics.gravity`, `Time.timeScale`, `Random.InitState`, los métodos de escritura de los ajustes de sombras de `QualitySettings`, `NavMesh.AddNavMeshData`, `NavMeshSurface.BuildNavMesh`, `Camera.Render` y los métodos de los búferes de comandos. [Enlaces de la API](bindings-surface.mdx) los enumera por tipo.

Un módulo de un objeto generable o de un avatar se carga aunque importe una función exclusiva de mundos. Antes de instanciarlo, `WasmVM.FillNonLinkedWithEmptyStubs` asigna una implementación vacía a cada importación sin resolver. La llamada termina sin lanzar una excepción y devuelve `0`, `false`, una estructura con sus campos a cero o una cadena vacía. Ten cuidado con las llamadas que devuelven objetos. Recibes el identificador `0`, que el módulo empaqueta como un objeto no nulo, pues el único identificador nulo es `-1`. Por eso la comprobación de nulidad pasa aunque el objeto recibido sea distinto del que pediste.

En esta versión del juego, `CVRScriptContext` solo reconoce las raíces `CVRSpawnable` (objeto generable) y `CVRWorld` (mundo). Por eso, al resolver la raíz de un avatar, tanto el contexto del objeto como el de propietario quedan en `None`. `CheckAccess` exige que la máscara de propietario y el contexto de propietario del script tengan algún bit en común. Con `None` nunca coinciden. Así, cualquier enlace que compruebe el acceso lanza `WasmAccessDeniedException` en un script de avatar, incluso si acepta cualquier destino. Esto afecta a todos los miembros de Unity salvo `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.GetHashCode` y `Object.ToString`, y a todos los métodos de modificación de CVR. Los miembros que prescinden de esa comprobación siguen funcionando. Entre ellos están los métodos de lectura de `Player`, `Avatar`, `AvatarPoint`, `Prop` y `Portal`, los de `LocalPlayer.CharacterController`, `Networking.SendMessage` y las demás llamadas a `Networking`, y `WasmUtils.GetOwnerContext`. En un avatar funcionan unos 137 de los miembros enlazados. Puedes identificarlos en la [Referencia de tipos](types/). El código que se ejecuta por completo dentro del módulo funciona en cualquier tipo de contenido. Es el caso de las operaciones aritméticas con `Vector3`, `Quaternion` y `Mathf`.

## Comprobaciones de acceso

`CheckAccess` recibe la máscara de propietario requerida, la máscara de alcance requerida y el alcance del objeto de destino. El contexto del objeto ya queda cubierto por la elección del enlazador.

| Criterio | Valores | De dónde sale |
| --- | --- | --- |
| Propietario | `Self`, `Other`, `Any` | En objetos generables, `Self` en el cliente de quien generó el objeto y `Other` en los demás. En mundos, `Any`. En avatares, `None` |
| Alcance | `Self`, `ExternalContent`, `GameInternal`, `Any` | Se determina para cada referencia. Es `Self` dentro de tu contenido, `ExternalContent` fuera de él y `None` para los recursos de tipo prefab |

Los métodos de lectura de Unity suelen exigir el alcance `Self | ExternalContent` y los de escritura suelen exigir `Self`. Puedes leer datos de otro contenido y modificar solo los del tuyo. Los miembros estáticos y los miembros de tipos de valor normalmente carecen de objeto de destino. En esos casos, la comprobación solo evalúa el contexto de propietario. Pasa en todos los scripts de objetos generables y mundos, y sigue lanzando una excepción en los avatares. Las páginas de tipos indican estos casos como «cualquier destino». Consulta [Permisos](../permissions.md).

## Cómo leer las tablas

| Columna | Significado |
| --- | --- |
| Importación | El nombre en el módulo `CVR`, sin el prefijo del módulo. |
| Propietario / Alcance | Las máscaras que se pasan a `CheckAccess`. `none` indica que el enlace prescinde de `CheckAccess`. |

Las firmas usan tipos de WASM. `i32` es un valor de 32 bits que también se usa para los punteros a la memoria del módulo y las longitudes. `i64` es un valor de 64 bits que se usa para las referencias a objetos. `f32` / `f64` son valores de coma flotante.

## Referencias y memoria

Los objetos del anfitrión pasan al módulo como referencias de 64 bits. Los 32 bits inferiores contienen un índice de ranura y los 32 superiores contienen la versión de esa ranura. La tabla que relaciona referencias y objetos está en `WasmAccessManager`.

Trata cada referencia como un identificador opaco. Evita hacer operaciones aritméticas con ella o guardarla para recuperarla después. Cuando se libera una ranura, cambia su versión. Si usas la referencia anterior, se lanza `WasmInvalidHandleException` ("Handle ... is stale"). La referencia nula es `-1`.

Para los resultados de longitud variable, como cadenas y arreglos, el anfitrión llama a la función exportada por el módulo `scripting_alloc(size)`, escribe en el búfer que devuelve y proporciona un puntero y una longitud. Las excepciones del anfitrión se lanzan en el módulo mediante `scripting_raise_exception`, así que puedes capturarlas en C# con `try`/`catch`.

## Código fuente

| Tipo | Miembros relevantes |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld`, `BindProp`, `BindManualShared`. |
| `WasmManager` | `WorldLinker`, `PropLinker`. |
| `WasmScriptingBridge` | Asignación de enlazadores por tipo de contenido. |
| `CVRScriptContext` | Resolución de los contextos del objeto y del propietario. |
| `WasmAccessManager` | Referencias, resolución del alcance y `CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` y `RegisterProp`. |

## Véase también

Consulta [Arquitectura](../architecture.md), [Permisos](../permissions.md) y [Límites](../limits.md).
