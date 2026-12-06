---
title: "Comportamiento de Lua"
description: "Miembros de la variable global Script (CVRLuaClientBehaviour) para identificar y detener un script, leer variables globales de otro script e invocar sus funciones globales."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

La variable global `Script` hace referencia al propio componente `CVRLuaClientBehaviour` que ejecuta el script. Sus miembros permiten detener la ejecución (`Crash`, `Destroy`) y averiguar dónde se ejecuta el script (`GetPath`, `GetOwnerID`, `GetObjectID`). Si se dispone de una referencia a otro script, también se pueden leer sus variables globales o llamar a sus funciones globales.

## Acceso a un comportamiento [#getting-a-behaviour]

`Script` representa el comportamiento del propio script. Para acceder a otro script, se puede vincular su componente `CVRLuaClientBehaviour` en `BoundObjects` o buscarlo con `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` en un GameObject accesible. Las dos vías dan acceso a los mismos miembros.

El comportamiento también ofrece los miembros habituales de un componente, entre ellos `gameObject`, `transform`, `name`, `tag`, `enabled` (que solo se puede modificar en comportamientos del propio contenido del script), `isActiveAndEnabled`, `CompareTag` y la familia de métodos `GetComponent*`.

## Propiedades [#properties]

| Nombre | Descripción |
| --- | --- |
| `Hash : string` | Hash SHA-512 del texto del script en Base64. |
| `HashBytes : byte[]` | El mismo hash, representado como un arreglo de bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nombre del recurso que contiene el script. |
| `PathArray : string[]` | Segmentos de la ruta que sitúa al comportamiento en la jerarquía. |
| `IsScriptInitialized : bool` | Indica si el script ha terminado de inicializarse. |
| `Globals : Table` | Tabla de variables globales del script. |

## Métodos [#methods]

| Método | Descripción |
| --- | --- |
| `Crash(string message) : void` | Registra `message` como error y muestra un aviso emergente de error. También deshabilita el componente y descarta el intérprete, aunque el componente sigue en el GameObject. |
| `Destroy(string message) : void` | Sigue el mismo procedimiento que `Crash` y, al terminar, destruye el componente. |
| `GetPath() : string` | Ruta que comienza con `/` y concatena los segmentos de `PathArray` con `/` como separador. |
| `GetOwnerID() : string` | ID del usuario que lleva el avatar o que generó el prop. Para un mundo, el valor es `"SYSTEM"`. |
| `GetObjectID() : string` | ID del recurso al que pertenece el script, ya sea un avatar, un prop o un mundo. |
| `CallGlobalFunction(string name, ...) : value` | Invoca la función global `name` con cualquier número de argumentos y devuelve el resultado. La llamada da error si el nombre corresponde a una función de evento, como `Start`, `Update` u `OnTriggerEnter`. |
| `GetGlobalBoolean(string name) : bool?` | Valor de la variable global como booleano, o `nil` si el script no está en ejecución. |
| `GetGlobalNumber(string name) : number?` | Valor de la variable global como número. |
| `GetGlobalString(string name) : string?` | Valor de la variable global como cadena de texto. |
| `GetGlobalTable(string name) : table?` | Tabla de solo lectura asociada a la variable global. |

Este acceso se limita a las variables y funciones globales. La principal forma de mantener privados los detalles internos de un script es declarar sus variables y funciones como `local`, ya que así otros scripts no pueden leer esas variables ni invocar esas funciones (véase [Seguridad](../security#rule-1-scope)).

## Ejemplo [#example]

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
