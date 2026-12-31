---
title: "Comportamiento de Lua"
description: "Miembros de la variable global Script (CVRLuaClientBehaviour) para identificar y detener un script, leer variables globales de otro script e invocar sus funciones globales."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

La variable global `Script` representa al propio componente `CVR Lua ClientBehaviour` que ejecuta el script. Permite detenerlo (`Crash`, `Destroy`), averiguar dónde se ejecuta (`GetPath`, `GetOwnerID`, `GetObjectID`) y acceder a las variables y funciones globales de otro script del que se tenga una referencia. Este último mecanismo permite la comunicación entre scripts, ya que Lua carece de un sistema de mensajería propio.

## Acceso a un comportamiento [#getting-a-behaviour]

`Script` representa el comportamiento del propio script. Para acceder a otro, se puede vincular su componente `CVR Lua ClientBehaviour` en [Bound Objects](./globals#bound-objects) (el botón C permite seleccionar el componente en lugar del GameObject), o buscarlo con `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` en un GameObject. Ambos métodos dan acceso a los mismos miembros.

Además de los miembros siguientes, un comportamiento dispone de los habituales de un componente: `gameObject`, `transform`, `name`, `tag`, `enabled` (solo modificable en comportamientos que pertenecen al propio contenido del script), `isActiveAndEnabled`, `CompareTag` y la familia de métodos `GetComponent`.

## Propiedades [#properties]

| Nombre | Descripción |
| --- | --- |
| `Hash : string` | Hash SHA-512 del texto del script, codificado en Base64. |
| `HashBytes : byte[]` | El mismo hash en forma de bytes. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | Nombre del recurso del script, tal como aparece en la consola de Lua. |
| `PathArray : string[]` | Nombres de los GameObjects desde el nivel inmediatamente inferior al objeto de nivel superior de la escena hasta el GameObject del comportamiento. Se excluye el propio objeto de nivel superior. En un prop, la ruta comienza con su objeto raíz (el que tiene el componente `CVR Spawnable`). En un avatar, comienza con los objetos del juego situados por encima de la raíz del avatar (`[PlayerAvatar]` en jugadores remotos), seguidos de la raíz del avatar. Si el comportamiento está en un objeto de nivel superior, solo contiene el nombre de su GameObject. |
| `IsScriptInitialized : bool` | Indica si ha terminado la carga del script. |
| `Globals : Table` | Tabla de variables globales del script. |

## Métodos [#methods]

| Método | Descripción |
| --- | --- |
| `Crash(string message) : void` | Registra `message` como error y detiene el script. El componente se deshabilita y deja de recibir llamadas de evento, pero permanece en el GameObject. Los jugadores no ven ningún mensaje. El error aparece en el registro y en la consola de Lua. |
| `Destroy(string message) : void` | Hace lo mismo que `Crash` y después elimina el componente. |
| `GetPath() : string` | Ruta que comienza con `/` y contiene los elementos de `PathArray` separados por `/`. |
| `GetOwnerID() : string` | ID de usuario de quien lleva el avatar o de quien generó el prop. En mundos devuelve `"SYSTEM"`. |
| `GetObjectID() : string` | ID del recurso al que pertenece el script, ya sea un avatar, un prop o un mundo. |
| `CallGlobalFunction(string name, ...) : value` | Invoca la función global `name` de ese script con cualquier número de argumentos y devuelve su resultado. Se detalla más adelante. |
| `GetGlobalBoolean(string name) : bool?` | Valor de la variable global como booleano, o `nil` si el script no está en ejecución. |
| `GetGlobalNumber(string name) : number?` | Valor de la variable global como número, o `nil` si el script no está en ejecución. |
| `GetGlobalString(string name) : string?` | Valor de la variable global como cadena de texto, o `nil` si el script no está en ejecución. |
| `GetGlobalTable(string name) : table?` | Tabla de la variable global, de solo lectura, o `nil` si el script no está en ejecución. |

`Crash` y `Destroy` sirven cuando el script detecta que no puede cumplir su función, por ejemplo, porque falta un objeto vinculado en Bound Objects o porque está en un tipo de contenido inadecuado. Si no se proporciona un mensaje, `Crash` registra `The Lua Script called the Crash(msg) function.` y `Destroy` registra `The Lua Script called the $Destroy`. El script permanece detenido hasta que se vuelve a cargar el contenido.

## Llamadas a otro script [#calling-another-script]

`CallGlobalFunction` ejecuta inmediatamente la función del otro script y devuelve su resultado. Ambos scripts se ejecutan en el mismo cliente, sin enviar datos a otros jugadores. Se aplican las siguientes reglas.

| Situación | Resultado |
| --- | --- |
| El otro script carece de una función global con ese nombre | No se ejecuta nada y la llamada devuelve `nil`. |
| El otro script se ha detenido | No se ejecuta nada y la llamada devuelve `nil`. |
| La función produce un error o tarda más de 1 segundo | El script receptor se detiene igual que si hubiera fallado uno de sus eventos. El script que realiza la llamada sigue ejecutándose y recibe `nil`. |
| `name` corresponde a una función de evento del otro script (`Start`, `Update`, `OnTriggerEnter`, etc.) | La llamada se rechaza y el script receptor se detiene con el error `... is a Game Event function, and can't be manually called!` |

Este mecanismo solo permite acceder a variables y funciones globales. Otros scripts no pueden invocar ni leer funciones y variables declaradas como `local`, lo que constituye el principal medio de mantener privados los datos internos de un script. Cualquier script que obtenga una referencia al comportamiento, incluidos los de otros avatares, props o del mundo, puede invocar sus funciones globales, leer sus variables globales mediante `Globals`, detenerlo con `Crash` y eliminar el componente con `Destroy`. Estas llamadas también se permiten fuera del contenido del script que las realiza, por lo que conviene comprobar los argumentos recibidos y guardar el estado privado en variables `local` (véase [Seguridad](../security#rule-1-scope)).

## Ejemplo [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

El ejemplo [Envío de eventos personalizados a un script](../examples/sending-events-to-a-script) explica esta configuración paso a paso.
