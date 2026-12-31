---
title: "Mesh-Erzeugung zur Laufzeit (Würfel mit beweglichen Eckpunkten)"
description: "Ein Weltskript erzeugt ein Würfelmesh aus Code, weist es einem Mesh Filter und einem Mesh Collider zu und verschiebt die Eckpunkte."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Dieses Weltskript erzeugt ein Würfelmesh vollständig aus Code, weist es den gebundenen Komponenten `MeshFilter` und `MeshCollider` zu und verschiebt seine Eckpunkte in jedem Frame. Das Beispiel zeigt, wie sich aus Lua ein Unity-Objekt erzeugen und mit Arrays aus Vektoren und Indizes füllen lässt.

Das Beispiel muss als Weltskript ausgeführt werden. Meshes lassen sich nur in Weltskripten erzeugen und nur dort können `Mesh` und `MeshFilter` verwendet werden. Auf einem Prop oder Avatar löst bereits die Zeile, die das Mesh erzeugt, den Fehler `Access to constructor (static) .ctor() denied in a PROP object context.` (beziehungsweise `AVATAR`) aus und das Skript stoppt.

Die Bewegung der Eckpunkte dient ausschließlich der Veranschaulichung. Da die Aktualisierung eines Meshes in der Update-Schleife viel Rechenzeit kostet, sollten Meshes in einer Welt einmal erzeugt und anschließend unverändert verwendet werden.

## Einrichtung [#setup]

1. In der Welt ein leeres GameObject erstellen und einen `MeshFilter`, einen `MeshRenderer` mit einem beliebigen Material sowie einen `MeshCollider` hinzufügen.
2. Dem GameObject ein `CVR Lua ClientBehaviour` hinzufügen.
3. Unter Bound Objects die Einträge `meshFilter` und `meshCollider` hinzufügen. Das GameObject in die Einträge ziehen und über die Schaltfläche C die Komponenten Mesh Filter und Mesh Collider auswählen, da das Skript die Komponenten selbst benötigt. Bei einer Bindung der GameObjects muss der Code so angepasst werden, dass er deren Komponenten mit `GetComponent` abruft.
4. Ein CVR Lua Script mit dem folgenden Code erstellen und in Script Asset ziehen.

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

## Funktionsweise [#how-it-works]

`UnityEngine.Mesh()` erzeugt ein leeres Mesh, das zur Welt gehört und beim Entladen der Welt entfernt wird. Ein Mesh enthält eine Liste mit Eckpunktpositionen, eine Liste von Dreiecken, deren Indizes auf diese Positionen verweisen (drei Indizes pro Dreieck, beginnend bei `0`, obwohl Lua-Tabellen bei `1` beginnen), und optional Normalen. Jede Würfelfläche erhält vier eigene Eckpunkte, damit ihre Normalen senkrecht nach außen zeigen können. Deshalb benötigt ein Würfel 24 statt 8 Eckpunkte.

Das Skript bewahrt die ursprünglichen Positionen in `originalVertices` auf und berechnet daraus die Positionen für jeden Frame. So summieren sich die Verschiebungen im Laufe der Zeit nicht auf. Durch die erneute Zuweisung an `mesh.vertices` werden die neuen Positionen auf das Mesh übertragen.

Ein Mesh Collider erkennt Änderungen an seinem Mesh nicht selbstständig. Das Skript deaktiviert und reaktiviert ihn daher nach jeder Änderung, damit die Kollisionsform neu aufgebaut wird. Dieser Neuaufbau ist der rechenintensive Teil der Schleife.

Fehlt eines der gebundenen Objekte, beendet `Script.Destroy` das Skript, bevor ein Fehler beim ersten Zugriff auf `nil` entstehen kann, und entfernt die Komponente. Dadurch erscheint das Skript auch nicht mehr in der Lua-Konsole. Die Meldung (`No MeshCollider component found!` oder `No MeshFilter component found!`) steht in `Player.log` als Fehler hinter dem Skriptpräfix `[Lua]`.

## Überprüfung im Spiel [#test-it]

Nach dem Erstellen des Welt-Builds zeigt das Objekt einen Würfel, dessen Oberfläche sich über seine Breite wellenförmig auf und ab bewegt. Die Kollision entspricht der jeweils aktuellen Form. In der Lua-Konsole im Main Menu erscheint `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Fehlt das Skript gänzlich in der Lua-Konsole, lässt sich in `Player.log` nach einer der beiden oben genannten Fehlermeldungen suchen.
