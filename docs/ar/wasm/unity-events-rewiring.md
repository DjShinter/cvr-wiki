---
title: إعادة توصيل أحداث Unity
description: كيف يعيد CCK أثناء البناء كتابة المستمعين الدائمين لأحداث Unity كي تستدعي أزرار الواجهة وخيارات التبديل والمنزلقات دوال مكوّنات تشغيل WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

عندما تربط زرًا بنص برمجي في Inspector، يحفظ `UnityEvent` هذا الربط على هيئة «استدعاء دائم». وتُستخدم هذه الآلية في `Button.onClick` و`Slider.onValueChanged` ومشغّلات الأحداث في CCK وغيرها. يتألّف الاستدعاء الدائم من بيانات محفوظة بالتسلسل تشير إلى كائن معيّن من نوع `Object` وإلى اسم الدالة. ولأن CCK يستبدل كل `WasmBehaviour` أثناء البناء، فإنه يعيد أيضًا كتابة كل استدعاء دائم يستهدفه. يصبح الهدف هو مكوّن `WasmRuntimeBehaviour` البديل، وتحلّ محلّ الدالة إحدى دوال التمرير التي تستدعي دوال WASM بالاسم.

## جدول إعادة التوصيل

يعتمد معالج البناء على `WasmBuildProcessor.RewireMap` لإعادة التوصيل وفق الجدول الآتي.

| نوع الوسيط الأصلي (`m_Mode`) | دالة الضبط | دالة الإطلاق | حقل الوسيط المحفوظ بالتسلسل |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

تأتي قيم `m_Mode` من تعداد Unity المسمّى `PersistentListenerMode`.

| القيمة | الاسم | الإجراء |
| --- | --- | --- |
| 0 | EventDefined | يُؤخذ نوع الوسيط من معامل النوع للحدث. يُعاد التوصيل إلى دالتَي الضبط والإطلاق المطابقتين، أو إلى `TriggerScriptEvent` إذا خلا الحدث من الوسائط. |
| 1 | Void | لا وسيط. يُستبدل الاستدعاء باستدعاء واحد هو `TriggerScriptEvent("MethodName")`. |
| 2 | Object | يُستبدل الاستدعاء بـ `set__InternalEventObjectArg` ثم `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` ثم `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` ثم `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` ثم `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` ثم `TriggerScriptEventBool`. |

## كيف يُنفّذ الاستدعاءان

في كل وضع يمرّر وسيطًا، يستبدل معالج البناء الاستدعاء الواحد المحفوظ بالتسلسل باستدعاءين متتاليين.

1. تحفظ دالة الضبط `set__InternalEventXxxArg(value)` الوسيط في مكوّن التشغيل، سواء كانت قيمته ثابتة أو يمرّرها الحدث.
2. تمرّر دالة الإطلاق `TriggerScriptEventXxx("MethodName")` الاستدعاء إلى البيئة الضيفة، حيث تُقرأ قيمة الوسيط المحفوظة وتُستدعى الدالة المقصودة.

يحدّد وضع استدعاء دالة الضبط نوع الوسيط الأصلي بقيمة من 2 إلى 6. أما دالة الإطلاق فتُستدعى دائمًا بالوضع `5` (String)، لأن الوسيط المحفوظ بالتسلسل لهذا الاستدعاء هو اسم الدالة كسلسلة نصية.

## الوسائط الثابتة والوسائط التي يمرّرها الحدث

تُحفَظ القيمة الثابتة ضمن بيانات الاستدعاء الدائم. يحدث ذلك مثلًا عندما تكتب `42` في Inspector لحدث يأخذ عددًا صحيحًا. في هذه الحالة تكون `isHardcoded = true` وتتلقّى دالة الضبط القيمة المحفوظة نفسها.

وقد تأتي قيمة الوسيط من الحدث عند إطلاقه وقت التشغيل، مثل القيمة الحالية التي يمرّرها `Slider.onValueChanged(float)`. عندئذ تكون `isHardcoded = false`، ويُصفّر حقل وسيط دالة الضبط أثناء البناء، ثم يُملأ عند التشغيل.

