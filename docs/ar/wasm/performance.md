---
title: الأداء
description: "سبل تسريع نصوص WASM في ChilloutVR بتقليل الاستدعاءات بين الضيف والمضيف، وإعادة استخدام القيم المقروءة، وتجنّب تخصيص الذاكرة في كل إطار."
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

تأتي معظم كلفة تنفيذ نصوص WASM في ChilloutVR من عبور الحدّ الفاصل بين الضيف والمضيف، إذ تهيّئ طبقة الربط بيانات كل استدعاء لـ Unity أو CVR كي تنقلها بين البيئتين. وفي المقابل، تكون العمليات التي تُنفَّذ داخل الوحدة الضيفة (`Mathf` و`Vector3` وعمليات LINQ على مجموعات البيانات داخلها) أقلّ كلفة. لذا يتحسّن الأداء بتخزين القيم المسترجعة لإعادة استخدامها، وتجميع العمليات في استدعاء واحد حيثما تسمح الواجهة، وتجنّب تخصيص الذاكرة في الشيفرة التي تُنفَّذ في كل إطار.

## كلفة الاستدعاء بين الضيف والمضيف [#the-interop-cost-model]

يمرّ استدعاء أي واجهة برمجية في Unity أو CVR بالمراحل الآتية في العادة.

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

