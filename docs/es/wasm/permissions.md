---
title: Permisos y control de acceso
description: Control de acceso en WASM mediante el enlazador de mundos o de props y las comprobaciones de los contextos de propietario y de alcance en cada enlace de la API.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

El acceso de un script de WASM se controla en dos capas. Primero, el tipo de contenido determina qué enlazador se usa, de modo que las API exclusivas de mundos no están disponibles para props ni avatares. Después, `WasmAccessManager.CheckAccess` compara el contexto de propietario del script y el alcance del objeto de destino con las máscaras fijadas en el código de cada enlace y lanza `WasmAccessDeniedException` si alguno queda fuera de su máscara.

## Capa 1. Selección del enlazador [#layer-1-the-linker]

Desde CCK 4.0.2 Preview.3, el contexto de objeto ya no se comprueba durante la ejecución. Las instancias de los mundos se crean con el enlazador de mundos, y las de los props y los avatares, con el enlazador de props, tal como se describe en [Arquitectura](architecture.md#two-linkers-world-and-prop). Como las funciones exclusivas de mundos, entre ellas `Object.Instantiate`, `FileStorage.WriteFile` o `RenderSettings.fog = ...`, no están definidas en el enlazador de props, al cargar el módulo se resuelven esas importaciones con implementaciones vacías. Una llamada desde un prop o un avatar devuelve entonces un valor predeterminado sin lanzar una excepción, por lo que es fácil pasar por alto el fallo la primera vez.

| Contenido | Enlazador | Acceso a las API exclusivas de mundos |
| --- | --- | --- |
| Mundo | Enlazador de mundos | Sí |
| Prop | Enlazador de props | No |
| Avatar | Enlazador de props | No |

La compilación condicional según el tipo de contenido se puede controlar con los símbolos del preprocesador `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` y `CVR_SCRIPTING_CONTEXT_AVATAR`, descritos en [Creación de un script de WASM](authoring.md#compile-defines).

## Capa 2. Contexto del script [#layer-2-the-script-context]

`CVRScriptContext` clasifica la VM a partir del componente `ICleanableContent` de la raíz de contenido.

| Componente de la raíz | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` generado por el jugador local | `Prop` | `Self` |
| `CVRSpawnable` generado por otro jugador | `Prop` | `Other` |
| Cualquier otro caso, incluido `CVRAvatar` | `None` | `None` |

El juego representa estos contextos con `CVRScriptObjectContext` y las demás enumeraciones de la familia. El CCK contiene copias de esas enumeraciones, entre ellas `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Aunque `Avatar` ya no es un valor de `CVRScriptObjectContext`, el contexto de objeto sigue determinando el presupuesto de cómputo descrito en [Límites](limits.md#compute-budget).

:::caution[Acceso desde scripts de avatar en esta versión]
El contexto de propietario de la raíz de un avatar es `None`, y ninguna máscara de propietario acepta `None`, ni siquiera `Any`. Por eso, en la versión public-scripting del 28 de noviembre de 2026 (ID de compilación 27001621), los scripts de avatar fallan al usar cualquier enlace que llame a `CheckAccess`. Esos scripts aún pueden usar los enlaces que prescinden de la comprobación, entre ellos la mayoría de los métodos de lectura de CVR (como `Player.GetAllPlayers` y `Avatar.GetWearer`) y las llamadas de red. En los enlaces generados de Unity, incluso una lectura sencilla como `Transform.position` provoca una excepción `WasmAccessDeniedException`. El fallo solo se manifiesta al probar el script en el cliente del juego, porque el modo de pruebas del editor del CCK siempre usa `Self` / `Any`.
:::

## Alcance del objeto de destino [#scope-of-a-target-object]

Cuando el anfitrión crea una referencia a un objeto, `WasmAccessManager.GetWrappedObjectScope` registra su alcance según la primera regla que se cumpla en este orden.

1. Si el objeto forma parte de un recurso de tipo prefab, el alcance es `None`, que ninguna máscara admite.
2. Si se trata de un objeto interno de CVR (`ContentTools.IsInternalObject`), el alcance es `ExternalContent`.
3. Si la VM pertenece a un prop y el objeto es hijo de la raíz de ese prop, el alcance es `Self`.
4. Si la VM pertenece a un mundo y el objeto está en la escena de ese mundo (fuera de `DontDestroyOnLoad`), el alcance es `Self`.
5. En los demás casos, como el de otros jugadores, avatares y props, el alcance es `ExternalContent`.

El anfitrión asigna siempre el alcance `Self` a las referencias a comportamientos que recibe el script. Aunque `GameInternal` figura en la enumeración y aparece en mensajes de error, el código de esta versión no lo asigna en ningún caso.

El script puede consultar el alcance de un objeto con `WasmUtils.GetScopeContext(obj)` y su propio contexto de propietario con `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

El método que comprueba el acceso pertenece a `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

El método comprueba primero el alcance y lanza una excepción si `scopeContextMask & targetScopeContext` da cero. Después comprueba el contexto de propietario y también lanza una excepción si `ownerContextMask & OwnerContext` da cero. Si falla la primera comprobación, puede aparecer un mensaje como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Si falla la segunda, el mensaje puede ser `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Los enlaces invocan el método mediante `WasmBindingUtils.CheckAccess`. Si se produce una excepción, el enlace la captura y la reenvía al módulo con `WasmBindingUtils.RaiseException`, de modo que el script puede capturarla con `try`/`catch`. El anfitrión también anota como error cada excepción que reenvía.

## Ejemplos de control de acceso [#worked-examples]

### Transform.position [#transformposition]

Los métodos de lectura y escritura de `TransformLinks` comprueban el alcance con máscaras distintas.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

El script puede leer la posición de cualquier transformación para la que consiga una referencia, salvo las de los recursos de tipo prefab. Para mover una transformación, esta debe pertenecer al contenido del propio script.

### Prop.Destroy [#propdestroy]

`PropBindings` exige el contexto de propietario `Self` y acepta cualquier alcance. Por tanto, pueden llamar al método tanto los scripts de mundo (cuyo contexto de propietario es `Any`) como el script del prop que se ejecuta en el cliente de quien lo generó. Las copias del prop en otros clientes quedan fuera de ese permiso.

### LocalPlayer.Respawn [#localplayerrespawn]

Como `LocalPlayerBindings` comprueba `(Any, Any, Any)` y la función figura en ambos enlazadores, tanto los scripts de mundo como los de props pueden hacer reaparecer al jugador local.

## Reglas generales de acceso [#rules-of-thumb]

La mayoría de los enlaces generados siguen las reglas de la tabla, aunque puede haber excepciones.

| Tipo de llamada | Contexto de propietario | Alcance |
| --- | --- | --- |
| Métodos de lectura de instancia | `Any` | `Self` o `ExternalContent` |
| Métodos de escritura y otros métodos de modificación de instancia | `Any` | `Self` |
| Parámetros que contienen referencias a objetos encapsulados | `Any` | Por lo general, la misma máscara que para el objeto de destino. |
| Métodos auxiliares estáticos de tipos de valor (`Vector3`, `Mathf`, `Quaternion`) | Sin comprobación | Sin comprobación, porque los métodos se ejecutan dentro del módulo. |
| Métodos de lectura de CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Por lo general, sin comprobación | Por lo general, sin comprobación |
| Métodos de modificación de CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any` en general y `Self` para `Prop.Destroy` | `Any` o el alcance del objeto de destino |

Por lo general, el script puede leer sin restricciones y solo puede escribir en su propio contenido. Cuando falla una llamada, el síntoma orienta sobre la comprobación que impidió el acceso.

| Síntoma | Causa y solución |
| --- | --- |
| «requires Self scope» | El script intentó acceder a un objeto que queda fuera de su raíz de contenido. La referencia debe apuntar a un hijo de esa raíz. |
| «requires Self owner context» | La llamada solo funciona en el cliente propietario del contenido. El contexto se puede comprobar antes de llamar con `WasmUtils.GetOwnerContext()`. |
| Llamada sin excepción ni efecto | Un script de un prop o de un avatar llamó a una función exclusiva de mundos. |

## Código fuente [#source]

| Tipo | Función |
| --- | --- |
| `CVRScriptContext` | Contextos de objeto y de propietario obtenidos del componente de la raíz de contenido. |
| `WasmAccessManager` | Gestión de la tabla de referencias y métodos `GetWrappedObjectScope` y `CheckAccess`. |
| `WasmBindingUtils` | Método que encapsula `CheckAccess`, método `RaiseException` y nombres de los contextos de alcance y de propietario. |
| `WasmAccessDeniedException` | Tipo de excepción para los errores de acceso. |
| `WasmScripting.CVRScriptContext` | Copia del CCK que incluye los valores alternativos `Self` / `Any` para uso exclusivo del editor. |

## Temas relacionados [#related]

Además de superar estas comprobaciones, algunas operaciones requieren la aprobación del usuario, como se explica en [Permisos de mundo](world-permissions.md). El reparto de las API se describe en [Arquitectura](architecture.md), y las máscaras de cada función se recogen en [Funciones de CVR del anfitrión](api/cvr-bindings.md).
