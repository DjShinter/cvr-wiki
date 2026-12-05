---
title: "03: تحريك دوري"
description: مكوّن Transform يتأرجح على محور يمكنك ضبطه، مع دوال عامة للتحكّم فيه وقت التشغيل.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

يحرّك هذا النص البرمجي مكوّن `Transform` حول موضعه الابتدائي وفق موجة جيبية. يمكنك استخدامه لجعل الكائنات القابلة للإمساك تطفو أو المنصّات تتمايل أو لإضافة حركات مشابهة في وضع الخمول. السعة والتردّد والمحور حقول عامة. وتحمل الدوال `Play` و`Stop` و`SetAmplitude` و`SetFrequency` السمة `[ExternallyVisible]`، لذا يمكنك ربطها بأزرار الواجهة أو بأحداث حيّز تشغيل، أو استدعاؤها من نصوص برمجية أخرى. لتعديل الموضع، يجب أن يكون الهدف داخل محتواك (النطاق `Self`).

## إعداد المشهد

ضع النص البرمجي `TimedAnimator` على كائن GameObject، ومكوّن `CCKWasmProjectDescriptor` على جذر المحتوى. اترك الحقل `Target` فارغًا لاستخدام مكوّن Transform الخاص بكائن النص البرمجي، أو اربطه بمكوّن Transform لكائن فرعي من جذر المحتوى.

## الشيفرة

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

يتجنّب الحقل `cachedAxis` حساب `sqrt` داخل `axis.normalized` في كل إطار. يظل `axis` حقلًا عامًا لتتمكّن من ضبطه في Inspector، لكن التغيير لا يسري إلا عند الاستدعاء التالي لـ `Play()`.

الملف المصدري هو `examples/03_TimedAnimator.cs`.

## نموذج الأذونات

| الاستدعاء | المالك | النطاق |
| --- | --- | --- |
| `Transform.localPosition` (قراءة) | أي مالك | `Self` أو محتوى خارجي |
| `Transform.localPosition` (كتابة) | أي مالك | `Self` فقط |
| `Time.time` | أي مالك | أي نطاق |

يُنفّذ كلّ من `Mathf.Sin` و`Vector3.normalized` بشيفرة C# داخل البيئة الضيفة دون استدعاء المضيف. إذا سحبت مكوّن Transform من محتوى آخر (مثل عنصر آخر قابل للاستدعاء أو لاعب) إلى `Target`، ترمي أول عملية إسناد الاستثناء `WasmAccessDeniedException`. تشرح صفحة [الأذونات](../permissions.md) سبب اشتراط النطاق `Self` للكتابة.

## لماذا نحفظ `originLocalPosition`

لولا هذا الحقل لتأرجح الكائن حول `(0,0,0)` في الإحداثيات المحلية، بدلًا من الموضع الذي وضعته فيه في المحرّر. يحافظ تسجيل الموضع الابتدائي عند أول استدعاء لـ `Start` على الموضع الذي اخترته، وتضمن السمة `[WasmSerialized]` إدراج الحقل الخاص في الحالة المحفوظة بالتسلسل. تشرح صفحة [الحفظ بالتسلسل](../serialization.md) لماذا تحتاج الحقول الخاصة إلى هذه السمة.

## ما يمكنك تجربته

اضبط `axis` على `new Vector3(1f, 0f, 1f)` للتحريك قطريًا، أو استبدل الكتابة إلى `target.localPosition` بتدوير الكائن باستخدام `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. أضف `[Range(0.1f, 5f)]` إلى `frequencyHz` ليظهر منزلق في Inspector. هذه سمة للمحرّر ولا تؤثّر وقت التشغيل. واربط `SetAmplitude(float)` بمنزلق في الواجهة لتضبط الحركة أثناء التشغيل.
