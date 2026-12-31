---
title: "Generación de mallas durante la ejecución (cubo oscilante)"
description: "Un script de mundo que crea por código la malla de un cubo, la asigna a los componentes Mesh Filter y Mesh Collider y hace oscilar sus vértices."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Este script de mundo genera íntegramente por código la malla de un cubo, la asigna a los componentes vinculados `MeshFilter` y `MeshCollider` y hace oscilar sus vértices en cada fotograma. Muestra cómo crear un objeto de Unity desde Lua y rellenarlo con arreglos de vectores e índices.

Debe ejecutarse como script de mundo. La creación de mallas y el uso de `Mesh` o `MeshFilter` solo están permitidos en scripts de mundo. En un prop o avatar, la primera línea que crea la malla provoca el error `Access to constructor (static) .ctor() denied in a PROP object context.` (o `AVATAR`) y el script se detiene.

La oscilación sirve únicamente como demostración. Actualizar una malla en cada iteración del bucle de actualización resulta costoso, por lo que en un mundo real conviene generar las mallas una sola vez y mantenerlas estáticas.

## Configuración [#setup]

1. Crear un GameObject vacío en el mundo y añadir un `MeshFilter`, un `MeshRenderer` con cualquier material y un `MeshCollider`.
2. Añadirle un `CVR Lua ClientBehaviour`.
3. Añadir `meshFilter` y `meshCollider` en Bound Objects. Arrastrar el GameObject y usar el botón C para seleccionar los componentes Mesh Filter y Mesh Collider, ya que el script necesita referencias a los componentes. Si se prefiere vincular los GameObjects, hay que modificar el código para llamar a `GetComponent` en ellos.
4. Crear un CVR Lua Script con el código siguiente y arrastrarlo a Script Asset.

## Código [#code]

```lua

UnityEngine = require "UnityEngine"

-- Variables to store mesh data
local mesh = nil
local meshCollider = nil
local vertices = nil
local originalVertices = nil

-- Configurable parameters
local wobbleStrength = 0.5
local wobbleSpeed = 2.0

function Start()

    -- Save a reference of our mesh collider, so we can force it to update
    meshCollider = BoundObjects.meshCollider

    if not meshCollider then
        Script.Destroy("No MeshCollider component found!")
        return
    end
    
    local meshFilter = BoundObjects.meshFilter
    
    if not meshFilter then
        Script.Destroy("No MeshFilter component found!")
        return
    end

    -- Create an empty mesh
    mesh = UnityEngine.Mesh()
    
    -- Create cube vertices (24 vertices, 4 for each face)
    vertices = {
        -- Front face
        UnityEngine.NewVector3(-0.5, -0.5,  0.5),  -- Bottom Left
        UnityEngine.NewVector3( 0.5, -0.5,  0.5),  -- Bottom Right
        UnityEngine.NewVector3( 0.5,  0.5,  0.5),  -- Top Right
        UnityEngine.NewVector3(-0.5,  0.5,  0.5),  -- Top Left
        
        -- Right face
        UnityEngine.NewVector3( 0.5, -0.5,  0.5),  -- Bottom Left
        UnityEngine.NewVector3( 0.5, -0.5, -0.5),  -- Bottom Right
        UnityEngine.NewVector3( 0.5,  0.5, -0.5),  -- Top Right
        UnityEngine.NewVector3( 0.5,  0.5,  0.5),  -- Top Left
        
        -- Back face
        UnityEngine.NewVector3( 0.5, -0.5, -0.5),  -- Bottom Left
        UnityEngine.NewVector3(-0.5, -0.5, -0.5),  -- Bottom Right
        UnityEngine.NewVector3(-0.5,  0.5, -0.5),  -- Top Right
        UnityEngine.NewVector3( 0.5,  0.5, -0.5),  -- Top Left
        
        -- Left face
        UnityEngine.NewVector3(-0.5, -0.5, -0.5),  -- Bottom Left
        UnityEngine.NewVector3(-0.5, -0.5,  0.5),  -- Bottom Right
        UnityEngine.NewVector3(-0.5,  0.5,  0.5),  -- Top Right
        UnityEngine.NewVector3(-0.5,  0.5, -0.5),  -- Top Left
        
        -- Top face
        UnityEngine.NewVector3(-0.5,  0.5,  0.5),  -- Bottom Left
        UnityEngine.NewVector3( 0.5,  0.5,  0.5),  -- Bottom Right
        UnityEngine.NewVector3( 0.5,  0.5, -0.5),  -- Top Right
        UnityEngine.NewVector3(-0.5,  0.5, -0.5),  -- Top Left
        
        -- Bottom face
        UnityEngine.NewVector3(-0.5, -0.5, -0.5),  -- Bottom Left
        UnityEngine.NewVector3( 0.5, -0.5, -0.5),  -- Bottom Right
        UnityEngine.NewVector3( 0.5, -0.5,  0.5),  -- Top Right
        UnityEngine.NewVector3(-0.5, -0.5,  0.5)   -- Top Left
    }
    
    -- Create triangles (faces)
    local triangles = {
        -- Front face
        0, 1, 2,  0, 2, 3,
        -- Right face
        4, 5, 6,  4, 6, 7,
        -- Back face
        8, 9, 10, 8, 10, 11,
        -- Left face
        12, 13, 14, 12, 14, 15,
        -- Top face
        16, 17, 18, 16, 18, 19,
        -- Bottom face
        20, 21, 22, 20, 22, 23
    }
    
    -- Create normals (pointing outward)
    local normals = {
        -- Front face normals (pointing forward)
        UnityEngine.NewVector3(0, 0, 1),
        UnityEngine.NewVector3(0, 0, 1),
        UnityEngine.NewVector3(0, 0, 1),
        UnityEngine.NewVector3(0, 0, 1),
        
        -- Right face normals (pointing right)
        UnityEngine.NewVector3(1, 0, 0),
        UnityEngine.NewVector3(1, 0, 0),
        UnityEngine.NewVector3(1, 0, 0),
        UnityEngine.NewVector3(1, 0, 0),
        
        -- Back face normals (pointing back)
        UnityEngine.NewVector3(0, 0, -1),
        UnityEngine.NewVector3(0, 0, -1),
        UnityEngine.NewVector3(0, 0, -1),
        UnityEngine.NewVector3(0, 0, -1),
        
        -- Left face normals (pointing left)
        UnityEngine.NewVector3(-1, 0, 0),
        UnityEngine.NewVector3(-1, 0, 0),
        UnityEngine.NewVector3(-1, 0, 0),
        UnityEngine.NewVector3(-1, 0, 0),
        
        -- Top face normals (pointing up)
        UnityEngine.NewVector3(0, 1, 0),
        UnityEngine.NewVector3(0, 1, 0),
        UnityEngine.NewVector3(0, 1, 0),
        UnityEngine.NewVector3(0, 1, 0),
        
        -- Bottom face normals (pointing down)
        UnityEngine.NewVector3(0, -1, 0),
        UnityEngine.NewVector3(0, -1, 0),
        UnityEngine.NewVector3(0, -1, 0),
        UnityEngine.NewVector3(0, -1, 0)
    }
    
    -- Store original vertices positions
    originalVertices = {}
    for i = 1, #vertices do
        originalVertices[i] = UnityEngine.NewVector3(vertices[i].x, vertices[i].y, vertices[i].z)
    end
    
    -- Set the mesh data
    mesh.vertices = vertices
    mesh.triangles = triangles
    mesh.normals = normals

    -- Assign the created mesh instance, to both the mesh filter and mesh collider
    meshFilter.mesh = mesh
    meshCollider.sharedMesh = mesh
    
    print("Cube Mesh created and Wobble initialized successfully! Vertice Count: " .. tostring(#vertices))
    
end

function Update()
    if not mesh or not originalVertices then return end
    
    -- Update vertices using original positions
    for i = 1, #vertices do
        local originalVertex = originalVertices[i]
        
        -- Calculate wobble based on original position
        local wobble = math.sin(UnityEngine.Time.time * wobbleSpeed + originalVertex.x) * wobbleStrength
        
        -- Create new vertex position based on original position
        vertices[i] = UnityEngine.NewVector3(
            originalVertex.x,
            originalVertex.y + wobble,
            originalVertex.z
        )
    end
    
    -- Apply vertices to mesh
    mesh.vertices = vertices

    -- Force mesh collider to update
    -- We need to do this to force the collider to update with the mesh changes
    meshCollider.enabled = false
    meshCollider.enabled = true
end

```

