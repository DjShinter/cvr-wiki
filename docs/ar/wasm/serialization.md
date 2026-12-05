---
title: الحفظ بالتسلسل
description: "حقول WasmBehaviour التي تنقل قيمها من Inspector إلى النص البرمجي عند تشغيله، وكيف تضمّن الحقول أو تستبعدها باستخدام السمات."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

تصل القيم التي تضبطها لمكوّن `WasmBehaviour` في Inspector داخل Unity إلى نصك البرمجي عبر الحفظ بالتسلسل. يحفظ البناء الحالة بقيمها الأولية، وتستعيدها بيئة WASM الضيفة عند إنشاء مثيل المكوّن. تُحفظ الحقول العامة ذات الأنواع المدعومة تلقائيًا. أضف `[WasmSerialized]` لتضمين الحقول الخاصة أو الأصناف المخصّصة، و`[NonWasmSerialized]` لاستبعاد حقل عام.

## السلوك الافتراضي

إذا لم تضع سمة على الحقل، فلا يُحفظ بالتسلسل إلا إذا كان حقل مثيل عامًا في صنف يرث من `WasmBehaviour` (أو في سلسلة أصناف قابلة للحفظ بالتسلسل)، وكان نوعه من الأنواع المدعومة أدناه. ترد هذه القائمة في تعليق توثيق `WasmSerializedAttribute`.

| الفئة | الأنواع |
| --- | --- |
| الأنواع الأولية في C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| كائنات Unity | الأصناف التي ترث من `UnityEngine.Object`، ومنها `GameObject` و`Component` و`ScriptableObject` والأصول |
| حاويات البيانات | `T[]` و`IList<T>` و`IDictionary<K,V>`، بشرط أن تكون الأنواع `T` و`K` و`V` نفسها قابلة للحفظ بالتسلسل |

تُحفظ بنى Unity (مثل `Vector3` و`Quaternion` و`Color` و`Bounds`) عبر الآلية المخصّصة لأنواع Unity، ما دام النوع ضمن الواجهات المربوطة بـ WASM. والبنى القياسية مربوطة بالفعل.

## السمات

تجد السمتين في نطاق الأسماء `WasmScripting`، وهما `WasmScripting.WasmSerializedAttribute` و`WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### وضع `[WasmSerialized]` على حقل

ضع هذه السمة على حقل غير عام لتضمينه في الحفظ بالتسلسل.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### وضع `[WasmSerialized]` على صنف

ضع السمة على الصنف المخصّص نفسه إذا أردت حفظ حقوله بالتسلسل وكان الصنف من خارج Unity. من دونها، تصل آلية الحفظ بالتسلسل إلى المرجع في الصنف الحاوي وتتجاوز كل ما بداخله.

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

### وضع `[NonWasmSerialized]` على حقل عام

استخدم هذه السمة لاستبعاد الحالة المؤقّتة لواجهة المستخدم أو حالة تنقيح الأخطاء من الحفظ بالتسلسل.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## متى يجري الحفظ بالتسلسل

1. أثناء البناء، تستدعي `WasmBuildProcessor.BuildScripts` الدالة `WasmSerializer.SerializeBehaviour(component, eventContext)` لكل مكوّن `WasmBehaviour` في المشهد. تحفظ الدالة حالة Inspector على هيئة `WasmSerializedObject` يضمّ `references[]` وكتلة بيانات ثنائية، وتُخزّن النتيجة في `WasmRuntimeBehaviour.serializationData` على المكوّن البديل.
2. في وقت التشغيل، تعطي `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` كل مكوّن تشغيل مرجع WASM أثناء إعداد الآلة الافتراضية. ثم تنسخ `MarshalSerializedObject(vmData)` كتلة البيانات المحفوظة بالتسلسل إلى ذاكرة البيئة الضيفة وتعيد مؤشرًا إليها، وتطلب `_deserializeInstance(handle, ptr)` من البيئة الضيفة إعادة بناء حالة الحقول من تلك البيانات.

تحتوي البيانات أيضًا على `references[]`، وهي مصفوفة من مراجع كائنات Unity، لذلك تظل مراجع حقول GameObject وComponent صالحة من مرحلة البناء إلى وقت التشغيل.

## ما لا يُحتفظ به عند الحفظ بالتسلسل

| البيانات | السبب |
| --- | --- |
| الحقول التي لا يرد نوعها ضمن الأنواع المدعومة ولا تحمل سمة `[WasmSerialized]` | تظل قيمتها فارغة دائمًا بعد استعادة البيانات. |
| المتغيّرات المحلية في الدوال | لا توجد إلا في وقت التشغيل. |
| الحقول على مستوى النوع | تتبع الحالة العمومية للبيئة الضيفة وتبقى مشتركة بين مكوّنات التشغيل حتى يُعاد تشغيل الآلة الافتراضية. |
| المفوّضات ومؤشرات الدوال والمؤشرات الأصلية الخام | لا تنتقل إلى بيئة التشغيل. |

## UnityEvents

تُعاد كتابة الاستدعاءات الدائمة التي تضيفها في Inspector داخل Unity، مثل الاستدعاءات في `Button.onClick`، بحيث تستدعي `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` بعد البناء. يتغيّر هدف الاستدعاء وحده وتبقى حالة `m_Arguments` و`m_Mode` المحفوظة بالتسلسل كما هي. راجع [إعادة توصيل أحداث Unity](unity-events-rewiring.md) للتفاصيل.

## الواجهة

تتعرّف آلية الحفظ بالتسلسل على الأنواع التي تشملها من خلال الواجهة الواصمة `IWasmSerialized` (بصيغتَي الاسم `WasmScripting.IWasmSerialized` و`IWasmSerialized`)، التي ينفّذها `WasmBehaviour` ضمنيًا.

## إرشادات عملية

| البيانات | ما تفعله |
| --- | --- |
| أي بيانات تريد عرضها في Inspector | ضعها في حقل عام حتى تُحفظ قيمتها ويسهل تعديلها. |
| بيانات مساعدة خاصة تحتاج إلى الاحتفاظ بها بين جلسات اللعب | استخدم `[WasmSerialized]`. |
| البيانات المخزّنة مؤقّتًا أو حالة واجهة المستخدم التي تعيد بناءها في `Start` أو `OnEnable` | ضع `[NonWasmSerialized]` على الحقل العام، أو اترك الحقل خاصًا من دون `[WasmSerialized]`. |
| أنواع البيانات المخصّصة | ضع `[WasmSerialized]` على الصنف. وتسري على حقوله القواعد المعتادة الخاصة بالحقول العامة والسمات. |

## صفحات ذات صلة

تبيّن صفحة [كتابة نص WASM برمجي](authoring.md) موضع هذه السمات في خطوات العمل المعتادة، وتتتبّع صفحة [دورة الحياة في وقت التشغيل](runtime-lifecycle.md) مسار استدعاء `_deserializeInstance`. وإذا احتجت إلى تعديل الحالة عند حفظها أو استعادتها، فراجع نقطتَي الربط `OnBeforeSerialize` و`OnAfterDeserialize` في صفحة [الأحداث](events.md).
