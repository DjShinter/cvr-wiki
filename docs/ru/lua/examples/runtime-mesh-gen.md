---
title: "Создание меша во время выполнения (деформируемый куб)"
description: "Скрипт мира программно строит меш куба, передаёт его компонентам Mesh Filter и Mesh Collider и смещает его вершины."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Этот скрипт мира строит меш куба целиком программно, назначает его привязанным компонентам `MeshFilter` и `MeshCollider`, а затем в каждом кадре смещает вершины. В примере показано, как создать объект Unity из Lua и заполнить его массивами векторов и индексов.

Создавать меши и работать с `Mesh` или `MeshFilter` можно только в скриптах мира. На предмете или аватаре первая же строка, создающая меш, приводит к ошибке `Access to constructor (static) .ctor() denied in a PROP object context.` (или `AVATAR`), после чего скрипт останавливается.

Покадровая деформация служит лишь для демонстрации. Обновление меша в каждом кадре требует значительных ресурсов, поэтому при разработке мира лучше создавать меши один раз и оставлять их неизменными.

## Настройка [#setup]

1. Создайте в мире пустой игровой объект и добавьте на него `MeshFilter`, `MeshRenderer` с любым материалом и `MeshCollider`.
2. Добавьте на него `CVR Lua ClientBehaviour`.
3. Добавьте в список Bound Objects записи `meshFilter` и `meshCollider`. Перетащите в них игровой объект и кнопкой C выберите соответствующие компоненты MeshFilter и MeshCollider, поскольку скрипту нужны сами компоненты. Если удобнее привязать игровые объекты, измените код так, чтобы он получал их компоненты вызовом `GetComponent`.
4. Создайте CVR Lua Script с приведённым ниже кодом и перетащите скрипт в поле Script Asset.

## Код [#code]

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

## Работа скрипта [#how-it-works]

Вызов `UnityEngine.Mesh()` создаёт пустой меш, который принадлежит миру и удаляется вместе с ним. Меш состоит из списка координат вершин, списка треугольников со ссылками на эти вершины (три индекса на треугольник, причём отсчёт начинается с `0`, хотя в таблицах Lua он начинается с `1`) и необязательных нормалей. У каждой грани четыре отдельные вершины, чтобы её нормали были направлены строго наружу, поэтому кубу нужны 24 вершины вместо 8.

Скрипт хранит `originalVertices` и в каждом кадре вычисляет положения вершин относительно исходных координат, поэтому смещение не накапливается. Повторная запись в `mesh.vertices` обновляет координаты вершин меша.

Компонент Mesh Collider не учитывает изменения своего меша автоматически. Поэтому после каждого изменения скрипт отключает и снова включает компонент, чтобы перестроить форму коллайдера. Именно перестроение коллайдера требует больше всего ресурсов в этом цикле.

Если одна из привязок в списке Bound Objects отсутствует, `Script.Destroy` останавливает скрипт до возникновения ошибки при обращении к первому `nil` и удаляет компонент. Скрипт пропадает из консоли Lua. Сообщение (`No MeshCollider component found!` или `No MeshFilter component found!`) записывается в `Player.log` как ошибка после префикса скрипта `[Lua]`.

## Проверка [#test-it]

Соберите мир. На объекте появится куб, поверхность которого колеблется вверх и вниз волной по всей ширине. Игрок при столкновениях взаимодействует с текущей формой куба, а в консоли Lua в главном меню появляется сообщение `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Если скрипта совсем нет в консоли Lua, найдите в `Player.log` одно из двух указанных выше сообщений об ошибке.
