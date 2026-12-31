---
title: "إرسال أحداث مخصّصة إلى نص برمجي"
description: "استدعاء دالة عمومية في نص برمجي آخر بلغة Lua عبر CallGlobalFunction واستخدام قيمتها المُعادة."
tags: [lua, example]
sourceHash: "0b14f24bdf3d"
---

يمكن لنص برمجي استدعاء دالة في نص آخر بربط مكوّن `CVR Lua ClientBehaviour` الخاص بالنص الآخر في حقل Bound Objects، ثم استدعاء `CallGlobalFunction("Name", ...)` عليه. تتيح هذه الطريقة تقسيم مشروع كبير إلى نصوص برمجية صغيرة، مثل عدة أزرار ترسل أحداثها إلى وحدة تحكّم واحدة. يكفي أن يعرّف النص المستقبِل دالة عمومية بذلك الاسم في المستوى الأعلى من النص البرمجي، مثل `RECEIVE_Touch` في المثال. تحصر اللعبة الدوال العمومية للنص مرة واحدة فور تشغيله للمرة الأولى، لذا لا يمكن استدعاء دالة أُنشئت لاحقًا (داخل `Start` مثلًا)، ويتلقّى المرسِل القيمة `nil`.

في هذا المثال، يرسل حيّز تشغيل إلى نص برمجي للعدّ معلومات عن كل مكوّن Collider يدخله، ويعيد نص العدّ عدد المكوّنات التي رصدها. يجب أن يكون النصّان ضمن المحتوى نفسه (أفاتار أو عنصر قابل للاستدعاء أو عالم)، ويسهل اختبارهما في عالم.

## الإعداد [#setup]

1. أنشئ كائن GameObject باسم `Counter`، وأضف إليه مكوّن `CVR Lua ClientBehaviour` وأسند إليه النص البرمجي المستقبِل أدناه.
2. أنشئ كائن GameObject باسم `Zone` يحتوي على مكوّن `BoxCollider` مع تفعيل خيار Is Trigger، وأضف إليه مكوّن `CVR Lua ClientBehaviour` وأسند إليه النص البرمجي المرسِل أدناه.
3. أضف إلى حقل Bound Objects في مكوّن `Zone` مدخلًا باسم `OtherScript`، واسحب `Counter` إليه واستخدم زر C لاختيار المكوّن `CVRLuaClientBehaviour` الخاص به.

## النص البرمجي المستقبِل [#receiving-script]

```lua
local touches = 0

-- Global, so other scripts can call it. Everything else stays local.
function RECEIVE_Touch(whoName)
    touches = touches + 1
    print("Touched by " .. whoName .. ", " .. touches .. " times in total")
    return touches
end
```

## النص البرمجي المرسِل [#sending-script]

```lua
-- Load the Unity types that the trigger event passes in.
UnityEngine = require("UnityEngine")

-- Called by Unity when a collider enters this trigger
function OnTriggerEnter(other)
    local counter = BoundObjects.OtherScript
    if not IsValid(counter) then return end

    local total = counter.CallGlobalFunction("RECEIVE_Touch", other.gameObject.name)
    print("The counter has seen " .. tostring(total) .. " touches")
end
```

## آلية العمل [#how-it-works]

تنفّذ دالة `CallGlobalFunction` دالة المستقبِل فورًا وتعيد ناتجها، لذا يحمل المتغيّر `total` العدد الذي أحصاه المستقبِل. يقتصر الاستدعاء بهذه الطريقة على الدوال العمومية. وقد عُرّف المتغيّر `touches` باستخدام `local`، فلا يستطيع المرسِل قراءته أو تغييره، وبهذه الطريقة يمكن حصر الوصول إلى حالة النص البرمجي في النص نفسه.

عندما يتعذّر تنفيذ الاستدعاء، يفشل دون ظهور خطأ، ويعيد `nil` إذا لم تكن الدالة موجودة لدى المستقبِل أو إذا توقّف النص المستقبِل. وإذا تسبّبت دالة المستقبِل في خطأ، يتوقّف المستقبِل ويتلقّى المرسِل `nil` ويواصل التنفيذ. كما يدخل زمن تنفيذ دالة المستقبِل ضمن حدّ التنفيذ الخاص بالمرسِل والبالغ ثانية واحدة. فإذا تجاوز المستقبِل ثانية واحدة، يتوقّف أولًا، ثم يتوقّف المرسِل فور تنفيذ سطره التالي. ولا يجوز استدعاء دوال الأحداث بهذه الطريقة، مثل `Update` أو `OnTriggerEnter`. إذا كان المستقبِل يعرّف الدالة، يؤدّي استدعاؤها إلى إيقافه وتسجيل رسالة مثل `Update is a Game Event function, and can't be manually called!`، وإذا لم يعرّفها فلا يعيد الاستدعاء سوى `nil`.

يعمل النصّان البرمجيان على العميل نفسه، ولا تُرسل أي بيانات إلى اللاعبين الآخرين. تسرد صفحة [مكوّن تشغيل Lua](../api/lua-behaviour) بقية الأعضاء المتاحة عبر مرجع المكوّن.

## الاختبار [#test-it]

عند دخول اللاعب إلى الحيّز، تعرض وحدة تحكّم النصوص البرمجية بلغة Lua في القائمة الرئيسية رسالة العدّ تحت اسم النص البرمجي المستقبِل والمجموع تحت اسم النص المرسِل. ويزداد العدد في الرسالتين مع دخول كل مكوّن Collider.
