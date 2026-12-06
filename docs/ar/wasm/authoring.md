---
title: كتابة نص برمجي لـ WASM
description: "إنشاء نص برمجي لـ WASM في ChilloutVR، من إعداد ملف C# وتعريف صنف مشتق من WasmBehaviour إلى ربط الأحداث وتسجيل النص في المكوّن الواصف للمشروع."
tags: [wasm, authoring]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "8276eecc362d"
---

نص WASM البرمجي هو صنف بلغة C# يرث `WasmBehaviour`، ويُنشأ في مشروع Unity يتضمّن حزمة CCK Wasm (`Assets > Create > CVR Wasm Behavior (C#)`). ولربط النص بالمحتوى، يُضاف `CCKWasmProjectDescriptor` إلى جذر الأفاتار أو العنصر القابل للاستدعاء أو العالم، ثم يُضاف مكوّن التشغيل إلى أي كائن فرعي أو يُدرج النص البرمجي في قائمة `includedScripts` في المكوّن الواصف. ويتعرّف نظام البناء تلقائيًا على الدوال التي تطابق أسماؤها قيمة من أحد التعدادين `UnityEvents` أو `GameEvents`، فتُستدعى هذه الدوال في وقت التشغيل.

## المتطلّبات [#prerequisites]

يتطلّب المشروع إصدار Unity المتوافق مع CVR CCK، مع استيراد حزمة `CVR.CCK.Wasm` إليه. ويلزم اتصال بالإنترنت عند البناء لأول مرّة، إذ تنزّل عملية البناء النسخة التجريبية من .NET 10 SDK، وWASI SDK 25، ووحدة CCK WASM 0.0.86 إلى `ChilloutVR/CVRBuildTools/` داخل مجلد بيانات التطبيقات المحلي (`%LOCALAPPDATA%` في Windows).

## إنشاء مكوّن تشغيل [#create-a-behaviour]

