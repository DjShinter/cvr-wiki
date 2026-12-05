---
title: الأداء
description: "حافظ على سرعة نصوص WASM في CVR بتقليل الاستدعاءات التي تعبر حدود الآلة الافتراضية، وحفظ القيم المقروءة لإعادة استخدامها، وتجنّب تخصيص الذاكرة في كل إطار."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

يأتي معظم البطء في نصوص WASM في CVR من عبور الحدود بين الضيف والمضيف، إذ تمرّ بيانات كل استدعاء لـ Unity أو CVR بطبقة الربط كي تتهيّأ للنقل. أما العمليات داخل الضيف (`Mathf` و`Vector3` وعمليات LINQ على مجموعات البيانات المحلية) فكلفتها أقلّ. احفظ ما تقرؤه لإعادة استخدامه، واجمع العمليات في استدعاء واحد حين تتيح الواجهة ذلك، وتجنّب تخصيص الذاكرة في الشيفرة التي تعمل في كل إطار.

## كلفة الاستدعاء بين الضيف والمضيف

عندما يستدعي النص البرمجي واجهة من Unity أو CVR، يمرّ الاستدعاء بالخطوات التالية تقريبًا.

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

تُحسب كلفة الذهاب إلى المضيف والعودة منه كاملةً ضمن ميزانية حوسبة الآلة الافتراضية. الحدّ الأقصى للعناصر القابلة للاستدعاء والشخصيات الافتراضية هو 50 ملّي ثانية لكل استدعاء و50 ملّي ثانية في الثانية. وللعوالم هو 200 ملّي ثانية لكل استدعاء و200 ملّي ثانية في الثانية. إذا استهلك نصّك البرمجي الرصيد أسرع من تجدّده، نفد الرصيد واقتصرت ميزانية كل استدعاء على حدّها الأدنى (2 أو 10 ملّي ثانية). تجد التفاصيل في [الحدود](limits.md#compute-budget).

## احفظ القيم التي تقرؤها لإعادة استخدامها

إذا قرأت خاصية من المضيف كلما احتجت إليها، دفعت كلفة الذهاب والإياب في كل مرة. اقرأها مرة واحدة في متغيّر محلي ثم أعد استخدامه.

### قراءة متكرّرة

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### إعادة استخدام القيمة

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

احتفظ بكل قيمة لأطول مدة تظلّ فيها صالحة للاستخدام.

| متى | ما تحفظه |
|-------|---------------|
| مرة واحدة عند Start | مراجع المكوّنات التي يملكها النص البرمجي (`Rigidbody` و`Animator` و`TextMeshProUGUI`)، و`transform` الخاص بجذره، والموضع الابتدائي. |
| مرة واحدة لكل حدث | المراجع المؤقّتة التي لا تحتاج إليها إلا في معالج ذلك الحدث، مثل `gameObject` الخاص بمكوّن Collider أو مرجع شخصية أحد اللاعبين. |
| تجنّب ذلك في Update | البحث في كل إطار باستدعاءات مثل `GameObject.Find`. |

## اجمع العمليات في استدعاء واحد

استدعاء واحد يحمل كل البيانات أقلّ كلفة من عدّة استدعاءات يعبر كل منها الحدود لنقل قيمة واحدة.

| بدلًا من | استخدم |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| تكرار استدعاء `Material.SetFloat` أو `SetColor` أو `SetVector` | جهّز `MaterialPropertyBlock` مرة واحدة وطبّقه باستدعاء واحد لـ `Renderer.SetPropertyBlock` |
| قراءة عناصر مصفوفة كبيرة أو كتابتها واحدًا تلو الآخر | استدعاء واحد لـ `ReadBlock` أو `WriteBlock` باستخدام `Span<T>` |
| `a.position.x` و`a.position.y` و`a.position.z` | اقرأ `a.position` مرة واحدة في متغيّر محلي من نوع `Vector3` |

قبل أن تقرأ كل خاصية على حدة، راجع [مرجع الواجهات البرمجية](/wasm/api/) لترى إن كان بإمكانك قراءتها باستدعاء واحد.

## نفّذ الحسابات داخل الضيف

تعمل عمليات C# البحتة بالكامل داخل وحدة WASM دون أي استدعاء للمضيف، وبسرعة تضاهي تنفيذ .NET المصرّف مسبقًا باستخدام AOT. من أمثلتها الحسابات ومعالجة السلاسل النصية والفرز والتحليل وعمليات LINQ على مجموعات البيانات داخل الضيف. اقرأ ما تحتاج إليه مرة واحدة، ونفّذ العمليات داخل الضيف، ثم اكتب النتيجة مرة واحدة.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

قارن ذلك بالصيغة التي تعود إلى المضيف لقراءة كل إحداثي.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## راقب تخصيص الذاكرة في كل إطار

تُخصّص ذاكرة عند كل استخدام لـ `new T[]` أو إدراج قيم في سلسلة نصية من نوع `string` أو استدعاء `.ToArray()` في LINQ. يعمل جامع القمامة على خيط التنفيذ الوحيد للضيف. وإذا استغرقت دورة الجمع وقتًا طويلًا، فقد يبلغ الاستدعاء الموعد الذي يوقفه عنده عدّاد الحِقب.

### عمليات تخصيص تجنّبها في `Update` و`FixedUpdate`

| الشيفرة | الكلفة |
|------|------|
| `$"{a} / {b}"` | إدراج القيم في السلسلة النصية يخصّص ذاكرة. خفّض معدل تحديث شاشة العرض إلى نحو 10 Hz (انظر [04: نظام السباق](examples/04-racing-system.md)). |
| `list.ToArray()` أو `list.ToList()` | يخصّص ذاكرة. |
| `new` مع نوع مرجعي | يخصّص ذاكرة. فضّل استخدام البنى، فهي أنواع قيمة. |
| الإغلاقات التي تلتقط متغيّرات محلية (`() => localVar`) | تخصّص ذاكرة لمثيل من الإغلاق. |

إذا احتجت إلى مساحة عمل مؤقّتة في كل إطار، فخصّص مخزنًا مؤقّتًا مرة واحدة واحتفظ به في مكوّن التشغيل.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## اشترك في الأحداث التي تحتاج إليها فقط

يُفعّل الفاحص أثناء البناء بتًا لكل اسم دالة حدث يعثر عليه. وكل بت مفعّل يجعل المضيف يرسل الحدث المقابل إلى آلتك الافتراضية. إذا عرّفت `OnPlayerTriggerEnter(Player)` في مكوّن تشغيل لا يحتاج إلى أحداث أحياز التشغيل، فستظلّ تدفع كلفة إرسال الحدث كلما عبر أي لاعب أيًّا من أحياز التشغيل في جذر محتواك. احذف دوال الأحداث الفارغة أو المتبقّية من عمل سابق إذا كنت لا تستخدمها، فهي تكلّف وقتًا عند التشغيل.

## اقرأ القيم في مرحلة التنفيذ المناسبة

| المرحلة | متى تستخدمها |
|-------|---------|
| `PostLateUpdate` | لقراءة الوضعية النهائية للاعب بعد عمل Avatar IK وNetwork IK. تجنّب قراءتها في `Update` أو `LateUpdate`. |
| `FixedUpdate` | للعمليات التي تعتمد على الفيزياء. تتغيّر قيمة `Time.fixedDeltaTime` في CVR بحسب معدل تحديث الشاشة (من 30 Hz إلى 144 Hz)، لذا لا تفترض أنه 50 Hz. |
| `Update` | للعمليات المرئية ومعالجة المدخلات والاستجابة للتغيّرات التي لا تعتمد على الفيزياء. |

لتقدير حجم العمل، إذا شغّلت 20 مكوّنًا بسيطًا بدالة `Update` عند 60 Hz، وأجرى كلّ منها استدعاءين للمضيف في كل إطار، فالمجموع 2400 استدعاء في الثانية، وهي كلفة يسهل تحمّلها. ولو شغّلت مئتي مكوّن يستدعي كلّ منها المضيف 20 مرة في `Update`، فسيبلغ المجموع 240 000 استدعاء في الثانية ويصبح أثرها قابلًا للقياس.

## قياس الأداء

يمكنك قياس الزمن بوسائل غير مباشرة إلى أن تتوفّر أداة لتحليل الأداء داخل الضيف. اقرأ `Time.realtimeSinceStartup` قبل مقطع الشيفرة وبعده. تستهلك كل قراءة استدعاءً واحدًا للمضيف، وهو قليل الكلفة قياسًا بالعمل الذي تقيسه. تعمل `System.Diagnostics.Stopwatch` أيضًا داخل الضيف لقياس الزمن النسبي ضمن استدعاء واحد، فهي تقرأ ساعة WASI (`clock_time_get` المعرّفة في `WasmStubs`). قلّل استخدام `Debug.Log` أثناء القياس لأن الكتابة إلى السجلّ تستدعي المضيف أيضًا.

## مثال تطبيقي على الأسلوب الرسمي

هذا المثال مأخوذ من إرشادات فريق CVR.

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

تجري هذه الشيفرة أربعة استدعاءات للمضيف بدل ستة أو أكثر في الصيغة المباشرة، ويسهل تتبّع منطقها أيضًا.

## صفحات ذات صلة

توضّح صفحة [الحدود](limits.md) ميزانية الحوسبة ومتى تتجاوزها، وتبيّن [دورة الحياة وقت التشغيل](runtime-lifecycle.md) مواضع إرسال الأحداث، وتشرح [الأحداث](events.md) أحداث ما بعد المرحلة وترتيب التنفيذ.
