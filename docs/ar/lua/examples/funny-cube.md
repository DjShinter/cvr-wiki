---
title: "المكعّب المرح"
description: "نص برمجي لعنصر قابل للاستدعاء يدير المكعّب حول محور عشوائي وينقله كل 10 ثوانٍ إلى موضع قريب يُختار عشوائيًا."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

يدور هذا العنصر القابل للاستدعاء حول محور عشوائي، ويقفز كل 10 ثوانٍ إلى موضع عشوائي بالقرب من نقطة انطلاقه ويختار محورًا جديدًا. وكان هذا أول اختبار لفريق برمجة النصوص، ويوضّح البنية المعتادة لمعظم النصوص البرمجية، وهي تهيئة الحالة في `Start` ثم تعديل مكوّن Transform الخاص بالكائن قليلًا في كل إطار داخل `Update`.

## الإعداد [#setup]

1. أنشئ مكعّبًا وأضف إليه مكوّن `CVR Spawnable` ليكون المكعّب جذر العنصر.
2. أضف مكوّن `CVR Lua ClientBehaviour` إلى المكعّب نفسه. اترك خيار "Run only for Prop's Spawner" مفعّلًا.
3. أنشئ نصًا برمجيًا من نوع CVR Lua Script باسم `funnycube.lua` يتضمّن الشيفرة أدناه واسحبه إلى حقل Script Asset.
4. ارفع المكعّب بصفته عنصرًا قابلًا للاستدعاء.

## الشيفرة [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## آلية العمل [#how-it-works]

يوجد المكوّن على جذر العنصر، لذا يمثّل `transform` العنصر بأكمله. ولأنّه جزء من المحتوى الذي ينتمي إليه النص البرمجي، يمكن للنص تحريكه. أما إذا وُضع المكوّن على كائن فرعي، فلن يتحرّك سوى ذلك الكائن.

تمثّل `transform.position` قيمةً تُعاد نسخة منها عند قراءتها، ولهذا تحتفظ `originalPosition` بنقطة الانطلاق أثناء حركة المكعّب. وتدعم المتّجهات العمليتين `+` و`*`، لذا ينتج الموضع الجديد من جمع نقطة الانطلاق مع إزاحة عشوائية داخل كرة نصف قطرها متر واحد، ويُحسب دوران كل إطار بضرب المحور في عدد الدرجات المخصّص لذلك الإطار.

جميع المتغيّرات معرّفة باستخدام `local` باستثناء دوال الأحداث التي تحتاج اللعبة إلى العثور عليها، و`UnityEngine`. ويمنع ذلك النصوص البرمجية الأخرى من قراءة حالة المكعّب أو تعديلها.

كانت النسخ الأقدم من هذا المثال تستدعي `ForceUpdate()` على مكوّن `CVRSpawnable` الخاص بالعنصر في كل إطار لفرض المزامنة. وفي نسخة اللعبة الحالية، لا ينفّذ الاستدعاء أي عملية، ولا يزال موجودًا فقط ليبقى تحميل النصوص القديمة ممكنًا، لذا حُذف من المثال.

## الاختبار [#test-it]

عند استدعاء العنصر، يبدأ بالدوران ويقفز كل 10 ثوانٍ، وتعرض وحدة تحكّم Lua في القائمة الرئيسية السطر `print: Funny Cube started` للنص `funnycube`.

مع تفعيل خيار "Run only for Prop's Spawner"، لا يعمل النص البرمجي إلا لدى عميل اللاعب الذي استدعى العنصر، لكن الجميع يرون المكعّب يتحرّك، إذ يحرّك العميل جذر العنصر وتنقل مزامنة موضعه كل دوران وقفزة إلى اللاعبين الآخرين. ويمكن التحقّق من ذلك بمراقبة أحد الأصدقاء للعنصر. يلزم إبقاء الخيار مفعّلًا لمثل هذا النص، فعند إيقافه تحرّك نسخة كل لاعب العنصر المتزامن نفسه باختيارات عشوائية مستقلة، وتستمر النسخ في استبدال تغييرات بعضها.
