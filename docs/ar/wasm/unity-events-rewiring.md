---
title: إعادة توصيل أحداث Unity
description: آلية تعديل الاستدعاءات الدائمة لأحداث Unity عند البناء باستخدام CCK، بحيث تستدعي الأزرار وخيارات التبديل والمنزلقات دوال مكوّنات تشغيل WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

عند ربط زر بنص برمجي في لوحة Inspector، يسجّل `UnityEvent` هذا الربط على هيئة استدعاء دائم، وهي الآلية التي تعتمد عليها أحداث مثل `Button.onClick` و`Slider.onValueChanged` ومشغّلات CCK. وتحدّد بيانات الاستدعاء بعد تسلسلها الكائن المستهدف من نوع `Object` واسم الدالة. ولأن CCK يستبدل كل مكوّن `WasmBehaviour` أثناء البناء، فإنه يعدّل كل استدعاء دائم يستهدفه، فيصبح مكوّن `WasmRuntimeBehaviour` البديل هو الهدف، ويجري الاستدعاء عبر إحدى دوال التمرير المحدّدة سلفًا، وهي تستدعي الدالة المقصودة داخل WASM باسمها.

## جدول إعادة التوصيل [#the-rewrite-map]

يستند معالج البناء إلى `WasmBuildProcessor.RewireMap` في إعادة التوصيل وفق الجدول الآتي.

| نوع الوسيط الأصلي (`m_Mode`) | دالة الضبط | دالة الإطلاق | حقل الوسيط المحفوظ بالتسلسل |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

يعرّف Unity قيم `m_Mode` في التعداد `PersistentListenerMode`.

| القيمة | الاسم | الإجراء |
| --- | --- | --- |
| 0 | EventDefined | يُؤخذ نوع الوسيط من معامل النوع للحدث. يُعاد التوصيل إلى دالتَي الضبط والإطلاق المطابقتين، أو إلى `TriggerScriptEvent` إذا خلا الحدث من الوسائط. |
| 1 | Void | لا وسيط. يُستبدل الاستدعاء باستدعاء واحد هو `TriggerScriptEvent("MethodName")`. |
| 2 | Object | يُستبدل الاستدعاء بـ `set__InternalEventObjectArg` ثم `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` ثم `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` ثم `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` ثم `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` ثم `TriggerScriptEventBool`. |

## تسلسل الاستدعاءين [#the-two-call-pattern]

يفكّك معالج البناء الاستدعاء المسجّل في بيانات التسلسل إلى استدعاءين متتاليين كلّما تضمّن الوضع وسيطًا.

1. تضع دالة الضبط `set__InternalEventXxxArg(value)` قيمة الوسيط في مكوّن التشغيل، سواء أكانت قيمة ثابتة أم قيمة يمرّرها الحدث.
2. توجّه دالة الإطلاق `TriggerScriptEventXxx("MethodName")` الاستدعاء إلى البيئة الضيفة، فتسترجع البيئة قيمة الوسيط وتستدعي بها الدالة المقصودة.

يحمل استدعاء دالة الضبط قيمة وضع من 2 إلى 6 تدلّ على نوع الوسيط الأصلي، في حين يُسجَّل استدعاء دالة الإطلاق دائمًا بالوضع `5` (String) لأن وسيطه في بيانات التسلسل هو اسم الدالة في صورة سلسلة نصية.

## الوسائط الثابتة والوسائط التي يمرّرها الحدث [#hardcoded-vs-event-defined-arguments]

يدخل الوسيط الثابت في بيانات تسلسل الاستدعاء الدائم، كما عند إدخال القيمة `42` في لوحة Inspector لحدث يقبل عددًا صحيحًا. وفي هذه الحالة تكون `isHardcoded = true`، فتتلقّى دالة الضبط القيمة نفسها من بيانات الاستدعاء.

وقد يحدّد الحدث قيمة الوسيط عند إطلاقه وقت التشغيل، كما يمرّر `Slider.onValueChanged(float)` القيمة الحالية للمنزلق. عندئذ تكون `isHardcoded = false`، فيصفّر معالج البناء حقل وسيط دالة الضبط وتتولّى بيئة التشغيل ملأه بالقيمة.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

