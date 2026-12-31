---
title: "Geração de malha em tempo de execução (cubo oscilante)"
description: "Um script de mundo gera por código a malha de um cubo, atribui a malha ao Mesh Filter e ao Mesh Collider e faz os vértices oscilarem."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

O script de mundo gera a malha de um cubo inteiramente por código, atribui a malha ao `MeshFilter` e ao `MeshCollider` vinculados e faz os vértices oscilarem a cada quadro. O exemplo mostra como criar um objeto do Unity a partir de Lua e preenchê-lo com arrays de vetores e índices.

O script precisa pertencer a um mundo. Tanto a criação de malhas quanto o uso de `Mesh` ou `MeshFilter` estão restritos a scripts de mundo. Em um prop ou avatar, a linha que cria a malha gera o erro `Access to constructor (static) .ctor() denied in a PROP object context.` (ou `AVATAR`) e o script deixa de ser executado.

Use a oscilação apenas como demonstração. Atualizar uma malha no loop de atualização tem um custo alto. No conteúdo final de um mundo, gere as malhas uma única vez e mantenha-as estáticas.

## Configuração [#setup]

1. No mundo, crie um GameObject vazio e adicione um `MeshFilter`, um `MeshRenderer` com qualquer material e um `MeshCollider`.
2. Adicione um `CVR Lua ClientBehaviour` ao mesmo objeto.
3. Em Bound Objects, adicione `meshFilter` e `meshCollider`. Arraste o GameObject para as entradas e use o botão C para selecionar os componentes MeshFilter e MeshCollider, pois o script precisa dos componentes em vez do GameObject. Se optar por vincular os GameObjects, altere o código para chamar `GetComponent` neles.
4. Crie um CVR Lua Script com o código abaixo e arraste-o para Script Asset.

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

## Funcionamento [#how-it-works]

`UnityEngine.Mesh()` cria uma malha vazia que pertence ao mundo e é descartada junto com ele. Uma malha contém uma lista de posições dos vértices, uma lista de triângulos que referenciam essas posições por índice (três índices por triângulo, a partir de `0`, embora as tabelas Lua comecem em `1`) e, opcionalmente, normais. Cada face tem quatro vértices próprios para que as normais apontem diretamente para fora. Por isso, o cubo precisa de 24 vértices em vez de 8.

O script conserva as posições originais em `originalVertices` e calcula as posições de cada quadro a partir delas, o que evita o acúmulo de deslocamentos ao longo da oscilação. A atribuição de `mesh.vertices` a cada quadro aplica as novas posições à malha.

Como o Mesh Collider não detecta alterações na própria malha, o script desativa e reativa o componente após cada alteração para reconstruir a forma de colisão. É essa reconstrução que mais custa em termos de desempenho no loop.

Se faltar qualquer um dos objetos vinculados em Bound Objects, `Script.Destroy` encerra o script antes que ele falhe ao acessar o primeiro `nil` e remove o componente. Por isso, o script deixa de aparecer no console Lua. A mensagem (`No MeshCollider component found!` ou `No MeshFilter component found!`) fica registrada em `Player.log` como erro, após o prefixo `[Lua]` do script.

## Teste [#test-it]

Gere a build do mundo. O objeto exibe um cubo que ondula para cima e para baixo ao longo da largura, com colisões que acompanham a forma atual. O console Lua no menu principal mostra `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. Se o script nem aparecer no console Lua, procure uma das duas mensagens acima em `Player.log`.
