---
title: بنية WASM
description: كيف يضمّن CVR بيئة Wasmtime، ويوزّع الربط بالمضيف بين رابط العوالم ورابط العناصر القابلة للاستدعاء، ويشغّل Store لكل كائن جذري للمحتوى.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "98627a8e8659"
---

في كل جلسة، ينشئ CVR كائن `Engine` مشتركًا من Wasmtime وكائنَي `Linker`، أحدهما للعوالم والآخر للعناصر القابلة للاستدعاء. تُنشأ مثيلات العوالم باستخدام رابط العوالم. وتُنشأ مثيلات العناصر القابلة للاستدعاء والشخصيات الافتراضية باستخدام رابط العناصر القابلة للاستدعاء، الذي يتضمّن الربط نفسه باستثناء الاستيرادات المخصّصة للعوالم. لكل كائن جذري للمحتوى يحمل وحدة مصرّفة كائنان خاصان به، هما `Store` و`Instance`. وإذا تجاوز الاستدعاء ميزانية الحوسبة المحدّدة له بالملّي ثانية، توقفه Wasmtime باستخدام عدّاد الحِقب. راجع هذه الصفحة إذا أردت أن تعرف لماذا يختلف سلوك استدعاء بين عنصر قابل للاستدعاء وعالم، أو كيف يمثّل المرجع كائنًا.

## الطبقات

```mermaid
flowchart LR
  guest["Your WASM module"] <-->|Wasmtime ABI| vm["WasmVM<br/>one per content root"]
  world["World linker"] --> vm
  prop["Prop linker"] --> vm
  engine["WasmManager<br/>shared Engine"] --> world
  engine --> prop
```

| الطبقة | ما تحتويه |
| --- | --- |
| وحدة WASM الخاصة بك (الضيف) | استيرادات من `CVR` و`UnityEngine` و`UnityEngine.UI` و`TMPro` و`env` و`wasi_snapshot_preview1`. وتصدّر `_initialize` و`scripting_initialize` و`scripting_create_instance` و`scripting_alloc` و`scripting_raise_exception` ونقاط الدخول `scripting_call_*`. |
| الواجهة الثنائية للتطبيقات في Wasmtime | القيم `i32` و`i64` و`f32` و`f64`، إلى جانب الذاكرة الخطية للوحدة. |
| `WasmVM` (المضيف، واحد لكل كائن جذري للمحتوى) | `Store` و`Module` و`Instance` و`VMData` لعالم واحد أو عنصر واحد قابل للاستدعاء أو شخصية افتراضية واحدة. |
| رابط العوالم ورابط العناصر القابلة للاستدعاء | يملؤهما `BindingManager.BindWorld` و`BindingManager.BindProp`. تستخدم العوالم الأول، وتستخدم العناصر القابلة للاستدعاء والشخصيات الافتراضية الثاني. |
| `WasmManager` | الكائنان المشتركان `Config` و`Engine`، عبر الغلاف `CVR.Wasmtime`. |

## الكائنات المشتركة في WasmManager

يملك `WasmManager` كائنات Wasmtime التي تتشاركها العملية بأكملها.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

ينشئ `Awake()` الكائن `Config` ويفعّل المقاطعة بعدّاد الحِقب وأنواع المراجع وإرجاع قيم متعدّدة وعمليات الذاكرة الكتلية ومعلومات تنقيح الأخطاء وSIMD واستثناءات WASM. وتظلّ خيوط تنفيذ WASM معطّلة دائمًا. ثم ينشئ `Engine` والرابطين، ويسجّل جدول الاستثناءات (`BindingManager.Initialize`)، ويملأ كل رابط بعمليات الربط، ويشغّل `WasmEpochTimer` في خيط تنفيذ يعمل في الخلفية. وفي Windows يرفع أيضًا دقّة مؤقّت النظام إلى 1 ملّي ثانية ليحسب المؤقّت ميزانية الحوسبة بدقّة.

