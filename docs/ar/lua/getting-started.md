---
title: "البدء باستخدام Lua"
description: "اضبط مشروع CCK لتتمكّن من تحرير نصوص Lua البرمجية الخاصة بـ ChilloutVR في VSCode باستخدام إضافة LuaLS."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

نصوص Lua البرمجية الخاصة بـ ChilloutVR ملفات نصية عادية. يدعم CCK تحريرها في VSCode باستخدام إضافة `sumneko.lua` (LuaLS). ثبّت البرنامج والإضافة، ثم اختر *ChilloutVR CCK* > *Scripting* > *Set Up VSCode* في Unity مرة واحدة لكل مشروع.

## ثبّت الأدوات

1. جهّز مشروع CCK يعمل في Unity.
2. ثبّت [Visual Studio Code](https://code.visualstudio.com/) وإضافة [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua).

## اضبط المشروع

يكفي أن تضبط كل مشروع مرة واحدة.

1. أغلق جميع نوافذ VSCode كي لا يستبدل ملف الإعدادات وهو مفتوح فيه.
2. في محرّر Unity، اختر *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*.

يضيف هذا الخيار مجلد `LuaStubs/Common` التابع لـ CCK إلى `Lua.workspace.library` في ملف `.vscode/settings.json` الخاص بالمشروع. تظهر علامة صح بجانب الخيار ما دام المشروع مضبوطًا، ويُحذف الإدخال إذا اخترته مرة أخرى. بعد الإعداد، يعرض عليك CCK فتح صفحة الإضافة ووثائق Lua.

:::note
في إصدار CCK 4.0.2 Preview.3، لا يضم مجلد `LuaStubs/Common` سوى ملف `config.json` ومجلد `library` فارغ. وهكذا يصل LuaLS إلى المجلد، لكن قد يجد فيه بعض تعريفات الواجهة البرمجية أو لا يجد أيًّا منها. لمعرفة ما تتيحه الواجهة فعليًا، راجع [مرجع الواجهة البرمجية](/lua/api/) و[دليل الربط](/lua/api/bindings/).
:::

## افتح مجلد المشروع

افتح مجلد المشروع (المجلد الذي يحتوي على `Assets`) في VSCode، حتى إذا كنت ستعدّل ملفًا واحدًا من ملفات `*.lua`. يقرأ LuaLS إعدادات مساحة العمل من ذلك المجلد، ويحتاج إليها للإكمال التلقائي وفحص الشيفرة.

## أنشئ نصًا برمجيًا

انقر بزر الفأرة الأيمن على مجلد في نافذة Project واختر *Create* > *CVR Lua Script*. ينشئ CCK الملف من قالب فيه الدالتان `Start()` و`Update()` فارغتين. تابع مع [نصك البرمجي الأول](/lua/hello-world/).
