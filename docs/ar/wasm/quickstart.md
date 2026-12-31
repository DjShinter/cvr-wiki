---
title: البدء السريع مع WASM
description: 'كتابة أول نص WASM في ChilloutVR وبناؤه وتشغيله لإظهار رسالة "Hello, world!" في سجل اللعبة.'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

يشرح هذا الدليل خطوات إنشاء نص برمجي من نوع `WasmBehaviour` من البداية، وإضافته إلى كائن في عالم، وبناء العالم باستخدام Build & Test، ثم العثور على الرسالة في سجل اللعبة. تستغرق الخطوات بضع دقائق لمن سبق له كتابة نص برمجي في Unity، بالإضافة إلى وقت تنزيل الأدوات لأول مرة.

## المتطلّبات [#what-you-need]

يلزم تثبيت ChilloutVR على الفرع التجريبي public-scripting (ويعمل فرع public-nightly أيضًا). تزيل اللعبة في الفرع الافتراضي نصوص WASM من كل عالم وعنصر قابل للاستدعاء وأفاتار تحمّله، فلا تعمل النصوص فيه. يلزم في Unity مشروع يحتوي على CCK الخاص بلعبة ChilloutVR وحزمة برمجة WASM، باستخدام إصدار من 2021.3.19f1 إلى 2022.3.61f1 من المحرّر على Windows أو Linux، مع ضبط منصة البناء المستهدفة على Windows. يرفض CCK إصدارات المحرّر خارج هذا النطاق بالرسالة "Unity version '...' is not supported." وعلى Linux يلزم إضافة Windows Build Support كما هو موضّح في صفحة [Linux](/linux). لا يزال CCK الخاص بتقنية WASM في مرحلة اختبار مغلقة، ولا تزال واجهته البرمجية تتغيّر بين الإصدارات.

تُنزَّل أدوات التصريف عند البناء لأول مرة، لذا يلزم اتصال بالإنترنت وبضع دقائق للانتظار. تستغرق عمليات البناء التالية بضع ثوانٍ.

## الخطوة 1. إنشاء النص البرمجي [#step-1-create-the-script]

يُنشأ الملف من نافذة Project باختيار Create > CVR Wasm Behavior (C#) وتسميته `HelloWorld`. بعد فتحه تُضاف تعليمة تسجيل إلى الدالة `Start` كما في المثال.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

هناك ثلاثة أجزاء أساسية في القالب. تستورد تعليمة `using WasmScripting;` النوع `WasmBehaviour` والسمات. وتحدّد عبارة `: WasmBehaviour` الصنف الأساسي بدلًا من `MonoBehaviour`، الذي لا يمكن استخدامه في هذه النصوص. ويلزم وجود الكلمة `partial` لأن عملية البناء تولّد الجزء الآخر من الصنف. يسهّل الوسم `[HelloWorld]` في بداية الرسالة العثور عليها، إذ لا يبيّن السجل اسم النص البرمجي الذي سجّل كل سطر.

## الخطوة 2. إضافة النص البرمجي إلى المحتوى [#step-2-put-it-in-your-content]

يُفضّل استخدام عالم في الاختبار الأول. ففي نسخة اللعبة الحالية لا تستدعي ميزة Build & Test العناصر القابلة للاستدعاء (تعرض ChilloutVR الرسالة "Loading local test prop" ولا يظهر شيء)، وتطرح نصوص الأفاتارات استثناءً عند كل استدعاء تقريبًا (انظر [نصوص الأفاتارات البرمجية](permissions.md#avatar-scripts)). لاختبار نص برمجي على عنصر قابل للاستدعاء، يلزم رفع العنصر واستدعاؤه داخل اللعبة.

1. حدّد كائنًا في مشهد العالم. يكفي كائن فارغ.
2. انقر على Add Component في لوحة Inspector، وابحث عن `HelloWorld` ثم أضِفه.

يعثر CCK على النص البرمجي عند البناء دون الحاجة إلى أي إعداد آخر.

## الخطوة 3. البناء والاختبار [#step-3-build-and-test]

1. افتح لوحة تحكّم CCK وحدّد العالم.
2. غيّر وضع البناء إلى Local Test واضغط على Build & Test.
3. في عملية البناء الأولى، انتظر بينما يعرض شريط التقدّم الرسائل "Installing .NET SDK" و"Installing WASI SDK" و"Installing CCK Wasm Module". ثم تبدأ مرحلة "Compiling Wasm"، وتعمل ChilloutVR بالمحتوى الناتج.

إذا فشل البناء، توضّح الأسطر الحمراء في نافذة Console في Unity السبب. وتشرح صفحة [البناء](build-pipeline.md#where-build-errors-appear) كيفية قراءتها.

## الخطوة 4. العثور على الرسالة [#step-4-find-your-message]

تغادر ChilloutVR الجلسة الحالية تلقائيًا وتحمّل العالم في جلسة اختبار محلية لا تضمّ أي لاعب آخر، مع عرض الرسالة "Loading local test world". ينفّذ النص البرمجي الدالة `Start` فور اكتمال تحميل العالم. تظهر الرسالة الآتية عند البحث في سجل اللعبة عن `[HelloWorld]`.

```text
[HelloWorld] Hello, world!
```

على Windows يوجد السجل `Player.log` في المجلد `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`. وعند تشغيل اللعبة باستخدام Proton، يوجد في المجلد المقابل داخل بيئة Proton الخاصة باللعبة، `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/`. يُفتح مجلد السجلّات من داخل اللعبة عبر Settings > Support > Open Logs Folder. تبدأ اللعبة سجلًا جديدًا عند كل تشغيل، لذا يلزم الاطّلاع عليه قبل إعادة تشغيلها. وترد تفاصيل قراءته في صفحة [أخطاء التصريف وتنقيح الأخطاء](errors-and-debugging.md).

## موضوعات للمتابعة [#what-to-read-next]

تشرح صفحة [كتابة نصوص WASM البرمجية](authoring.md) قواعد أصناف النصوص البرمجية وكيفية تعاونها. وتعرض صفحة [الأحداث](events.md) جميع الأحداث التي يمكن الاستجابة لها، مثل `Update` و`OnPlayerJoined` وأحداث أحياز التشغيل، وتوضّح صفحة [ما يمكن للنص البرمجي الوصول إليه](permissions.md) سبب طرح الاستثناءات في بعض الاستدعاءات. وتبيّن صفحة [دورة حياة النص البرمجي](runtime-lifecycle.md) مراحل التنفيذ والعملاء الذين ينفّذون الشيفرة.

تتدرّج صفحة [الأمثلة](/wasm/examples/) من هذا المثال حتى نظام سباق متكامل، وتتناول صفحة [استكشاف الأخطاء وإصلاحها](troubleshooting.md) المشكلات الشائعة في التجربة الأولى، مثل أول عملية بناء يبدو أنها توقّفت، أو نوع ينجح تصريفه في Unity ويفشل عند البناء، أو نص ينجح تصريفه دون أن يكون له أي أثر عند التشغيل.
