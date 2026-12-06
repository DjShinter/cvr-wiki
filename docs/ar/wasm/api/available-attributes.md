---
title: السمات المتاحة
description: سمات C# التي تضبط تسلسل البيانات واستدعاءات UnityEvent في نصوص WASM في CVR، وسمات Unity التي تتجاهلها بيئة التشغيل.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

يضيف CVR أربع سمات إلى نطاق الأسماء `WasmScripting`، هي `[WasmSerialized]` و`[NonWasmSerialized]` و`[ExternallyVisible]` و`[WasmRuntimeInitializeOnLoadMethod]`. تحدّد السمات الثلاث الأولى البيانات التي تُسلسَل وتُكتب في الوحدة، والدوال التي يستطيع المضيف استدعاءها بالاسم، أما الرابعة فتعريفها محجوز لتنفيذ لاحق. وتظل سمات لوحة Inspector تعمل في محرّر Unity، فيما تتجاهلها بيئة تشغيل CVR. بقي هذا السلوك على حاله في CCK 4.0.3-Preview.2-WASM.

## سمات CVR [#cvr-attributes]

ترد تعريفات السمات في CCK ضمن نطاق الأسماء `WasmScripting` في Assembly-CSharp.dll، وللعبة نسخ مطابقة منها في نطاق الأسماء `WasmScripting` الخاص بها (`WasmScripting.WasmSerializedAttribute` و`WasmScripting.NonWasmSerializedAttribute` و`WasmScripting.ExternallyVisibleAttribute` و`WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| السمة | مواضع استخدامها | الغرض |
| --- | --- | --- |
| `[WasmSerialized]` | حقل، صنف | تتيح حفظ حقل خاص بالتسلسل. وعند وضعها على صنف، تتيح حفظ الحقول التي من نوع ذلك الصنف بالتسلسل. |
| `[NonWasmSerialized]` | حقل | تستبعد حقلًا عامًا من الحفظ بالتسلسل. |
| `[ExternallyVisible]` | دالة | تتيح للمضيف استدعاء الدالة بالاسم عبر أحداث UnityEvent أو أحداث النصوص البرمجية. |
| `[WasmRuntimeInitializeOnLoadMethod]` | بلا قيود | محجوزة لتنفيذ لاحق. يحتوي تعريفها على تعليق TODO ولا يقرأها أي جزء من النظام. |

### `[WasmSerialized]` [#wasmserialized]

تُعرَّف السمة في `WasmScripting.allow`، ويذكر تعليق التوثيق أن التسلسل يشمل افتراضيًا أنواع C# الأساسية (`int` و`bool` و`string` وغيرها)، إلى جانب كائنات Unity والمصفوفات و`IList` و`IDictionary`. فإذا كان نوع الحقل صنفًا مخصّصًا لا يحمل السمة `[WasmSerialized]`، يتجاوزه التسلسل بالكامل ولا تصل إلى الوحدة القيمة المضبوطة له في لوحة Inspector.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

عند البناء، تتولّى أداة التسلسل (`WasmScripting.Serialization.WasmSerializer`) كتابة قيم كل مكوّن تشغيل في مثيل `WasmRuntimeBehaviour` المقابل له. وترد تفاصيل العملية في صفحة [التسلسل](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

تُعرَّف هذه السمة أيضًا في `WasmScripting.allow`، وتُضاف إلى الحقل العام إذا كان المطلوب استبعاده من الوحدة، كما في حقول الحالة المخصّصة لتنقيح الأخطاء أو للاستخدام في المحرّر وحده.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

يقيّد تعريف `WasmScripting.ExternallyVisibleAttribute` استخدام السمة بالدوال، وفق التصريح `[AttributeUsage(AttributeTargets.Method)]`.

تلزم السمة لكل دالة يستدعيها المضيف بالاسم، سواء استهدفها مستمع دائم لحدث UnityEvent (مثل `Button.onClick` و`Toggle.onValueChanged` و`Slider.onValueChanged` وأحداث الحركة) أم أطلق المضيف حدثًا لنص برمجي باسم الدالة. يعيد معالج البناء توصيل المستمع حتى عند غياب السمة، لكن موزّع الاستدعاءات في البيئة الضيفة لا يجد حينها مدخلًا باسم الدالة. لذلك قد يظهر الزر موصولًا في لوحة Inspector من دون أن يُنفّذ الضغط عليه شيئًا.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

أما دوال دورة الحياة والفيزياء في Unity (`Start` و`Update` و`OnTriggerEnter` وغيرها)، ومعالجات أحداث CVR (`OnPlayerJoined` و`OnPlayerLeft` وغيرها)، فلا تتطلّب هذه السمة. ويسري ذلك أيضًا على الاشتراك في المفوّضات مثل `Networking.OnReceiveMessage`، وعلى الاستدعاءات المباشرة بين مكوّنات التشغيل المعرَّفة في المشروع. وتفصّل صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md) آلية الاستدعاء.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

لا يتضمّن `WasmScripting.WasmRuntimeInitializeOnLoadMethod` سوى تعريف الصنف وتعليق TODO لتنفيذه لاحقًا. ولأن عملية البناء في CCK واللعبة لا تقرآن هذه السمة، فلا تُفعّل في أي مرحلة.

## سمات Unity [#unity-attributes]

| السمة | أثرها في نص WASM برمجي |
| --- | --- |
| `[SerializeField]` | تُظهر حقلًا خاصًا في Inspector. لإيصال قيمته إلى الوحدة، أضف `[WasmSerialized]`، فالحفظ بالتسلسل يقتصر افتراضيًا على الحقول العامة. |
| `[Serializable]` | تتيح تعديل صنف مخصّص في Inspector. استخدم معها `[WasmSerialized]` لحفظ القيم بالتسلسل. |
| `[Header]`، `[Tooltip]`، `[Range]`، `[Space]`، `[TextArea]`، `[ColorUsage]`، `[HideInInspector]`، `[FormerlySerializedAs]` | تعمل في المحرّر فقط. تتحكّم في طريقة عرض `WasmBehaviour` في Inspector أثناء إعداده. |
| `[ContextMenu]` | تعمل في المحرّر فقط. |
| `[DefaultExecutionOrder]` | لا تغيّر ترتيب تشغيل الآلة الافتراضية بالنسبة إلى أنظمة Unity أو CVR. يرسل المضيف كل حدث من `Update` و`LateUpdate` و`FixedUpdate` في استدعاء واحد لكل آلة افتراضية يتضمّن مراجع كل مكوّنات التشغيل النشطة. لذا تحدّد بيئة التشغيل الضيفة ترتيب التنفيذ بين المكوّنات، وهي خارج الشيفرة المصدرية المرجعية. تجنّب الاعتماد على هذه السمة. |
| `[RuntimeInitializeOnLoadMethod]` | تتجاهل بيئة تشغيل WASM سمة Unity هذه. |
| `[DllImport]` | لا تعمل. لا تستورد الوحدة إلا ما يعرّفه رابط CVR. |
| `[Preserve]` | لا تؤثّر في إزالة الشيفرة غير المستخدمة ضمن NativeAOT. |

## صفحات ذات صلة [#related]

تبيّن صفحة [كتابة النصوص البرمجية](../authoring.md) موضع هذه السمات من سير العمل، وتشرح صفحة [التسلسل](../serialization.md) البيانات التي تخضع له وكيفية تسلسلها. أما سبب اشتراط `[ExternallyVisible]` فتوضّحه صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md).
