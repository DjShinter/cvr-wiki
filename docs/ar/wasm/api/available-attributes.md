---
title: السمات المتاحة
description: سمات C# التي تستخدمها في نصوص WASM في CVR للحفظ بالتسلسل واستدعاءات UnityEvent، وسمات Unity التي تتجاهلها بيئة التشغيل.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

يضيف CVR أربع سمات في نطاق الأسماء `WasmScripting`. وهي `[WasmSerialized]` و`[NonWasmSerialized]` و`[ExternallyVisible]` و`[WasmRuntimeInitializeOnLoadMethod]`، والأخيرة محجوزة لتنفيذ لاحق. استخدم السمات الثلاث الأولى لتحديد ما يُحفظ بالتسلسل داخل وحدتك وأي الدوال يستطيع المضيف استدعاءها بالاسم. تظل سمات Inspector تعمل في محرّر Unity، وتتجاهلها بيئة تشغيل CVR. يسري هذا السلوك في CCK 4.0.3-Preview.2-WASM أيضًا.

## سمات CVR

تجد تعريفات CCK في نطاق الأسماء `WasmScripting` داخل Assembly-CSharp.dll. وللعبة نسخ مطابقة في نطاق الأسماء `WasmScripting` الخاص بها (`WasmScripting.WasmSerializedAttribute` و`WasmScripting.NonWasmSerializedAttribute` و`WasmScripting.ExternallyVisibleAttribute` و`WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| السمة | مواضع استخدامها | الغرض |
| --- | --- | --- |
| `[WasmSerialized]` | حقل، صنف | تتيح حفظ حقل خاص بالتسلسل. وعند وضعها على صنف، تتيح حفظ الحقول التي من نوع ذلك الصنف بالتسلسل. |
| `[NonWasmSerialized]` | حقل | تستبعد حقلًا عامًا من الحفظ بالتسلسل. |
| `[ExternallyVisible]` | دالة | تتيح للمضيف استدعاء الدالة بالاسم عبر أحداث UnityEvent أو أحداث النصوص البرمجية. |
| `[WasmRuntimeInitializeOnLoadMethod]` | بلا قيود | محجوزة لتنفيذ لاحق. يحتوي تعريفها على تعليق TODO ولا يقرأها أي جزء من النظام. |

### `[WasmSerialized]`

تجد تعريفها في `WasmScripting.allow`. وفق تعليق التوثيق، تُحفظ أنواع C# الأساسية (`int` و`bool` و`string` وغيرها) وكائنات Unity والمصفوفات و`IList` و`IDictionary` بالتسلسل افتراضيًا. إذا كان الحقل من نوع صنف مخصّص بلا سمة `[WasmSerialized]`، يُتخطّى الحقل بالكامل، فلا تصل إلى الوحدة أي قيمة تضبطها له في Inspector.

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

تعمل أداة الحفظ بالتسلسل (`WasmScripting.Serialization.WasmSerializer`) وقت البناء وتكتب قيم كل مكوّن تشغيل في `WasmRuntimeBehaviour` الخاص به. راجع [الحفظ بالتسلسل](../serialization.md).

### `[NonWasmSerialized]`

تجد هذه السمة أيضًا في `WasmScripting.allow`. ضعها على أي حقل عام تريد استبعاده من الوحدة، مثل حالة مخصّصة لتنقيح الأخطاء أو للمحرّر وحده.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

يحدّد تعريف `WasmScripting.ExternallyVisibleAttribute` موضع استخدامها بواسطة `[AttributeUsage(AttributeTargets.Method)]`.

ضعها على كل دالة يستدعيها المضيف بالاسم. يشمل ذلك الدوال التي يستهدفها مستمعو UnityEvent الدائمون (`Button.onClick` و`Toggle.onValueChanged` و`Slider.onValueChanged` وأحداث الحركة)، وأي حدث لنص برمجي يطلقه المضيف باسم الدالة. يعيد معالج البناء توصيل المستمع في الحالتين. إذا غابت السمة، فلن يجد موزّع الاستدعاءات في البيئة الضيفة مدخلًا بهذا الاسم، ولن ينفّذ الاستدعاء شيئًا. قد ترى الزر موصولًا في Inspector، ثم تضغط عليه فلا يحدث شيء.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

يمكنك الاستغناء عنها في دوال دورة الحياة والفيزياء في Unity (`Start` و`Update` و`OnTriggerEnter` وغيرها)، وأحداث اللعبة في CVR (`OnPlayerJoined` و`OnPlayerLeft` وغيرها)، والاشتراكات في المفوّضات مثل `Networking.OnReceiveMessage`، والاستدعاءات المباشرة بين مكوّنات التشغيل التي تكتبها. راجع [إعادة توصيل أحداث Unity](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

يقتصر `WasmScripting.WasmRuntimeInitializeOnLoadMethod` على تعريف الصنف، مع تعليق TODO لتنفيذه لاحقًا. لا تقرأه عملية البناء في CCK ولا اللعبة، فلا يُفعّل أبدًا.

## سمات Unity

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

## صفحات ذات صلة

توضّح صفحة [كتابة النصوص البرمجية](../authoring.md) أين تستخدم هذه السمات أثناء العمل. وتشرح صفحة [الحفظ بالتسلسل](../serialization.md) ما يُحفظ وكيف، وتبيّن صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md) سبب اشتراط `[ExternallyVisible]`.
