---
title: "Cubo inquieto"
description: "Script de prop que hace girar un cubo en torno a un eje aleatorio y lo desplaza a un punto cercano elegido al azar cada 10 segundos."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Este prop gira en torno a un eje aleatorio y, cada 10 segundos, salta a un punto elegido al azar cerca de su posición inicial y cambia de eje. Fue el primer caso de prueba del equipo de scripting y sirve para ilustrar la estructura básica de la mayoría de los scripts: preparar el estado en `Start` y después modificar ligeramente la transformación del propio objeto en cada fotograma mediante `Update`.

## Configuración [#setup]

1. Crear un cubo y añadirle un componente `CVR Spawnable` para que el cubo sea la raíz del prop.
2. Añadir un componente `CVR Lua ClientBehaviour` al mismo cubo. Dejar activada la opción «Run only for Prop's Spawner».
3. Crear un CVR Lua Script llamado `funnycube.lua` con el código siguiente y arrastrarlo al campo Script Asset.
4. Subir el cubo como prop.

## Código [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## Funcionamiento [#how-it-works]

Como el componente se encuentra en la raíz del prop, `transform` corresponde al prop entero. El script puede moverlo porque forma parte de su propio contenido. Si el componente se coloca en un objeto hijo, solo se mueve ese objeto.

`transform.position` es un valor y, al leerlo, se obtiene una copia. Por eso `originalPosition` conserva el punto de partida mientras el cubo se mueve. Los vectores admiten los operadores `+` y `*`, por lo que la nueva posición se calcula sumando a la inicial un desplazamiento aleatorio dentro de una esfera de 1 m, y la rotación de cada fotograma se calcula multiplicando el eje por los grados de giro correspondientes a ese fotograma.

Todas las variables son `local` salvo `UnityEngine`, y las funciones de eventos también quedan fuera del ámbito local para que el juego pueda encontrarlas. Así se evita que otros scripts lean o modifiquen el estado del cubo.

Las versiones anteriores de este ejemplo llamaban a `ForceUpdate()` en el componente `CVRSpawnable` del prop en cada fotograma para forzar su sincronización. En la versión actual del juego, esta llamada no tiene efecto y se conserva únicamente para que los scripts antiguos sigan cargándose, por lo que se ha omitido.

## Pruebas [#test-it]

Al generar el prop, este empieza a girar y salta cada 10 segundos. La consola de Lua del menú principal muestra `print: Funny Cube started` para `funnycube`.

Como la opción «Run only for Prop's Spawner» está activada, solo el cliente de quien genera el prop ejecuta el script, pero todos ven moverse el cubo. Ese cliente mueve la raíz del prop y la sincronización de posición del prop transmite cada giro y salto a los demás jugadores. Para comprobarlo, se puede pedir a un amigo que observe el prop. En scripts de este tipo conviene mantener activada esa opción. Si se desactiva, la copia del script de cada jugador mueve el mismo prop sincronizado con sus propios valores aleatorios y las copias sobrescriben continuamente los cambios de las demás.