## Funcionamiento [#how-it-works]

`UnityEngine.Mesh()` crea una malla vacía que pertenece al mundo y se elimina junto con él. Una malla consta de una lista de posiciones de vértices, una lista de triángulos que hacen referencia a esas posiciones mediante índices (tres índices por triángulo, empezando por `0` aunque las tablas de Lua empiecen por `1`) y, opcionalmente, las normales. Cada cara dispone de cuatro vértices propios para que sus normales apunten directamente hacia afuera. Por eso un cubo necesita 24 vértices en lugar de 8.

El script conserva `originalVertices` y calcula las posiciones de cada fotograma a partir de esos vértices, de modo que la oscilación no sufre desplazamientos acumulativos. Al volver a asignar `mesh.vertices`, las nuevas posiciones se aplican a la malla.

El componente Mesh Collider no detecta las modificaciones de su malla, por lo que el script lo desactiva y lo vuelve a activar tras cada cambio para reconstruir la forma de colisión. Esta reconstrucción es la operación más costosa del bucle.

Si falta cualquiera de los objetos de Bound Objects, `Script.Destroy` detiene el script antes de que falle al encontrar el primer `nil` y elimina el componente, por lo que el script deja de aparecer en la consola de Lua. El mensaje correspondiente (`No MeshCollider component found!` o `No MeshFilter component found!`) aparece en `Player.log` como un error tras el prefijo `[Lua]` del script.

## Prueba [#test-it]

Tras compilar el mundo, el objeto muestra un cubo que se ondula de arriba abajo a lo largo de su anchura. El jugador colisiona con la forma que tiene el cubo en cada momento, y la consola de Lua del menú principal muestra `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Si el script no aparece en la consola de Lua, conviene buscar en `Player.log` alguno de los dos mensajes anteriores.
