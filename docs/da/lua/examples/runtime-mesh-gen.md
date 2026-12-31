---
title: "Meshgenerering under kørsel (terning med bevægelige toppunkter)"
description: "Et verdensscript, der opretter et mesh til en terning i kode, tildeler det til Mesh Filter og Mesh Collider og sætter toppunkterne i bevægelse."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Dette verdensscript opretter hele terningens mesh i kode, tildeler meshet til en bundet `MeshFilter` og `MeshCollider` og forskyder derefter toppunkterne frem og tilbage ved hvert billede. Eksemplet viser, hvordan et Lua-script opretter et Unity-objekt og udfylder det med arrays af vektorer og indekser.

Scriptet skal køre i en verden. Oprettelse af mesh og brug af `Mesh` og `MeshFilter` virker kun i verdensscripts. På en prop eller avatar giver den første linje, der opretter meshet, fejlmeddelelsen `Access to constructor (static) .ctor() denied in a PROP object context.` (eller `AVATAR`), og scriptet stopper.

Brug kun bevægelsen som demonstration. Det er ressourcekrævende at opdatere et mesh i opdateringsløkken, så i en verden til almindelig brug bør du oprette hvert mesh én gang og derefter lade det være statisk.

## Opsætning [#setup]

1. Opret et tomt GameObject i verdenen, og tilføj en `MeshFilter`, en `MeshRenderer` med et valgfrit materiale og en `MeshCollider`.
2. Tilføj en `CVR Lua ClientBehaviour` til objektet.
3. Tilføj `meshFilter` og `meshCollider` under Bound Objects. Træk objektet ind, og vælg komponenterne Mesh Filter og Mesh Collider med knappen C, da scriptet skal bruge referencer til selve komponenterne. Hvis du hellere vil binde GameObjects, skal du ændre koden, så den kalder `GetComponent` på objekterne.
4. Opret et CVR Lua Script med koden nedenfor, og træk det ind i Script Asset.

## Kode [#code]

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

`UnityEngine.Mesh()` opretter et tomt mesh, der tilhører verdenen og fjernes sammen med den. Et mesh består af en liste med toppunkternes positioner, en liste med trekanter, der henviser til toppunkterne med indekser (tre indekser pr. trekant, nummereret fra `0`, selv om Lua-tabeller tæller fra `1`), og eventuelt normaler. Hver side får sine egne fire toppunkter, så sidens normaler kan pege vinkelret ud fra fladen. Derfor har terningen brug for 24 toppunkter frem for 8.

Scriptet beholder `originalVertices` og beregner toppunkternes positioner ved hvert billede ud fra de oprindelige positioner, så bevægelsen ikke gradvist forskydes. Når scriptet tildeler `mesh.vertices` igen, får meshet de nye positioner.

En Mesh Collider registrerer ikke automatisk ændringer i meshet. Scriptet slår derfor komponenten fra og til igen efter hver ændring, så kollisionsformen gendannes. Gendannelsen er den ressourcekrævende del af løkken.

Hvis en af posterne i Bound Objects mangler, stopper `Script.Destroy` scriptet, før det kan fejle på den første `nil`-værdi, og fjerner komponenten, så scriptet ikke længere vises i Lua-konsollen. Meddelelsen (`No MeshCollider component found!` eller `No MeshFilter component found!`) står som en fejl i `Player.log` efter scriptets præfiks `[Lua]`.

## Test [#test-it]

Byg verdenen. Objektet viser en terning, der bølger op og ned på tværs af sin bredde. Spilleren kolliderer med terningens aktuelle form, og Lua-konsollen i hovedmenuen viser `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Hvis scriptet slet ikke vises i Lua-konsollen, skal du søge efter en af de to ovenstående meddelelser i `Player.log`.
