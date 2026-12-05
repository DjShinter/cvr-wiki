---
title: Permisos y control de acceso
description: Cómo limita CVR el acceso de un script de WASM mediante el enlazador de mundos o de objetos generables, el contexto de propietario, el contexto de alcance y las comprobaciones de acceso de cada enlace.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Dos capas determinan a qué puede acceder un script de WASM. Primero, el tipo de contenido determina el enlazador. Las API exclusivas de mundos quedan fuera de los objetos generables y los avatares. Después, en cada enlace, `WasmAccessManager.CheckAccess` compara el contexto de propietario del script y el alcance del objeto de destino con las máscaras escritas directamente en el código del enlace. Si no coinciden, lanza `WasmAccessDeniedException`.

## Capa 1. El enlazador

Desde CCK 4.0.2 Preview.3 ya no se comprueba el contexto de objeto durante la ejecución. Los mundos se instancian con el enlazador de mundos, y los objetos generables y los avatares, con el enlazador de objetos generables (consulta [Arquitectura](architecture.md#two-linkers-world-and-prop)). Las funciones exclusivas de mundos, como `Object.Instantiate`, `FileStorage.WriteFile` o `RenderSettings.fog = ...`, no están definidas en el enlazador de objetos generables. Al cargar el módulo, la importación se resuelve con una función vacía. Si haces la llamada desde un objeto generable o un avatar, devuelve un valor predeterminado sin lanzar una excepción. Es fácil pasar por alto el problema la primera vez que ocurre.

| Contenido | Enlazador | Acceso a las API exclusivas de mundos |
| --- | --- | --- |
| Mundo | Enlazador de mundos | Sí |
| Objeto generable | Enlazador de objetos generables | No |
| Avatar | Enlazador de objetos generables | No |

Para compilar código distinto según el tipo de contenido, usa los símbolos del preprocesador `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` y `CVR_SCRIPTING_CONTEXT_AVATAR` (consulta [Creación de un script de WASM](authoring.md#compile-defines)).

## Capa 2. El contexto del script

`CVRScriptContext` clasifica la VM según el componente `ICleanableContent` de la raíz:

| Componente de la raíz | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` generado por el jugador local | `Prop` | `Self` |
| `CVRSpawnable` generado por otro jugador | `Prop` | `Other` |
| Cualquier otro caso, incluido `CVRAvatar` | `None` | `None` |

Se usan `CVRScriptObjectContext` y las demás enumeraciones de contexto, con sus copias en el CCK en `WasmScripting.CVRScriptObjectContext`:

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` ya no es un valor de `CVRScriptObjectContext`. El contexto de objeto sigue determinando el presupuesto de cómputo (consulta [Límites](limits.md#compute-budget)).

:::caution[Scripts de avatar en esta versión]
La raíz de un avatar tiene el contexto de propietario `None`. Ninguna máscara de propietario admite `None`, ni siquiera `Any`. Por eso, en la versión public-scripting del 2026-11-28 (ID de compilación 27001621), todos los enlaces que llaman a `CheckAccess` fallan en los scripts de avatar. Estos scripts aún pueden usar los enlaces que omiten la comprobación, como la mayoría de los métodos de lectura de CVR, entre ellos `Player.GetAllPlayers` y `Avatar.GetWearer`, y las llamadas de red. En los enlaces generados de Unity, incluso una lectura sencilla como `Transform.position` lanza `WasmAccessDeniedException`. El modo de pruebas del editor del CCK usa siempre `Self` / `Any`. Verás el fallo al probar el script en el cliente del juego.
:::

## Alcance del objeto de destino

Cuando el anfitrión encapsula un objeto en una referencia, `WasmAccessManager.GetWrappedObjectScope` registra su alcance según la primera regla que se cumpla:

1. Si forma parte de un recurso de tipo prefab, usa `None`. Ninguna máscara lo admite.
2. Si es un objeto interno de CVR (`ContentTools.IsInternalObject`), usa `ExternalContent`.
3. Si la VM pertenece a un objeto generable y el objeto es hijo de su raíz, usa `Self`.
4. Si la VM pertenece a un mundo y el objeto está en la escena del mundo (fuera de `DontDestroyOnLoad`), usa `Self`.
5. En cualquier otro caso, como con otros jugadores, avatares u objetos generables, usa `ExternalContent`.

Las referencias a comportamientos que recibe tu script siempre se encapsulan con el alcance `Self`. `GameInternal` existe en la enumeración y aparece en los mensajes de error, aunque en esta versión el código nunca lo asigna.

Desde tu script, `WasmUtils.GetScopeContext(obj)` te indica el alcance de un objeto y `WasmUtils.GetOwnerContext()` te indica tu propio contexto de propietario.

## CheckAccess

La comprobación está en `WasmScripting.WasmAccessManager`:

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Primero comprueba el alcance y lanza una excepción si `scopeContextMask & targetScopeContext` da cero. Después comprueba el propietario y lanza una excepción si `ownerContextMask & OwnerContext` da cero. Si falla el alcance, puedes ver un mensaje como `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Si falla el propietario, puedes ver uno como `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Los enlaces llaman a este método a través de `WasmBindingUtils.CheckAccess`. El enlace captura la excepción y la reenvía al módulo con `WasmBindingUtils.RaiseException`, así que puedes manejarla con `try`/`catch`. El anfitrión también registra cada excepción reenviada como un error.

## Ejemplos de comprobaciones

### Transform.position

En `TransformLinks`, los métodos de lectura y escritura usan máscaras de alcance distintas:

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

Puedes leer la posición de cualquier transformación de la que puedas obtener una referencia, salvo las de los recursos de tipo prefab. Solo puedes mover las transformaciones que estén dentro de tu propio contenido.

### Prop.Destroy

`PropBindings` requiere el contexto de propietario `Self` y admite cualquier alcance. Pueden llamar al método los scripts del mundo (propietario `Any`) y la copia del objeto generable que se ejecuta en el cliente de quien lo generó. Las copias de los demás clientes carecen de ese permiso.

### LocalPlayer.Respawn

`LocalPlayerBindings` comprueba `(Any, Any, Any)` y la función está disponible en ambos enlazadores. Puedes hacer reaparecer al jugador local tanto desde un script de mundo como desde uno de objeto generable.

## Reglas generales

La tabla se aplica a la mayoría de los enlaces generados. Algunos enlaces pueden usar otras reglas.

| Tipo de llamada | Propietario | Alcance |
| --- | --- | --- |
| Métodos de lectura de instancia | `Any` | `Self` o `ExternalContent` |
| Métodos de escritura y de modificación de instancia | `Any` | `Self` |
| Parámetros que son objetos encapsulados | `Any` | Normalmente se comprueban con la misma máscara que el destino. |
| Métodos auxiliares estáticos de tipos de valor (`Vector3`, `Mathf`, `Quaternion`) | Sin comprobación | Sin comprobación. Se ejecutan dentro del módulo. |
| Métodos de lectura de CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Por lo general, sin comprobación | Por lo general, sin comprobación |
| Métodos de modificación de CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, o `Self` para `Prop.Destroy` | `Any` o el alcance del destino |

Por lo general, puedes leer sin restricciones y escribir solo dentro de tu propio contenido. Si una llamada falla, el síntoma te indica qué comprobación la detuvo:

| Síntoma | Causa y solución |
| --- | --- |
| "requires Self scope" | Accediste a un objeto fuera de tu raíz de contenido. Usa una referencia a un hijo de tu propia raíz. |
| "requires Self owner context" | La llamada solo funciona en el cliente propietario del contenido. Comprueba primero `WasmUtils.GetOwnerContext()`. |
| La llamada termina sin excepción y sin efecto | La función es exclusiva de mundos y la llamaste desde un objeto generable o un avatar. |

## Código fuente

| Tipo | Función |
| --- | --- |
| `CVRScriptContext` | Obtiene los contextos de objeto y de propietario a partir del componente de la raíz. |
| `WasmAccessManager` | Tabla de referencias, `GetWrappedObjectScope` y `CheckAccess`. |
| `WasmBindingUtils` | Método envolvente de `CheckAccess`, `RaiseException` y nombres de alcance y de propietario. |
| `WasmAccessDeniedException` | Tipo de excepción. |
| `WasmScripting.CVRScriptContext` | Copia del CCK con los valores alternativos `Self` / `Any`, exclusivos del editor. |

## Temas relacionados

[Permisos de mundo](world-permissions.md) describe las capacidades que requieren la aprobación del usuario además de pasar estas comprobaciones. [Arquitectura](architecture.md) explica cómo se reparten las API entre los dos enlazadores. [Funciones de CVR del anfitrión](api/cvr-bindings.md) enumera las máscaras que usa cada función.
