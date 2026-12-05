---
title: كتابة نص WASM برمجي
description: "كيف تكتب نص WASM لـ CVR من الصفر، بدءًا بإنشاء ملف C# والوراثة من WasmBehaviour، وصولًا إلى ربط الأحداث وتسجيل النص لدى المكوّن الواصف للمشروع."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

نص WASM البرمجي صنف C# يرث `WasmBehaviour`. أنشئه في مشروع Unity يحتوي على حزمة CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`)، وأضف `CCKWasmProjectDescriptor` إلى الكائن الجذري للشخصية الافتراضية أو العنصر القابل للاستدعاء أو العالم. بعد ذلك ضع المكوّن على أي كائن فرعي أو أضف النص البرمجي إلى قائمة `includedScripts` في المكوّن الواصف. يتعرّف نظام البناء تلقائيًا على الدوال التي تطابق أسماؤها إحدى قيم تعدادَي `UnityEvents` أو `GameEvents`، وتُستدعى هذه الدوال في وقت التشغيل.

## المتطلّبات

استخدم إصدار Unity المتوافق مع CVR CCK، واستورد الحزمة `CVR.CCK.Wasm` إلى مشروعك. تحتاج في البناء الأول إلى اتصال بالإنترنت، إذ تنزّل عملية البناء الإصدار التجريبي من .NET 10 SDK وWASI SDK 25 ووحدة CCK WASM 0.0.86 إلى `ChilloutVR/CVRBuildTools/` داخل مجلد بيانات التطبيقات المحلي (`%LOCALAPPDATA%` في Windows).

## إنشاء مكوّن تشغيل

