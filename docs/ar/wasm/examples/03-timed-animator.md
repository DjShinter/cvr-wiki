---
title: "03: التحريك الدوري"
description: حركة تردّدية على محور قابل للضبط، مع دوال عامة للتحكّم فيها وقت التشغيل.
tags: [wasm, examples, animation]
source: docs/examples/03_TimedAnimator.cs
sourceHash: "3cbe304007e8"
---

يُحرّك النص البرمجي مكوّن `Transform` ذهابًا وإيابًا حول موضعه الابتدائي وفق موجة جيبية، وهي حركة تكفي لجعل كائن قابل للإمساك يطفو أو منصّة تتمايل، ولإنشاء حركات مشابهة في وضع الخمول. وتُمثَّل السعة والتردّد والمحور بحقول عامة، فيما تحمل الدوال `Play` و`Stop` و`SetAmplitude` و`SetFrequency` السمة `[ExternallyVisible]`، فيمكن ربطها بأزرار الواجهة أو بأحداث حيّز تشغيل، كما يمكن استدعاؤها من نصوص برمجية أخرى. ويشترط تعديل الموضع أن يكون الهدف داخل المحتوى الذي ينتمي إليه النص البرمجي (النطاق `Self`).

## إعداد المشهد [#scene-setup]

يُرفق النص البرمجي `TimedAnimator` بـ GameObject واحد، ويُضاف مكوّن `CCKWasmProjectDescriptor` إلى جذر المحتوى. ويمكن ربط الحقل `Target` بمكوّن Transform على أحد الكائنات المتفرّعة من جذر المحتوى، وإذا تُرك فارغًا استُخدم مكوّن Transform على الكائن الذي يحمل النص البرمجي.

## الشيفرة [#code]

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

يحتفظ الحقل `cachedAxis` بالمحور بعد تطبيعه، فلا يُعاد حساب `sqrt` داخل `axis.normalized` في كل إطار. ويظلّ `axis` حقلًا عامًا يمكن ضبطه من لوحة Inspector، على أن يسري التعديل عند الاستدعاء التالي للدالة `Play()`.

ترد الشيفرة في الملف المصدري `examples/03_TimedAnimator.cs`.

## نموذج الأذونات [#permission-model]

| الاستدعاء | المالك | النطاق |
| --- | --- | --- |
| `Transform.localPosition` (قراءة) | أي مالك | `Self` أو محتوى خارجي |
| `Transform.localPosition` (كتابة) | أي مالك | `Self` فقط |
| `Time.time` | أي مالك | أي نطاق |

يُنفَّذ كلّ من `Mathf.Sin` و`Vector3.normalized` بشيفرة C# في البيئة الضيفة من دون استدعاء المضيف. وإذا سُحب إلى الحقل `Target` مكوّن Transform من محتوى آخر، مثل عنصر آخر قابل للاستدعاء أو لاعب، طرحت أول محاولة لتعديل الموضع الاستثناء `WasmAccessDeniedException`. وتبيّن صفحة [الأذونات](../permissions.md) سبب اشتراط النطاق `Self` للكتابة.

## حفظ الموضع الابتدائي في `originLocalPosition` [#why-store-originlocalposition]

لولا هذا الحقل لتأرجح الكائن حول النقطة `(0,0,0)` في الإحداثيات المحلية بدلًا من الموضع المحدّد في المحرّر. ويظلّ موضع المحرّر مركزًا للحركة لأن النص البرمجي يسجّله عند أول استدعاء للدالة `Start`، فيما تُدرج السمة `[WasmSerialized]` الحقل الخاص ضمن الحالة المتسلسلة. وتوضّح صفحة [التسلسل](../serialization.md) سبب الحاجة إلى هذه السمة مع الحقول الخاصة.

## تجارب على اتجاه الحركة وضبطها [#things-to-try]

يمكن تحريك الكائن قطريًا بضبط `axis` على `new Vector3(1f, 0f, 1f)`، أو تدويره باستبدال الكتابة إلى `target.localPosition` بعملية الإسناد `target.localRotation = Quaternion.Euler(0f, offset * 90f, 0f)`. وتُظهر السمة `[Range(0.1f, 5f)]` منزلقًا للحقل `frequencyHz` في لوحة Inspector، ويقتصر أثرها على المحرّر. أمّا ربط `SetAmplitude(float)` بمنزلق في الواجهة فيتيح ضبط الحركة أثناء التشغيل.
