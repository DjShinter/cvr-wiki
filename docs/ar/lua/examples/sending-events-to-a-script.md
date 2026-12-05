---
title: "إرسال أحداث مخصّصة إلى نص برمجي"
description: "استدعِ دالة عمومية في نص Lua برمجي آخر باستخدام CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

يمكنك استدعاء دالة في نص برمجي آخر بربط مكوّن `CVRLuaClientBehaviour` الخاص به في `BoundObjects` ثم استدعاء `CallGlobalFunction("Name", ...)` على ذلك المكوّن. يكفي أن يعرّف النص المستقبِل دالة عمومية بالاسم الذي تمرّره.

## النص البرمجي المرسِل

اربط مكوّن تشغيل Lua المستقبِل بالاسم `OtherScript` في حقل Bound Objects لدى المرسِل.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## النص البرمجي المستقبِل

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## ملاحظات

يقتصر الاستدعاء بهذه الطريقة على الدوال العمومية. استخدم `local` لأي دالة تريد حصر استدعائها داخل نصك البرمجي. ترفض هذه الطريقة أسماء دوال الأحداث مثل `Update` و`OnTriggerEnter`.

يعمل النصّان البرمجيان على العميل نفسه ولا يرسلان شيئًا إلى اللاعبين الآخرين. راجع [مكوّن تشغيل Lua](../api/lua-behaviour) لمعرفة الأعضاء الأخرى التي يمكنك استخدامها عبر مرجع المكوّن.
