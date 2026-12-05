---
title: "Lua Behaviour"
description: "Miembros de la variable global Script (CVRLuaClientBehaviour) para identificar y detener el script, consultar las variables globales de otro script o llamar a sus funciones globales."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

La variable global `Script` es el propio componente `CVRLuaClientBehaviour` que ejecuta el script. Con ella puedes detener el script (`Crash`, `Destroy`), averiguar dónde se ejecuta (`GetPath`, `GetOwnerID`, `GetObjectID`) y leer las variables globales o llamar a las funciones globales de cualquier otro script al que tengas una referencia.

## Cómo obtener el componente

`Script` es tu propio componente. Para acceder a otro script, vincula su componente `CVRLuaClientBehaviour` en `BoundObjects` o búscalo con `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` en un GameObject al que tengas acceso. Ambas formas te dan acceso a los mismos miembros.

El componente también tiene los miembros habituales `gameObject`, `transform`, `name`, `tag`, `enabled` (solo puedes modificarlo en componentes de tu propio contenido), `isActiveAndEnabled`, `CompareTag` y la familia `GetComponent*`.

## Propiedades

| Nombre | Descripción |
| --- | --- |
| `Hash : string` | Hash SHA-512 del texto del script, codificado en Base64. |
| `HashBytes : byte[]` | El mismo hash en bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nombre del recurso del script. |
| `PathArray : string[]` | Segmentos de la ruta del componente en la jerarquía. |
| `IsScriptInitialized : bool` | Indica si el script terminó de inicializarse. |
| `Globals : Table` | Tabla de variables globales del script. |

## Métodos

| Método | Descripción |
| --- | --- |
| `Crash(string message) : void` | Registra `message` como error, muestra un aviso emergente, deshabilita el componente y descarta el intérprete. El componente permanece en el GameObject. |
| `Destroy(string message) : void` | Primero hace lo mismo que `Crash` y después destruye el componente. |
| `GetPath() : string` | `/` seguido de los segmentos de `PathArray` unidos con `/`. |
| `GetOwnerID() : string` | ID del usuario que lleva el avatar o que generó el objeto. En los mundos, devuelve `"SYSTEM"`. |
| `GetObjectID() : string` | ID del recurso del avatar, objeto generable o mundo al que pertenece el script. |
| `CallGlobalFunction(string name, ...) : value` | Llama a la función global `name` con cualquier cantidad de argumentos y devuelve su resultado. Si le pasas el nombre de una función de evento, como `Start`, `Update` u `OnTriggerEnter`, se produce un error. |
| `GetGlobalBoolean(string name) : bool?` | Valor booleano de la variable global, o `nil` si el script no se está ejecutando. |
| `GetGlobalNumber(string name) : number?` | Valor numérico de la variable global. |
| `GetGlobalString(string name) : string?` | Valor de la variable global como cadena. |
| `GetGlobalTable(string name) : table?` | Tabla de solo lectura de la variable global. |

Por esta vía solo puedes acceder a las variables y funciones globales. Declara las funciones y variables como `local` para impedir que otros scripts las llamen o las lean. Es la principal forma de mantener privados los detalles internos de un script (consulta [Seguridad](../security#rule-1-scope)).

## Ejemplo

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
