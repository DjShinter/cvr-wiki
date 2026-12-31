---
title: "Meshgenerering under kjøring (kube med bevegelige vertekser)"
description: "Et verdensskript som bygger en kubeformet mesh fra kode, tilordner den til Mesh Filter og Mesh Collider og forskyver verteksene."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Dette verdensskriptet bygger meshen til en kube utelukkende fra kode, tilordner den til de bundne komponentene `MeshFilter` og `MeshCollider` og forskyver verteksene for hvert bilde. Eksemplet viser hvordan du oppretter et Unity-objekt fra Lua og fyller det med tabeller med vektorer og indekser.

Skriptet må kjøres som verdensskript. Oppretting av mesher og bruk av `Mesh` eller `MeshFilter` er bare mulig i verdensskript. På en prop eller avatar gir linjen som oppretter meshen, feilen `Access to constructor (static) .ctor() denied in a PROP object context.` (eller `AVATAR`), og skriptet stopper.

Bevegelsen er bare ment som en demonstrasjon. Det er ressurskrevende å oppdatere en mesh i oppdateringsløkken. I en verden som skal brukes i praksis, bør du generere meshene én gang og la dem være statiske.

## Oppsett [#setup]

1. Opprett et tomt GameObject i verdenen, og legg til en `MeshFilter`, en `MeshRenderer` med et valgfritt materiale og en `MeshCollider`.
2. Legg til en `CVR Lua ClientBehaviour` på objektet.
3. Legg til `meshFilter` og `meshCollider` under Bound Objects. Dra inn GameObject-et og bruk C-knappen til å velge henholdsvis Mesh Filter og Mesh Collider, siden skriptet trenger selve komponentene. Hvis du vil binde GameObject-er, endre koden slik at den kaller `GetComponent` på dem.
4. Opprett et CVR Lua Script med koden nedenfor, og dra det til Script Asset.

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

## Virkemåte [#how-it-works]

`UnityEngine.Mesh()` oppretter en tom mesh som tilhører verdenen og fjernes når verdenen lastes ut. En mesh består av en liste med verteksposisjoner, en liste med trekanter som viser til posisjonene med indekser (tre indekser per trekant, med telling fra `0` selv om Lua-tabeller begynner på `1`), og eventuelle normaler. Hver side får fire egne vertekser, slik at normalene kan peke rett ut fra siden. Derfor trenger kuben 24 vertekser i stedet for 8.

Skriptet beholder `originalVertices` og beregner posisjonene for hvert bilde ut fra disse, slik at forskyvningen ikke akkumuleres over tid. Ved å tilordne en ny verdi til `mesh.vertices` oppdaterer skriptet meshen med de nye posisjonene.

En Mesh Collider registrerer ikke endringer i meshen automatisk. Skriptet deaktiverer derfor komponenten etter hver endring og aktiverer den igjen for å bygge opp kollisjonsformen på nytt. Det er denne gjenoppbyggingen som er ressurskrevende i løkken.

Hvis ett av de bundne objektene mangler, stopper `Script.Destroy` skriptet før det feiler på den første `nil`-verdien, og fjerner komponenten, slik at skriptet forsvinner fra Lua-konsollen. Meldingen (`No MeshCollider component found!` eller `No MeshFilter component found!`) vises som en feil i `Player.log` etter skriptets `[Lua]`-prefiks.

## Testing [#test-it]

Bygg verdenen. Objektet viser en kube som bølger opp og ned på tvers av bredden, og du kolliderer med formen kuben har til enhver tid. Lua-konsollen i hovedmenyen viser `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Hvis skriptet mangler helt i Lua-konsollen, se etter en av de to meldingene ovenfor i `Player.log`.