في Unity، اختر Assets > Create > CVR Wasm Behavior (C#). يبدأ الملف الجديد بالقالب التالي.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

يجب أن يرث الصنف `WasmBehaviour` مباشرةً أو عبر صنف آخر. إذا أردت إضافة مثيلات منه إلى كائنات GameObject، فيجب أن يكون صنفًا قابلًا لإنشاء مثيلات منه، إذ يتجاوز `WasmBuildProcessor` الأنواع المجرّدة في قائمة المكوّن الواصف.

أبقِ الكلمة المفتاحية `partial`. يجب أن يكون كلّ من الصنف الفرعي من `WasmBehaviour` وأي صنف مخصّص تضع عليه السمة `[WasmSerialized]` جزئيًا. تولّد عملية البناء الجزء الآخر من الصنف لدمجه مع نظام الحفظ بالتسلسل. يمكن تصريف صنف `WasmBehaviour` بلا `partial`، لكن حفظه بالتسلسل لن يعمل كما ينبغي، لذلك قد يفوتك هذا الخطأ.

يمكنك استخدام نطاق أسماء على مستوى الملف، أو تعريف نوع واحد على المستوى الأعلى في كل ملف. لا تصرّف عملية البناء في CCK سوى الملفات التي تجمع مساراتها، من دون تصريف كامل تجميعة Unity المعرّفة بملف `asmdef`.

## ربط الأحداث

يحدّد معالج البناء الأحداث من أسماء الدوال. سمِّ دالة عامة أو خاصة باسم إحدى القيم في أيّ من التعدادين، فتُستدعى تلقائيًا.

### بعض أحداث Unity

فيما يلي أكثر الأحداث شيوعًا. تجد القائمة الكاملة في صفحة [الأحداث](./events.md).

```csharp
void Awake()            { }
void Start()            { }
void Update()           { }
void LateUpdate()       { }
void FixedUpdate()      { }
void OnEnable()         { }
void OnDisable()        { }
void OnDestroy()        { }
void OnTriggerEnter(Collider other) { }
void OnCollisionEnter(Collision hit) { }
```

### أحداث اللعبة

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

لا يُطلق `OnInstanceOwnerChange` إلا عند تغيّر المالك، ولا تعيد `Networking.GetInstanceOwner()` لاعبًا فعليًا في بنية اللعبة الحالية. لذلك لا يستطيع النص البرمجي الاعتماد على أيّ منهما لمعرفة المالك. لإسناد سلطة التحكّم في الحالة المشتركة إلى لاعب واحد، اختر صاحب أدنى معرّف شبكة كما هو موضّح في [الاتصال عبر الشبكة](networking.md#authority-patterns).

### أحداث Unity غير المسموح بها

يوفّر `WasmBehaviour` تنفيذات صورية لـ `OnServerInitialized` و`OnConnectedToServer` و`OnGUI` و`OnApplicationQuit` و`OnApplicationFocus(bool)` و`OnApplicationPause(bool)`، لذلك لا تعمل هذه الأحداث حتى إن عرّفتها. تجد التنفيذات الصورية داخل كتلة `#if !CVR_SCRIPTING_ENVIRONMENT` في `WasmScripting.WasmBehaviour`.

## حفظ الحالة بالتسلسل

تُحفظ الحقول العامة بالتسلسل افتراضيًا. ويمكنك تغيير هذا السلوك لكل حقل باستخدام السمات في `WasmScripting`.

```csharp
using WasmScripting;

public partial class Score : WasmBehaviour
{
    public int points;                 // serialized

    [NonWasmSerialized]
    public float uiJiggleTimer;        // NOT serialized (transient UI state)

    [WasmSerialized]
    private int hiddenCombo;           // private, BUT serialized

    [WasmSerialized]
    private CustomBag savedBag;        // custom class must also carry [WasmSerialized]
}
```

تُحفظ افتراضيًا، من دون سمة، أنواع C# الأولية (`int` و`bool` و`string` و`float` وغيرها)، ومراجع `UnityEngine.Object`، والمصفوفات، و`IList<T>`، و`IDictionary<K,V>` (المصدر `WasmScripting.allow`). تجد القواعد كاملةً في [الحفظ بالتسلسل](serialization.md).

## الإضافة إلى الكائن الجذري للمحتوى

يجب أن يحمل كائن GameObject الجذري للشخصية الافتراضية أو العنصر القابل للاستدعاء أو العالم مكوّن `CCKWasmProjectDescriptor`. أضفه من Inspector عبر `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. فيما يلي حقول المكوّن (`WasmScripting.CCKWasmProjectDescriptor`).

| الحقل | الغرض |
| --- | --- |
| `enableDebugging` | البناء بإعداد `Debug`، وهو أبطأ ويتضمّن رموز تنقيح الأخطاء. ويُبدَّل هذا الخيار تلقائيًا في Play Mode أيضًا. |
| `enableReflection` | حذف `<IlcDisableReflection>true</IlcDisableReflection>` من ملف csproj المولّد. يفعّل الاستبطان في وقت التشغيل، على حساب زيادة كبيرة في حجم ملف `.wasm`. |
| `includedScripts[]` | نصوص C# تُصرّف ضمن الوحدة حتى في غياب أي مكوّن يستخدمها في التسلسل الهرمي. كل إدخال يحوي `isActive` ومرجع `MonoScript`. |
| `projectDefines[]` | رموز مخصّصة للمعالج المسبق (`isActive` و`define`). تُعدّل الأسماء تلقائيًا لتصبح معرّفات صالحة. |
| `externalProjectPath` | مسار ملف `.csproj` الخاص بك. إذا ضبطته، تشغّل عملية البناء `dotnet publish` عليه مباشرةً، وتتخطّى توليد ملف csproj وتضمّن الناتج بصفته الوحدة. |

تلتقط عملية البناء النص البرمجي بإحدى طريقتين. المعتاد أن تضيف الصنف الفرعي من `WasmBehaviour` إلى أي كائن GameObject ضمن الكائن الجذري، لأن معالج البناء يفحص التسلسل الهرمي. أو أضف `MonoScript` إلى `includedScripts` للأنواع المساعدة أو الاستدعاءات الراجعة التي تستدعيها ديناميكيًا دون إضافتها كمكوّن.

## رموز التصريف

يعرّف ملف csproj المولّد دائمًا رمزًا واحدًا فقط من `CVR_SCRIPTING_CONTEXT_AVATAR` أو `CVR_SCRIPTING_CONTEXT_PROP` أو `CVR_SCRIPTING_CONTEXT_WORLD`، حسب نوع المحتوى الذي تبنيه، بالإضافة إلى أي رموز مخصّصة من `projectDefines`.

ازدادت أهمية رمز السياق منذ CCK 4.0.2 Preview.3. تستخدم وحدة العالم رابط العوالم، وتستخدم وحدات العناصر القابلة للاستدعاء والشخصيات الافتراضية رابط العناصر القابلة للاستدعاء. يغيب عن هذا الرابط إنشاء الكائنات وإعدادات التصيير والفيزياء العمومية و`Input` وعمليات الحوسبة و`World` و`WorldSettings` و`WorldPermissions` و`FileStorage`. تُصرّف الاستدعاءات إليها من عنصر قابل للاستدعاء أو شخصية افتراضية، لكنها بلا أثر في وقت التشغيل. لذلك ضع الشيفرة المخصّصة للعوالم داخل شرط `#if CVR_SCRIPTING_CONTEXT_WORLD`. يشرح [قسم الرابط في صفحة الأذونات](permissions.md#layer-1-the-linker) كيفية توزيع الربط.

يُعرّف `CVR_SCRIPTING_ENVIRONMENT` أيضًا داخل بيئة النص البرمجي (ويستخدمه `WasmScripting.WasmBehaviour` في مطلع الملف). يتيح لك فصل أدوات محرّر Unity عن الشيفرة التي تُصرّف لـ WASM، مثل وضع الأنواع التي لا تحتاج إليها إلا في المحرّر داخل شرط `#if !CVR_SCRIPTING_ENVIRONMENT`.

## استدعاء الدوال

الاستدعاءات داخل نصّك البرمجي هي استدعاءات عاديّة لدوال C#. ويتولّى معالج البناء تمرير الاستدعاءات الواردة إلى مكوّن التشغيل من نظام `UnityEvent` في Unity (مثل `Button.onClick`). يعيد المعالج كتابة الاستدعاءات الدائمة لتمرّ عبر `TriggerScriptEvent(...)`. تشرح صفحة [إعادة توصيل أحداث Unity](unity-events-rewiring.md) كيف يجري ذلك.

## القيود الحالية

يجب أن يكون كل صنف فرعي من `WasmBehaviour` وكل صنف مخصّص يحمل `[WasmSerialized]` معرّفًا بـ `partial` كي يعمل مولّد الحفظ بالتسلسل.

لا يبني CCK النصوص الموجودة على كائنات Prefab خارج المشهد الرئيسي ضمن وحدة WASM. ضع الكائنات التي تحتاج إليها في المشهد الرئيسي، واتركها غير نشطة إلى أن تحتاج إليها، ثم أنشئ مثيلاتها منه. كذلك فإن تصفّح التسلسل الهرمي لكائنات Prefab خارج المشهد يطرح أخطاء أذونات، لأن آلية تحديد النطاق تصنّف محتوياتها ضمن `CVRScriptScopeContext.None`، وترفض كل فحوص صلاحية الوصول هذا النطاق.

لا تجتاز نصوص الشخصيات الافتراضية فحوص صلاحية الوصول في العميل الحالي. فسياق المالك للكائن الجذري للشخصية الافتراضية هو `None`، لذا يطرح أي ربط يستدعي `CheckAccess` استثناءً عند تشغيله من نص شخصية افتراضية. يوضّح [قسم سياق النص البرمجي في صفحة الأذونات](permissions.md#layer-2-the-script-context) سبب ذلك.

حقول `ScriptableObject` غير مدعومة. احتفظ بالبيانات المشتركة في حقول محفوظة بالتسلسل على مكوّن `WasmBehaviour`.

لا تغيّر `[DefaultExecutionOrder]` توقيت تشغيل نصوصك بالنسبة إلى أنظمة Unity أو CVR المدمجة. ولا تعتمد أيضًا على ترتيب مكوّنات التشغيل داخل آلة افتراضية واحدة. إذا أردت تنفيذ شيء بعد كل ما عداه، فاستخدم `PostUpdate` أو `PostLateUpdate` أو `PostFixedUpdate` (راجع [ترتيب التنفيذ في صفحة الأحداث](events.md#execution-order)).

لا يستطيع مكوّن `Animator` تحريك قيم الحقول في `WasmBehaviour`. غيّر هذه الحالة باستدعاء الدوال من النص البرمجي.

تعمل `StartCoroutine` وأنماط البرمجة غير المتزامنة على خيط تنفيذ WASM الوحيد، ولا تعيد التحكّم إلى Unity بين عمليات الانتظار. نفّذ العمل الدوري في `Update` أو `FixedUpdate`.

## قبل البناء

تحقّق من وجود `CCKWasmProjectDescriptor` على الكائن الجذري، ومن أن كل نوع يشير إليه `MonoScript` يرث `WasmBehaviour` ومعرّف بـ `partial`. تجنّب استخدام الواجهات غير المتاحة مثل `Application` و`System.IO` و`System.Net`، أو استخدام الواجهات المخصّصة للعوالم في نص عنصر قابل للاستدعاء أو شخصية افتراضية (راجع قائمة [الواجهات غير المتاحة](api/not-exposed.md)). وتجنّب الاعتماد على أحداث Unity غير المسموح بها المذكورة أعلاه.

ضع الحالة التي يجب أن تنتقل إلى وضع التشغيل في حقول تتّبع قواعد الحفظ بالتسلسل الافتراضية أو تحمل السمة `[WasmSerialized]`. ويجب أن يكون أي كائن GameObject تنشئ مثيلًا منه في وقت التشغيل موجودًا مسبقًا في المشهد الرئيسي، ويمكن أن يكون معطّلًا. وتحقّق من خلوّ `WasmBehaviour` من حقول `ScriptableObject`.

## المصدر

| المصدر | المحتويات |
| --- | --- |
| `WasmScripting.WasmBehaviour` | الصنف الأساسي من نوع `MonoBehaviour` الذي ترثه نصوص WASM. ويتضمّن أيضًا التنفيذات الصورية الفارغة لـ `OnGUI` و`OnApplicationQuit` و`OnApplicationFocus` و`OnApplicationPause` و`OnServerInitialized` و`OnConnectedToServer`. |
| نطاق الأسماء `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute` و`SerializationAttributes` (`WasmSerialized` و`NonWasmSerialized`) و`WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | حقول المكوّن الواصف (`enableDebugging` و`enableReflection` و`includedScripts` و`projectDefines` و`externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | القالب الذي يستخدمه `Assets > Create > CVR Wasm Behavior (C#)`. |

## صفحات ذات صلة

تجد قائمة الأحداث كاملةً مع توقيعاتها في [الأحداث](events.md). وتشرح صفحة [الأذونات](permissions.md) لماذا قد يطرح استدعاءٌ الاستثناء `WasmAccessDeniedException`، وتصف صفحة [عملية البناء](build-pipeline.md) ما يحدث عند الضغط على زر البناء في CCK.
