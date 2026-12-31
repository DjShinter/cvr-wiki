---
title: "运行时生成网格（摆动的立方体）"
description: "世界脚本通过代码生成立方体网格，将其赋给 Mesh Filter 和 Mesh Collider，并让顶点来回摆动。"
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

此世界脚本完全通过代码生成立方体网格，将其赋给已绑定的 `MeshFilter` 和 `MeshCollider`，再逐帧调整顶点位置，使网格来回摆动。示例展示了如何从 Lua 创建 Unity 对象，并用向量和索引数组填充数据。

此脚本必须在世界中运行。创建网格以及使用 `Mesh` 或 `MeshFilter` 都仅限世界脚本。如果在道具或 avatar 上运行，脚本执行到创建网格的第一行时就会报错 `Access to constructor (static) .ctor() denied in a PROP object context.`（或 `AVATAR`），随后停止运行。

摆动效果仅用于演示。在更新循环中修改网格的开销很大，实际制作世界时，建议只生成一次网格，此后保持网格不变。

## 配置 [#setup]

1. 在世界中创建一个空 GameObject，添加 `MeshFilter`、带有任意材质的 `MeshRenderer` 和 `MeshCollider`。
2. 在该对象上添加 `CVR Lua ClientBehaviour`。
3. 在 Bound Objects 中添加 `meshFilter` 和 `meshCollider` 两个条目。拖入 GameObject 后，通过 C 按钮分别选择 MeshFilter 和 MeshCollider 组件，使脚本能够直接取得这两个组件。如果改为绑定 GameObject，则需要修改代码，对其调用 `GetComponent` 获取组件。
4. 使用下方代码创建 CVR Lua Script，并将脚本拖入 Script Asset 字段。

## 代码 [#code]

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

## 实现原理 [#how-it-works]

`UnityEngine.Mesh()` 会创建一个属于当前世界的空网格，卸载世界时也会清理该网格。网格包含一组顶点位置、一组通过索引引用顶点的三角形（每个三角形有三个索引，从 `0` 开始计数，尽管 Lua 表从 `1` 开始计数），以及可选的法线。每个面都有独立的四个顶点，使法线可以垂直于该面朝外，因此立方体需要 24 个顶点，而非 8 个。

脚本保留 `originalVertices`，每帧都根据其中的原始位置计算当前顶点位置，避免摆动过程中产生累积偏移。再次给 `mesh.vertices` 赋值即可将新的顶点位置应用到网格上。

Mesh Collider 不会自动检测网格的变化，因此脚本在每次修改后都会禁用并重新启用该组件，以重建碰撞形状。重建碰撞形状是这个循环中开销最大的部分。

如果缺少任意一个 Bound Object，`Script.Destroy` 会直接停止脚本并移除脚本组件，避免脚本首次遇到 `nil` 时发生错误。因此，该脚本也不会再显示在 Lua 控制台中。相应的错误消息（`No MeshCollider component found!` 或 `No MeshFilter component found!`）会记录到 `Player.log`，位于脚本的 `[Lua]` 前缀之后。

## 测试 [#test-it]

构建世界后，该对象会显示为一个沿宽度方向呈波浪形上下摆动的立方体。玩家与立方体的碰撞会随其当前形状变化，主菜单中的 Lua 控制台会输出 `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`。如果 Lua 控制台中完全找不到该脚本，在 `Player.log` 中查找上文所列的两条消息。
