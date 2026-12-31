---
title: "03: التحريك الدوري"
description: حركة تردّدية لمكوّن Transform على محور قابل للضبط، مع دوال عامة للتحكّم فيها وقت التشغيل.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "e03f6d5cd6b1"
---

يحرّك هذا النص البرمجي مكوّن `Transform` وفق موجة جيبية حول موضعه الابتدائي. وتكفي هذه الحركة لجعل الكائنات القابلة للإمساك تطفو والمنصّات تتأرجح صعودًا وهبوطًا، وإنشاء حركات مشابهة في وضع الخمول. وتُضبط السعة والتردّد والمحور من حقول لوحة Inspector، بينما تحمل الدوال `Play` و`Stop` و`SetAmplitude` و`SetFrequency` السمة `[ExternallyVisible]`، ويمكن استدعاؤها من أزرار الواجهة أو مكوّن `CVR Interactable` أو نصوص برمجية أخرى. ويعمل المثال في عالم أو عنصر قابل للاستدعاء.

## إعداد المشهد [#scene-setup]

1. أضف مكوّن `TimedAnimator` إلى GameObject في العالم أو العنصر القابل للاستدعاء.
2. اترك الحقل `Target` فارغًا لتحريك GameObject نفسه، أو اسحب إليه مكوّن Transform آخر ينتمي إلى العالم أو العنصر القابل للاستدعاء نفسه.
3. اضبط `Axis` و`Amplitude` (بالمتر) و`Frequency Hz`، وألغِ تحديد `Auto Start` إذا كان المطلوب بدء الحركة بزر.
4. اربط الأزرار اختياريًا بالدالتين `Play` و`Stop` من قوائم On Click () الخاصة بها، كما في [02: عدّاد النقرات](02-click-counter.md).

## الشيفرة [#code]

يعمل هذا النص البرمجي في عالم أو عنصر قابل للاستدعاء.

```csharp
using UnityEngine;
using WasmScripting;

public partial class TimedAnimator : WasmBehaviour
{
    public Transform target;
    public Vector3 axis = Vector3.up;
    public float amplitude = 1.0f;
    public float frequencyHz = 0.5f;
    public bool autoStart = true;

    [WasmSerialized] private Vector3 originLocalPosition;
    [WasmSerialized] private Vector3 cachedAxis;
    [WasmSerialized] private bool running;
    [WasmSerialized] private float startTime;

    void Start()
    {
        if (target == null) target = transform;
        originLocalPosition = target.localPosition;
        cachedAxis = axis.normalized;
        if (autoStart) Play();
    }

    void Update()
    {
        if (!running || target == null) return;
        float t = Time.time - startTime;
        float offset = Mathf.Sin(t * frequencyHz * 2f * Mathf.PI) * amplitude;
        target.localPosition = originLocalPosition + cachedAxis * offset;
    }

    [ExternallyVisible]
    public void Play()
    {
        if (running) return;
        cachedAxis = axis.normalized;
        running = true;
        startTime = Time.time;
    }

    [ExternallyVisible]
    public void Stop()
    {
        running = false;
        if (target != null) target.localPosition = originLocalPosition;
    }

    [ExternallyVisible]
    public void SetAmplitude(float a) => amplitude = Mathf.Max(0f, a);

    [ExternallyVisible]
    public void SetFrequency(float hz) => frequencyHz = Mathf.Max(0.01f, hz);
}
```

يمكن أيضًا تنزيل النص من [/assets/examples/03_TimedAnimator.cs](/assets/examples/03_TimedAnimator.cs).

يحتفظ الحقل `cachedAxis` بالمحور بعد تطبيعه لتجنّب إعادة تطبيعه في كل إطار. ويظلّ `axis` حقلًا عامًا قابلًا للضبط من لوحة Inspector، لكن التعديل لا يسري إلا عند الاستدعاء التالي للدالة `Play()`.

## الغرض من حفظ `originLocalPosition` [#why-store-originlocalposition]

لولا هذا الحقل لتأرجح الكائن حول النقطة `(0,0,0)` في الإحداثيات المحلية بدلًا من الموضع المحدّد في المحرّر. وحفظ الموضع الابتدائي في `Start` يبقي الموضع المحدّد مركزًا للحركة. ولا تعني السمة `[WasmSerialized]` سوى حفظ قيمة الحقل وقت البناء، إذ يبدأ النص البرمجي من جديد عند كل تحميل (توضّح صفحة [التسلسل](../serialization.md) القواعد).

## نطاق عمل المثال [#where-it-works]

يمكن قراءة مكوّن Transform لأي كائن، لكن الكتابة إلى `localPosition` تقتصر على الكائنات داخل المحتوى الخاص بالنص البرمجي، أي الكائنات في مشهد العالم لنص العالم، والكائنات المتفرّعة من العنصر القابل للاستدعاء لنص ذلك العنصر. وإذا سُحب إلى الحقل `Target` مكوّن Transform من محتوى آخر، مثل عنصر قابل للاستدعاء يخصّ لاعبًا آخر أو أفاتار، تطرح أول عملية كتابة استثناءً يفيد بأن الهدف لا ينتمي إلى المحتوى الخاص بالنص البرمجي، ويظهر الخطأ في سجل اللعبة. وتُنفّذ `Mathf.Sin` وعمليات حساب المتّجهات داخل النص البرمجي وتعمل في جميع أنواع المحتوى، بينما تعمل `Time.time` في العوالم والعناصر القابلة للاستدعاء. وفي الأفاتار، تطرح `Time.time` واستدعاءات Transform استثناءً في النسخة الحالية من اللعبة ([أمثلة سياق الأفاتار](avatar/index.md)).

يشغّل كل عميل نسخته الخاصة من النص البرمجي، لذا لا تتزامن الحركة بين اللاعبين. وتبدأ الموجة عند تحميل المحتوى لدى كل لاعب، فقد يرى لاعبان الكائن في موضعين مختلفين من مسار الموجة. لا يشكّل ذلك عادةً مشكلة في العالم، ويمكن عند الحاجة ضبط طور الموجة بناءً على قيمة مشتركة تُرسل عبر [الاتصال عبر الشبكة](../networking.md).

## اختبار المثال [#test-it]

يُستخدم خيار Build & Test في أداة البناء ضمن CCK لمشاهدة حركة الكائن. وإذا رُبطت الأزرار، فإن الضغط على Stop يعيد الكائن إلى موضعه الابتدائي، والضغط على Play يبدأ الحركة من جديد.

## تجارب إضافية [#things-to-try]

يمكن ضبط `axis` على `new Vector3(1f, 0f, 1f)` للتحريك قطريًا، أو استبدال الكتابة إلى `target.localPosition` بعملية تدوير باستخدام `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. وتُظهر إضافة السمة `[Range(0.1f, 5f)]` إلى `frequencyHz` منزلقًا في لوحة Inspector (يقتصر أثرها على المحرّر، وتعمل أيضًا السمتان `[Header]` و`[Tooltip]`، لكن السمتين `[Min]` و`[TextArea]` تتسبّبان في فشل البناء في وحدة CCK الحالية). ويتيح ربط `SetAmplitude(float)` بمنزلق في الواجهة ضبط الحركة أثناء التشغيل.
