---
title: "Génération en jeu du maillage d’un cube oscillant"
description: "Un script de monde qui crée par le code le maillage d’un cube, l’affecte aux composants Mesh Filter et Mesh Collider, puis fait osciller ses sommets."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

Ce script de monde crée entièrement par le code le maillage d’un cube, l’affecte aux composants liés `MeshFilter` et `MeshCollider`, puis fait osciller ses sommets à chaque image. Il montre comment créer un objet Unity depuis Lua et le remplir à l’aide de tableaux de vecteurs et d’indices.

Cet exemple doit être exécuté dans un monde. La création d’un maillage et l’utilisation de `Mesh` ou de `MeshFilter` sont réservées aux scripts de monde. Sur un prop ou un avatar, dès la première ligne qui crée le maillage, l’erreur `Access to constructor (static) .ctor() denied in a PROP object context.` (ou `AVATAR`) est levée et le script s’arrête.

L’oscillation sert uniquement de démonstration. La mise à jour d’un maillage dans la boucle de mise à jour est coûteuse. Dans un monde destiné à une utilisation réelle, générez les maillages une seule fois et laissez-les statiques.

## Configuration [#setup]

1. Dans le monde, créez un GameObject vide et ajoutez-lui un composant `MeshFilter`, un composant `MeshRenderer` doté d’un matériau quelconque et un composant `MeshCollider`.
2. Ajoutez-lui un composant `CVR Lua ClientBehaviour`.
3. Dans Bound Objects, ajoutez `meshFilter` et `meshCollider`. Glissez-y le GameObject et utilisez le bouton C pour sélectionner les composants MeshFilter et MeshCollider, dont le script a directement besoin. Si les références portent sur les GameObjects, modifiez le code pour appeler `GetComponent` sur chacun.
4. Créez un CVR Lua Script contenant le code ci-dessous, puis glissez-le dans le champ Script Asset.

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

## Fonctionnement [#how-it-works]

`UnityEngine.Mesh()` crée un maillage vide qui appartient au monde et est libéré au déchargement de celui-ci. Un maillage contient une liste de positions de sommets, une liste de triangles qui référencent ces positions par leurs indices (trois indices par triangle, à partir de `0` alors que les tables Lua commencent à `1`) et éventuellement des normales. Chaque face possède quatre sommets qui lui sont propres pour que ses normales puissent pointer directement vers l’extérieur. C’est pourquoi un cube nécessite 24 sommets au lieu de 8.

Le script conserve `originalVertices` et calcule les positions à chaque image à partir de ces données, ce qui évite toute dérive de l’oscillation. Une nouvelle affectation de `mesh.vertices` applique les positions calculées au maillage.

Un composant Mesh Collider ne détecte pas les modifications de son maillage. Le script le désactive donc puis le réactive après chaque modification pour reconstruire la forme de collision. Cette reconstruction est la partie coûteuse de la boucle.

Si l’une des deux références de Bound Objects manque, `Script.Destroy` arrête le script avant qu’il échoue sur la première valeur `nil` et retire le composant. Le script disparaît alors de la console Lua. Le message (`No MeshCollider component found!` ou `No MeshFilter component found!`) figure dans `Player.log`, sous forme d’erreur après le préfixe `[Lua]` du script.

## Essai en jeu [#test-it]

Compilez le monde. L’objet affiche un cube qui ondule de haut en bas sur toute sa largeur et avec lequel le joueur entre en collision selon sa forme actuelle. La console Lua du menu principal affiche `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Si le script ne figure pas dans la console Lua, recherchez l’un des deux messages précédents dans `Player.log`.
