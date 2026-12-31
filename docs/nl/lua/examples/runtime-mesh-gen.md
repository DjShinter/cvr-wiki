---
title: "Meshgeneratie tijdens het uitvoeren (wiebelende kubus)"
description: "Een wereldscript dat een kubusmesh via code genereert, deze aan een Mesh Filter en Mesh Collider toewijst en de hoekpunten laat wiebelen."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Dit wereldscript genereert een kubusmesh volledig via code, wijst deze toe aan een gekoppelde `MeshFilter` en `MeshCollider` en laat de hoekpunten vervolgens elk frame wiebelen. Het voorbeeld laat zien hoe Lua een Unity-object aanmaakt en vult met arrays van vectoren en indices.

Het voorbeeld moet als wereldscript worden uitgevoerd. Een mesh aanmaken en de typen `Mesh` en `MeshFilter` gebruiken is alleen mogelijk in wereldscripts. Op een prop of avatar stopt het script bij de regel die de mesh aanmaakt met de foutmelding `Access to constructor (static) .ctor() denied in a PROP object context.` (of `AVATAR`).

De beweging dient uitsluitend ter demonstratie. Een mesh bijwerken in de updatelus kost veel rekenkracht. Genereer meshes in een wereld bij voorkeur eenmaal en laat ze daarna statisch.

## Configuratie [#setup]

1. Maak een leeg GameObject aan in de wereld en voeg een `MeshFilter`, een `MeshRenderer` met een willekeurig materiaal en een `MeshCollider` toe.
2. Voeg aan dit object een `CVR Lua ClientBehaviour` toe.
3. Voeg onder Bound Objects de koppelingen `meshFilter` en `meshCollider` toe. Sleep het GameObject naar beide koppelingen en selecteer met de knop C respectievelijk de Mesh Filter en de Mesh Collider. Het script heeft de componenten zelf nodig. Pas bij een rechtstreekse koppeling met GameObjects de code aan om daarop `GetComponent` aan te roepen.
4. Maak een CVR Lua Script aan met de onderstaande code en sleep het naar Script Asset.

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

## Werking [#how-it-works]

`UnityEngine.Mesh()` maakt een lege mesh aan die bij de wereld hoort en bij het verlaten daarvan wordt opgeruimd. Een mesh bestaat uit een lijst met posities van hoekpunten, een lijst met driehoeken die via indices naar die posities verwijzen (drie indices per driehoek, beginnend bij `0`, hoewel Lua-tabellen bij `1` beginnen) en optionele normaalvectoren. Elk vlak krijgt vier eigen hoekpunten, zodat de normaalvectoren loodrecht naar buiten kunnen wijzen. Daarom heeft de kubus 24 hoekpunten nodig in plaats van 8.

Het script bewaart `originalVertices` en berekent elk frame de posities op basis daarvan, zodat de beweging niet steeds verder afwijkt. Opnieuw toewijzen van `mesh.vertices` werkt de posities in de mesh bij.

Een meshcollider merkt wijzigingen in de mesh niet automatisch op. Het script schakelt de collider daarom na iedere wijziging uit en weer in om de botsingsvorm opnieuw op te bouwen. Vooral die herberekening kost veel rekenkracht.

Als een van de twee Bound Objects ontbreekt, stopt `Script.Destroy` het script voordat de eerste `nil` tot een fout leidt. De component wordt verwijderd, zodat het script uit de Lua-console verdwijnt. De melding (`No MeshCollider component found!` of `No MeshFilter component found!`) staat als fout in `Player.log` achter het voorvoegsel `[Lua]` van het script.

## Testen [#test-it]

Bouw de wereld. Het object toont een kubus die over de breedte in een golf op en neer beweegt. De speler botst tegen de actuele vorm van de kubus. In de Lua-console in het hoofdmenu verschijnt `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Staat het script helemaal niet in de Lua-console, zoek dan in `Player.log` naar een van de twee bovenstaande foutmeldingen.
