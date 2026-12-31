---
title: "النقل الآني عند الغمر بالماء"
description: "نص برمجي للعالم ينقل اللاعب المحلي آنيًا إلى موضع ثابت عند غمره بالكامل بالماء."
tags: [lua, example]
sourceHash: "4aacf3572580"
---

ينقل هذا النص البرمجي للعالم اللاعب المحلي آنيًا إلى موضع ثابت ما إن يغمره الماء بالكامل، مثل إعادة اللاعب إلى الشاطئ عند الغوص في المياه العميقة. يوضّح المثال كيفية قراءة حالة اللاعب المحلي في كل إطار وتحريكه باستخدام `TeleportPlayerTo`.

## الإعداد [#setup]

1. أضف إلى العالم ماءً يمكن للاعب السباحة فيه باستخدام مكوّن [Fluid Volume](/cck/components/fluid-volume) من CCK، فمن دونه لن يُغمَر اللاعب بالماء.
2. أضف مكوّن `CVR Lua ClientBehaviour` إلى أي كائن GameObject في العالم، مثل كائن فارغ باسم `Scripts`.
3. أنشئ أصل CVR Lua Script بالشيفرة التالية واسحبه إلى حقل Script Asset. غيّر `(0, 10, 0)` إلى موضع آمن في العالم.

## الشيفرة [#code]

```lua
UnityEngine = require("UnityEngine")

local function isPlayerFullyImmersed(player)
    return player.ImmersionDepth >= 1
end

-- Update is called once per frame
function Update()
    local localPlayer = PlayerAPI.LocalPlayer -- Get the local player

    if localPlayer and isPlayerFullyImmersed(localPlayer) then
        local targetPosition = UnityEngine.NewVector3(0, 10, 0) -- Teleport to position (0, 10, 0)
        localPlayer.TeleportPlayerTo(targetPosition, false, true, false)
        print("Player fully immersed in water. Teleporting to (0, 10, 0).")
    end
end
```

## آلية العمل [#how-it-works]

تتراوح قيمة `ImmersionDepth` من `0` (خارج الماء) إلى `1` (مغمور بالكامل بالماء)، ولا تتاح هذه الخاصية إلا للاعب المحلي. يشغّل كل لاعب نسخته الخاصة من النص البرمجي للعالم، ولا تحرّك كل نسخة سوى لاعبها المحلي، لذا يتولّى عميل كل لاعب نقله آنيًا.

تنقل دالة `TeleportPlayerTo(position, interpolate, updateGround, preserveVelocity)` اللاعب هنا فورًا (دون استيفاء)، وتحدّث حالة استقراره على الأرض في الموضع الجديد وتلغي سرعته السابقة كي لا يواصل الغرق بعد النقل الآني.

## الاستخدام خارج العالم [#use-it-outside-a-world]

يُستخدم هذا المثال كنص برمجي للعالم، إذ يجوز لنصوص العالم تحريك اللاعب دائمًا. ويمكن لنص برمجي على أفاتار أو عنصر قابل للاستدعاء استدعاء الدالة نفسها، لكن اللعبة لا تطبّق أثرها إلا إذا سمح العالم بالطيران وسمح إعداد اللاعب الخاص بتحريكه دون مدخلات بذلك المحتوى (ويُسمح افتراضيًا بمحتوى اللاعب وأصدقائه). وفي غير هذه الحالة لا يكون للاستدعاء أي أثر ولا يظهر خطأ. ترد الشروط في قسم [أذونات استدعاء الدوال](../api/player-api#who-can-call-what).

## الاختبار [#test-it]

بعد بناء العالم، يقفز اللاعب في الماء ويغوص حتى يغمره الماء بالكامل. ينتقل عندئذٍ إلى الموضع المحدّد، وتعرض وحدة تحكّم النصوص البرمجية بلغة Lua في القائمة الرئيسية رسالة "Teleporting" مرة واحدة لكل عملية نقل آني.
