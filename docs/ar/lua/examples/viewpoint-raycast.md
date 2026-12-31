---
title: "فحص الإصابة بشعاع من نقطة الرؤية"
description: "نص برمجي للأفاتار يفحص الإصابة بشعاع ينطلق من نقطة رؤية اللاعب الذي يستخدمه، ويقتصر الفحص على طبقتَي الماء واللاعبين البعيدين."
tags: [lua, example]
sourceHash: "74b99f8c2404"
---

يطلق هذا النص البرمجي للأفاتار شعاعًا في اتجاه نظر اللاعب الذي يستخدمه ويطبع معلومات عمّا يصيبه الشعاع. يوضّح المثال كيفية إنشاء قناع طبقات من `CVR.CVRLayers`، وكيف تعيد دالة `Physics.Raycast` معلومات الإصابة، وكيف يمكن للنص التحقّق من سياق تشغيله وإزالة نفسه إذا كان السياق غير مناسب.

يقتصر الفحص على اللاعبين البعيدين وطبقة الماء، ولا يُطلق الشعاع إلا حين يكون المعامل الأساسي `Toggle` مساويًا لـ `1`. ولضبطه، تُفتح القائمة السريعة وتُختار صفحة Emotes & Toggles ثم يُضغط الزر الثاني `State 1` ضمن Toggles (قد يكون اسم الزر مختلفًا بحسب الأفاتار، كما يوضّح قسم [خانات التبديل](/avatars/override-slots-and-layers#toggle-slots)). يعيد زر `Default` المعامل إلى `0`، ويمكن ضبطه أيضًا باستخدام اختصارات مفاتيح التبديل في وضع سطح المكتب.

## الإعداد [#setup]

1. أضف مكوّن `CVR Lua ClientBehaviour` إلى أي كائن GameObject داخل الأفاتار، واترك خيار "Run only for Avatar's Wearer" مفعّلًا.
2. أنشئ أصل CVR Lua Script بالشيفرة التالية واسحبه إلى حقل Script Asset.
3. ارفع الأفاتار.

## الشيفرة [#code]

```lua

-- Import necessary UnityEngine components
UnityEngine = require "UnityEngine"
local CVR   = require "CVR"

function Start()
    -- Check if this script is running on an Avatar
    if not RunningInAvatar then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on Avatars only!")
        return;
    end

    -- Also check if we're the one wearing the avatar, no point in spamming other people's consoles
    if not IsWornByMe then 
        -- If not, lets destroy the script to prevent wasting resources
        Script.Destroy("This script is only meant to run on for the Avatar Wearer!")
        return;
    end
    
    print("Starting the Viewpoint Raycaster example!")
end

-- The bit32 is exposed without importing. It's useful to calculate bit operations

-- Calculate the layer mask for water
local onlyWaterMask = bit32.lshift(1, CVR.CVRLayers.Water)

-- Calculate the layer mask for the remote players
local onlyRemotePlayerMask = bit32.lshift(1, CVR.CVRLayers.PlayerNetwork)

-- Combine both masks into a single one
local onlyWaterAndRemotePlayerMask = bit32.bor(onlyWaterMask, onlyRemotePlayerMask)

-- Define the maximum distance for the raycast
local maxDistance = 100.0

function Update()

    -- Lets only fire raycasts when the Core parameter toggle is 1
    -- Set it with the Toggles buttons under Emotes & Toggles in the Quick Menu
    if PlayerAPI.LocalPlayer.Core.Toggle ~= 1 then return end

    -- Only raycast every 200 frames (let's not create a lot of spam)
    if UnityEngine.Time.frameCount % 200 ~= 0 then return end

    -- Get the position of the local player view point, since that's where we're going to shoot the raycast from
    local origin = PlayerAPI.LocalPlayer.GetViewPointPosition()

    -- Get the local player viewpoint Rotation and convert into a forward direction
    -- We can do this by multiplying the Quaternion with the forward vector
    -- This result in a Vector3 with with the direction of where the player is looking at
    local forward = PlayerAPI.LocalPlayer.GetViewPointRotation() * UnityEngine.Vector3.forward

    -- Shoot a raycast from the playe's view point, that can hit the layers water and remotePlayers, and hits colliders with IsTrigger enabled
    local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterAndRemotePlayerMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Other examples:

    -- Shoot a raycast from the playe's view point, that can hit ONLY the water layers, and hits colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, onlyWaterMask, UnityEngine.QueryTriggerInteraction.Collide)

    -- Shoot a raycast from the playe's view point, that can hit all layers, and ignores colliders with IsTrigger enabled
    -- local hit, hitInfo = UnityEngine.Physics.Raycast(origin, forward, maxDistance, UnityEngine.Physics.AllLayers, UnityEngine.QueryTriggerInteraction.Ignore)

    print("Shooting the Raycast...")

    -- Check if the raycast hit something
    if hit then

        print("Raycast hit an object!")

        -- Access the hit information
        local hitPoint = hitInfo.point
        local hitNormal = hitInfo.normal
        local hitDistance = hitInfo.distance

        print("Hit point: " .. hitPoint.ToString() .. " | Hit normal: " .. hitNormal.ToString() .. " | Hit distance: " .. hitDistance)

    end
end

```

## آلية العمل [#how-it-works]

تتحقّق دالة `Start` من `RunningInAvatar` و`IsWornByMe` وتستدعي `Script.Destroy` مع ذكر السبب إذا كانت إحدى القيمتين غير صحيحة. وعند تفعيل خيار التشغيل للاعب الذي يستخدم الأفاتار فقط، يقتصر التشغيل عليه بالفعل. وتضمن عمليات التحقّق سلامة النص إذا نُسخ إلى عنصر قابل للاستدعاء أو عُطّل الخيار. تسجّل دالة `Script.Destroy` رسالتها على هيئة خطأ في ملف `Player.log` وتزيل النص البرمجي، فيختفي أيضًا من وحدة تحكّم النصوص البرمجية بلغة Lua. ويمكن معرفة سبب اختفائه من ملف `Player.log`.

أقنعة الطبقات أعداد يُخصّص فيها بتّ واحد لكل طبقة. تنشئ دالة `bit32.lshift(1, layer)` قناعًا لطبقة واحدة، وتدمج دالة `bit32.bor` قناعين. وتمثّل `CVR.CVRLayers.PlayerNetwork` طبقة اللاعبين البعيدين.

تستقبل دالة `UnityEngine.Physics.Raycast` نقطة البداية والاتجاه والمسافة وقناع الطبقات وخيار إصابة أحياز التشغيل، وتعيد قيمتين، `true` أو `false`، ومعلومات الإصابة التي تشمل `point` و`normal` و`distance`. ويسهّل حصر الفحص في مرة واحدة كل 200 إطار قراءة السجل، أما في نص برمجي فعلي فيُجرى الفحص عند الحاجة إلى نتيجته.

## المخرجات المتوقّعة [#expected-output]

```text
print: Starting the Viewpoint Raycaster example!
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Shooting the Raycast...
print: Raycast hit an object!
print: Hit point: (-1.61, 1.72, 5.73) | Hit normal: (-0.86, 0.00, -0.51) | Hit distance: 1,0413384437561
print: Shooting the Raycast...

```

لاختبار المثال، يُستخدم الأفاتار ويُضغط الزر `State 1` ضمن Toggles في صفحة Emotes & Toggles من القائمة السريعة، ثم يوجّه اللاعب نظره نحو لاعب آخر أو نحو الماء. تعرض وحدة تحكّم النصوص البرمجية بلغة Lua في القائمة الرئيسية الأسطر السابقة تحت اسم النص البرمجي. ولا يبدأ النص أصلًا على عملاء اللاعبين الآخرين، إذ يقتصر تشغيله على اللاعب الذي يستخدم الأفاتار.