يضع معالج البناء في هذا الحقل، لكل استدعاء يُعاد توصيله، الاسم الكامل لنوع مكوّن التشغيل لدى المضيف متبوعًا باسم التجميعة، أي `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`. وبذلك يتعرّف Unity على الدالة بالاستبطان وقت التشغيل، حتى بعد إزالة MonoScript الأصلي.

## اشتراط السمة `[ExternallyVisible]` [#externallyvisible-is-required]

تحدّد السمة `WasmScripting.ExternallyVisibleAttribute` الدوال التي يمكن استدعاؤها من خارج وحدة WASM. ومنذ Preview.11-WASM، يقتصر استدعاء المضيف للدوال بأسمائها على الدوال التي تحمل السمة `WasmScripting.ExternallyVisibleAttribute`، ويمرّ الاستدعاء عبر `TriggerScriptEvent(methodName)`.

لذلك يجب أن تكون كل دالة مرتبطة بمستمع دائم في UnityEvent مصرّحًا بها على أنها `public` وأن تحمل السمة `[ExternallyVisible]`، سواء كان الربط عبر Button.onClick أو Toggle.onValueChanged أو Slider.onValueChanged أو أحد أحداث الحركة أو CVRInteractable، أو ما شابه ذلك.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### الدوال التي تحتاج إلى السمة [#what-needs-the-attribute]

تلزم السمة للدوال التي يشير إليها مستمع دائم في UnityEvent حتى عندما لا يمرّر المستمع أي وسيط، كما في `UnityEngine.UI.Button.onClick`. وتلزم كذلك لكل دالة يستدعيها المضيف باسمها، بما في ذلك استدعاءات `CVRInteractable` ومعالجات أحداث `CVRPointer` الموجّهة عبر `TriggerScriptEvent` والاستدعاءات الراجعة لأحداث الحركة.

### الدوال التي لا تحتاج إلى السمة [#what-doesnt]

