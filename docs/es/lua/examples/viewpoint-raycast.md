---
title: "Lanzamiento de un rayo desde el punto de vista"
description: "Un script de avatar que lanza un rayo desde el punto de vista de quien lo lleva y detecta impactos en las capas de agua y de jugadores remotos."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

Este script de avatar lanza un rayo en la dirección en la que mira quien lleva el avatar e indica en el registro con qué colisiona. Muestra cómo construir una máscara de capas a partir de `CVR.CVRLayers`, cómo devuelve `Physics.Raycast` la información del impacto y cómo puede un script comprobar dónde se ejecuta y eliminarse si no está en el contexto adecuado.

El rayo solo detecta jugadores remotos y la capa de agua. Únicamente se lanza mientras el parámetro básico `Toggle` del jugador vale `1`. Para ajustar este valor, se abre Quick Menu, se accede a Emotes & Toggles y se pulsa `State 1` en Toggles, el segundo botón (el avatar puede tener otro nombre para ese botón, véase [Ranuras de estados seleccionables](/avatars/override-slots-and-layers#toggle-slots)). `Default` restablece el valor a `0`. En modo Desktop también se puede cambiar mediante las teclas asignadas a Toggles.

## Configuración [#setup]

1. Añadir un `CVR Lua ClientBehaviour` a cualquier GameObject del avatar y mantener activada la casilla «Run only for Avatar's Wearer».
2. Crear un CVR Lua Script con el código siguiente y arrastrarlo a Script Asset.
3. Subir el avatar.

## Código [#code]

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## Funcionamiento [#how-it-works]

`Start` comprueba `RunningInAvatar` y `IsWornByMe` y llama a `Script.Destroy` con el motivo si cualquiera de los dos valores es falso. Con la casilla de ejecución activada, solo quien lleva el avatar ejecuta el script. Las comprobaciones evitan que funcione si alguien lo copia a un prop o desactiva la casilla. `Script.Destroy` escribe su mensaje en `Player.log` como un error y elimina el script, que también desaparece de la consola de Lua. El motivo de su eliminación se puede consultar en `Player.log`.

Las máscaras de capas son números con un bit por capa. `bit32.lshift(1, layer)` crea la máscara de una capa y `bit32.bor` combina dos máscaras. `CVR.CVRLayers.PlayerNetwork` es la capa de los jugadores remotos.

A partir de un punto de origen y una dirección, `UnityEngine.Physics.Raycast` recibe la distancia, la máscara de capas y la opción que indica si debe detectar los activadores, y devuelve dos valores, `true` o `false` y la información del impacto con `point`, `normal` y `distance`. Limitar los lanzamientos a uno cada 200 fotogramas facilita la lectura del registro. En un script real, se lanzaría el rayo cuando fuera necesario conocer el resultado.

## Salida esperada [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

Para probarlo, el jugador se pone el avatar, pulsa `State 1` en Toggles, en la página Emotes & Toggles de Quick Menu, y mira hacia otro jugador o hacia el agua. La consola de Lua del menú principal muestra las líneas anteriores correspondientes al script. El script nunca se inicia en los clientes de los demás jugadores, ya que solo se ejecuta para quien lleva el avatar.