تُحتسَب الكلفة الكاملة لكل استدعاء إلى المضيف، من إرسال الطلب إلى استلام النتيجة، ضمن ميزانية حوسبة الآلة الافتراضية. ففي الأفاتارات والعناصر القابلة للاستدعاء تبلغ الميزانية في أقصاها 50 ملّي ثانية لكل استدعاء و50 ملّي ثانية في الثانية، وفي العوالم تبلغ 200 ملّي ثانية لكل استدعاء و200 ملّي ثانية في الثانية. وإذا استهلك النص البرمجي رصيد الحوسبة أسرع ممّا يتجدّد، ينفد الرصيد ولا يتبقّى لكل استدعاء سوى الحدّ الأدنى المخصّص له، وهو 2 أو 10 ملّي ثانية بحسب نوع المحتوى. وترد التفاصيل في صفحة [الحدود](limits.md#compute-budget).

## إعادة استخدام القيم المقروءة [#cache-what-you-fetched]

تتكرّر كلفة الذهاب إلى المضيف والعودة منه إذا قرأ النص البرمجي الخاصية من جديد عند كل استخدام، ويمكن تفادي هذه الكلفة بقراءتها مرة واحدة وحفظ قيمتها في متغيّر محلي لإعادة استخدامها.

### تكرار القراءة من المضيف [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### قراءة القيمة مرة واحدة [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

يمكن الاحتفاظ بكل قيمة ما دامت صالحة لإعادة الاستخدام، كما يبيّن الجدول.

| متى | ما تحفظه |
|-------|---------------|
| مرة واحدة عند Start | مراجع المكوّنات التي يملكها النص البرمجي (`Rigidbody` و`Animator` و`TextMeshProUGUI`)، و`transform` الخاص بجذره، والموضع الابتدائي. |
| مرة واحدة لكل حدث | المراجع المؤقّتة التي لا تحتاج إليها إلا في معالج ذلك الحدث، مثل `gameObject` الخاص بمكوّن Collider أو مرجع شخصية أحد اللاعبين. |
| تجنّب ذلك في Update | البحث في كل إطار باستدعاءات مثل `GameObject.Find`. |

## تجميع العمليات في استدعاء واحد [#use-batched-apis]

تنخفض الكلفة حين تعبر البيانات كلها الحدّ بين الضيف والمضيف في استدعاء واحد، مقارنةً بعدّة استدعاءات ينقل كلٌّ منها قيمة واحدة.

| بدلًا من | استخدم |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| تكرار استدعاء `Material.SetFloat` أو `SetColor` أو `SetVector` | جهّز `MaterialPropertyBlock` مرة واحدة وطبّقه باستدعاء واحد لـ `Renderer.SetPropertyBlock` |
| قراءة عناصر مصفوفة كبيرة أو كتابتها واحدًا تلو الآخر | استدعاء واحد لـ `ReadBlock` أو `WriteBlock` باستخدام `Span<T>` |
| `a.position.x` و`a.position.y` و`a.position.z` | اقرأ `a.position` مرة واحدة في متغيّر محلي من نوع `Vector3` |

عند الحاجة إلى أكثر من قيمة، يُرجع أولًا إلى [مرجع الواجهات البرمجية](/wasm/api/) لمعرفة ما إذا كانت الواجهة تتيح جلبها كلها باستدعاء واحد.

## الحسابات داخل الوحدة الضيفة [#push-computation-into-the-guest]

تُنفَّذ عمليات C# البحتة بالكامل داخل وحدة WASM من غير أي استدعاء للمضيف، وتضاهي سرعتها سرعة شيفرة .NET المصرّفة مسبقًا باستخدام AOT. وتشمل هذه العمليات الحسابات ومعالجة السلاسل النصية والفرز والتحليل وعمليات LINQ على المجموعات داخل الوحدة الضيفة. ويمكن الاستفادة من ذلك بقراءة القيم المطلوبة مرة واحدة، ثم إجراء العمليات داخل الوحدة الضيفة وكتابة النتيجة مرة واحدة.

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

وفي الصيغة الآتية، يعود النص البرمجي إلى المضيف لقراءة كل إحداثي على حدة.

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## تخصيص الذاكرة في كل إطار [#watch-per-frame-allocations]

يُخصّص النص البرمجي ذاكرة في كل مرة يستخدم فيها `new T[]`، أو يضمّن قيمًا في سلسلة نصية من نوع `string`، أو يستدعي `.ToArray()` في LINQ. ولأن جامع القمامة يعمل على خيط التنفيذ الوحيد للوحدة الضيفة، فقد تستغرق إحدى دورات الجمع وقتًا تنقضي معه مهلة الاستدعاء التي يحدّدها عدّاد الحِقب.

### عمليات تخصيص الذاكرة التي يُفضّل تجنّبها في `Update` و`FixedUpdate` [#allocation-offenders-to-avoid-in-update--fixedupdate]

| الشيفرة | الكلفة |
|------|------|
| `$"{a} / {b}"` | إدراج القيم في السلسلة النصية يخصّص ذاكرة. خفّض معدل تحديث شاشة العرض إلى نحو 10 Hz (انظر [04: نظام السباق](examples/04-racing-system.md)). |
| `list.ToArray()` أو `list.ToList()` | يخصّص ذاكرة. |
| `new` مع نوع مرجعي | يخصّص ذاكرة. فضّل استخدام البنى، فهي أنواع قيمة. |
| الإغلاقات التي تلتقط متغيّرات محلية (`() => localVar`) | تخصّص ذاكرة لمثيل من الإغلاق. |

إذا احتاج مكوّن التشغيل إلى مساحة عمل مؤقّتة في كل إطار، فيكفي أن يخصّص مخزنًا مؤقّتًا مرة واحدة ويحتفظ به لإعادة استخدامه.

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## الاقتصار على الأحداث اللازمة [#dont-subscribe-what-you-dont-need]

يضبط الفاحص أثناء البناء بتًّا لكل اسم دالة حدث يجده، ويرسل المضيف إلى الآلة الافتراضية كل حدث ضُبط البتّ المقابل له. فإذا تضمّن مكوّن تشغيل لا يستخدم أحياز التشغيل دالةً باسم `OnPlayerTriggerEnter(Player)`، ظلّ المضيف يرسل الحدث كلما عبر أي لاعب أيَّ حيّز تشغيل ضمن جذر المحتوى، وتتحمّل الآلة كلفة كل استدعاء. وحتى دوال الأحداث الفارغة أو المتبقّية من عمل سابق، التي يسهل تركها في الشيفرة، تستهلك وقتًا عند التشغيل، لذا تُحذف الدوال التي لا تُستخدم.

## توقيت قراءة القيم [#sample-at-the-right-phase]

| المرحلة | متى تستخدمها |
|-------|---------|
| `PostLateUpdate` | لقراءة الوضعية النهائية للاعب بعد عمل Avatar IK وNetwork IK. تجنّب قراءتها في `Update` أو `LateUpdate`. |
| `FixedUpdate` | للعمليات التي تعتمد على الفيزياء. تتغيّر قيمة `Time.fixedDeltaTime` في CVR بحسب معدل تحديث الشاشة (من 30 Hz إلى 144 Hz)، لذا لا تفترض أنه 50 Hz. |
| `Update` | للعمليات المرئية ومعالجة المدخلات والاستجابة للتغيّرات التي لا تعتمد على الفيزياء. |

لبيان حجم هذه الكلفة، إذا عمل 20 مكوّن تشغيل بسيطًا بدالة `Update` عند 60 Hz، وأجرى كلٌّ منها استدعاءين للمضيف في كل إطار، بلغ المجموع 2400 استدعاء في الثانية، وهو معدل يسهل تحمّله. أمّا إذا أجرى كلٌّ من 200 مكوّن تشغيل 20 استدعاءً للمضيف في `Update`، فإن المجموع يبلغ 240 000 استدعاء في الثانية، وعندها يصبح أثرها في الأداء قابلًا للقياس.

## قياس الأداء [#profiling]

لا تتوفّر بعد أداة لقياس الأداء داخل الوحدة الضيفة، لذا يُقاس الزمن بوسائل غير مباشرة، منها قراءة `Time.realtimeSinceStartup` قبل تنفيذ مقطع الشيفرة وبعده. وتتطلّب كل قراءة استدعاءً واحدًا للمضيف، وهي كلفة تكاد تُهمَل قياسًا بالعمل الجاري قياسه. وتعمل `System.Diagnostics.Stopwatch` أيضًا داخل الوحدة الضيفة لقياس الزمن النسبي ضمن استدعاء واحد، إذ تقرأ ساعة WASI (`clock_time_get` المعرّفة في `WasmStubs`). ويُفضّل تقليل استخدام `Debug.Log` أثناء القياس لأن تسجيل الرسائل يستدعي المضيف بدوره.

## مثال تطبيقي من إرشادات فريق CVR [#worked-example-official-pattern]

يبيّن المثال الآتي النمط الذي يورده فريق CVR في إرشاداته.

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

تقتصر هذه الصيغة على أربعة استدعاءات للمضيف، مقارنةً بستة استدعاءات أو أكثر في الصيغة المباشرة، ويسهل تتبّع منطقها أيضًا.

## صفحات ذات صلة [#related]

تبيّن صفحة [الحدود](limits.md) مقدار ميزانية الحوسبة والحالات التي تُستنفد فيها، وتوضّح صفحة [دورة الحياة وقت التشغيل](runtime-lifecycle.md) مواضع إرسال الأحداث، بينما تشرح صفحة [الأحداث](events.md) أحداث ما بعد المرحلة وترتيب التنفيذ.