غلاف Wasmtime هو التجميعة `CVR.Wasmtime` الخاصة بـ CVR (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`)، مع بيئتي تشغيل أصليتين للمنصتين `win-x64` و`android-aarch64` في `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. وكانت إصدارات CCK الأقدم تأتي بحزمة `Wasmtime.Dotnet` 34.0.2 بدلًا منها.

## رابط للعوالم ورابط للعناصر القابلة للاستدعاء

يملأ `WasmScripting.BindingManager` الرابطين، ويتضمّن CCK الصنف نفسه.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    WorldBindings.BindMethods(linker);
    WorldSettingsBindings.BindMethods(linker);
    WorldPermissionsBindings.BindMethods(linker);
    FileStorageBindings.BindMethods(linker);
}
```

لا يشغّل `BindProp` سوى التنفيذات الصورية نفسها و`RegisterBindings.RegisterProp` و`BindManualShared`. يتولّى `BindManualShared` ربط `Debug.Log*` و`Object.Destroy*` و`GameObject.GetComponent*` وواجهات CVR المشتركة بين الرابطين. وواجهات CVR المشتركة هي Player وAvatar وAvatarPoint وLocalPlayer وLocalPlayer.CharacterController وNetworking وPortal وProp والدوال المساعدة في WasmUtils.

يحدّد `WasmScriptingBridge` الرابط الذي تستخدمه الآلة الافتراضية.

| المحتوى | آلية التحميل | الرابط |
| --- | --- | --- |
| عالم | `SetupWasmInScene` بعد تحميل مشهد العالم | `WasmManager.WorldLinker` |
| عنصر قابل للاستدعاء | `SetupWasmOnGameObject` (مهمّة تحميل المحتوى) | `WasmManager.PropLinker` |
| شخصية افتراضية | `SetupWasmOnGameObject` (مهمّة تحميل المحتوى) | `WasmManager.PropLinker` |

يعتمد وضع الاختبار في محرّر CCK على `CVRAssetInfo.type` لاختيار الرابط بالطريقة نفسها (`WasmScripting.WasmVM`).

### ما يقتصر على رابط العوالم

| الفئة | الأعضاء |
| --- | --- |
| أصناف ربط بكاملها | `Input` و`Graphics` و`GraphicsBuffer` و`ComputeBuffer` و`ComputeShader` و`RenderParams` و`AvatarBuilder`. |
| إنشاء الكائنات | `Object.Instantiate*` و`GameObject.AddComponent`، وعمليات إنشاء مثل `new GameObject` و`new Material` و`new Mesh` و`new Texture2D` و`new RenderTexture` و`RenderTexture.GetTemporary` و`Sprite.Create` و`AudioClip.Create`. |
| دوال ضبط الحالة العمومية | دوال ضبط `RenderSettings.*` و`Shader.SetGlobal*` و`Physics.gravity` و`Physics2D.gravity` و`Time.timeScale`، وإعدادات الظلال في `QualitySettings`، و`Random.InitState`، وتسجيل بيانات `NavMesh` وروابطها، و`NavMeshSurface.BuildNavMesh`. |
| التصيير المباشر | `Camera.Render*` ومخازن أوامر الكاميرا و`ReflectionProbe.RenderProbe` و`Texture2D.ReadPixels` و`GraphicsBuffer.SetData` و`GetData`. |
| واجهات CVR البرمجية | `World` و`WorldSettings` و`WorldPermissions` و`FileStorage`. |

تجد قوائم الأعضاء لكل نوع في [الأنواع والأعضاء المربوطة](api/bindings-surface.mdx) و[الواجهات المربوطة من UnityEngine](api/unity-surface.md).

تُربط وحدة العنصر القابل للاستدعاء أو الشخصية الافتراضية حتى إن استوردت دالة مخصّصة للعوالم. يعرّف `WasmVM.FillNonLinkedWithEmptyStubs` كل استيراد لدالة لم يجد له الرابط تعريفًا على أنه تنفيذ صوري يصفّر النتائج. لا يُحدث الاستدعاء أي أثر ويعيد `0` أو `false` أو `default`. وإذا كان يُرجع كائنًا، فالنتيجة هي المرجع `0`. وبما أن `-1` وحده يدلّ على المرجع الفارغ، تغلّف الوحدة المرجع على أنه كائن غير فارغ. لذلك قد يعيد استدعاء مخصّص للعوالم من عنصر قابل للاستدعاء كائنًا لا يتّضح خلله إلا عند استخدامه لاحقًا.

## الربط المولّد والمكتوب يدويًا

يُولَّد ربط Unity في صنف واحد لكل نوع في نطاق الأسماء `WasmScripting.Bindings.<Namespace>` ضمن `Assembly-CSharp.dll` في اللعبة وCCK. من أمثلتها `WasmScripting.Bindings.UnityEngine.TransformLinks` و`WasmScripting.Bindings.UnityEngine.UI.ImageLinks` و`WasmScripting.Bindings.TMPro.TMP_TextLinks` و`WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. لكل صنف دالتان هما `BindWorld` و`BindProp`، ويستدعي `WasmScripting.Bindings.RegisterBindings` إحداهما لكل نوع.

الاستدعاءات التي تتطلّب تهيئة خاصة للبيانات عند نقلها أو شروطًا إضافية للسماح بها لها ربط يدوي في أصناف `WasmScripting.Bindings.Manual` (`DebugLinks` و`ObjectLinks` و`GameObjectLinks` و`GraphicsBufferLinks`). وكل ربط CVR مكتوب يدويًا (`WasmScripting.PlayerBindings` و`PropBindings` و`WorldBindings` وغيرها)، وله نسخ مطابقة في CCK.

