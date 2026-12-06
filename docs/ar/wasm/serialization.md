---
title: التسلسل
description: "حقول WasmBehaviour التي تصل قيمها من لوحة Inspector إلى النص البرمجي عند التشغيل، وكيفية تضمين الحقول في التسلسل أو استبعادها منه بالسمات."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

تصل قيم الحقول المضبوطة لمكوّن `WasmBehaviour` في لوحة Inspector في Unity إلى النص البرمجي عن طريق التسلسل. ففي أثناء البناء تُسلسَل حالة المكوّن لتثبيت قيمها الأولية، ثم تستعيد بيئة WASM الضيفة تلك الحالة عند إنشاء مثيل من المكوّن. يشمل التسلسل افتراضيًا الحقول العامة من الأنواع المدعومة، وتتيح سمة `[WasmSerialized]` تضمين الحقول الخاصة أو الأصناف المخصّصة، بينما تستبعد سمة `[NonWasmSerialized]` حقلًا عامًا.

## السلوك الافتراضي [#default-behavior]

في غياب السمة، لا يُسلسَل الحقل إلا إذا كان حقل مثيل عامًا في صنف مشتق من `WasmBehaviour` أو ضمن سلسلة من الأصناف القابلة للتسلسل، وكان نوعه في الحالتين من الأنواع المدعومة أدناه. والقائمة مأخوذة من التعليق التوثيقي لسمة `WasmSerializedAttribute`.

| الفئة | الأنواع |
| --- | --- |
| الأنواع الأولية في C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| كائنات Unity | الأصناف التي ترث من `UnityEngine.Object`، ومنها `GameObject` و`Component` و`ScriptableObject` والأصول |
| حاويات البيانات | `T[]` و`IList<T>` و`IDictionary<K,V>`، بشرط أن تكون الأنواع `T` و`K` و`V` نفسها قابلة للحفظ بالتسلسل |

تُسلسَل بنى Unity، مثل `Vector3` و`Quaternion` و`Color` و`Bounds`، عبر الآلية المخصّصة لأنواع Unity ما دام النوع متاحًا عبر واجهات الربط في WASM، وهو شرط تستوفيه البنى القياسية.

## السمات [#the-attributes]

يضمّ نطاق الأسماء `WasmScripting` السمتين `WasmScripting.WasmSerializedAttribute` و`WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### سمة `[WasmSerialized]` على حقل [#wasmserialized-on-a-field]

يشمل التسلسل الحقل غير العام عند إضافة هذه السمة إليه.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### سمة `[WasmSerialized]` على صنف [#wasmserialized-on-a-class]

يتطلّب تسلسل حقول أيّ صنف مخصّص من خارج Unity إضافة السمة إلى الصنف نفسه. ففي غيابها تصل آلية التسلسل إلى مرجع الكائن في الصنف الحاوي، لكنها تتجاوز جميع محتويات الكائن.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### سمة `[NonWasmSerialized]` على حقل عام [#nonwasmserialized-on-a-public-field]

تتيح هذه السمة استبعاد الحالة المؤقّتة لواجهة المستخدم أو الحالة الخاصة بتنقيح الأخطاء من التسلسل.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## مراحل التسلسل واستعادة البيانات [#when-serialization-happens]

1. في مرحلة البناء، تنفّذ `WasmBuildProcessor.BuildScripts` الاستدعاء `WasmSerializer.SerializeBehaviour(component, eventContext)` لكل مكوّن `WasmBehaviour` في المشهد، فيلتقط الاستدعاء الحالة المضبوطة في لوحة Inspector على هيئة كائن `WasmSerializedObject` يضمّ مصفوفة `references[]` وكتلة بيانات ثنائية. وتُخزَّن النتيجة على المكوّن البديل في `WasmRuntimeBehaviour.serializationData`.
2. في وقت التشغيل، وأثناء إعداد الآلة الافتراضية، تخصّص `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` مرجع WASM لكل مكوّن تشغيل. ثم تنسخ `MarshalSerializedObject(vmData)` كتلة البيانات المتسلسلة إلى ذاكرة البيئة الضيفة وتعيد مؤشّرًا إليها، فتستعيد البيئة الضيفة حالة الحقول من تلك البيانات عند استدعاء `_deserializeInstance(handle, ptr)`.

وتحمل كتلة البيانات أيضًا مصفوفة `references[]` التي تضمّ مراجع كائنات Unity، ولذلك تظلّ المراجع في حقول GameObject وComponent صالحة من مرحلة البناء إلى وقت التشغيل.

## البيانات التي لا تنتقل بالتسلسل [#what-does-not-survive-serialization]

| البيانات | السبب |
| --- | --- |
| الحقول التي لا يرد نوعها ضمن الأنواع المدعومة ولا تحمل سمة `[WasmSerialized]` | تظل قيمتها فارغة دائمًا بعد استعادة البيانات. |
| المتغيّرات المحلية في الدوال | لا توجد إلا في وقت التشغيل. |
| الحقول على مستوى النوع | تتبع الحالة العمومية للبيئة الضيفة وتبقى مشتركة بين مكوّنات التشغيل حتى يُعاد تشغيل الآلة الافتراضية. |
| المفوّضات ومؤشرات الدوال والمؤشرات الأصلية الخام | لا تنتقل إلى بيئة التشغيل. |

## UnityEvents [#unityevents]

أثناء البناء، يُعاد توجيه الاستدعاءات الدائمة المضافة من لوحة Inspector في Unity، ومنها الاستدعاءات المرتبطة بـ `Button.onClick`، لتتّجه إلى `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. ويقتصر التغيير على هدف الاستدعاء، إذ تبقى الحالة المتسلسلة في `m_Arguments` و`m_Mode` كما هي. وترد تفاصيل الآلية في صفحة [إعادة توصيل أحداث Unity](unity-events-rewiring.md).

## واجهة التسلسل [#interface]

تحدّد آلية التسلسل الأنواع المشاركة من خلال الواجهة الواصمة `IWasmSerialized`، بصيغتَي الاسم `WasmScripting.IWasmSerialized` و`IWasmSerialized`، وهي واجهة ينفّذها `WasmBehaviour` ضمنيًا.

## إرشادات عملية [#practical-guidance]

| البيانات | ما تفعله |
| --- | --- |
| أي بيانات تريد عرضها في Inspector | ضعها في حقل عام حتى تُحفظ قيمتها ويسهل تعديلها. |
| بيانات مساعدة خاصة تحتاج إلى الاحتفاظ بها بين جلسات اللعب | استخدم `[WasmSerialized]`. |
| البيانات المخزّنة مؤقّتًا أو حالة واجهة المستخدم التي تعيد بناءها في `Start` أو `OnEnable` | ضع `[NonWasmSerialized]` على الحقل العام، أو اترك الحقل خاصًا من دون `[WasmSerialized]`. |
| أنواع البيانات المخصّصة | ضع `[WasmSerialized]` على الصنف. وتسري على حقوله القواعد المعتادة الخاصة بالحقول العامة والسمات. |

## صفحات ذات صلة [#related]

توضّح صفحة [كتابة نصوص WASM البرمجية](authoring.md) موضع هذه السمات في خطوات العمل المعتادة، وتتتبّع صفحة [دورة حياة النص البرمجي](runtime-lifecycle.md) مسار الاستدعاء `_deserializeInstance`. ولتعديل الحالة عند تسلسلها أو استعادتها، تتوفّر نقطتا الربط `OnBeforeSerialize` و`OnAfterDeserialize` الموضّحتان في صفحة [الأحداث](events.md).