تعمل دوال دورة حياة Unity من دون السمة، ومنها `Start` و`Update` و`LateUpdate` و`FixedUpdate` و`OnEnable` و`OnDisable` و`OnDestroy` ومجموعتا `OnTrigger*` و`OnCollision*`، لأن `WasmBuildProcessor.ScanForUnityEvents` يكشف عنها بمطابقة أسمائها مع أسماء قيم التعداد. ويجري الكشف بالطريقة نفسها عن معالجات أحداث اللعبة `OnPlayerJoined` و`OnPlayerLeft` و`OnPlayerRespawned` و`OnPropSpawned/Despawned` و`OnPlayerTriggerEnter/Stay/Exit` و`OnPlayerCollisionEnter/Stay/Exit` و`OnPropTrigger*` و`OnPropCollision*` و`OnPortalCreated/Destroyed` و`OnInstanceOwnerChange` و`OnInputReady` و`OnWorldPermissionsChanged` عبر `ScanForGameEvents`. يُكتشف معالج `OnInstanceOwnerChange` مثل بقية المعالجات، لكن `Networking.GetInstanceOwner()` لا يعيد لاعبًا فعليًا في النسخة الحالية من اللعبة، فلا يصلح مالك الجلسة أساسًا لتحديد صاحب سلطة التحكّم. وترد الطريقة التي تعمل في صفحة [الاتصال عبر الشبكة](networking.md#authority-patterns).

لا يتطلّب الاشتراك عبر مفوّض هذه السمة أيضًا، كما في `Networking.OnReceiveMessage += HandleMessage`، إذ يصل المضيف إلى الدالة عبر مؤشّر المفوّض من دون البحث عن اسمها في موزّع الاستدعاءات. وكذلك الاستدعاءات المباشرة بين مكوّنات التشغيل في الآلة الافتراضية نفسها، مثل `other.RunMethod()`، فهي استدعاءات C# عادية لا تتجاوز حدود البيئة الضيفة إلى المضيف.

### لماذا لا يستدعي حدث Unity الدالة عند غياب السمة؟ [#failure-mode]

إذا غابت السمة عن دالة يستهدفها UnityEvent، فلن يظهر خطأ في المحرّر أو أثناء البناء، إذ تظلّ خطوة إعادة التوصيل تستبدل المستمع باستدعاء `TriggerScriptEvent("YourMethod")`. ومع أن الزر يبدو مرتبطًا بالدالة في لوحة Inspector، فإن موزّع الاستدعاءات الذي تولّده أدوات CCK للبيئة الضيفة لا يجد مدخلًا باسم الدالة، فيمرّ الاستدعاء وقت التشغيل من دون تنفيذ شيفرتها أو إصدار رسالة خطأ.

## التواقيع المدعومة [#supported-signatures]

يمكن إعادة توصيل الاستدعاء إذا كانت الدالة المستهدفة بلا وسائط أو تقبل وسيطًا واحدًا فقط.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

لأن نظام الاستدعاءات الدائمة في Unity لا يدعم استهداف الدوال متعدّدة الوسائط مباشرةً، يمكن تمرير البيانات مجمّعة في وسيط واحد إلى معالج يستدعي الدالة المطلوبة.

## موضع إعادة التوصيل في عملية البناء [#integration-in-the-build-flow]

تأتي إعادة التوصيل في ختام الخطوات الثلاث التي ينفّذها `WasmBuildProcessor.BuildScripts`.

1. يستبدل معالج البناء كل مثيل من `WasmBehaviour` بمثيل من `WasmRuntimeBehaviour` ويسجّل العلاقة بين معرّفَي المثيل الأصلي والبديل.
2. تحوّل الدالة `RemapWasmBehaviourReferences(...)` كل مرجع إلى مكوّن التشغيل الأصلي في بيانات التسلسل بحيث يشير إلى المكوّن البديل.
3. تفحص الدالة `RewireUnityEvents(...)` خصائص كل Component، بما فيها الخصائص المتداخلة، بحثًا عن عناصر `SerializedProperty` من نوع `PersistentCall`، ثم تعيد توصيل الاستدعاءات التي تستهدف معرّفات المثيلات المستبدلة وفق قواعد الجدول السابق.

## سجل إعادة التوصيل [#debug-logging]

يكتب معالج البناء في السجل رسائل من هذا القبيل لكل عملية إعادة توصيل.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

عند الاشتباه في بقاء استدعاء دائم على حاله، يمكن البحث عن الأسطر الخاصّة به في نافذة Console في Unity بعد البناء باستخدام CCK.

## حدود إعادة التوصيل [#what-to-avoid]

تقتصر المستمعات الديناميكية المضافة عبر `UnityEvent.AddListener(lambda)` على بيئة تشغيل C#، فهي لا تُسجَّل على هيئة استدعاءات دائمة ولا ينفّذ مكوّن تشغيل WASM آلية مماثلة لها. لذلك يجري الربط إما بإعداد استدعاءات دائمة في لوحة Inspector، وإما بإرسال الأحداث من شيفرة تعمل داخل البيئة الضيفة. ويتعذّر كذلك إعادة توصيل استدعاء صادر من واجهة المستخدم إذا كانت الدالة تقبل أكثر من وسيط أو كان نوع الوسيط غير قابل للتسلسل، مثل بنية يعرّفها النص البرمجي، لأن الجدول يقتصر على الأنواع الأولية الخمسة القابلة للتسلسل في Unity، إضافةً إلى `Object`.

## المصدر [#source]

| النوع | الدور |
| --- | --- |
| `WasmBuildProcessor` | يضم `RewireUnityEvents` و`RecursiveRewire` و`RewireCall` و`RewireVoidTarget` و`RewireEventDefinedTarget`، وقاموس `RewireMap` الذي يربط كل وضع بدالتَي الضبط والإطلاق المطابقتين. |
| `WasmRuntimeBehaviour` | يضم دوال الضبط `_InternalEventXxxArg` ودوال التمرير `TriggerScriptEvent` و`TriggerScriptEvent{String,Int,Float,Bool,Object}` التي تستهدفها الاستدعاءات بعد إعادة التوصيل. |
| `WasmScripting.ExternallyVisibleAttribute` | السمة التي يبحث عنها موزّع الاستدعاءات في البيئة الضيفة. |

## صفحات ذات صلة [#related]

تسرد صفحة [الأحداث](events.md) أحداث Unity واللعبة التي يكتشفها معالج البناء بآلية مستقلّة عن إعادة التوصيل، وتشرح صفحة [دورة حياة النص البرمجي](runtime-lifecycle.md) دوال التصدير `scripting_call_trigger_script_event*` التي تتلقّى الاستدعاءات بعد إعادة توصيلها. وترد التواقيع الموصى بها لدوال مكوّن التشغيل في صفحة [كتابة نص برمجي لـ WASM](authoring.md).