تمرّ استدعاءات Unity التي تتطلّب احتياطًا إضافيًا عبر أصناف تضبط الوسائط (`WasmEngineGuards` و`WasmGlobalStateGuards` و`WasmShaderGuards` و`WasmTextureGuards` و`WasmInputGate`). تتحقّق هذه الأصناف من صلاحية الوسائط وتحصر قيمها ضمن نطاقات محدّدة. تجدها في [قسم ضوابط الوسائط في صفحة الحدود](limits.md#guards).

كانت البنى السابقة تسجّل أيضًا صنف الربط `Legacy2022Links` للتوافق مع Unity 2022 في كلا الرابطين. أوقفت بنية اللعبة الحالية تسجيله، فأصبحت أسماء الاستيراد القديمة هذه تشير إلى تنفيذات صورية فارغة. تسردها صفحة [الواجهات غير المتاحة](api/not-exposed.md#unity-2022-names-the-game-no-longer-binds).

تتبع أسماء الاستيراد النمط `<Type>_<kind>_<Member>_<overload>`، مثل `Transform_get_position_1` و`Transform_set_position_1` و`Transform_fn_Find_1` و`GameObject_ctor_2`. تستخدم واجهات CVR وحدة الاستيراد `CVR` (`Player_fn_GetUserId_1`)، وتستخدم واجهات Unity وحدة تحمل اسم نطاق أسمائها (`UnityEngine` و`TMPro` وغيرهما).

## بيئة التشغيل لكل كائن جذري في WasmVM

يحصل كل كائن جذري يحمل `WasmVMAnchor` على مكوّن `WasmVM` واحد (`WasmVM`). تملك الآلة الافتراضية كائن `Module`، وتحمّله من ذاكرة التخزين المؤقّت على القرص إذا تطابقت قيمة تجزئة بايتات الوحدة. وتملك أيضًا كائن `Store` يُنشأ على `Engine` المشترك، وكائن `Instance` الناتج عن `linker.Instantiate(store, module)`، وكائن `VMData` الذي يحتفظ بـ `WasmAccessManager` وذاكرة الضيف `memory` وتصديرَي الضيف `scripting_alloc` و`scripting_raise_exception` ومرجع يعود إلى الآلة الافتراضية.

`VMData.Current` حقل على مستوى النوع له قيمة مستقلّة لكل خيط تنفيذ. تقرأه كل دالة ربط، وتضبطه الآلة الافتراضية قبل كل استدعاء للضيف. يطرح الربط `InvalidOperationException` إذا شُغّل خارج خيط التنفيذ الرئيسي (`WasmBindingUtils.ThrowIfNotMainThread`).

## إيقاف التنفيذ عند نفاد الميزانية

يحسب `WasmVM.StartEpochTimer` ميزانية بالملّي ثانية من رصيد الحوسبة المخصّص للآلة الافتراضية، ثم يستدعي `WasmManager.StartEpochTimer(store, budgetMs)`، فيضبط حدّ الحِقبة للمخزن على 1 ويوقظ خيط المؤقّت. إذا ظلّ استدعاء الضيف جاريًا عند نفاد الميزانية، يستدعي الخيط `Engine.IncrementEpoch()` فيتوقّف تنفيذ الضيف بخطأ WASM. تحصل العوالم على رصيد أكبر من العناصر القابلة للاستدعاء والشخصيات الافتراضية. تجد الأرقام في [قسم ميزانية الحوسبة في صفحة الحدود](limits.md#compute-budget).

## مراجع الكائنات

تعبر كائنات المضيف الواجهة الثنائية للتطبيقات على هيئة مراجع من 64 بت ينشئها `WasmAccessManager`. تمثّل البتات الـ32 الدنيا فهرس الخانة، وتمثّل البتات الـ32 العليا رقم الإصدار، ويشير `-1` إلى المرجع الفارغ. وتسجّل كل خانة أيضًا نطاق الكائن (`Self` أو `ExternalContent` أو غيرهما) كما كان حين غُلّف الكائن. إذا استخدمت مرجعًا لكائن أُتلف أو استُبدل، يفشل الاستدعاء بالاستثناء `WasmInvalidHandleException` ("Handle ... is stale").

## ما يجري عند البناء

عند البناء باستخدام CCK، يجمع `WasmBuildProcessor` كل مكوّنات `WasmBehaviour` والنصوص المدرجة في `CCKWasmProjectDescriptor`، ويولّد `WasmModule.csproj`، ويشغّل `dotnet publish`، ثم يخزّن `Assets/WasmModule.wasm` في `WasmVMAnchor` على الكائن الجذري. تشرح صفحة [عملية البناء](build-pipeline.md) كل خطوة.

## المصدر

| النوع | دوره |
| --- | --- |
| `WasmManager` | `Config` و`Engine` والرابطان وخيط مؤقّت الحِقب. |
| `BindingManager` | `BindWorld` و`BindProp` و`BindManualShared`. |
| `RegisterBindings` | التسجيل عبر `BindWorld` و`BindProp` لكل نوع. |
| `WasmVM` | Store وذاكرة التخزين المؤقّت للوحدات ورصيد الحوسبة وإضافة التنفيذات الصورية. |
| `WasmAccessManager` | جدول المراجع وتحديد النطاق. |
| `WasmScriptingBridge` | اختيار الرابط حسب نوع المحتوى. |

## صفحات ذات صلة

تتتبّع صفحة [دورة حياة الوحدة في وقت التشغيل](runtime-lifecycle.md) الوحدة من تحميلها إلى إنهائها. وتشرح صفحة [الأذونات](permissions.md) فحص المالك والنطاق داخل كل ربط. وتتناول صفحة [الحدود](limits.md) ميزانية الحوسبة وضوابط الوسائط والحصص.
