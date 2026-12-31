---
title: التسلسل
description: "قيم لوحة Inspector التي تصل إلى حقول نص WASM في ChilloutVR: الأنواع المدعومة ومراجع الكائنات والأصول وحقول UnityEvent وما لا يُحفظ."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

تُحفَظ قيم النص البرمجي المضبوطة في لوحة Inspector في Unity وقت البناء، وتعيد اللعبة وضعها في الحقول عند تحميل المحتوى، قبل تنفيذ `Awake`. تقتصر وظيفة التسلسل على نقل قيم المحرّر إلى اللعبة. فلا تُحفَظ أي تغييرات يجريها النص أثناء تشغيله، ويبدأ كل تحميل من جديد بقيم لوحة Inspector. وللاحتفاظ بالبيانات بين الزيارات، يجب أن يكتبها نص برمجي في العالم باستخدام [تخزين الملفات](file-storage.md).

## الحقول المشمولة بالتسلسل [#which-fields-are-included]

| الحقل | هل يشمله التسلسل؟ |
| --- | --- |
| حقل مثيل `public` من نوع مدعوم | نعم، ما لم يحمل سمة `[NonWasmSerialized]` أو `[System.NonSerialized]`. |
| حقل `private` أو `protected` أو `internal` يحمل سمة `[SerializeField]` | نعم، ويعرضه Unity في لوحة Inspector. |
| حقل `private` يحمل سمة `[WasmSerialized]` | نعم، لكن Unity لا يعرضه ولا يحفظه، فلا ينقل التسلسل سوى قيمة الحقل الموجودة في المحرّر وقت البناء. |
| الحقول `static` و`const` | لا. |
| الخصائص، بما فيها الخصائص تلقائية التنفيذ | لا. |
| حقل `public readonly` | يفشل البناء بالخطأ `CS0192`. يلزم إضافة `[NonWasmSerialized]` أو إزالة `readonly`. |

لتعديل حقل خاص في لوحة Inspector تُستخدم سمة `[SerializeField]` كما هو معتاد في Unity. ولا تفيد سمة `[WasmSerialized]` إلا مع القيم التي تُحسب في المحرّر، مثل القيم المحسوبة في `OnBeforeSerialize`.

إذا لم يشمل التسلسل حقلًا ما، تبقى قيمته في اللعبة هي القيمة التي يحدّدها تعبير تهيئة الحقل أو المُنشئ، لأن اللعبة تنشئ النص البرمجي باستخدام `new` قبل تطبيق القيم المحفوظة.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## الأنواع المدعومة [#supported-types]

