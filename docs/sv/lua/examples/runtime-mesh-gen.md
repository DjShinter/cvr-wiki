---
title: "Meshgenerering vid körning (svajande kub)"
description: "Ett världsskript som skapar en kubmesh från kod, tilldelar den till Mesh Filter och Mesh Collider och får dess vertexar att svaja."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Världsskriptet skapar en kubmesh helt från kod, tilldelar den till de bundna komponenterna `MeshFilter` och `MeshCollider` och flyttar sedan meshens vertexar varje bildruta så att kuben svajar. Exemplet visar hur ett Unity-objekt skapas från Lua och fylls med arrayer av vektorer och index.

Skriptet måste köras i en värld. Det går bara att skapa meshar och använda `Mesh` och `MeshFilter` i världsskript. På en prop eller avatar ger den första raden som skapar meshen felet `Access to constructor (static) .ctor() denied in a PROP object context.` (eller `AVATAR`) och skriptet stannar.

Kubens rörelse är bara en demonstration. Det är resurskrävande att uppdatera en mesh i uppdateringsloopen. I en färdig värld bör meshar genereras en gång och sedan lämnas oförändrade.

## Konfiguration [#setup]

1. Skapa ett tomt GameObject i världen och lägg till komponenterna `MeshFilter`, `MeshRenderer` med valfritt material och `MeshCollider`.
2. Lägg till en `CVR Lua ClientBehaviour` på objektet.
3. Lägg till posterna `meshFilter` och `meshCollider` under Bound Objects. Dra in objektets GameObject och välj komponenterna Mesh Filter och Mesh Collider med knappen C, eftersom skriptet behöver referenser till själva komponenterna. Om bindningarna i stället ska peka på GameObject, ändra koden så att den anropar `GetComponent` på objekten.
4. Skapa en CVR Lua Script-resurs med koden nedan och dra den till Script Asset.

## Kod [#code]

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

## Funktion [#how-it-works]

`UnityEngine.Mesh()` skapar en tom mesh som tillhör världen och tas bort tillsammans med den. En mesh består av en lista med vertexpositioner, en lista med trianglar som hänvisar till dessa positioner via index (tre index per triangel, räknat från `0` trots att Lua-tabeller räknas från `1`) och eventuellt normaler. Varje sida får fyra egna vertexar så att normalerna kan peka rakt ut från sidan. Därför behöver kuben 24 vertexar i stället för 8.

Skriptet sparar `originalVertices` och beräknar positionerna för varje bildruta utifrån dem, så att kubens rörelse aldrig förskjuts gradvis. En ny tilldelning till `mesh.vertices` uppdaterar positionerna i meshen.

En Mesh Collider-komponent känner inte av ändringar i sin mesh. Skriptet inaktiverar därför komponenten och aktiverar den igen efter varje ändring för att bygga om kollisionsformen. Det är ombyggnaden som är den resurskrävande delen av loopen.

Om någon av posterna under Bound Objects saknas stoppar `Script.Destroy` skriptet innan det stöter på det första `nil`-värdet och tar bort komponenten, så att skriptet inte längre visas i Lua-konsolen. Meddelandet (`No MeshCollider component found!` eller `No MeshFilter component found!`) finns som ett fel i `Player.log` efter skriptets prefix `[Lua]`.

## Testning [#test-it]

Bygg världen. Objektet visas som en kub som rör sig upp och ned i en våg över kubens bredd. Spelaren kolliderar med kubens aktuella form och Lua-konsolen i huvudmenyn visar `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Om skriptet inte alls visas i Lua-konsolen, leta efter något av de två meddelandena ovan i `Player.log`.
