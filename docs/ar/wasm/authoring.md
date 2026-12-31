---
title: كتابة نص برمجي لـ WASM
description: "كتابة نص WASM في ChilloutVR: قواعد أصناف النصوص البرمجية، وكيف تستدعي بعضها وتُضاف وقت التشغيل، وميزات C# غير المتاحة."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "9c23dab2c3fb"
---

نص WASM البرمجي هو صنف بلغة C# يرث `WasmBehaviour` ويُضاف كمكوّن إلى كائن داخل عالم أو عنصر قابل للاستدعاء أو أفاتار. تشبه كتابته كتابة صنف `MonoBehaviour` في Unity، مع بعض القواعد التي يفرضها تصريفه إلى وحدة تعمل في بيئة معزولة. وتشمل هذه الصفحة تلك القواعد وأنماط العمل المشترك بين النصوص البرمجية.

## إنشاء مكوّن تشغيل [#create-a-behaviour]

يُنشأ النص من نافذة Project باختيار Create > CVR Wasm Behavior (C#). ينشئ Unity الملف `NewWasmBehavior.cs` من القالب الآتي، ويسمّي الصنف باسم الملف.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

يكفي إضافة النص البرمجي كمكوّن إلى أي كائن داخل المحتوى ثم بناؤه. يعثر CCK تلقائيًا على جميع مكوّنات النصوص البرمجية في المحتوى، بما فيها الموجودة على كائنات غير نشطة، فلا يلزم إعداد آخر. مكوّن CCK Wasm Project Descriptor اختياري ولا يضمّ سوى إعدادات البناء (انظر [عملية البناء](build-pipeline.md#project-descriptor)).

## قواعد أصناف النصوص البرمجية [#rules-for-script-classes]

| القاعدة | نتيجة مخالفتها |
| --- | --- |
| وراثة `WasmBehaviour` مباشرةً أو عبر صنف أساسي مخصّص. | يفشل تصريف الصنف الذي يرث `MonoBehaviour` ضمن الوحدة بالخطأ `CS7036` ولا يعمل في اللعبة. |
| تعريف الصنف باستخدام `partial`. | تضيف عملية البناء الجزء الآخر من تعريف الصنف، وتفشل بالخطأ `CS0260`. |
| الإبقاء على مُنشئ عام بلا معاملات، أو عدم تعريف مُنشئ. | يؤدّي المُنشئ ذو المعاملات إلى فشل البناء بالخطأ `CS7036` في ملف تولّده عملية البناء، ويؤدّي المُنشئ بلا معاملات من نوع `private` أو `protected` إلى الخطأ `WASM0001`. يمكن إجراء التهيئة في `Awake` أو `Start`. |
| تعريف صنف نص برمجي واحد في كل ملف، باسم مطابق لاسم الملف. | يشترط Unity تطابق الاسمين للمكوّنات. وقد يؤدّي وجود صنف نص برمجي إضافي في الملف إلى إنشاء اللعبة نصًا برمجيًا غير المقصود، إذ ترقّم عملية البناء الأصناف بحسب أسمائها. |
| تخصيص اسم فريد لكل صنف نص برمجي، حتى عبر نطاقات الأسماء المختلفة. | تميّز عملية البناء بين الأصناف بالاسم وحده، لذا يفشل البناء عند تكرار الاسم حتى في نطاقَي أسماء مختلفين. يظهر التحذير `CS8785` بأن اسم الملف المولّد يجب أن يكون فريدًا، يليه `error CS0103: The name 'WasmInitializationHelper' does not exist in the current context`. |
| تعريف دوال الأحداث في الصنف الأساسي المشترك باستخدام `protected`. | تؤدّي دالة حدث من نوع `private` في الصنف الأساسي إلى فشل البناء بالخطأ `CS0122`. |
| عدم تعريف الحقول العامة باستخدام `readonly`. | يفشل البناء بالخطأ `CS0192` (انظر [التسلسل](serialization.md#which-fields-are-included)). |

يمكن استخدام أصناف أساسية مجرّدة ما دامت الأصناف المضافة إلى الكائنات غير مجرّدة. ويعمل تعريف نطاق الأسماء على مستوى الملف أيضًا.

## العمل المشترك بين النصوص البرمجية [#how-scripts-work-together]

تعمل جميع النصوص البرمجية للمحتوى الواحد في وحدة واحدة، لذا تتعامل فيما بينها مثل نصوص Unity. يظهر الحقل الذي نوعه أحد أصناف النصوص البرمجية في لوحة Inspector، ويشير داخل اللعبة إلى كائن النص البرمجي الآخر. وتعثر الدوال `GetComponent<T>()` و`GetComponentInChildren<T>()` و`GetComponentInParent<T>()` وصيغها التي تُعيد عدة مكوّنات على نصوص المحتوى بحسب أصنافها. وتشترك جميع نصوص المحتوى في الحقول `static`. ويجري استدعاء دالة في نص برمجي آخر كأي استدعاء في C# دون كلفة إضافية.

يعمل النصّان الآتيان في العوالم والعناصر القابلة للاستدعاء.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Scoreboard : WasmBehaviour
{
    public int score;

    public void AddPoints(int points)
    {
        score += points;
        Debug.Log("[Scoreboard] score is now " + score);
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Target : WasmBehaviour
{
    public Scoreboard scoreboard;   // drag the object with the Scoreboard here
    public int points = 10;

    void Start()
    {
        if (scoreboard == null)
            scoreboard = GetComponentInParent<Scoreboard>();
    }

    [ExternallyVisible]
    public void Hit()
    {
        if (scoreboard != null)
            scoreboard.AddPoints(points);
    }
}
```

تتيح السمة `[ExternallyVisible]` لزر في الواجهة أو مكوّن CVR Interactable استدعاء `Hit` (انظر [استدعاء النصوص البرمجية من أحداث Unity](unity-events-rewiring.md)). وتظلّ نصوص المحتويات الأخرى خارج نطاق الوصول، فلا يمكن لنص عنصر قابل للاستدعاء العثور على نص عالم أو استدعاء دواله. وللتواصل مع نُسخ المحتوى لدى العملاء الآخرين، تُستخدم الرسائل عبر [الاتصال عبر الشبكة](networking.md).

## إضافة النصوص البرمجية في وقت التشغيل [#adding-scripts-at-run-time]

ينجح تصريف `AddComponent<T>()` عند استخدامه مع صنف نص برمجي مخصّص، ويعمل في وضع اختبار CCK داخل المحرّر، لكنه يطرح استثناءً في نصوص العوالم والعناصر القابلة للاستدعاء في نسخة اللعبة الحالية. ويمكن بدلًا من ذلك إضافة النص إلى الكائن في Unity مع تعطيل المكوّن بإزالة علامة تحديده، ثم ضبط حقوله من الشيفرة وتفعيله باستخدام `enabled = true`. تُستدعى `OnEnable` عندئذ، ثم `Start` قبل الاستدعاء التالي لـ `Update`. يعمل النصّان الآتيان في العوالم والعناصر القابلة للاستدعاء.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinnerSwitch : WasmBehaviour
{
    public Spinner spinner;   // a Spinner in this prop or world, unticked in the inspector

    [ExternallyVisible]
    public void StartSpinning()
    {
        if (spinner == null) return;

        spinner.degreesPerSecond = 180f;
        spinner.enabled = true;   // OnEnable runs now, Start before its next Update
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

public partial class Spinner : WasmBehaviour
{
    public float degreesPerSecond = 45f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
```

تقتصر إضافة مكوّنات Unity مثل `Light` على العوالم (انظر [الاستدعاءات المتاحة لنصوص العوالم فقط](architecture.md#what-only-world-scripts-can-call))، ولا يمكن لنصوص الأفاتارات إضافة أي مكوّن في نسخة اللعبة الحالية.

## رموز التصريف [#compile-defines]

تعرّف عملية البناء رمزًا واحدًا لنوع المحتوى، مما يتيح استبعاد الشيفرة التي لا تناسبه.

| الرمز | نوع البناء الذي يعرّفه |
| --- | --- |
| `CVR_SCRIPTING_CONTEXT_WORLD` | عالم |
| `CVR_SCRIPTING_CONTEXT_PROP` | عنصر قابل للاستدعاء |
| `CVR_SCRIPTING_CONTEXT_AVATAR` | أفاتار |
| `CVR_SCRIPTING_ENVIRONMENT` | يُعرّف دائمًا عند بناء WASM، ولا يُعرّف عند التصريف الخاص بـ Unity |

تُوضع الاستدعاءات المخصّصة للعوالم داخل شرط `#if CVR_SCRIPTING_CONTEXT_WORLD`، إذ ينجح تصريفها في عنصر قابل للاستدعاء أو أفاتار لكنها لا تُحدث أثرًا. ويُستخدم `#if !CVR_SCRIPTING_ENVIRONMENT` للشيفرة المخصّصة لـ Unity وحده، مثل أدوات المحرّر أو السمات غير المتاحة في الوحدة. وتُحدّد الرموز المخصّصة في Project Defines على المكوّن الواصف للمشروع.

يخصّ المثال الآتي عالمًا أو عنصرًا قابلًا للاستدعاء. أما في الأفاتار، فيطرح `lamp.enabled = true` استثناءً في نسخة اللعبة الحالية (انظر [نصوص الأفاتارات](permissions.md#avatar-scripts)).

```csharp
using UnityEngine;
using WasmScripting;

public partial class Lamp : WasmBehaviour
{
    public Light lamp;

    void Start()
    {
#if CVR_SCRIPTING_CONTEXT_WORLD
        RenderSettings.fog = true;   // world only, so it is left out of prop and avatar builds
#endif
        lamp.enabled = true;
    }

#if !CVR_SCRIPTING_ENVIRONMENT
    // Compiled by Unity for the inspector, never compiled into the module.
    [ContextMenu("Find Lamp")]
    void FindLamp()
    {
        lamp = GetComponentInChildren<Light>();
    }
#endif
}
```

## الميزات غير المتاحة [#what-is-not-available]

| الميزة غير المتاحة | البديل |
| --- | --- |
| `StartCoroutine` و`Invoke` و`InvokeRepeating` | لا ينجح تصريفها. يمكن حساب الزمن في `Update`. |
| خيوط التنفيذ والشيفرة غير المتزامنة التي تنتظر باستخدام `async` | لا توجد خيوط تنفيذ في الوحدة، ولا توجد آلية تستأنف تنفيذ الدالة المنتظرة (انظر [كيفية تشغيل النصوص البرمجية](architecture.md#one-thread-one-call-at-a-time)). |
| `System.IO` و`System.Net` و`UnityEngine.Application` وسائر الواجهات البرمجية خارج البيئة المعزولة | تسرد صفحة [الواجهات غير المتاحة](api/not-exposed.md) البدائل، مثل [تخزين الملفات](file-storage.md) في العوالم. |
| الاستبطان (`Type.GetType` و`GetMethod` و`Activator.CreateInstance`) | يمكن استخدام `switch` أو المفوّضات أو تفعيل Enable Reflection (انظر [عملية البناء](build-pipeline.md#reflection)). |
| `OnMouseDown` وسائر أحداث الفأرة و`OnGUI` | يمكن استخدام زر في الواجهة أو مكوّن CVR Interactable أو `CVRInput` (انظر [الأحداث](events.md#mouse-events)). |
| `Debug.DrawLine` و`Debug.DrawRay` | ينجح تصريفهما لكنهما لا يرسمان شيئًا. |
| البيانات في أصول ScriptableObject المخصّصة | تُحفظ البيانات المشتركة في حقول على نص برمجي. |
| النصوص البرمجية على أصول Prefab خارج المشهد | يُوضع الكائن في المشهد أو العنصر القابل للاستدعاء، ويمكن إبقاؤه غير نشط عند الحاجة، ثم إنشاء نسخة منه باستخدام `Instantiate` (في العوالم فقط). |
| تحريك حقول النص البرمجي بواسطة `Animator` | يمكن ضبط القيم من الشيفرة أو قراءة معاملات Animator. |

## التحقّق قبل البناء [#before-you-build]

يلزم التحقّق من أن كل صنف مضاف إلى كائن يرث `WasmBehaviour` ويُعرّف باستخدام `partial`، وأن استدعاءات العوالم فقط في النصوص المشتركة محاطة بشرط `#if CVR_SCRIPTING_CONTEXT_WORLD`، وأن كل دالة يستدعيها زر تحمل السمة `[ExternallyVisible]`. وتتيح [أداة التحقق من النصوص البرمجية](validator.mdx) فحص النص وفق هذه القواعد قبل بدء البناء في Unity.

## صفحات ذات صلة [#related]

تسرد صفحة [الأحداث](events.md) جميع الأحداث وتوقيعاتها، وتوضّح صفحة [التسلسل](serialization.md) الحقول التي تصل إلى اللعبة، وتبيّن صفحة [نطاق وصول النص البرمجي](permissions.md) أسباب رفض الاستدعاءات، وتشرح صفحة [عملية البناء](build-pipeline.md) ما يجري عند بدء البناء.
