---
title: "إرسال أحداث مخصّصة إلى نص برمجي"
description: "استدعاء دالة عمومية في نص برمجي آخر بلغة Lua عبر CallGlobalFunction."
tags: [lua, example]
sourceHash: "49bc4d97a199"
---

يمكن لنص برمجي استدعاء دالة يعرّفها نص آخر عند ربط مكوّن `CVRLuaClientBehaviour` الخاص بالنص المستقبِل في `BoundObjects` ثم استدعاء `CallGlobalFunction("Name", ...)` على المكوّن المربوط. يكفي أن يتضمّن النص المستقبِل دالة عمومية يطابق اسمها الاسم الممرَّر في الاستدعاء.

## النص البرمجي المرسِل [#sending-script]

في حقل Bound Objects للمكوّن المرسِل، يُربط مكوّن تشغيل Lua الخاص بالنص المستقبِل بالاسم `OtherScript`.

```lua
-- Called when the player clicks this object's collider
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if IsValid(other) then
        other.CallGlobalFunction("RECEIVE_Click", Script.Hash)
    end
end
```

## النص البرمجي المستقبِل [#receiving-script]

```lua
function RECEIVE_Click(senderHash)
    print("Got a click from script " .. senderHash)
end
```

## ملاحظات [#notes]

تتيح هذه الطريقة استدعاء الدوال العمومية وحدها، وتُستخدم `local` لتعريف الدوال التي يقتصر استدعاؤها على النص البرمجي نفسه. ويُرفض الاستدعاء إذا كان الاسم لدالة من دوال الأحداث، مثل `Update` أو `OnTriggerEnter`.

يظلّ الاستدعاء محليًا لأن النصّين البرمجيين يعملان على العميل نفسه، ولا تُرسل أيّ بيانات إلى اللاعبين الآخرين. تسرد صفحة [مكوّن تشغيل Lua](../api/lua-behaviour) بقية الأعضاء المتاحة عبر مرجع المكوّن.
