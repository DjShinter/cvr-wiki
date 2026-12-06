---
title: "البدء باستخدام Lua"
description: "إعداد مشروع CCK لتحرير نصوص ChilloutVR المكتوبة بلغة Lua في VSCode باستخدام إضافة LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

نصوص Lua في ChilloutVR ملفات نصية عادية، والمحرّر الذي يدعمه CCK لتحريرها هو VSCode مع إضافة `sumneko.lua` (LuaLS). بعد تثبيت البرنامج والإضافة، يُختار *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* في Unity مرة واحدة لكل مشروع.

## الأدوات المطلوبة [#install-the-tools]

1. مشروع CCK صالح للعمل في Unity.
2. [Visual Studio Code](https://code.visualstudio.com/) مع إضافة [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## إعداد المشروع [#configure-the-project]

يكفي إجراء هذا الإعداد مرة واحدة لكل مشروع.

1. أغلق جميع نوافذ VSCode، فقد يستبدل البرنامج ملف الإعدادات ما دام مفتوحًا فيه.
2. اختر *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* من محرّر Unity.

يضيف هذا الخيار مجلد `LuaStubs/Common` من طقم CCK إلى `Lua.workspace.library` في ملف إعدادات المشروع `.vscode/settings.json`. وتظهر بجانبه علامة اختيار ما دام الإعداد مفعّلًا، فإذا اختير مرة أخرى أزال الإدخال من الملف. وبعد الإعداد، يعرض CCK فتح صفحة الإضافة ووثائق Lua.

:::note
لا يحتوي مجلد `LuaStubs/Common` في إصدار CCK 4.0.2 Preview.3 إلا على ملف `config.json` ومجلد `library` فارغ، لذا يصل LuaLS إلى المجلد، لكنّه لا يجد فيه إلا قدرًا ضئيلًا من تعريفات الواجهة البرمجية، إن وجد أيًّا منها. وترد تفاصيل ما تتيحه الواجهة فعليًا في [مرجع الواجهة البرمجية](/lua/api/) و[دليل الربط](/lua/api/bindings/).
:::

## فتح مجلد المشروع في VSCode [#open-the-project-not-the-file]

يُفتح مجلد المشروع في VSCode، وهو المجلد الذي يحتوي على `Assets`، حتى عند تحرير ملف واحد من ملفات `*.lua`. فإضافة LuaLS تقرأ إعدادات مساحة العمل من مجلد المشروع، ومن دون هذه الإعدادات لا يعمل الإكمال التلقائي ولا فحص الشيفرة.

## إنشاء نص برمجي [#create-a-script]

يُنشأ الملف بالنقر بزر الفأرة الأيمن على أحد المجلدات في نافذة Project واختيار *Create* > *CVR Lua Script*. ويستند الملف الجديد إلى قالب CCK الذي يحتوي على الدالتين `Start()` و`Update()` من دون تعليمات فيهما. وترد الخطوات التالية في [أول نص برمجي بلغة Lua](/lua/hello-world/).
