---
title: "مكوّن تشغيل Lua"
description: "أعضاء الاسم العمومي Script في مكوّن CVRLuaClientBehaviour لمعرفة هوية النص البرمجي وإيقافه أو إزالة مكوّنه، ولقراءة القيم العمومية واستدعاء الدوال العمومية في نص آخر."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

يشير الاسم العمومي `Script` إلى مكوّن `CVRLuaClientBehaviour` نفسه الذي يشغّل النص البرمجي. ويمكن عبر هذا المكوّن إيقاف النص البرمجي باستدعاء `Crash` أو `Destroy`، ومعرفة سياق تشغيله من خلال `GetPath` و`GetOwnerID` و`GetObjectID`. وعند توفّر مرجع إلى مكوّن نص برمجي آخر، يمكن كذلك قراءة قيمه العمومية أو استدعاء دواله العمومية.

## مراجع مكوّنات تشغيل Lua [#getting-a-behaviour]

يتيح `Script` الوصول إلى مكوّن النص البرمجي الحالي، أما الوصول إلى نص آخر فيتم بربط مكوّن `CVRLuaClientBehaviour` الذي يشغّله في `BoundObjects`، أو بالبحث عنه بواسطة `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` على GameObject متاح للنص الحالي. وفي الحالتين يتيح المرجع الوصول إلى الأعضاء أنفسهم.

يضمّ المكوّن أيضًا الأعضاء المعتادة في مكوّنات Unity، وهي `gameObject` و`transform` و`name` و`tag` و`enabled` (لا تُعدّل هذه الخاصية إلا لمكوّن ضمن محتوى النص البرمجي)، و`isActiveAndEnabled` و`CompareTag` ومجموعة دوال `GetComponent*`.

## الخصائص [#properties]

| الاسم | الوصف |
| --- | --- |
| `Hash : string` | قيمة تجزئة النص البرمجي بخوارزمية SHA-512، ممثَّلة بترميز Base64. |
| `HashBytes : byte[]` | قيمة التجزئة ذاتها في مصفوفة بايتات. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | اسم أصل النص البرمجي. |
| `PathArray : string[]` | أجزاء المسار المؤدّي إلى المكوّن في التسلسل الهرمي. |
| `IsScriptInitialized : bool` | تبيّن ما إذا اكتملت تهيئة النص البرمجي. |
| `Globals : Table` | جدول الأسماء العمومية الخاص بالنص البرمجي. |

## الدوال [#methods]

| الدالة | الوصف |
| --- | --- |
| `Crash(string message) : void` | تسجّل الدالة `message` على أنها خطأ وتعرض رسالة خطأ منبثقة، ثم تعطّل المكوّن وتتخلّص من المفسّر، مع إبقاء المكوّن على GameObject. |
| `Destroy(string message) : void` | تؤدّي وظيفة `Crash` ثم تزيل المكوّن. |
| `GetPath() : string` | تعيد مسارًا يبدأ بعلامة `/`، تليها أجزاء `PathArray` وبين كل جزء وآخر علامة `/`. |
| `GetOwnerID() : string` | تعيد معرّف مستخدم الأفاتار أو معرّف اللاعب الذي استدعى العنصر، وتعيد `"SYSTEM"` إذا كان المحتوى عالمًا. |
| `GetObjectID() : string` | تعيد معرّف أصل المحتوى الذي يتبعه النص البرمجي، سواء أكان أفاتارًا أم عنصرًا قابلًا للاستدعاء أم عالمًا. |
| `CallGlobalFunction(string name, ...) : value` | تستدعي الدالة العمومية المحدّدة بالاسم `name` بأي عدد من الوسائط وتعيد نتيجتها. ويؤدّي تمرير اسم دالة حدث، مثل `Start` أو `Update` أو `OnTriggerEnter`، إلى رفض الاستدعاء وظهور خطأ. |
| `GetGlobalBoolean(string name) : bool?` | تعيد قيمة الاسم العمومي بصيغة منطقية، أو `nil` إذا كان النص البرمجي متوقّفًا. |
| `GetGlobalNumber(string name) : number?` | تعيد قيمة الاسم العمومي في صورة عدد. |
| `GetGlobalString(string name) : string?` | تعيد قيمة الاسم العمومي في صورة سلسلة نصية. |
| `GetGlobalTable(string name) : table?` | تعيد الجدول الذي يشير إليه الاسم العمومي بصيغة تتيح القراءة فقط. |

يقتصر الوصول بهذه الطريقة على الأسماء العمومية، لذا فإن تعريف الدوال والمتغيّرات باستخدام `local` هو الوسيلة الأساسية لإبقاء تفاصيل التنفيذ داخل النص البرمجي، إذ يتعذّر على النصوص الأخرى استدعاء تلك الدوال أو قراءة تلك المتغيّرات. وترد التفاصيل في صفحة [الأمان](../security#rule-1-scope).

## مثال [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
