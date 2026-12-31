---
title: "Pagbuo ng mesh sa runtime (umaalong cube)"
description: "World script na bumubuo ng mesh ng cube mula sa code, nag-a-assign nito sa Mesh Filter at Mesh Collider at nagpapagalaw sa mga vertex nito."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Binubuo ng world script na ito ang buong mesh ng cube mula sa code, ina-assign ito sa naka-bind na `MeshFilter` at `MeshCollider`, saka ginagalaw ang mga vertex nito sa bawat frame. Ipinapakita rito kung paano gumawa ng Unity object mula sa Lua at punan ito ng mga array ng vector at index.

Kailangang world script ito. Sa world script lamang puwedeng gumawa ng mesh at gumamit ng `Mesh` o `MeshFilter`. Sa prop o avatar, maglalabas ng error na `Access to constructor (static) .ctor() denied in a PROP object context.` (o `AVATAR`) ang unang linya na gumagawa ng mesh at titigil ang script.

Para lamang sa demonstrasyon ang pag-alon. Mabigat sa pagproseso ang pag-update ng mesh sa update loop. Sa world na aktuwal na gagamitin, buuin nang isang beses ang mga mesh at panatilihing static ang mga ito.

## Pag-set up [#setup]

1. Gumawa ng walang lamang GameObject sa world at dagdagan ito ng `MeshFilter`, `MeshRenderer` na may anumang material, at `MeshCollider`.
2. Magdagdag dito ng `CVR Lua ClientBehaviour`.
3. Sa Bound Objects, idagdag ang `meshFilter` at `meshCollider`. I-drag ang GameObject at gamitin ang C button upang piliin ang mga component na MeshFilter at MeshCollider, dahil ang mismong mga component ang kailangan ng script, hindi ang GameObject. Kung mga GameObject ang gustong i-bind, baguhin ang code upang tawagin ang `GetComponent` sa mga ito.
4. Gumawa ng CVR Lua Script gamit ang code sa ibaba at i-drag ito sa Script Asset.

## Code [#code]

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

## Pag-andar ng script [#how-it-works]

Gumagawa ang `UnityEngine.Mesh()` ng mesh na wala pang laman, na nakalaan sa world at kasabay nitong inaalis. Ang mesh ay binubuo ng listahan ng mga posisyon ng vertex, listahan ng mga triangle na tumutukoy sa mga vertex sa pamamagitan ng index (tatlong index bawat triangle, nagsisimula sa `0` kahit nagsisimula sa `1` ang mga table sa Lua), at mga optional na normal. May sariling apat na vertex ang bawat face upang maituro nang diretso palabas ang mga normal nito. Kaya 24 na vertex ang kailangan ng cube sa halip na 8.

Pinananatili ng script ang `originalVertices` at mula rito kinakalkula ang mga posisyon sa bawat frame, upang hindi unti-unting lumihis ang pag-alon. Kapag muling itinakda ang `mesh.vertices`, inilalapat sa mesh ang mga bagong posisyon.

Hindi awtomatikong nakikita ng mesh collider ang mga pagbabago sa mesh nito, kaya dini-disable at muling ine-enable ito ng script pagkatapos ng bawat pagbabago upang buuin muli ang hugis para sa collision. Ang muling pagbuong iyon ang mabigat na bahagi ng loop.

Kung may kulang na Bound Object, pinatitigil ng `Script.Destroy` ang script bago pa ito pumalya sa unang `nil` at inaalis ang component, kaya hindi na makikita ang script sa Lua console. Nasa `Player.log` ang mensahe nito (`No MeshCollider component found!` o `No MeshFilter component found!`) bilang error kasunod ng prefix na `[Lua]` ng script.

## Pagsubok [#test-it]

I-build ang world. Makikita sa object ang isang cube na umaalon pataas at pababa sa buong lapad nito. Ang kasalukuyang hugis nito ang ginagamit sa collision sa manlalaro, at ipapakita sa Lua console sa Main Menu ang `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Kung wala sa listahan ng Lua console ang script, hanapin sa `Player.log` ang isa sa dalawang mensahe sa itaas.
