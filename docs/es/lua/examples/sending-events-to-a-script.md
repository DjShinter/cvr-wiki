---
title: "Envío de eventos personalizados a un script"
description: "Invocación de una función global de otro script de Lua mediante CallGlobalFunction y uso de su valor de retorno."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

Un script puede llamar a una función de otro script si vincula el `CVR Lua ClientBehaviour` del receptor en Bound Objects y llama a `CallGlobalFunction("Name", ...)` en él. De esta forma se puede dividir un proyecto más grande en varios scripts pequeños, por ejemplo, varios botones que informan a un mismo controlador. El script receptor solo necesita definir una función global con ese nombre en el nivel superior del script, como `RECEIVE_Touch` en el ejemplo. El juego registra las funciones globales una sola vez, justo después de la primera ejecución del script. Si la función se crea más tarde (por ejemplo, dentro de `Start`), nunca se invoca y el emisor recibe `nil`.

En este ejemplo, un volumen de activación informa a un script contador de cada colisionador que entra en él, y el contador devuelve el número total de entradas. Ambos scripts deben estar en el mismo contenido (avatar, prop o mundo). Lo más sencillo es probarlos en un mundo.

## Configuración [#setup]

1. Crear un GameObject llamado `Counter`, añadirle un `CVR Lua ClientBehaviour` y asignarle el script receptor del ejemplo.
2. Crear un GameObject llamado `Zone` con un `BoxCollider` que tenga activada la casilla Is Trigger, añadirle un `CVR Lua ClientBehaviour` y asignarle el script emisor del ejemplo.
3. Añadir al campo Bound Objects del componente de `Zone` una entrada llamada `OtherScript`, arrastrar `Counter` y usar el botón C para seleccionar su componente `CVRLuaClientBehaviour`.

## Script receptor [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## Script emisor [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## Funcionamiento [#how-it-works]

`CallGlobalFunction` ejecuta de inmediato la función del receptor y devuelve su resultado, de modo que `total` contiene el recuento del receptor. Solo se pueden llamar funciones globales de esta forma. Como `touches` se declara con `local`, el emisor no puede leerlo ni modificarlo, lo que permite mantener privado el estado de un script.

Cuando la llamada no se puede ejecutar, falla sin generar un error en el emisor y devuelve `nil` si el receptor no tiene esa función o si se ha detenido. Si la función del receptor provoca un error, el receptor se detiene y el emisor recibe `nil` y continúa. El tiempo que consume el receptor también cuenta para el límite de un segundo del emisor, de modo que, si el receptor supera un segundo de ejecución, se detiene primero y el emisor se detiene en cuanto ejecuta su siguiente línea. No se pueden invocar de esta forma funciones de evento como `Update` u `OnTriggerEnter`. Si el receptor define esa función, la llamada detiene el receptor y registra un mensaje como `Update is a Game Event function, and can't be manually called!`. Si no la define, el emisor solo recibe `nil`.

Ambos scripts se ejecutan en el mismo cliente y no se envían datos a los demás jugadores. Los otros miembros accesibles mediante una referencia al comportamiento se enumeran en [Comportamiento de Lua](../api/lua-behaviour).

## Prueba [#test-it]

Cuando el jugador entra en la zona, la consola de Lua del menú principal muestra el mensaje del contador bajo el nombre del script receptor y el total bajo el nombre del script emisor. Ambos recuentos aumentan con cada colisionador que entra en la zona.
