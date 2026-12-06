---
title: "Variables globales"
description: "Variables globales que ChilloutVR registra para cada script de Lua, entre ellas require, las funciones auxiliares, los indicadores de contexto, los objetos del script y las API del juego."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour` prepara el mismo conjunto de variables globales de solo lectura para todos los scripts. Incluye las funciones `require`, `cast`, `typeof` e `IsValid`, los indicadores de contexto `Running*`, `IsWornByMe` e `IsSpawnedByMe`, los objetos propios del script (`gameObject`, `transform`, `BoundObjects` y `Script`), `Storage` y seis objetos de las API del juego. El resto está disponible mediante `require(...)`.

## Módulos [#modules]

`require(moduleName)` devuelve el objeto del módulo y registra en el intérprete los tipos que este expone. Una segunda llamada con el mismo nombre devuelve el mismo objeto.

| Nombre del módulo | Contenido | Referencia |
| --- | --- | --- |
| `System` | `System.ValueType` | [Catálogo de enlaces de la API](./bindings#system) |
| `UnityEngine` | Tipos básicos de Unity y estructuras matemáticas, además de física, renderizado, audio y partículas | [Enlaces de UnityEngine](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` y otros tipos relacionados | [Enlaces de UnityEngine](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | Componentes de uGUI | [Enlaces de UnityEngine](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [Catálogo de enlaces de la API](./bindings#cvr) |
| `CVR.CCK` | Componentes del CCK y sus enumeraciones | [Enlaces de CCK y RCC](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [Catálogo de enlaces de la API](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [Enlaces de CCK y RCC](./bindings-cck#rcc-realistic-car-controller) |

La función devuelve `nil` con cualquier otro nombre, incluido `CVR.Network`. Si una entrada de `BoundObjects` necesita un módulo, por ejemplo, al vincular un `AudioSource`, el juego lo carga automáticamente. Aun así, para acceder a los miembros estáticos y a los constructores del módulo hace falta `require`.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## Funciones auxiliares [#helper-functions]

| Función | Descripción |
| --- | --- |
| `IsValid(object) : bool` | Devuelve `false` para `nil`, para los objetos de Unity destruidos y para los objetos de la API que han dejado de ser válidos, como el objeto [Player](./player-api#player) de un jugador que ya salió de la instancia. Para los objetos de Unity aplica la comprobación de valores nulos del propio motor. |
| `typeof(object) : string` | Devuelve el nombre completo del tipo .NET del valor expuesto, por ejemplo, `"UnityEngine.Transform"`. Si el objeto de Unity se ha destruido o el objeto de la API ya no es válido, devuelve `nil`. |
| `cast(wrapper, typeName) : value` | Vuelve a envolver el valor para exponerlo con otro tipo, como en `cast(component, "UnityEngine.Collider")`. El parámetro `typeName` recibe el nombre completo del tipo. |
| `print(...)` | Envía `print: <text>` al registro del juego y a la consola de scripts. |

## Indicadores de contexto [#context-flags]

| Variable global | Descripción |
| --- | --- |
| `RunningOnClient` | Vale `true` cuando el script se ejecuta en un cliente. En la versión actual, su valor es siempre `true`. |
| `RunningOnServer` | Vale `true` si el script se ejecuta en un servidor. En la versión actual siempre vale `false`. |
| `RunningInAvatar` | Indica que el script se ejecuta en un avatar. |
| `RunningInProp` | Indica que el script se ejecuta en un prop. |
| `RunningInWorld` | Indica que el script se ejecuta en un mundo. |
| `IsWornByMe` | Para un script de avatar, vale `true` en el cliente de quien lo lleva y `false` en los demás. Fuera de ese contexto vale `nil`. |
| `IsSpawnedByMe` | Para un script de prop, vale `true` en el cliente de quien lo generó y `false` en los demás. Fuera de ese contexto vale `nil`. |

## Objetos del script [#the-scripts-own-objects]

| Variable global | Descripción |
| --- | --- |
| `gameObject` | GameObject al que está asociado el componente `CVRLuaClientBehaviour`, con alcance `SELF`. |
| `transform` | Transformación del GameObject que aloja el script. |
| `name` | Nombre del componente. |
| `Hash` | Hash SHA-512 del texto del script, expresado en Base64. |
| `BoundObjects` | Tabla de solo lectura con los objetos vinculados en el campo Bound Objects del componente. Las claves son los nombres asignados en el editor. En el apartado siguiente se detalla cómo se resuelven las entradas. |
| [`Script`](./lua-behaviour) | Componente `CVRLuaClientBehaviour` en ejecución. Un ejemplo de llamada es `Script.Destroy("done")`. |
| [`Storage`](./storage) | Almacenamiento persistente local para el contenido del que forma parte el script. |

### Bound Objects [#bound-objects]

Cada entrada puede contener un GameObject, un componente u otro objeto de Unity, como un material o una textura. El juego omite las entradas sin nombre y emite una advertencia. Una entrada se resuelve como `nil` si la referencia está vacía, si apunta fuera del contenido del script (por ejemplo, a un objeto ajeno al avatar o al prop que lo aloja), si se trata de un prefab y el script no pertenece a un mundo, o si el tipo carece de enlaces para Lua. Solo los scripts de mundo pueden vincular prefabs. En cualquiera de estos casos, el registro del script indica el motivo.

## API del juego [#game-apis]

| Variable global | Descripción | Ejemplo |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | Jugadores de la instancia. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | Avatar local y avatar que aloja el script. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | La instancia actual. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | Props de la instancia. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | El mundo actual. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | Gizmos durante la ejecución del script. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## Biblioteca estándar [#standard-library]

Los módulos del núcleo de MoonSharp que se cargan para cada script incluyen las funciones básicas, las constantes globales, los iteradores de tablas, las metatablas, `string`, `table`, `math`, `coroutine`, `bit32` y las funciones de tiempo de `os`. El juego deja fuera las funciones de carga (`load`, `loadstring`, `dofile`), las de manejo de errores (`pcall`, `xpcall`, `error`), `io`, el resto de `os`, `debug` y `json`. El cargador de módulos de CVR descrito en esta página sustituye al `require` estándar.
