---
title: "البدء باستخدام Lua"
description: "إعداد مشروع CCK لتحرير نصوص ChilloutVR المكتوبة بلغة Lua في VSCode باستخدام إضافة LuaLS، وإنشاء أول أصل لنص برمجي."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

نصوص Lua البرمجية في ChilloutVR ملفات نصية عادية تُحرَّر خارج Unity. يدعم CCK محرّر VSCode مع إضافة `sumneko.lua` (LuaLS). بعد تثبيت المحرّر والإضافة، يُختار *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* في Unity مرة واحدة لكل مشروع.

## تثبيت الأدوات [#install-the-tools]

يلزم وجود مشروع CCK صالح للعمل في Unity، ومحرّر [Visual Studio Code](https://code.visualstudio.com/) مع إضافة [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

يتطلّب اختبار النصوص البرمجية داخل اللعبة أيضًا استخدام فرع public-scripting أو public-nightly على Steam، لأن الفرع الافتراضي لا يشغّل النصوص البرمجية.

## إعداد المشروع [#configure-the-project]

يكفي إجراء هذا الإعداد مرة واحدة لكل مشروع.

1. أغلق جميع نوافذ VSCode، فقد يستبدل VSCode ملف الإعدادات ما دام الملف مفتوحًا فيه.
2. اختر *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* من محرّر Unity.

يضيف خيار القائمة مجلد `LuaStubs/Common` الخاص بحزمة CCK إلى `Lua.workspace.library` في ملف إعدادات المشروع `.vscode/settings.json`. يعمل الخيار بالتبديل، فتظهر بجانبه علامة اختيار ما دام المشروع معدًّا، ويؤدّي اختياره مرة أخرى إلى إزالة الإدخال. بعد الإعداد، يعرض CCK فتح صفحة الإضافة ووثائق Lua.

:::note
لا يحتوي مجلد `LuaStubs/Common` في إصدار CCK 4.0.3 Preview.2 إلا على ملف `config.json` ومجلد `library` فارغ، لذا يصل LuaLS إلى المجلد من دون أي تعريفات للواجهة البرمجية، ولا تتوفّر معلومات عن واجهة اللعبة البرمجية للإكمال التلقائي. ترد تفاصيل الواجهة المتاحة فعليًا في [مرجع الواجهة البرمجية](/lua/api/) و[دليل الربط](/lua/api/bindings/).
:::

## فتح مجلد المشروع في VSCode [#open-the-project-not-the-file]

يُفتح مجلد المشروع (المجلد الذي يحتوي على `Assets`) في VSCode بدلًا من فتح ملفات `*.lua` منفردة. تقرأ إضافة LuaLS إعدادات مساحة العمل من ذلك المجلد، ومن دون هذه الإعدادات لا يعمل الإكمال التلقائي ولا فحص الشيفرة.

## إنشاء نص برمجي [#create-a-script]

يُنشأ النص بالنقر بزر الفأرة الأيمن على أحد المجلدات في نافذة Project واختيار *Create* > *CVR Lua Script*. يحمل الملف الجديد الاسم `NewLuaScript.lua` إلى أن يُعاد تسميته، ويستند إلى قالب CCK الذي يحتوي على دالتَي `Start()` و`Update()` فارغتين. يُسحب الملف إلى حقل Script Asset في مكوّن `CVR Lua ClientBehaviour`، ولا يقبل الحقل إلا ملفات `.lua`.

يخزّن Unity نص الشيفرة في الأصل عند استيراد الملف، وهذا النص المخزّن هو ما يُضمّن في المحتوى المرفوع. بعد تعديل نص برمجي في VSCode، يلزم الرجوع إلى Unity لكي يلتقط التغيير قبل البناء. وتعرض لوحة Inspector الخاصة بالمكوّن النص المخزّن حاليًا، مما يتيح التحقّق منه بسرعة.

ترد الخطوات التالية في [أول نص برمجي بلغة Lua](/lua/hello-world/).
