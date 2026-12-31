---
title: "Impulso con ambos pulgares en alto"
description: "Un script de mundo que impulsa al jugador local hacia arriba cuando hace el gesto del pulgar levantado con ambas manos."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

Este script de mundo lanza al jugador local por los aires cuando hace el gesto del pulgar levantado con ambas manos. Muestra cómo leer los gestos del jugador en `Player.Core`, actuar una sola vez por gesto sin repetir la acción en cada fotograma y desplazar al jugador con `LaunchCharacter`.

## Configuración [#setup]

1. Añadir un `CVR Lua ClientBehaviour` a cualquier GameObject del mundo.
2. Crear un CVR Lua Script con el código siguiente y arrastrarlo a Script Asset.

## Código [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## Funcionamiento [#how-it-works]

`Player.Core` contiene los valores de los parámetros básicos del Animator del jugador. `GestureLeftIdx` y `GestureRightIdx` representan los gestos de cada mano redondeados a números enteros. El valor `2` corresponde al pulgar levantado, y en [Valores de los gestos](../api/player-api#gesture-values) figuran los demás. El script recuerda el estado del fotograma anterior en `wasThumbsUp`, por lo que mantener el gesto solo impulsa al jugador una vez en vez de hacerlo en cada fotograma.

`LaunchCharacter(velocity, overrideVerticalVelocity)` añade la velocidad al movimiento del jugador. Al pasar `true` como segundo argumento, se sustituye la velocidad vertical actual en lugar de sumarle la nueva. Así el salto alcanza la misma altura tanto si el jugador está de pie como si está cayendo. El juego mantiene pegado al suelo al jugador que está de pie sobre él, de modo que `PauseGroundConstraint()` suspende ese ajuste durante 0,1 segundos justo antes del impulso. Cada jugador ejecuta su propia copia del script de mundo y solo recibe su propio impulso.

## Uso fuera de un mundo [#use-it-outside-a-world]

El ejemplo funciona siempre como script de mundo. En un avatar o prop, `LaunchCharacter`, `PauseGroundConstraint` y `AddForce` solo tienen efecto si el mundo permite el vuelo y el ajuste del jugador *move without user input* permite que ese contenido lo desplace. En los demás casos, no hacen nada. Las reglas se describen en [Permisos por método](../api/player-api#who-can-call-what).

## Prueba [#test-it]

Tras compilar el mundo y entrar en él en VR, el jugador hace el gesto del pulgar levantado con ambas manos. El jugador sale disparado hacia arriba una vez. Para repetir el impulso, basta con bajar las manos y volver a hacer el gesto. La consola de Lua del menú principal muestra el mensaje cada vez.
