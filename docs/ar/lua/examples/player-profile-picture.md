---
title: "صورة الملف الشخصي وصورة الأفاتار"
description: "طلب صورة الملف الشخصي للاعب المحلي وصورة أفاتاره وعرضهما على سطحين مستويين."
tags: [lua, example]
sourceHash: "db095fbe98f6"
---

يطلب هذا النص البرمجي صورة الملف الشخصي للاعب المحلي وصورة الأفاتار الذي يستخدمه حاليًا، ثم يعرض كل صورة على سطح مستوٍ. يوضّح المثال كيفية التعامل مع الطلبات التي تكتمل لاحقًا، إذ تُمرَّر دالة تستدعيها اللعبة بعد انتهاء تنزيل الصورة.

يعمل النص في عالم أو على عنصر قابل للاستدعاء أو أفاتار، بشرط أن يكون السطحان جزءًا من المحتوى نفسه. يرى كل لاعب يشغّل النص صوره الخاصة. وإذا كان خيار التشغيل للمالك فقط مفعّلًا على الأفاتار أو العنصر القابل للاستدعاء، فلا يشغّل النص إلا اللاعب الذي يستخدم الأفاتار أو الذي استدعى العنصر ويرى باقي اللاعبين السطحين بخامتهما الأصلية.

## الإعداد [#setup]

1. أنشئ سطحين مستويين داخل المحتوى، أحدهما لصورة الملف الشخصي والآخر لصورة الأفاتار. أسند إليهما خامة يحتوي مظلّلها على نسيج باسم `_MainTex`، مثل Standard أو Unlit/Texture في Unity.
2. أضف مكوّن `CVR Lua ClientBehaviour` إلى أي كائن GameObject في المحتوى نفسه.
3. أضف المدخلين `playerMeshRenderer` و`avatarMeshRenderer` ضمن Bound Objects. اسحب كل سطح إلى مدخله، ثم استخدم زر C لاختيار مكوّن Mesh Renderer الخاص به، بحيث يشير المدخل إلى المكوّن نفسه بدلًا من كائن GameObject (وعندئذٍ يظهر رمز Mesh Renderer في المدخل). إذا رُبط كائنا GameObject مباشرةً، يلزم استدعاء `GetComponent("UnityEngine.MeshRenderer")` عليهما في النص البرمجي.
4. أنشئ أصل CVR Lua Script بالشيفرة التالية واسحبه إلى حقل Script Asset.

## الشيفرة [#code]

```lua
UnityEngine = require "UnityEngine"

function Start()

    -- The two Mesh Renderers bound in Bound Objects
    local playerMeshRenderer = BoundObjects.playerMeshRenderer
    local avatarMeshRenderer = BoundObjects.avatarMeshRenderer

    -- We're going to use the local player
    local player = PlayerAPI.LocalPlayer

    -- Request the profile picture image for the player
    print("Requesting the player's profile image for player " .. player.UserID)
    player.RequestProfileImage(function(texture)
        -- Wrap the handler so it also receives the player and the renderer
        OnPlayerProfileImage(texture, player, playerMeshRenderer)
    end, true)

    -- If the player has the avatar loaded, request the current avatar image for the player
    if player.Avatar.IsLoaded then
        print("Requesting the avatar's profile image for avatar " .. player.Avatar.AvatarID)
        -- Wrap the handler so it also receives the avatar and the renderer
        player.Avatar.RequestImage(function(texture)
            OnAvatarImage(texture, player.Avatar, avatarMeshRenderer)
        end, true)
    end
end

function OnPlayerProfileImage(texture, player, playerMeshRenderer)
    print("Received the Player Profile Image for user " .. player.UserID .. "! " .. tostring(texture))
    if texture == nil then
        print("Unfortunately it was nil :(")
        return
    end
    -- Get the current material on the meshrenderer and set the texture
    -- Material.SetTexture takes a Texture, not a Texture2D, which is why the
    -- request passed true as its second argument
    local materialInstance = playerMeshRenderer.material
    materialInstance.SetTexture("_MainTex", texture)
end

function OnAvatarImage(texture, avatar, avatarMeshRenderer)
    print("Received the Avatar Profile Image for avatar " .. avatar.AvatarID .. "! " .. tostring(texture))
    if texture == nil then
        print("Unfortunately it was nil :(")
        return
    end
    -- Get the current material on the meshrenderer and set the texture
    -- Material.SetTexture takes a Texture, not a Texture2D, which is why the
    -- request passed true as its second argument
    local materialInstance = avatarMeshRenderer.material
    materialInstance.SetTexture("_MainTex", texture)
end
```

## آلية العمل [#how-it-works]

تعود الدالتان `RequestProfileImage` و`RequestImage` فورًا، ثم تستدعيان الدالة الممرّرة بعد انتهاء تنزيل الصورة. تتلقّى الدالة النسيج في الوسيط الأول، أو `nil` إذا فشل التنزيل، وفي الوسيط الثاني معرّف المستخدم (عند استخدام `RequestProfileImage`) أو معرّف الأفاتار (عند استخدام `RequestImage`). تغلّف الدوال المجهولة الاسم في المثال دوال المعالجة الفعلية لتمرّر إليها أيضًا اللاعب ومكوّن التصيير المعنيّ.

يطلب الوسيط الثاني `true` نسيجًا من نوع `Texture` عوضًا عن `Texture2D`، لأن دالة `Material.SetTexture` تستقبل النوع `Texture`. وتعيد قراءة الخاصية `renderer.material` نسخة الخامة الخاصة بمكوّن التصيير، لذا لا يؤثّر تغيير النسيج إلا في ذلك السطح.

يضمن فحص `player.Avatar.IsLoaded` عدم طلب صورة الأفاتار قبل اكتمال تحميله، إذ لا توجد صورة يمكن جلبها للاعب ما دام تحميل أفاتاره جاريًا.

## الاختبار [#test-it]

بعد تحميل المحتوى بقليل، يعرض السطح الأول صورة الملف الشخصي للاعب ويعرض الثاني صورة أفاتاره الحالي، كما تظهر رسائل "Requesting" و"Received" في وحدة تحكّم النصوص البرمجية بلغة Lua في القائمة الرئيسية. إذا ظلّ أحد السطحين فارغًا، يُفحص السجل بحثًا عن عبارة "it was nil" التي تدلّ على فشل التنزيل، ويُتحقّق أيضًا من استخدام خامة السطح للنسيج `_MainTex`.
