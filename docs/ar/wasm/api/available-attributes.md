---
title: السمات المتاحة
description: "سمات C# المهمة لنصوص WASM في ChilloutVR: الحقول التي تصل إلى النص، والدوال التي يمكن للأزرار استدعاؤها، والسمات التي تعطّل البناء."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

تحدّد السمات في نص WASM البرمجي أمرين، هما قيم الحقول التي تصل من لوحة Inspector إلى النص داخل اللعبة، والدوال التي يستطيع زر أو حدث UnityEvent آخر استدعاءها. يضيف CVR السمات `[WasmSerialized]` و`[NonWasmSerialized]` و`[ExternallyVisible]` في نطاق الأسماء `WasmScripting`. وتعمل أيضًا عدّة سمات من Unity، في حين تتسبّب بعض السمات الشائعة في فشل البناء.

## الحقول التي تصل قيمها إلى النص البرمجي [#which-fields-reach-your-script]

تُحفظ القيم المضبوطة في لوحة Inspector عند البناء وتكون موجودة في الحقول قبل تنفيذ `Awake`. وتشمل عملية الحفظ الحقول الآتية:

| الحقل | هل يُحفظ؟ |
| --- | --- |
| `public` | نعم، ما لم يحمل السمة `[NonWasmSerialized]` أو `[NonSerialized]` |
| `private` مع السمة `[WasmSerialized]` أو `[SerializeField]` | نعم |
| أي حقل آخر من نوع `private` | لا، يبدأ بقيمته الافتراضية |

| نوع الحقل | هل يُحفظ؟ |
| --- | --- |
| الأعداد و`bool` والتعدادات وبنى Unity مثل `Vector3` أو `Color` أو `LayerMask` | نعم |
| `string` | نعم |
| مراجع كائنات Unity، ومنها المكوّنات وكائنات GameObject والخامات ومقاطع الصوت وغيرها من الأصول | نعم |
| `UnityEvent` | نعم |
| الأصناف المخصّصة التي تحمل `[WasmSerialized]` أو `[Serializable]`، والمعلنة بصفتها `partial` وغير معمّمة | نعم، حقلًا حقلًا، بشرط أن تنطبق قواعد الحفظ هذه على كل حقول المثيل في الصنف. إذا تعذّر حفظ حقل واحد منها (حقل خاص من دون `[SerializeField]` أو `[WasmSerialized]`، أو حقل يحمل `[NonSerialized]` أو `[NonWasmSerialized]`، أو قاموس، أو خاصية تلقائية التنفيذ)، تُستبعد جميع الحقول التي من نوع ذلك الصنف من دون تحذير |
| المصفوفات و`List<T>` من الأنواع السابقة | نعم |
| القواميس والحقول المعرّفة بنوع واجهة مثل `IList<T>` والأصناف التي لا تحمل أيًا من السمتين | لا |

يذكر التعليق على السمة `[WasmSerialized]` أن حفظ النوعين `IList` و`IDictionary` يتم افتراضيًا. لكن CCK الحالي يحفظ الحقل من نوع `List<T>`، ويتجاوز الحقل المعرّف بنوع واجهة مثل `IList<T>` وأي قاموس. وتوضح صفحة [التسلسل](../serialization.md) التفاصيل.

## سمات CVR [#cvr-attributes]

| السمة | موضع استخدامها | وظيفتها |
| --- | --- | --- |
| `[WasmSerialized]` | حقل أو صنف | تحفظ قيمة الحقل الخاص، وتتيح عند وضعها على صنف حفظ الحقول التي من نوعه |
| `[NonWasmSerialized]` | حقل | تستبعد الحقل العام من الحفظ |
| `[ExternallyVisible]` | دالة | تتيح لحدث UnityEvent، مثل `onClick` الخاص بزر، استدعاء الدالة بالاسم |

### `[WasmSerialized]` على صنف [#wasmserialized-on-a-class]

يجب أن يحمل الصنف المستخدم نوعًا لحقل السمة `[WasmSerialized]` أو `[Serializable]` وأن يكون معلنًا بصيغة `partial`، لأن CCK يضيف شيفرة الحفظ إلى الصنف نفسه. في غياب `partial` يطرح CCK استثناءً من نوع `InvalidCastException` أثناء البناء كلما احتوى الحقل على قيمة، ويملأ Unity كل حقل يحمل `[Serializable]` ويعرضه في لوحة Inspector. تتيح إضافة `[Serializable]` تعديل القيم في لوحة Inspector، إذ لا يعرض Unity فيها سوى الأصناف التي تحمل `[Serializable]`.