## `m_TargetAssemblyTypeName`

يُضبط هذا الحقل في كل استدعاء يُعاد توصيله على `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`، وهو اسم نوع مكوّن التشغيل لدى المضيف مؤهّلًا باسم التجميعة. يستخدمه Unity للعثور على الدالة بالاستبطان وقت التشغيل، حتى بعد زوال MonoScript الأصلي.

## السمة `[ExternallyVisible]` مطلوبة

تجعل السمة `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) الدالة قابلة للاستدعاء من خارج وحدة WASM، فيستطيع المضيف استدعاءها عبر `TriggerScriptEvent(methodName)`. ومنذ Preview.11-WASM، هذه هي الطريقة الوحيدة التي يستطيع بها المضيف استدعاء دالة باسمها.

لذلك عرّف كل دالة تربطها بمستمع دائم لـ UnityEvent على أنها `public` وأضف إليها `[ExternallyVisible]`. ينطبق ذلك على Button.onClick وToggle.onValueChanged وSlider.onValueChanged وأحداث الحركة وCVRInteractable وغيرها.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### الدوال التي تحتاج إلى السمة

تحتاج إليها كل دالة يشير إليها مستمع دائم لـ UnityEvent، حتى لو كان الاستدعاء بلا وسائط (`UnityEngine.UI.Button.onClick`). وينطبق ذلك أيضًا على كل دالة يستدعيها المضيف باسمها، مثل الدوال التي يستدعيها `CVRInteractable`، وأحداث `CVRPointer` التي تمرّ عبر `TriggerScriptEvent`، والاستدعاءات الراجعة لأحداث الحركة.

### الدوال التي لا تحتاج إلى السمة

يمكنك تعريف دوال دورة حياة Unity (`Start` و`Update` و`LateUpdate` و`FixedUpdate` و`OnEnable` و`OnDisable` و`OnDestroy` ومجموعتَي `OnTrigger*` و`OnCollision*`) من دون السمة، لأن `WasmBuildProcessor.ScanForUnityEvents` يبحث عن دوال تطابق أسماء قيم التعداد. أما أحداث اللعبة (`OnPlayerJoined` و`OnPlayerLeft` و`OnPlayerRespawned` و`OnPropSpawned/Despawned` و`OnPlayerTriggerEnter/Stay/Exit` و`OnPlayerCollisionEnter/Stay/Exit` و`OnPropTrigger*` و`OnPropCollision*` و`OnPortalCreated/Destroyed` و`OnInstanceOwnerChange` و`OnInputReady` و`OnWorldPermissionsChanged`) فتكتشفها `ScanForGameEvents` بالطريقة نفسها. يُكتشف `OnInstanceOwnerChange` مثل بقية الأحداث، لكن `Networking.GetInstanceOwner()` لا يعيد لاعبًا فعليًا في بنية اللعبة الحالية. اتّبع الطريقة الموضّحة في [الاتصال عبر الشبكة](networking.md#authority-patterns) لتحديد صاحب سلطة التحكّم.

يمكنك أيضًا الاشتراك عبر المفوّضات من دون السمة، كما في `Networking.OnReceiveMessage += HandleMessage`، لأن المضيف يستدعي الدالة عبر مؤشّر المفوّض من دون البحث عنها في موزّع الاستدعاءات. وينطبق ذلك على الاستدعاءات المباشرة بين مكوّنات التشغيل في الآلة الافتراضية نفسها (`other.RunMethod()`)، فهي استدعاءات C# عادية تبقى داخل البيئة الضيفة.

### ما يحدث عند غياب السمة

إذا أغفلت السمة عن دالة يستهدفها UnityEvent، فلن ترى خطأ في المحرّر أو أثناء البناء. تستبدل خطوة إعادة التوصيل المستمع باستدعاء `TriggerScriptEvent("YourMethod")` كالمعتاد. لكن موزّع الاستدعاءات الذي تولّده أدوات CCK في البيئة الضيفة لا يتضمّن إدخالًا بهذا الاسم، فلا يفعل الاستدعاء شيئًا وقت التشغيل ولا يظهر أي خطأ. سيبدو الزر مرتبطًا بالدالة في Inspector، لكنه لن يشغّل شيفرتك.

## التواقيع المدعومة

تقتصر إعادة التوصيل على الدوال التي تقبل وسيطًا واحدًا على الأكثر.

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

لا يدعم نظام الاستدعاءات الدائمة في Unity الدوال متعدّدة الوسائط أصلًا. لاستدعاء إحداها، استخدم معالجًا يستقبل البيانات مجمّعة في وسيط واحد ثم يمرّرها إلى الدالة.

## موضع إعادة التوصيل في عملية البناء

تجري إعادة التوصيل في آخر خطوة من ثلاث خطوات داخل `WasmBuildProcessor.BuildScripts`.

1. يستبدل المعالج `WasmBehaviour` بـ `WasmRuntimeBehaviour` ويسجّل معرّف المثيل البديل لكل معرّف أصلي.
2. تعيد `RemapWasmBehaviourReferences(...)` توجيه كل مرجع كائن محفوظ بالتسلسل كان يشير إلى مكوّن التشغيل القديم، فيشير إلى المكوّن البديل.
3. تفحص `RewireUnityEvents(...)` كل Component فحصًا تكراريًا بحثًا عن إدخالات `SerializedProperty` من نوع `PersistentCall`، ثم تعيد توصيل الإدخالات التي تستهدف معرّف مثيل جرى استبداله وفق الجدول أعلاه.

## رسائل سجل تنقيح الأخطاء

يسجّل معالج البناء كل عملية إعادة توصيل برسائل مثل الآتية.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

إذا شككت في أن استدعاءً دائمًا لم يُعَد توصيله، فابحث عن سطور سجله في نافذة Console في Unity بعد البناء باستخدام CCK.

## ما ينبغي تجنّبه

توجد المستمعات الديناميكية المضافة عبر `UnityEvent.AddListener(lambda)` في بيئة تشغيل C# فقط. لا تُحفَظ على هيئة استدعاءات دائمة، ولا يقابلها شيء في مكوّن تشغيل WASM. اضبط الاستدعاءات الدائمة في Inspector أو تولَّ إرسال الأحداث بنفسك داخل البيئة الضيفة. يتعذّر أيضًا إعادة توصيل استدعاءات الواجهة إذا كانت الدالة تقبل أكثر من وسيط، أو إذا كان نوع الوسيط لا يُحفَظ بالتسلسل، مثل بنية عرّفتها بنفسك. يقتصر جدول إعادة التوصيل على الأنواع الأولية الخمسة التي يحفظها Unity بالتسلسل، إضافة إلى `Object`.

## المصدر

| النوع | الدور |
| --- | --- |
| `WasmBuildProcessor` | يضم `RewireUnityEvents` و`RecursiveRewire` و`RewireCall` و`RewireVoidTarget` و`RewireEventDefinedTarget`، وقاموس `RewireMap` الذي يربط كل وضع بدالتَي الضبط والإطلاق المطابقتين. |
| `WasmRuntimeBehaviour` | يضم دوال الضبط `_InternalEventXxxArg` ودوال التمرير `TriggerScriptEvent` و`TriggerScriptEvent{String,Int,Float,Bool,Object}` التي تستهدفها الاستدعاءات بعد إعادة التوصيل. |
| `WasmScripting.ExternallyVisibleAttribute` | السمة التي يبحث عنها موزّع الاستدعاءات في البيئة الضيفة. |

## صفحات ذات صلة

تسرد صفحة [الأحداث](events.md) أحداث Unity واللعبة التي يبحث عنها معالج البناء بآلية مستقلة عن إعادة التوصيل. وتشرح صفحة [دورة الحياة في وقت التشغيل](runtime-lifecycle.md) دوال التصدير `scripting_call_trigger_script_event*` التي تتلقّى هذه الاستدعاءات. وتجد في صفحة [كتابة نص WASM برمجي](authoring.md) تواقيع الدوال الموصى بها لمكوّن التشغيل.
