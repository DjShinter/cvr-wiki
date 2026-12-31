---
title: "دفع اللاعب إلى أعلى بإيماءة الإبهام"
description: "نص برمجي للعالم يدفع اللاعب المحلي إلى أعلى عند أداء إيماءة الإبهام إلى أعلى بكلتا اليدين."
tags: [lua, example]
sourceHash: "13c1cd64a0a5"
---

يدفع هذا النص البرمجي للعالم اللاعب المحلي في الهواء عند أداء إيماءة الإبهام إلى أعلى بكلتا اليدين. يوضّح المثال كيفية قراءة إيماءات اللاعب من `Player.Core`، وتنفيذ الإجراء مرة واحدة لكل إيماءة، وتحريك اللاعب باستخدام `LaunchCharacter`.

## الإعداد [#setup]

1. أضف مكوّن `CVR Lua ClientBehaviour` إلى أي كائن GameObject في العالم.
2. أنشئ أصل CVR Lua Script بالشيفرة التالية واسحبه إلى حقل Script Asset.

## الشيفرة [#code]

```lua
UnityEngine = require("UnityEngine")

local LAUNCH_SPEED = 8 -- metres per second, straight up
local wasThumbsUp = false

-- Gesture 2 is a thumbs up.
local function isPlayerDoubleThumbsUp(player)
    return player.Core.GestureLeftIdx == 2 and player.Core.GestureRightIdx == 2
end

function Update()
    local localPlayer = PlayerAPI.LocalPlayer
    if not localPlayer then return end

    local thumbsUp = isPlayerDoubleThumbsUp(localPlayer)
    -- Launch on the frame the gesture starts, not on every frame it is held.
    if thumbsUp and not wasThumbsUp then
        -- Let go of the ground first, the way the game does for its own launches.
        localPlayer.PauseGroundConstraint()
        localPlayer.LaunchCharacter(UnityEngine.NewVector3(0, LAUNCH_SPEED, 0), true)
        print("Dual thumbs up detected! Launching local player upward.")
    end
    wasThumbsUp = thumbsUp
end
```

## آلية العمل [#how-it-works]

تحتوي `Player.Core` على قيم معاملات الحركة الأساسية للاعب، وتمثّل `GestureLeftIdx` و`GestureRightIdx` إيماءة كل يد بعد تقريب قيمتها إلى عدد صحيح. تمثّل القيمة `2` إيماءة الإبهام إلى أعلى، وترد بقية القيم في قسم [قيم الإيماءات](../api/player-api#gesture-values). يحتفظ النص البرمجي بحالة الإطار السابق في `wasThumbsUp` لكي يندفع اللاعب مرة واحدة فقط عند الاستمرار في أداء الإيماءة.

تضيف دالة `LaunchCharacter(velocity, overrideVerticalVelocity)` السرعة المتّجهة إلى حركة اللاعب. ويؤدّي تمرير `true` في الوسيط الثاني إلى استبدال السرعة الرأسية الحالية بدلًا من إضافة السرعة الجديدة إليها، فيبلغ ارتفاع القفزة المقدار نفسه سواء كان اللاعب واقفًا أو ساقطًا. تظلّ حركة اللاعب الواقف على الأرض مقيّدة بملازمتها، لذا تلغي دالة `PauseGroundConstraint()` هذا القيد لمدة 0.1 ثانية قبيل الدفع. يشغّل كل لاعب نسخته الخاصة من النص البرمجي للعالم ولا تدفع هذه النسخة سوى لاعبها المحلي.

## الاستخدام خارج العالم [#use-it-outside-a-world]

يعمل المثال دائمًا في سياق العالم. أما على أفاتار أو عنصر قابل للاستدعاء، فلا تُحدث دوال `LaunchCharacter` و`PauseGroundConstraint` و`AddForce` أثرًا إلا عند سماح العالم بالطيران وسماح إعداد اللاعب الخاص بتحريكه دون مدخلات بذلك المحتوى. ترد الشروط في قسم [أذونات استدعاء الدوال](../api/player-api#who-can-call-what).

## الاختبار [#test-it]

بعد بناء العالم والانضمام إليه في وضع VR، يؤدّي اللاعب إيماءة الإبهام إلى أعلى بكلتا اليدين فيندفع إلى أعلى مرة واحدة. ويمكن خفض اليدين وتكرار الإيماءة للاندفاع مجددًا. تعرض وحدة تحكّم النصوص البرمجية بلغة Lua في القائمة الرئيسية الرسالة في كل مرة.