يجب أن تنطبق قواعد الحفظ السابقة على كل حقل من حقول المثيل في الصنف. يكفي وجود حقل مساعد خاص أو حقل يحمل `[NonSerialized]` أو `[NonWasmSerialized]` أو خاصية تلقائية التنفيذ كي يتجاوز CCK جميع الحقول التي من نوع ذلك الصنف من دون تحذير، مع أن Unity يظل يعرض الصنف الذي يحمل `[Serializable]` في لوحة Inspector. لذا يُحفظ ما يلزم من حالة مساعدة في مكوّن التشغيل نفسه. ولا تسبّب الدوال وحقول `static` وحقول `const` هذه المشكلة (انظر [التسلسل](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

تلزم هذه السمة لكل دالة يستدعيها حدث UnityEvent، بما في ذلك المستمعون الدائمون لأحداث `Button.onClick` و`Toggle.onValueChanged` و`Slider.onValueChanged` وسائر أحداث UnityEvent في المحتوى. عند البناء يعيد CCK توصيل المستمع بحيث يستدعي الدالة بالاسم، سواء حملت السمة أم لا، لكن اللعبة لا تعثر بالاسم إلا على الدوال التي تحملها. وعند غيابها يبدو الزر موصولًا في لوحة Inspector، إلا أن الضغط عليه لا يُحدث أثرًا ولا يظهر خطأ. وتورد صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md) أنواع الوسائط التي تقبلها الدالة.

لا تلزم السمة لرسائل Unity (`Start` و`Update` و`OnTriggerEnter` وغيرها)، ولا لأحداث CVR (`OnPlayerJoined` و`OnInputReady` وغيرها)، ولا عند الاشتراك في المفوّضات مثل `Networking.OnReceiveMessage` أو عند الاستدعاء بين مكوّنات التشغيل المخصّصة.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

تعرّف نسخة CCK المخصّصة لـ Unity هذه السمة تمهيدًا لتنفيذها مستقبلًا، ولا يقرأها أي جزء من النظام. وهي غير موجودة في الواجهة البرمجية المستخدمة عند البناء، لذا يفشل بناء النص البرمجي الذي يستخدمها ويظهر الخطأ CS0246.

## سمات Unity [#unity-attributes]

| السمة | أثرها في نص WASM البرمجي |
| --- | --- |
| `[SerializeField]` | تُظهر الحقل الخاص في لوحة Inspector وتحفظ قيمته مثل `[WasmSerialized]` |
| `[Serializable]` | تُظهر الصنف المخصّص في لوحة Inspector وتتيح حفظه إذا كان معلنًا بصيغة `partial` كما سبق |
| `[NonSerialized]` | تستبعد الحقل العام من الحفظ مثل `[NonWasmSerialized]` |
| `[Header]`، `[Tooltip]`، `[Range]`، `[Space]`، `[ColorUsage]`، `[HideInInspector]`، `[RequireComponent]` | ينجح البناء عند استخدامها ويقتصر أثرها على محرّر Unity. ويظل الحقل العام الذي يحمل `[HideInInspector]` يُحفظ بالقيمة التي احتفظ بها Unity |
| `[TextArea]`، `[Multiline]`، `[Min]`، `[FormerlySerializedAs]`، `[ContextMenu]` | لا تتوفّر إلا في Unity، لذا يفشل البناء. يلزم وضعها داخل شرط `#if !CVR_SCRIPTING_ENVIRONMENT` كما في المثال |
| `[RuntimeInitializeOnLoadMethod]`، `[Preserve]` | لا تتوفّران عند البناء فيفشل، ولا يوجد ما يستدعيهما أصلًا |
| `[DefaultExecutionOrder]` | ينجح البناء لكنها لا تؤثّر داخل اللعبة. تحصل جميع مكوّنات التشغيل على قيمة الترتيب نفسها، وتعمل مكوّنات المحتوى الواحد من دون ترتيب ثابت فيما بينها |
| `[DllImport]` | ينجح البناء لكن اللعبة لا تتيح شيفرة أصلية لتحميلها، لذا يطرح استدعاء الدالة الاستثناء `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

إذا كان من الضروري تشغيل مكوّن قبل آخر، يمكن أن يستدعي الأول الثاني مباشرةً بدل الاعتماد على ترتيب التنفيذ، مثل استدعاء دالة في المكوّن الآخر من داخل `Update`.

## صفحات ذات صلة [#related]

توضّح صفحة [التسلسل](../serialization.md) ما يُحفظ ومتى يتم الحفظ، وتشرح صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md) سبب اشتراط `[ExternallyVisible]`، وتبيّن صفحة [كتابة النصوص البرمجية](../authoring.md) موضع هذه السمات من سير العمل.
