---
title: "Teletransporte desde el agua"
description: "Un script de mundo que teletransporta al jugador local a una posición fija cuando queda totalmente sumergido."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

Este script de mundo teletransporta al jugador local a un punto fijo en cuanto queda completamente sumergido, como en un mundo que devuelve al jugador a la orilla cuando se sumerge en aguas profundas. El ejemplo muestra cómo leer el estado del jugador local en cada fotograma y desplazarlo con `TeleportPlayerTo`.

## Configuración [#setup]

1. Preparar una zona de agua en el mundo en la que se pueda nadar con un componente [Fluid Volume](/cck/components/fluid-volume) del CCK. Sin este componente, el jugador nunca se sumerge.
2. Añadir un `CVR Lua ClientBehaviour` a cualquier GameObject del mundo, por ejemplo, a un objeto vacío llamado `Scripts`.
3. Crear un CVR Lua Script con el código siguiente y arrastrarlo a Script Asset. Sustituir `(0, 10, 0)` por una posición segura del mundo.

## Código [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## Funcionamiento [#how-it-works]

`ImmersionDepth` va de `0` (fuera del agua) a `1` (completamente sumergido) y solo está disponible para el jugador local. Cada jugador ejecuta su propia copia del script de mundo, y cada copia solo puede desplazar a su jugador local. Por tanto, es el cliente de cada jugador el que lo teletransporta.

En este ejemplo, `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` desplaza al jugador de inmediato (sin interpolación), actualiza su estado de apoyo en el suelo en la nueva posición y descarta su velocidad anterior para que deje de hundirse después del teletransporte.

## Uso fuera de un mundo [#use-it-outside-a-world]

Conviene mantener este ejemplo como script de mundo. Los scripts de mundo siempre pueden desplazar al jugador. Un script de avatar o prop puede llamar a la misma función, pero el juego solo aplica el desplazamiento si el mundo permite el vuelo y el ajuste del jugador *move without user input* permite que ese avatar o prop lo desplace (de forma predeterminada, el contenido propio y el de sus amigos). En los demás casos, la llamada no tiene efecto ni genera un error. Las reglas se describen en [Permisos por método](../api/player-api#who-can-call-what).

## Prueba [#test-it]

Tras compilar el mundo, el jugador se lanza al agua y nada hacia abajo hasta quedar completamente sumergido. Aparece en la posición de destino y la consola de Lua del menú principal muestra el mensaje «Teleporting» una vez por teletransporte.
