---
title: "런타임 메시 생성 (흔들리는 큐브)"
description: "코드로 큐브 메시를 생성해 Mesh Filter와 Mesh Collider에 할당한 뒤 버텍스를 움직이는 월드 스크립트입니다."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

이 월드 스크립트는 코드만으로 큐브 메시를 생성해 연결된 `MeshFilter`와 `MeshCollider`에 할당하고, 매 프레임 버텍스를 움직여 큐브를 흔듭니다. Lua에서 Unity 오브젝트를 생성하고 벡터와 인덱스 배열로 메시 데이터를 채우는 방법을 보여 줍니다.

메시를 생성하거나 `Mesh`, `MeshFilter`를 사용하는 기능은 월드 스크립트에서만 동작하므로 반드시 월드에 연결해야 합니다. 프롭이나 아바타에서는 메시를 생성하는 첫 줄에서 `Access to constructor (static) .ctor() denied in a PROP object context.`(또는 `AVATAR`) 오류가 발생하고 스크립트가 중단됩니다.

큐브를 흔드는 동작은 시연용입니다. 업데이트 루프에서 메시를 갱신하려면 많은 연산이 필요하므로 실제 월드에서는 메시를 한 번 생성한 뒤 고정된 상태로 사용합니다.

## 설정 [#setup]

1. 월드에 빈 게임 오브젝트를 만들고 `MeshFilter`, 임의의 머티리얼을 지정한 `MeshRenderer`, `MeshCollider`를 추가합니다.
2. 같은 오브젝트에 `CVR Lua ClientBehaviour`를 추가합니다.
3. Bound Objects에 `meshFilter`와 `meshCollider`를 추가합니다. 게임 오브젝트를 끌어다 놓고 C 버튼으로 MeshFilter와 MeshCollider 컴포넌트를 각각 선택합니다. 스크립트가 사용하는 것은 컴포넌트 자체입니다. 게임 오브젝트를 등록하려면 해당 오브젝트에서 `GetComponent`를 호출하도록 코드를 수정합니다.
4. 아래 코드로 CVR Lua Script를 만든 뒤 Script Asset에 끌어다 놓습니다.

## 코드 [#code]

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

## 동작 원리 [#how-it-works]

`UnityEngine.Mesh()`는 월드에 속하는 빈 메시를 생성하며, 월드를 나갈 때 함께 정리됩니다. 메시는 버텍스 위치 목록, 해당 목록의 인덱스로 구성된 삼각형 목록(삼각형당 세 개의 인덱스로, Lua 테이블은 `1`부터 시작하지만 인덱스는 `0`부터 시작합니다), 선택적인 법선으로 구성됩니다. 면마다 법선이 바깥쪽을 곧바로 향하도록 네 개의 버텍스를 별도로 할당하므로 큐브에는 8개 대신 24개의 버텍스가 필요합니다.

스크립트는 `originalVertices`를 보관하고 이 값으로 매 프레임 위치를 계산하므로 흔들림으로 인한 위치 변화가 누적되지 않습니다. `mesh.vertices`에 다시 할당하면 새 위치가 메시에 반영됩니다.

메시 콜라이더는 메시의 변경을 감지하지 못하므로 스크립트는 변경할 때마다 콜라이더를 비활성화했다가 다시 활성화해 충돌 형상을 재구성합니다. 이 재구성 작업이 루프에서 연산 비용이 큰 부분입니다.

Bound Objects의 두 항목 중 하나라도 빠지면 `Script.Destroy`로 스크립트를 중단합니다. 이렇게 하면 첫 `nil` 값에서 오류가 발생하기 전에 컴포넌트가 제거되어 Lua 콘솔에서도 스크립트가 사라집니다. 전달한 메시지(`No MeshCollider component found!` 또는 `No MeshFilter component found!`)는 `Player.log`에 해당 스크립트의 `[Lua]` 접두사 뒤에 오류로 기록됩니다.

## 테스트 [#test-it]

월드를 빌드하면 가로 방향으로 물결치듯 위아래로 움직이는 큐브가 나타납니다. 플레이어는 현재 형상에 맞춰 큐브와 충돌하고 메인 메뉴의 Lua 콘솔에는 `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`가 표시됩니다. Lua 콘솔에 스크립트가 아예 표시되지 않으면 `Player.log`에서 위의 두 메시지 중 하나가 기록되었는지 확인합니다.
