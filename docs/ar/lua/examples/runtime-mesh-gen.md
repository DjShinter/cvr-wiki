---
title: "توليد مجسّم شبكي في وقت التشغيل (مكعّب متمايل)"
description: "نص برمجي للعالم يبني مجسّمًا شبكيًا على شكل مكعّب من الشيفرة، ويسنده إلى Mesh Filter وMesh Collider ويحرّك رؤوسه."
tags: [lua, example]
sourceHash: "5b831cc47d10"
---

ينشئ هذا النص البرمجي للعالم مجسّمًا شبكيًا على شكل مكعّب اعتمادًا على الشيفرة وحدها، ويسنده إلى المكوّنين المربوطين `MeshFilter` و`MeshCollider`، ثم يحرّك رؤوسه في كل إطار ليبدو متمايلًا. يوضّح المثال كيفية إنشاء كائن Unity من Lua وتعبئته بمصفوفات من المتّجهات والفهارس.

يجب تشغيل النص في سياق العالم. يقتصر إنشاء المجسّمات الشبكية واستخدام `Mesh` أو `MeshFilter` على نصوص العوالم البرمجية. وعند تشغيل النص على عنصر قابل للاستدعاء أو أفاتار، يتسبّب أول سطر ينشئ المجسّم الشبكي في ظهور الخطأ `Access to constructor (static) .ctor() denied in a PROP object context.` (أو `AVATAR`) ويتوقّف النص البرمجي.

الغرض من التمايل توضيح الفكرة فحسب، فتحديث مجسّم شبكي داخل حلقة التحديث مُكلف من حيث الأداء. في عالم فعلي، يُفضّل توليد المجسّمات الشبكية مرة واحدة وإبقاؤها ثابتة بعد ذلك.

## الإعداد [#setup]

1. أنشئ كائن GameObject فارغًا في العالم، وأضف إليه مكوّن `MeshFilter` ومكوّن `MeshRenderer` بأي خامة ومكوّن `MeshCollider`.
2. أضف إليه مكوّن `CVR Lua ClientBehaviour`.
3. أضف المدخلين `meshFilter` و`meshCollider` ضمن Bound Objects. اسحب كائن GameObject واستخدم زر C لاختيار المكوّنين MeshFilter وMeshCollider، لأن النص البرمجي يتطلّب المكوّنين نفسيهما. وإذا اختير ربط كائنات GameObject، يلزم تعديل الشيفرة لاستدعاء `GetComponent` عليها.
4. أنشئ أصل CVR Lua Script بالشيفرة التالية واسحبه إلى حقل Script Asset.

## الشيفرة [#code]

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

## آلية العمل [#how-it-works]

تنشئ دالة `UnityEngine.Mesh()` مجسّمًا شبكيًا فارغًا يتبع العالم ويُزال عند إزالته. يتألّف المجسّم الشبكي من قائمة بمواضع الرؤوس وقائمة بالمثلثات التي تشير فهارسها إلى تلك المواضع (ثلاثة فهارس لكل مثلث، يبدأ الترقيم من `0` رغم أن ترقيم جداول Lua يبدأ من `1`)، ويمكن إضافة متّجهات عمودية. لكل وجه أربعة رؤوس خاصة به كي تتّجه متّجهاته العمودية إلى الخارج مباشرةً، ولذلك يتطلّب المكعّب 24 رأسًا بدلًا من 8.

يحتفظ النص البرمجي بالمواضع الأصلية في `originalVertices` ويحسب انطلاقًا منها مواضع الرؤوس في كل إطار، فلا يتراكم انزياح الرؤوس مع التمايل. وعند إسناد المواضع الجديدة إلى `mesh.vertices` مجددًا، تنتقل هذه المواضع إلى المجسّم الشبكي.

لا يتعرّف مكوّن Mesh Collider تلقائيًا على التغييرات في مجسّمه الشبكي، لذا يعطّله النص البرمجي ثم يعيد تفعيله بعد كل تعديل لإعادة بناء شكل التصادم. وتستهلك عملية إعادة البناء هذه الجزء الأكبر من موارد المعالجة في الحلقة.

إذا غاب أحد الكائنات المربوطة، تُوقِف دالة `Script.Destroy` النص البرمجي قبل أن يفشل عند أول قيمة `nil`، وتزيل المكوّن فلا يعود النص ظاهرًا في وحدة تحكّم النصوص البرمجية بلغة Lua. وتظهر رسالته (`No MeshCollider component found!` أو `No MeshFilter component found!`) في ملف `Player.log` على هيئة خطأ بعد البادئة `[Lua]` الخاصة بالنص البرمجي.

## الاختبار [#test-it]

بعد بناء العالم، يظهر الكائن على شكل مكعّب تتموّج رؤوسه صعودًا وهبوطًا عبر عرضه، ويصطدم اللاعب بشكله الحالي. وتعرض وحدة تحكّم النصوص البرمجية بلغة Lua في القائمة الرئيسية الرسالة `Cube Mesh created and Wobble initialized successfully! Vertice Count: 24`. إذا لم يظهر النص البرمجي أصلًا في وحدة تحكّم النصوص البرمجية بلغة Lua، يُفحص ملف `Player.log` بحثًا عن إحدى رسالتَي الخطأ السابقتين.
