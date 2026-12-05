---
title: "Variables globales"
description: "Elementos globales que ChilloutVR registra para los scripts de Lua, desde require y las funciones auxiliares hasta los indicadores de contexto, los objetos del script y las API del juego."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

Todos los scripts empiezan con los mismos elementos globales de solo lectura, que configura `LuaScriptFactory.ForLuaBehaviour`. Tienes disponibles `require`, `cast`, `typeof` e `IsValid`, los indicadores de contexto `Running*`, `IsWornByMe` e `IsSpawnedByMe`, los objetos del script (`gameObject`, `transform`, `BoundObjects` y `Script`), `Storage` y seis objetos de la API. Para acceder al resto, usa `require(...)`.

## Módulos

`require(moduleName)` devuelve un objeto de módulo y registra en el intérprete los tipos que expone. Si lo vuelves a llamar con el mismo nombre, obtienes el mismo objeto.

| Nombre del módulo | Contenido | Referencia |
| --- | --- | --- |
| `System` | `System.ValueType` | [Catálogo de enlaces de la API](./bindings#system) |
| `UnityEngine` | Tipos básicos de Unity, estructuras matemáticas, física, renderizado, audio y partículas | [Enlaces de UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` y tipos relacionados | [Enlaces de UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Componentes de uGUI | [Enlaces de UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Catálogo de enlaces de la API](./bindings#cvr) |
| `CVR.CCK` | Componentes del CCK y sus enumeraciones | [Enlaces de CCK y RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Catálogo de enlaces de la API](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Enlaces de CCK y RCC](./bindings-cck#rcc-realistic-car-controller) |

Cualquier otro nombre devuelve `nil`, incluido `CVR.Network`. Si una entrada de `BoundObjects` necesita un módulo, como al vincular un `AudioSource`, el juego lo carga automáticamente. Para acceder a los miembros estáticos y a los constructores de ese módulo, usa `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Funciones auxiliares

| Función | Descripción |
| --- | --- |
| `IsValid(object) : bool` | Devuelve `false` si recibe `nil`, un objeto destruido de Unity o un objeto de la API que ya no es válido, como un [Player](./player-api#player) que salió de la instancia. Para objetos de Unity, usa la comprobación de valores nulos de Unity. |
| `typeof(object) : string` | Nombre completo del tipo .NET del valor expuesto, como `"UnityEngine.Transform"`. Devuelve `nil` para objetos destruidos de Unity y objetos de la API que ya no son válidos. |
| `cast(wrapper, typeName) : value` | Vuelve a exponer un valor con otro tipo, como en `cast(component, "UnityEngine.Collider")`. Pasa el nombre completo del tipo en `typeName`. |
| `print(...)` | Escribe `print: <text>` en el registro del juego y en la consola del script. |

## Indicadores de contexto

| Variable global | Descripción |
| --- | --- |
| `RunningOnClient` | `true` si el script se ejecuta en un cliente. En la versión actual siempre es `true`. |
| `RunningOnServer` | `true` si el script se ejecuta en un servidor. En la versión actual siempre es `false`. |
| `RunningInAvatar` | El script forma parte de un avatar. |
| `RunningInProp` | El script forma parte de un objeto generable. |
| `RunningInWorld` | El script forma parte de un mundo. |
| `IsWornByMe` | En un avatar, vale `true` para quien lo lleva y `false` para los demás. Fuera de un avatar, vale `nil`. |
| `IsSpawnedByMe` | En un objeto generable, vale `true` para quien lo generó y `false` para los demás. Fuera de un objeto generable, vale `nil`. |

## Objetos del propio script

| Variable global | Descripción |
| --- | --- |
| `gameObject` | GameObject que contiene el componente `CVRLuaClientBehaviour` (alcance `SELF`). |
| `transform` | Transformación de ese GameObject. |
| `name` | Nombre del componente. |
| `Hash` | Hash SHA-512 del texto del script, codificado en Base64. |
| `BoundObjects` | Tabla de solo lectura con los objetos que asignaste al campo Bound Objects del componente en el editor. Las claves son los nombres que les diste. Los casos especiales se describen a continuación. |
| [`Script`](./lua-behaviour) | El componente `CVRLuaClientBehaviour` que ejecuta el script. Puedes usar, por ejemplo, `Script.Destroy("done")`. |
| [`Storage`](./storage) | Persistencia local para este contenido. |

### Bound Objects

Una entrada puede ser un GameObject, un componente u otro objeto de Unity, como un material o una textura. Si dejas el nombre vacío, el juego omite la entrada y emite una advertencia. Una entrada vale `nil` si la referencia está vacía, si apunta fuera del contenido del script (por ejemplo, a algo que no pertenece a tu avatar u objeto generable), si es un prefab y el script no está en un mundo (solo los scripts de mundo pueden vincular prefabs) o si su tipo carece de enlaces para Lua. El registro del script indica cuál de estos casos se dio.

## API del juego

| Variable global | Descripción | Ejemplo |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Jugadores de la instancia. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | El avatar local y el avatar al que pertenece el script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | La instancia actual. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Objetos generables de la instancia. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | El mundo actual. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmos durante la ejecución. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Biblioteca estándar

Los scripts reciben las funciones básicas de MoonSharp, las constantes globales, los iteradores de tablas, las metatablas, `string`, `table`, `math`, `coroutine`, `bit32` y las funciones de tiempo de `os`. Quedan fuera las funciones de carga (`load`, `loadstring`, `dofile`), las funciones de manejo de errores (`pcall`, `xpcall`, `error`), `io`, el resto de `os`, `debug` y `json`. El cargador de módulos de CVR que se describe arriba reemplaza la función estándar `require`.