| الفئة | الأنواع |
| --- | --- |
| قيم C# | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string`، وأي تعداد `enum` |
| قيم Unity | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| كائنات Unity | `GameObject` وأي مكوّن بما في ذلك النصوص البرمجية الأخرى في المحتوى، والأصول مثل `Material` و`Mesh` و`Texture2D` و`AudioClip` |
| المنحنيات | `AnimationCurve`, `Gradient` |
| الأحداث | ينجح تصريف `UnityEvent` ويحتفظ بمستمعيه في لوحة Inspector، لكنهم لا يُستدعون مطلقًا في CCK الحالي (انظر [حقول UnityEvent](#unityevent-fields)) |
| الأنواع المخصّصة | الأصناف والبنى المعرّفة بسمة `[Serializable]` والكلمة `partial` (انظر القسم التالي) |
| حاويات البيانات | `T[]` و`List<T>` من أي نوع أعلاه |

يتجاوز التسلسل الحقول من الأنواع التالية دون أي تحذير لأنها غير مدعومة. تشمل هذه الأنواع `decimal` و`Dictionary` وسائر أنواع حاويات البيانات، ومصفوفات أو قوائم تحتوي بدورها على مصفوفات أو قوائم (`int[][]`، `List<int[]>`)، والأصناف المعمّمة المخصّصة، والحقول المعرّفة بنوع واجهة. ويتعذّر تصريف `UnityEvent<T>` أصلًا.

## الأصناف والبنى المخصّصة [#your-own-classes-and-structs]

يلزم وضع السمة `[System.Serializable]` على الصنف أو البنية وتعريفه بالكلمة `partial`. يحتاج Unity إلى السمة `[Serializable]` لإظهار النوع في لوحة Inspector، بينما تولّد عملية البناء شيفرة الحفظ في الجزء المكمّل من تعريف `partial`. تصلح سمة `[WasmSerialized]` على الصنف أيضًا لأغراض البناء، لكن Unity حينئذ لا يعرض الحقل ولا يحفظه، ولا يمكن وضع هذه السمة على بنية أصلًا.

يلزم أن يشمل التسلسل كل حقل مثيل في النوع وفق القواعد السابقة، أي أن يكون الحقل عامًا ومن نوع مدعوم، أو يحمل سمة `[SerializeField]`. ويكفي وجود حقل خاص مساعد، أو حقل يحمل سمة `[NonSerialized]` أو `[NonWasmSerialized]`، أو خاصية تلقائية التنفيذ لجعل النوع بأكمله غير مدعوم، فيتجاوز التسلسل جميع الحقول من ذلك النوع دون تحذير. يمكن الاحتفاظ بالحالة المساعدة في النص البرمجي نفسه أو في نوع آخر غير خاضع للتسلسل. ولا يمنع وجود الدوال أو الحقول `static` أو `const` تسلسل النوع.

## مراجع الكائنات والأصول [#references-to-objects-and-assets]

يحمل حقل المرجع مرجعًا إلى الكائن داخل اللعبة (انظر [كيفية تشغيل النصوص البرمجية](architecture.md#object-references-are-handles)). وتعتمد العمليات المتاحة على الكائن الذي يشير إليه الحقل.

| ما يشير إليه الحقل | النتيجة داخل اللعبة |
| --- | --- |
| كائن أو مكوّن داخل المحتوى | مرجع إلى كائن فعلي يمكن قراءته وتعديله. |
| نص برمجي آخر من نصوص المحتوى | كائن النص البرمجي نفسه بحقوله ودواله. |
| أصل مثل خامة أو مجسّم شبكي أو نسيج أو مقطع صوتي | مرجع يمكن قراءة بياناته وتعديلها. |
| أصل من نوع Prefab في المشروع | غير قابل للاستخدام، إذ يفشل كل استدعاء عليه يخضع للتحقّق من صلاحية الوصول، بما في ذلك `Instantiate`. يمكن بدلًا من ذلك الإشارة إلى نسخة منه في المشهد أو العنصر القابل للاستدعاء. |
| أصل ScriptableObject مخصّص | غير مدعوم. لا تحتوي الوحدة على نسخة من صنف الأصل أو بياناته، لذا يمكن الاحتفاظ بالبيانات المشتركة في نص برمجي بدلًا منه. |

تصل حقول `AnimationCurve` و`Gradient` على هيئة مراجع إلى النسخ الفعلية الموجودة في اللعبة، لذا يشكّل `speedCurve.Evaluate(t)` استدعاءً للعبة. يُفضّل تخزين نتائج التقييم مؤقّتًا عند تكراره كثيرًا.

## حقول UnityEvent [#unityevent-fields]

ينجح تصريف حقل `public UnityEvent` وتظهر قائمة الأحداث المعتادة في لوحة Inspector، لكن عملية البناء في CCK الحالي لا تربط المستمعين المضافين إليها. لذلك لا يفعل استدعاء `Invoke()` على الحقل شيئًا أيًا كان المستمعون المضافون، ولا يصدر أي تحذير أثناء البناء أو في اللعبة. يمكن استدعاء الدوال المطلوبة من النص البرمجي مباشرةً، مثلًا عبر حقل يشير إلى النص الآخر.

أمّا الاستدعاء في الاتجاه الآخر، أي استدعاء النص البرمجي من زر في واجهة المستخدم أو من مكوّن CVR Interactable، فيعمل مع تمرير الوسائط. وتشرحه صفحة [استدعاء النصوص البرمجية من أحداث Unity](unity-events-rewiring.md).

## تنفيذ الشيفرة عند التسلسل واستعادة البيانات [#running-code-around-serialization]

يمكن تنفيذ شيفرة في مرحلتين عبر حدثين. تُنفَّذ `OnBeforeSerialize` في محرّر Unity أثناء البناء وقبل قراءة القيم مباشرةً، ما يتيح حساب بيانات تُحفَظ في النسخة الناتجة. وتُنفَّذ `OnAfterDeserialize` داخل اللعبة بعد تطبيق القيم مباشرةً وقبل `Awake`. يؤدّي طرح استثناء في `OnAfterDeserialize` إلى توقّف الوحدة بأكملها، لذا ينبغي الاقتصار فيها على العمليات البسيطة.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## سمات لوحة Inspector [#inspector-attributes]

تدعم الوحدة سمات Unity التالية للحقول: `[SerializeField]` و`[HideInInspector]` و`[Header]` و`[Space]` و`[Tooltip]` و`[Range]` و`[ColorUsage]`، وللأصناف: `[RequireComponent]` و`[DefaultExecutionOrder]` (ينجح تصريف الأخيرة لكن ليس لها أي أثر، انظر [ترتيب التنفيذ](events.md#execution-order)). ينجح تصريف سمات Unity الأخرى مثل `[TextArea]` و`[Min]` و`[ContextMenu]` و`[FormerlySerializedAs]` في Unity، لكن استخدامها يؤدّي إلى فشل بناء WASM بالخطأ `CS0246`. ويمكن حصرها في المحرّر بوضعها تحت الشرط `#if !CVR_SCRIPTING_ENVIRONMENT` عند الحاجة إليها (انظر [كتابة نصوص WASM البرمجية](authoring.md#compile-defines)).

## البيانات التي لا تُحفَظ [#what-is-not-saved]

| البيانات | النتيجة |
| --- | --- |
| التغييرات التي يجريها النص البرمجي أثناء تشغيله | تضيع عند إلغاء تحميل المحتوى. ويمكن حفظ بيانات العالم باستخدام [تخزين الملفات](file-storage.md). |
| الحالة لدى العملاء الآخرين | يبدأ كل عميل بقيم لوحة Inspector، بما في ذلك عميل اللاعب المنضم لاحقًا. ويمكن إرسال الحالة باستخدام [الاتصال عبر الشبكة](networking.md). |
| قيم حقول الكائن الأصلي عند نسخه باستخدام `Instantiate` | تتلقّى النصوص البرمجية في النسخة قيم لوحة Inspector المحفوظة وقت البناء. ويمكن ضبط القيم المطلوبة على النسخة بعد `Instantiate`. |
| الحقول `static` | تشترك فيها جميع النصوص البرمجية ضمن محتوى واحد، وتُعاد تهيئتها عند كل تحميل للمحتوى. |
| الحقول من الأنواع غير المدعومة | القيمة الناتجة عن تعبير تهيئة الحقل. |

## صفحات ذات صلة [#related]

توضّح صفحة [كتابة نصوص WASM البرمجية](authoring.md) كيفية استخدام هذه السمات عند كتابة النص البرمجي، وتبيّن صفحة [دورة حياة النص البرمجي](runtime-lifecycle.md) متى تُطبَّق القيم، وتعرض صفحة [الأحداث](events.md) قائمة الأحداث كاملةً.