يُنشأ الملف في Unity من قائمة Assets > Create > CVR Wasm Behavior (C#)، ويأتي بالقالب الآتي.

```csharp
using UnityEngine;
using WasmScripting;

public partial class NewWasmBehavior : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

يجب أن يرث الصنف `WasmBehaviour` مباشرةً أو عبر صنف آخر. ولإضافة مثيلات من الصنف إلى GameObject، يلزم أن يكون الصنف غير مجرّد، إذ يتجاوز `WasmBuildProcessor` الأنواع المجرّدة الواردة في قائمة المكوّن الواصف.

يلزم إبقاء الكلمة المفتاحية `partial` في تعريف كل صنف مشتق من `WasmBehaviour` وكل صنف مخصّص يحمل السمة `[WasmSerialized]`، لأن عملية البناء تولّد الجزء الآخر من تعريف الصنف كي تدمجه مع نظام التسلسل. وقد يمرّ حذفها من صنف `WasmBehaviour` دون ملاحظة، إذ ينجح تصريفه بلا `partial` مع أن تسلسله لا يعمل كما ينبغي.

يعمل تعريف نطاق الأسماء على مستوى الملف، وكذلك تعريف نوع واحد على المستوى الأعلى في كل ملف. وتقتصر عملية البناء في CCK على تصريف الملفات التي تجمع مساراتها، من دون تصريف كامل تجميعة Unity المعرّفة بملف `asmdef`.

## ربط الأحداث [#hook-events]

يتعرّف معالج البناء على معالجات الأحداث من أسماء الدوال، فتُستدعى الدالة تلقائيًا إذا طابق اسمها إحدى قيم أيٍّ من التعدادين، سواء كانت عامة أم خاصة.

### أحداث Unity الشائعة [#unity-events-subset]

ترد أدناه توقيعات أكثر الأحداث شيوعًا، وتضمّ صفحة [الأحداث](./events.md) القائمة كاملةً.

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

### أحداث اللعبة [#game-events]

```csharp
void OnPlayerJoined(Player p) { }
void OnPlayerLeft(Player p)   { }
void OnPropSpawned(Prop p)    { }
void OnInstanceOwnerChange(Player newOwner) { }
void OnWorldPermissionsChanged() { }
```

لا يُطلَق `OnInstanceOwnerChange` إلا عند تغيّر مالك الجلسة، ولا تُرجع `Networking.GetInstanceOwner()` لاعبًا فعليًا في نسخة اللعبة الحالية، ولذلك لا يمكن للنص البرمجي معرفة المالك بالاعتماد على أيٍّ منهما. ولإسناد سلطة التحكّم في الحالة المشتركة إلى لاعب واحد، يُختار اللاعب صاحب أدنى معرّف شبكة وفق النمط الموضّح في [الاتصال عبر الشبكة](networking.md#authority-patterns).

### أحداث Unity غير المسموح بها [#disallowed-unity-events]

يعرّف `WasmBehaviour` تنفيذات صورية للدوال `OnServerInitialized` و`OnConnectedToServer` و`OnGUI` و`OnApplicationQuit` و`OnApplicationFocus(bool)` و`OnApplicationPause(bool)`، فلا تُستدعى معالجات هذه الأحداث حتى لو عرّفها النص البرمجي. وترد التنفيذات الصورية في كتلة `#if !CVR_SCRIPTING_ENVIRONMENT` في `WasmScripting.WasmBehaviour`.

## تسلسل الحالة [#serialize-state]

تخضع الحقول العامة للتسلسل افتراضيًا، ويمكن تغيير هذا السلوك لكل حقل على حدة باستخدام السمات التي يوفّرها `WasmScripting`.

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

يشمل التسلسل الافتراضي، دون حاجة إلى سمة، أنواع C# الأولية (`int` و`bool` و`string` و`float` وغيرها)، ومراجع `UnityEngine.Object`، والمصفوفات، و`IList<T>`، و`IDictionary<K,V>` (المصدر `WasmScripting.allow`). وترد القواعد كاملةً في صفحة [التسلسل](serialization.md).

## ربط النص البرمجي بجذر المحتوى [#attach-to-a-content-root]

يجب أن يحمل GameObject الجذري للأفاتار أو العنصر القابل للاستدعاء أو العالم مكوّن `CCKWasmProjectDescriptor`، الذي يُضاف من لوحة Inspector عبر `Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor`. ويضمّ المكوّن (`WasmScripting.CCKWasmProjectDescriptor`) الحقول الآتية.

| الحقل | الغرض |
| --- | --- |
| `enableDebugging` | البناء بإعداد `Debug`، وهو أبطأ ويتضمّن رموز تنقيح الأخطاء. ويُبدَّل هذا الخيار تلقائيًا في Play Mode أيضًا. |
| `enableReflection` | حذف `<IlcDisableReflection>true</IlcDisableReflection>` من ملف csproj المولّد. يفعّل الاستبطان في وقت التشغيل، على حساب زيادة كبيرة في حجم ملف `.wasm`. |
| `includedScripts[]` | نصوص C# تُصرّف ضمن الوحدة حتى في غياب أي مكوّن يستخدمها في التسلسل الهرمي. كل إدخال يحوي `isActive` ومرجع `MonoScript`. |
| `projectDefines[]` | رموز مخصّصة للمعالج المسبق (`isActive` و`define`). تُعدّل الأسماء تلقائيًا لتصبح معرّفات صالحة. |
| `externalProjectPath` | مسار ملف `.csproj` الخاص بك. إذا ضبطته، تشغّل عملية البناء `dotnet publish` عليه مباشرةً، وتتخطّى توليد ملف csproj وتضمّن الناتج بصفته الوحدة. |

يُدرج معالج البناء النص البرمجي بإحدى طريقتين. ففي الحالة المعتادة، يُضاف الصنف المشتق من `WasmBehaviour` كمكوّن إلى أي GameObject ضمن جذر المحتوى، فيعثر عليه المعالج عند فحص التسلسل الهرمي. ويمكن أيضًا إضافة مرجع `MonoScript` إلى `includedScripts`، وهو ما يلائم الأنواع المساعدة أو الاستدعاءات الراجعة التي تُنفَّذ ديناميكيًا ولا تُضاف كمكوّنات.

## رموز التصريف [#compile-defines]

يعرّف ملف csproj المولّد دائمًا رمز سياق واحدًا بالضبط من بين `CVR_SCRIPTING_CONTEXT_AVATAR` و`CVR_SCRIPTING_CONTEXT_PROP` و`CVR_SCRIPTING_CONTEXT_WORLD` وفق نوع المحتوى الجاري بناؤه، ويضمّ أيضًا أي رموز مخصّصة من `projectDefines`.

ازدادت أهمية رمز السياق منذ CCK 4.0.2 Preview.3، إذ تُربط وحدة العالم بأداة ربط العوالم، فيما تُربط وحدات الأفاتارات والعناصر القابلة للاستدعاء بأداة ربط العناصر القابلة للاستدعاء. وتغيب عن هذه الأداة عمليات إنشاء الكائنات، وإعدادات التصيير والفيزياء العمومية، و`Input`، وعمليات الحوسبة، و`World` و`WorldSettings` و`WorldPermissions` و`FileStorage`. وينجح تصريف الاستدعاءات إلى هذه الواجهات من نص أفاتار أو عنصر قابل للاستدعاء، لكنها لا تُحدث أثرًا في وقت التشغيل، لذا تُوضع الشيفرة المخصّصة للعوالم داخل شرط `#if CVR_SCRIPTING_CONTEXT_WORLD`. ويشرح [قسم أداة الربط في صفحة الأذونات](permissions.md#layer-1-the-linker) كيفية توزيع الربط.

تعرّف بيئة النصوص البرمجية أيضًا الرمز `CVR_SCRIPTING_ENVIRONMENT` (ويستخدمه `WasmScripting.WasmBehaviour` في مطلع الملف). ويتيح هذا الرمز فصل أدوات محرّر Unity عن الشيفرة التي تُصرّف لـ WASM، مثل استبعاد الأنواع المخصّصة للمحرّر من التصريف بوضعها داخل شرط `#if !CVR_SCRIPTING_ENVIRONMENT`.

## استدعاء الدوال [#invoke-and-call]

تجري استدعاءات الدوال داخل النص البرمجي وفق آلية C# المعتادة، بينما يتولّى معالج البناء توجيه الاستدعاءات الواردة إلى مكوّن التشغيل من نظام `UnityEvent` في Unity (مثل `Button.onClick`). ولهذا يعيد المعالج كتابة الاستدعاءات الدائمة كي تمرّ عبر `TriggerScriptEvent(...)`، كما توضّح صفحة [إعادة توصيل أحداث Unity](unity-events-rewiring.md).

## القيود الحالية [#current-limitations]

يشترط مولّد شيفرة التسلسل أن يتضمّن تعريف كل صنف مشتق من `WasmBehaviour` وكل صنف مخصّص يحمل السمة `[WasmSerialized]` الكلمة المفتاحية `partial`.

من قيود CCK أن وحدة WASM المبنيّة لا تتضمّن النصوص البرمجية الموجودة على أصول من نوع Prefab خارج المشهد الرئيسي. لذا تُوضَع الكائنات المطلوبة في المشهد الرئيسي وتظلّ غير نشطة حتى يحين وقت إنشاء مثيلاتها منه. ويؤدّي تتبّع التسلسل الهرمي لأصول Prefab خارج المشهد إلى أخطاء في الأذونات أيضًا، لأن آلية تحديد النطاق تسند إلى محتوياتها `CVRScriptScopeContext.None`، وهو نطاق ترفضه جميع فحوص صلاحية الوصول.

لا تجتاز نصوص الأفاتارات فحوص صلاحية الوصول في نسخة العميل الحالية. فسياق المالك لجذر الأفاتار هو `None`، ولذلك تطرح أي دالة ربط تستدعي `CheckAccess` استثناءً إذا استُدعيت من نص أفاتار. وترد التفاصيل في [قسم سياق النص البرمجي في صفحة الأذونات](permissions.md#layer-2-the-script-context).

لا يدعم النظام حقول `ScriptableObject`، لذا تُوضع البيانات المشتركة في حقول تخضع للتسلسل على مكوّن `WasmBehaviour`.

لا تغيّر السمة `[DefaultExecutionOrder]` ترتيب تشغيل النصوص البرمجية بالنسبة إلى الأنظمة المدمجة في Unity أو CVR، ولا ينبغي الاعتماد على ترتيب مكوّنات التشغيل داخل الآلة الافتراضية نفسها. ولتنفيذ عملية بعد سائر العمليات، تُستخدم `PostUpdate` أو `PostLateUpdate` أو `PostFixedUpdate`، وفق ما يوضّحه [قسم ترتيب التنفيذ في صفحة الأحداث](events.md#execution-order).

لا يستطيع مكوّن `Animator` تغيير قيم حقول `WasmBehaviour` عن طريق الحركة، لذا يتولّى النص البرمجي تغيير هذه القيم باستدعاء الدوال.

تعمل `StartCoroutine` وأنماط البرمجة غير المتزامنة على خيط التنفيذ الوحيد في WASM، من دون إعادة التحكّم إلى Unity بين عمليات الانتظار. لذا يُنفَّذ العمل الدوري في `Update` أو `FixedUpdate`.

## التحقّق قبل البناء [#before-you-build]

قبل البناء، يلزم التحقّق من وجود `CCKWasmProjectDescriptor` على جذر المحتوى، ومن أن كل نوع يشير إليه مرجع `MonoScript` يرث `WasmBehaviour` ويُعرّف باستخدام `partial`. وينبغي أن يخلو النص البرمجي من استدعاءات الواجهات غير المتاحة مثل `Application` و`System.IO` و`System.Net`، وأن تقتصر استدعاءات الواجهات المخصّصة للعوالم على نصوص العوالم دون نصوص الأفاتارات والعناصر القابلة للاستدعاء، وفق قائمة [الواجهات غير المتاحة](api/not-exposed.md). كذلك ينبغي ألّا يعتمد النص البرمجي على أيٍّ من أحداث Unity غير المسموح بها المذكورة أعلاه.

تُخزّن الحالة المطلوب نقلها إلى وضع التشغيل في حقول تخضع لقواعد التسلسل الافتراضية أو تحمل السمة `[WasmSerialized]`. ويلزم أن يكون أي GameObject يُنشأ منه مثيل في وقت التشغيل موجودًا مسبقًا في المشهد الرئيسي، ويجوز أن يكون غير نشط. كما يجب أن يخلو `WasmBehaviour` من حقول `ScriptableObject`.

## المصدر [#source]

| المصدر | المحتويات |
| --- | --- |
| `WasmScripting.WasmBehaviour` | الصنف الأساسي من نوع `MonoBehaviour` الذي ترثه نصوص WASM. ويتضمّن أيضًا التنفيذات الصورية الفارغة لـ `OnGUI` و`OnApplicationQuit` و`OnApplicationFocus` و`OnApplicationPause` و`OnServerInitialized` و`OnConnectedToServer`. |
| نطاق الأسماء `WasmScripting` (Assembly-CSharp.dll) | `ExternallyVisibleAttribute` و`SerializationAttributes` (`WasmSerialized` و`NonWasmSerialized`) و`WasmRuntimeInitializeOnLoadMethod`. |
| `WasmScripting.CCKWasmProjectDescriptor` | حقول المكوّن الواصف (`enableDebugging` و`enableReflection` و`includedScripts` و`projectDefines` و`externalProjectPath`). |
| `Assets/CVR.CCK.Wasm/CCK/Editor/Templates/WasmBehaviorTemplate.cs.template` | القالب الذي يستخدمه `Assets > Create > CVR Wasm Behavior (C#)`. |

## صفحات ذات صلة [#related]

تضمّ صفحة [الأحداث](events.md) القائمة الكاملة للأحداث وتوقيعاتها، وتوضّح صفحة [الأذونات](permissions.md) الحالات التي قد يطرح فيها الاستدعاء الاستثناء `WasmAccessDeniedException`. وتعرض صفحة [عملية البناء](build-pipeline.md) ما يجري عند الضغط على زر البناء في CCK.
