---
title: "مكوّن تشغيل Lua"
description: "أعضاء الاسم العمومي Script (CVRLuaClientBehaviour) للتعرّف على النص البرمجي وإيقافه وإزالة مكوّنه وقراءة الأسماء العمومية في نص آخر أو استدعاء دواله العمومية."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

يشير الاسم العمومي `Script` إلى مكوّن `CVRLuaClientBehaviour` الجاري تشغيله. يمكنك من خلاله إيقاف النص البرمجي باستخدام `Crash` أو `Destroy`، ومعرفة أين يعمل باستخدام `GetPath` و`GetOwnerID` و`GetObjectID`، وقراءة القيم العمومية أو استدعاء الدوال العمومية في أي نص برمجي آخر لديك مرجع إليه.

## الحصول على مكوّن تشغيل Lua

يشير `Script` إلى مكوّن النص البرمجي الحالي. للوصول إلى نص آخر، اربط مكوّن `CVRLuaClientBehaviour` الخاص به في `BoundObjects`، أو ابحث عنه باستخدام `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")` على كائن GameObject يمكنك الوصول إليه. تتيح لك الطريقتان الأعضاء أنفسهم.

يتيح المكوّن أيضًا الأعضاء المعتادين للمكوّنات، وهم `gameObject` و`transform` و`name` و`tag` و`enabled` (لا يمكنك تغييرها إلا لمكوّن داخل محتواك)، و`isActiveAndEnabled` و`CompareTag` ومجموعة دوال `GetComponent*`.

## الخصائص

| الاسم | الوصف |
| --- | --- |
| `Hash : string` | قيمة تجزئة SHA-512 للنص البرمجي، مرمّزة بصيغة Base64. |
| `HashBytes : byte[]` | قيمة التجزئة نفسها على هيئة بايتات. |
| `TypeLabel : string` | `"Client Lua"`. |
| `ScriptName : string` | اسم أصل النص البرمجي. |
| `PathArray : string[]` | أجزاء مسار المكوّن في التسلسل الهرمي. |
| `IsScriptInitialized : bool` | ما إذا كان النص البرمجي قد أكمل التهيئة. |
| `Globals : Table` | جدول الأسماء العمومية للنص البرمجي. |

## الدوال

| الدالة | الوصف |
| --- | --- |
| `Crash(string message) : void` | يسجّل `message` بوصفها خطأ، ويعرض نافذة منبثقة للخطأ، ويعطّل المكوّن ويتخلّص من المفسّر. يبقى المكوّن على كائن GameObject. |
| `Destroy(string message) : void` | ينفّذ ما يفعله `Crash` ثم يزيل المكوّن. |
| `GetPath() : string` | يبدأ المسار بـ `/`، ثم تأتي أجزاء `PathArray` مفصولةً بعلامة `/`. |
| `GetOwnerID() : string` | معرّف المستخدم الذي يرتدي الشخصية الافتراضية أو الذي استدعى العنصر. يعيد `"SYSTEM"` للعوالم. |
| `GetObjectID() : string` | معرّف أصل الشخصية الافتراضية أو العنصر القابل للاستدعاء أو العالم الذي يتبعه النص البرمجي. |
| `CallGlobalFunction(string name, ...) : value` | يستدعي الدالة العمومية `name` بأي عدد من الوسائط ويعيد نتيجتها. إذا مرّرت اسم دالة حدث مثل `Start` أو `Update` أو `OnTriggerEnter`، فسيؤدي الاستدعاء إلى خطأ. |
| `GetGlobalBoolean(string name) : bool?` | قيمة الاسم العمومي على هيئة قيمة منطقية، أو `nil` إذا كان النص البرمجي متوقّفًا. |
| `GetGlobalNumber(string name) : number?` | قيمة الاسم العمومي على هيئة عدد. |
| `GetGlobalString(string name) : string?` | قيمة الاسم العمومي على هيئة سلسلة نصية. |
| `GetGlobalTable(string name) : table?` | جدول الاسم العمومي، للقراءة فقط. |

يقتصر الوصول بهذه الطريقة على الأسماء العمومية. صرّح عن الدوال والمتغيّرات باستخدام `local` كي تعزل تفاصيل نصك البرمجي الداخلية، فعندها لا تستطيع النصوص الأخرى استدعاء تلك الدوال أو قراءة تلك المتغيّرات (انظر [الأمان](../security#rule-1-scope)).

## مثال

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
