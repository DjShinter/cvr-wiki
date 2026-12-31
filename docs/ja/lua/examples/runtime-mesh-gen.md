---
title: "実行時のメッシュ生成（波打つキューブ）"
description: "キューブのメッシュをコードで生成し、Mesh Filter と Mesh Collider に設定して頂点を揺らすワールドスクリプトです。"
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

このワールドスクリプトでは、コードだけでキューブのメッシュを生成し、Bound Objects に登録した `MeshFilter` と `MeshCollider` に設定して、毎フレーム頂点を変位させます。Lua から Unity のオブジェクトを生成し、ベクトルとインデックスの配列で内容を設定する例です。

ワールドスクリプトとして設定する必要があります。メッシュの生成や `Mesh`、`MeshFilter` の利用はワールドスクリプトに限られます。プロップやアバターでは、メッシュを生成する最初の行で `Access to constructor (static) .ctor() denied in a PROP object context.`（アバターの場合は `AVATAR`）というエラーが発生し、スクリプトが停止します。

頂点を揺らす処理は動作を示すためのものです。更新ループでのメッシュの変更は負荷が高いため、実際のワールドでは一度だけメッシュを生成し、その後は形状を変えずに使います。

## 設定手順 [#setup]

1. ワールド内に空のゲームオブジェクトを作成し、`MeshFilter`、任意のマテリアルを設定した `MeshRenderer`、`MeshCollider` を追加します。
2. 同じオブジェクトに `CVR Lua ClientBehaviour` を追加します。
3. Bound Objects に `meshFilter` と `meshCollider` を追加します。ゲームオブジェクトをドラッグ＆ドロップし、C ボタンでそれぞれの MeshFilter と MeshCollider コンポーネントを選択します。スクリプトにはコンポーネント自体の参照が必要です。ゲームオブジェクトを登録する場合は、各オブジェクトの `GetComponent` を呼び出すようにコードを変更します。
4. 以下のコードで CVR Lua Script を作成し、Script Asset にドラッグ＆ドロップします。

## コード [#code]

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

## 仕組み [#how-it-works]

`UnityEngine.Mesh()` はワールドに属する空のメッシュを生成します。このメッシュはワールドとともに破棄されます。メッシュは頂点位置のリスト、そのリストのインデックスで指定する三角形のリスト、任意の法線で構成されます。Lua のテーブルは `1` から始まりますが、三角形のインデックスは `0` から数え、1 つの三角形につき 3 つ指定します。各面の法線が面に対して垂直に外を向くよう、面ごとに独立した 4 頂点を用意しています。そのため、キューブの頂点は 8 個では足りず、24 個必要です。

スクリプトは `originalVertices` に元の頂点位置を保持し、毎フレームその位置を基準に計算するため、揺れによる位置のずれが蓄積しません。`mesh.vertices` に再代入すると、新しい頂点位置がメッシュに反映されます。

Mesh Collider はメッシュの変更を自動で検出しないため、形状を変更するたびにいったん無効にし、再度有効にして衝突形状を再構築します。この再構築がループ内で最も負荷の高い処理です。

Bound Objects のどちらかの登録が欠けている場合は、最初に `nil` を使ってエラーになる前に `Script.Destroy` でスクリプトを停止します。コンポーネントも削除されるため、Lua コンソールにはそのスクリプトが表示されなくなります。停止時のメッセージ（`No MeshCollider component found!` または `No MeshFilter component found!`）は、`Player.log` にスクリプトの `[Lua]` 接頭辞に続くエラーとして記録されます。

## 動作確認 [#test-it]

ワールドをビルドします。キューブが横方向に伝わる波のように上下に変形し、プレイヤーとの衝突もその時点の形状に沿って判定されます。メインメニューの Lua コンソールには `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24` が出力されます。スクリプト自体が Lua コンソールに表示されない場合は、`Player.log` に前述の 2 つのメッセージのどちらかが出ていないか確認します。
