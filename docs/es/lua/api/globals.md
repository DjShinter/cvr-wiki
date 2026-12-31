---
title: "Variables globales"
description: "Variables globales iniciales de un script de Lua de ChilloutVR: require, funciones auxiliares, indicadores de contexto, objetos propios del script, Bound Objects, API del juego y biblioteca estándar."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

Todos los scripts parten del mismo conjunto de variables globales: `require`, las funciones auxiliares `cast`, `typeof` e `IsValid`, los indicadores que identifican dónde se ejecuta el script, sus propios objetos `gameObject`, `transform`, `BoundObjects` y `Script`, la persistencia local en `Storage` y seis objetos de la API del juego. Conviene reservar estos nombres y evitar su reutilización en variables propias. Todo lo demás se obtiene mediante `require(...)`.

## Módulos [#modules]

`require(moduleName)` carga un módulo y lo devuelve. Las llamadas posteriores devuelven el mismo módulo.

| Nombre del módulo | Contenido | Referencia |
| --- | --- | --- |
| `System` | `System.ValueType` | [Catálogo de enlaces de la API](./bindings#system) |
| `UnityEngine` | Tipos básicos de Unity, estructuras matemáticas, física, renderizado, audio y partículas | [Enlaces de UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` y tipos relacionados | [Enlaces de UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Componentes de uGUI | [Enlaces de UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [Catálogo de enlaces de la API](./bindings#cvr) |
| `CVR.CCK` | Componentes del CCK y sus enumeraciones | [Enlaces de CCK y RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Catálogo de enlaces de la API](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Enlaces de CCK y RCC](./bindings-cck#rcc-realistic-car-controller) |

Cualquier otro nombre devuelve `nil`, incluidos `CVR.Network` y las bibliotecas estándar de Lua que no se cargan. Si una entrada de `BoundObjects` requiere un módulo (por ejemplo, al vincular un `AudioSource`), el juego lo carga automáticamente. Aun así, para acceder a los miembros estáticos, las enumeraciones y los constructores del módulo se necesita `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Funciones auxiliares [#helper-functions]

| Función | Descripción |
| --- | --- |
| `IsValid(object) : bool` | Devuelve `false` para `nil`, los objetos de Unity destruidos y los objetos de la API que ya no son válidos (por ejemplo, un [Player](./player-api#player) que salió de la instancia). Sirve para comprobar una referencia guardada anteriormente antes de usarla. |
| `typeof(object) : string` | Nombre completo del tipo del valor, por ejemplo, `"UnityEngine.Transform"`. Devuelve `nil` para objetos de Unity destruidos y objetos de la API no válidos. |
| `cast(object, typeName) : value` | Devuelve el mismo objeto con otro tipo, por ejemplo, `cast(component, "UnityEngine.Collider")`. El argumento `typeName` es el nombre completo del tipo. |
| `print(...)` | Escribe `print: <text>` en el registro del script (véase más adelante). Elimina los saltos de línea y otros caracteres de control, de modo que cada llamada a `print` ocupa una sola línea. |
| `error(message)`, `assert(value, message)` | Producen un error de Lua. Los scripts no pueden capturar errores, por lo que una de estas llamadas dentro de un evento detiene el script si produce un error. Véase [Eventos](./events#when-something-goes-wrong). |

La salida de `print`, las advertencias del juego y los errores del script aparecen en dos sitios. En el archivo `Player.log` del juego, cada línea comienza con `[Lua]`, seguido de la ruta y el nombre del objeto que aloja el script. La consola de Lua del menú principal del juego muestra cada script en ejecución con el nombre de su recurso. En [Registros del juego](/logs/) se explica dónde se encuentra `Player.log`.

## Indicadores de contexto [#context-flags]

| Variable global | Descripción |
| --- | --- |
| `RunningOnClient` | Vale `true` cuando el script se ejecuta en un cliente. Actualmente siempre vale `true`. |
| `RunningOnServer` | Vale `true` cuando el script se ejecuta en un servidor. Actualmente siempre vale `false`. |
| `RunningInAvatar` | El script pertenece a un avatar. |
| `RunningInProp` | El script pertenece a un prop. |
| `RunningInWorld` | El script pertenece a un mundo. |
| `IsWornByMe` | En avatares, vale `true` para quien lleva el avatar y `false` para los demás. Fuera de avatares vale `nil`. |
| `IsSpawnedByMe` | En props, vale `true` para quien generó el prop y `false` para los demás. Fuera de props vale `nil`. |

Con la casilla de ejecución del componente marcada (el valor predeterminado), el script de un avatar o prop solo se ejecuta para quien lo lleva o lo generó, respectivamente, de modo que `IsWornByMe` e `IsSpawnedByMe` siempre valen `true` en sus respectivos contextos. Estas variables resultan útiles al desmarcar la casilla, cuyo funcionamiento se explica en [Contexto y permisos](./context-and-permissions#which-players-run-your-script).

## Objetos propios del script [#the-scripts-own-objects]

| Variable global | Descripción |
| --- | --- |
| `gameObject` | GameObject que contiene el componente `CVR Lua ClientBehaviour`. El script puede modificarlo porque forma parte de su propio contenido. |
| `transform` | Transformación de ese GameObject. |
| `name` | Nombre del GameObject. |
| `Hash` | Hash SHA-512 del texto del script, codificado en Base64. |
| `BoundObjects` | Tabla de solo lectura de los objetos configurados en Bound Objects del componente. Las claves son los nombres asignados a las entradas. Se detalla más adelante. |
| [`Script`](./lua-behaviour) | El componente `CVRLuaClientBehaviour` en ejecución. Por ejemplo, `Script.Destroy("done")`. |
| [`Storage`](./storage) | Persistencia local del contenido. |

### Bound Objects [#bound-objects]

Bound Objects permite al script acceder a otros objetos de su contenido. En el componente, se pulsa Add Bound Object, se introduce un nombre en la columna izquierda y se arrastra el objeto a la columna derecha. El botón C junto a un GameObject permite seleccionar uno de sus componentes en lugar del propio GameObject. La entrada queda disponible en el script como `BoundObjects.<name>`.

Cada entrada puede contener un GameObject, un componente u otro objeto de Unity, como un material, una textura o un clip de audio. Un componente vinculado conserva su tipo concreto, por lo que para invocar miembros del renderizador se vincula el propio `MeshRenderer`. Si dos entradas tienen el mismo nombre, prevalece la última.

Algunas entradas devuelven `nil`. El registro del script indica el motivo.

| Caso | Mensaje del registro |
| --- | --- |
| El nombre está vacío o solo contiene espacios. | Se omite la entrada y se emite una advertencia. |
| La referencia está vacía. | `Found a null reference assigned to BoundObjects.<name>` |
| El GameObject o componente está fuera del avatar o prop del script. | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| Se trata de un prefab y el script no pertenece a un mundo. | Solo los scripts de mundo pueden vincular prefabs. El registro del juego indica que se ha omitido el prefab. |
| Lua no admite el tipo del objeto. | `There are currently no bindings for <type>.` |

Conviene comprobar cada entrada antes de usarla, por ejemplo, con `if not BoundObjects.Door then return end`, para evitar que el script se detenga con un error si falta un objeto vinculado.

## API del juego [#game-apis]

| Variable global | Descripción | Ejemplo |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Jugadores de la instancia. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Avatar local y avatar al que pertenece el script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | Instancia actual. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props de la instancia. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | Mundo actual. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmos durante la ejecución. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Biblioteca estándar [#standard-library]

Los scripts se ejecutan en MoonSharp, un intérprete de Lua 5.2, con parte de la biblioteca estándar.

| Elementos disponibles | Funciones |
| --- | --- |
| Funciones básicas | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| Metatablas | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| Bibliotecas | `string`, `table`, `math`, `coroutine`, `bit32` |
| Tiempo | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| Constantes | `_G`, `_VERSION` |

No están disponibles `pcall` ni `xpcall`, las funciones de carga (`load`, `loadstring`, `loadfile`, `dofile`), `io`, el resto de `os`, `debug` ni `json`. El cargador de módulos descrito anteriormente sustituye al `require` estándar. Sin `pcall` no es posible capturar errores, por lo que conviene comprobar los valores con `IsValid` o compararlos con `nil` antes de usarlos.
