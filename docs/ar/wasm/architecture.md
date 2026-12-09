---
title: بنية WASM
description: دمج Wasmtime في ChilloutVR، وتوزيع الربط بالمضيف بين أداة ربط العوالم وأداة ربط العناصر القابلة للاستدعاء، وتخصيص Store مستقل لكل جذر محتوى.
tags: [wasm, architecture]
source: "WasmScripting.WasmManager (Assembly-CSharp.dll)"
sourceHash: "00438b7d8e22"
---

تنشئ ChilloutVR في كل جلسة كائن `Engine` واحدًا مشتركًا من Wasmtime وكائنَي `Linker`. تستخدم اللعبة أداة ربط العوالم لإنشاء مثيلات وحدات العوالم، وأداة ربط العناصر القابلة للاستدعاء لإنشاء مثيلات وحدات الأفاتارات والعناصر القابلة للاستدعاء. وتوفّر الأداة الثانية الربط نفسه باستثناء الاستيرادات المخصّصة للعوالم.

تخصّص اللعبة كائنَي `Store` و`Instance` لكل جذر محتوى يحمل وحدة مصرّفة، ويوقف Wasmtime الاستدعاء بعدّاد الحِقب إذا تجاوز ميزانية الحوسبة المحدّدة له بالملّي ثانية. وتوضّح هذه الصفحة كيف يؤثّر اختيار أداة الربط في سلوك الاستدعاءات في العوالم والعناصر القابلة للاستدعاء، وكيف يمثّل المرجع كائنًا في هذه البنية.

## طبقات البنية [#layers]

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

## كائنات WasmManager المشتركة [#shared-objects-wasmmanager]

يدير `WasmManager` كائنات Wasmtime المشتركة على مستوى عملية اللعبة.

```csharp
public static Config Config { get; private set; }
public static Engine Engine { get; private set; }
public static Linker WorldLinker { get; private set; }
public static Linker PropLinker { get; private set; }
```

يُعِدّ `Awake()` الكائن `Config` بحيث يفعّل المقاطعة بعدّاد الحِقب، وأنواع المراجع، وإرجاع قيم متعدّدة، وعمليات الذاكرة الكتلية، ومعلومات تنقيح الأخطاء، وSIMD، واستثناءات WASM، فيما تظلّ ميزة خيوط تنفيذ WASM معطّلة دائمًا. ثم ينشئ `Engine` وأداتَي الربط، ويسجّل جدول الاستثناءات (`BindingManager.Initialize`)، ويجهّز الأداتين بالربط اللازم، ويشغّل `WasmEpochTimer` في خيط تنفيذ في الخلفية. وعلى Windows، يضبط دقّة مؤقّت النظام على 1 ملّي ثانية كي يتمكّن المؤقّت من قياس الوقت المتاح بدقّة.

تغلّف ChilloutVR مكتبة Wasmtime في تجميعتها `CVR.Wasmtime` (`Assets/CVR.CCK.Wasm/Wasmtime/CVR.Wasmtime.dll`)، وتوفّر بيئتَي تشغيل أصليتين للمنصّتَين `win-x64` و`android-aarch64` في `Assets/CVR.CCK.Wasm/Wasmtime/runtimes/`. وكانت إصدارات CCK الأقدم تتضمّن حزمة `Wasmtime.Dotnet` بالإصدار 34.0.2 بدلًا من هذه التجميعة.

## أداتا ربط العوالم والعناصر القابلة للاستدعاء [#two-linkers-world-and-prop]

يتولّى `WasmScripting.BindingManager` تسجيل الربط في الأداتين، ويأتي الصنف نفسه ضمن CCK.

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

يقتصر عمل `BindProp` على تسجيل التنفيذات الصورية نفسها واستدعاء `RegisterBindings.RegisterProp` و`BindManualShared`. ويسجّل `BindManualShared` في كلتا الأداتين ربط `Debug.Log*` و`Object.Destroy*` و`GameObject.GetComponent*`، إلى جانب واجهات CVR المشتركة، وهي Player وAvatar وAvatarPoint وLocalPlayer وLocalPlayer.CharacterController وNetworking وPortal وProp والدوال المساعدة في WasmUtils.

يختار `WasmScriptingBridge` أداة الربط التي تستخدمها الآلة الافتراضية بحسب نوع المحتوى.

| المحتوى | آلية التحميل | الرابط |
| --- | --- | --- |
| عالم | `SetupWasmInScene` بعد تحميل مشهد العالم | `WasmManager.WorldLinker` |
| عنصر قابل للاستدعاء | `SetupWasmOnGameObject` (مهمّة تحميل المحتوى) | `WasmManager.PropLinker` |
| شخصية افتراضية | `SetupWasmOnGameObject` (مهمّة تحميل المحتوى) | `WasmManager.PropLinker` |

يمرّر الجسر أداة الربط المختارة إلى `WasmVM.Setup`، ويختار وضع الاختبار داخل محرّر CCK أداة الربط بالطريقة نفسها استنادًا إلى `CVRAssetInfo.type` (`WasmScripting.WasmVM`).

### الواجهات المخصّصة لأداة ربط العوالم [#what-only-the-world-linker-has]

| الفئة | الأعضاء |
| --- | --- |
| أصناف ربط بكاملها | `Input` و`Graphics` و`GraphicsBuffer` و`ComputeBuffer` و`ComputeShader` و`RenderParams` و`AvatarBuilder`. وتعيد استيرادات التوافق إلى أداة ربط العناصر القابلة للاستدعاء صيغة تحميل زائد واحدة من `Graphics.DrawMeshInstanced` والخاصية `RenderParams.lightProbeProxyVolume`. |
| إنشاء الكائنات | `Object.Instantiate*` و`GameObject.AddComponent`، وعمليات إنشاء مثل `new GameObject` و`new Material` و`new Mesh` و`new Texture2D` (جميع صيغ التحميل الزائد عدا واحدة) و`new RenderTexture` و`RenderTexture.GetTemporary` و`Sprite.Create` و`AudioClip.Create`. |
| دوال ضبط الحالة العمومية | دوال ضبط `RenderSettings.*` و`Shader.SetGlobal*` و`Physics.gravity` و`Physics2D.gravity` و`Time.timeScale`، وإعدادات الظلال في `QualitySettings`، و`Random.InitState`، وتسجيل بيانات `NavMesh` وروابطها، و`NavMeshSurface.BuildNavMesh`. |
| التصيير المباشر | `Camera.Render*` ومخازن أوامر الكاميرا و`ReflectionProbe.RenderProbe` و`Texture2D.ReadPixels` و`GraphicsBuffer.SetData` و`GetData`. |
| واجهات CVR البرمجية | `World` و`WorldSettings` و`WorldPermissions` و`FileStorage`. |

ترد قوائم الأعضاء بحسب النوع في صفحتَي [الأنواع والأعضاء المربوطة](api/bindings-surface.mdx) و[الواجهات المربوطة من UnityEngine](api/unity-surface.md).

ينجح ربط وحدة الأفاتار أو العنصر القابل للاستدعاء حتى إذا استوردت دالة مخصّصة للعوالم، لأن `WasmVM.FillNonLinkedWithEmptyStubs` يوفّر لكل استيراد دالة تعذّر ربطه تنفيذًا صوريًا يصفّر النتائج. ويُعاد عند استدعاء هذا التنفيذ `0` أو `false` أو `default` من دون أن يحدث أي أثر. وإذا كانت الدالة تُرجع كائنًا، تتلقّى الوحدة المرجع `0` وتغلّفه على أنه كائن غير فارغ، لأن `-1` وحده يدلّ على المرجع الفارغ. وهكذا قد يبدو أن استدعاء دالة مخصّصة للعوالم من عنصر قابل للاستدعاء أعاد كائنًا صالحًا، ثم يفشل استخدامه لاحقًا.

## الربط المولّد والمكتوب يدويًا [#generated-and-hand-written-bindings]

لكل نوع مربوط من Unity صنف ربط مولّد في نطاق الأسماء `WasmScripting.Bindings.<Namespace>` ضمن `Assembly-CSharp.dll` في كلٍّ من اللعبة وCCK. ومن هذه الأصناف `WasmScripting.Bindings.UnityEngine.TransformLinks` و`WasmScripting.Bindings.UnityEngine.UI.ImageLinks` و`WasmScripting.Bindings.TMPro.TMP_TextLinks` و`WasmScripting.Bindings.Unity.AI.Navigation.NavMeshSurfaceLinks`. ويعرّف كل صنف الدالتين `BindWorld` و`BindProp`، فيستدعي `WasmScripting.Bindings.RegisterBindings` الدالة المناسبة لكل نوع.

عندما يتطلّب الاستدعاء تهيئة البيانات للنقل بطريقة خاصة أو يخضع لشروط إضافية، يتولّى ربطه أحد الأصناف المكتوبة يدويًا في `WasmScripting.Bindings.Manual` (`DebugLinks` و`ObjectLinks` و`GameObjectLinks` و`GraphicsBufferLinks`). وكذلك تُكتب أصناف ربط CVR كلّها يدويًا (`WasmScripting.PlayerBindings` و`PropBindings` و`WorldBindings` وغيرها)، ويضمّ CCK نسخًا مطابقة منها.

تمرّ استدعاءات Unity التي تتطلّب قيودًا إضافية عبر أصناف ضوابط الوسائط (`WasmEngineGuards` و`WasmGlobalStateGuards` و`WasmShaderGuards` و`WasmTextureGuards` و`WasmInputGate`)، فتتحقّق هذه الأصناف من صلاحية الوسائط وتحصر قيمها ضمن الحدود المقرّرة. وترد قائمتها في [قسم ضوابط الوسائط في صفحة الحدود](limits.md#guards).

تتضمّن اللعبة أيضًا صنف الربط `WasmScripting.Bindings.Legacy2022.Legacy2022Links` للتوافق مع Unity 2022. ويستدعيه كلٌّ من `RegisterWorld` و`RegisterProp` في نهايته، مع السماح بإعادة تعريف أسماء سبق تسجيلها في أداة الربط. ويتولّى الصنف في الأداتين معالجة أسماء الاستيراد القديمة التي لا تزال وحدة CCK تستخدمها، ومنها `Rigidbody_get_velocity_1` و`PhysicMaterial_*` و`Object_fn_GetInstanceID_1` ونحو 130 اسمًا آخر، وذلك باستدعاء أعضاء Unity 6 المقابلة. وترد القائمة في قسم [استيرادات التوافق](api/unity-surface.md#compatibility-imports).

تأتي أسماء الاستيراد على صيغة `<Type>_<kind>_<Member>_<overload>`، كما في `Transform_get_position_1` و`Transform_set_position_1` و`Transform_fn_Find_1` و`GameObject_ctor_2`. وتندرج استيرادات واجهات CVR ضمن الوحدة `CVR` (`Player_fn_GetUserId_1`)، أما استيرادات واجهات Unity فتندرج ضمن وحدات تحمل أسماء نطاقاتها (`UnityEngine` و`TMPro` وغيرهما).

## بيئة تشغيل WasmVM لكل جذر محتوى [#per-root-runtime-wasmvm]

يُضاف إلى كل جذر محتوى يحمل `WasmVMAnchor` مكوّن `WasmVM` واحد (من النوع `WasmVM`). وتملك الآلة الافتراضية كائن `Module`، الذي تحمّله من المخزن المؤقّت على القرص عند تطابق قيمة تجزئة بايتات الوحدة، وكائن `Store` ينشأ على `Engine` المشترك، وكائن `Instance` ينشئه `linker.Instantiate(store, module)`. وتملك أيضًا كائن `VMData` الذي يحتفظ بـ `WasmAccessManager`، وذاكرة الوحدة الضيفة `memory`، وتصديرَيها `scripting_alloc` و`scripting_raise_exception`، ومرجع إلى الآلة الافتراضية نفسها.

تضبط الآلة الافتراضية `VMData.Current` قبل كل استدعاء للوحدة الضيفة. وهو حقل على مستوى النوع له قيمة مستقلّة لكل خيط تنفيذ، وتقرأه كل دالة ربط. وإذا جرى استدعاء دالة ربط خارج خيط التنفيذ الرئيسي، فإنها تطرح `InvalidOperationException` (`WasmBindingUtils.ThrowIfNotMainThread`).

## إيقاف التنفيذ عند نفاد الميزانية [#preemption]

يحسب `WasmVM.StartEpochTimer` الميزانية بالملّي ثانية استنادًا إلى رصيد الحوسبة الخاص بالآلة الافتراضية، ثم يستدعي `WasmManager.StartEpochTimer(store, budgetMs)` لضبط حدّ الحِقبة في المخزن على 1 وإيقاظ خيط المؤقّت. وإذا كان استدعاء الوحدة الضيفة لا يزال جاريًا عند نفاد الميزانية، يستدعي الخيط `Engine.IncrementEpoch()`، فيتوقّف تنفيذ WASM قسرًا. وتُخصّص للعوالم أرصدة أكبر من أرصدة الأفاتارات والعناصر القابلة للاستدعاء، كما تبيّن القيم الواردة في [قسم ميزانية الحوسبة في صفحة الحدود](limits.md#compute-budget).

## مراجع الكائنات [#object-handles]

تُمثَّل كائنات المضيف عبر الواجهة الثنائية للتطبيقات بمراجع من 64 بت ينشئها `WasmAccessManager`. ويُرمَّز فهرس الخانة في البتات الـ32 الدنيا، ورقم الإصدار في البتات الـ32 العليا، في حين تدلّ القيمة `-1` على المرجع الفارغ. وتحتفظ كل خانة أيضًا بنطاق الكائن (`Self` أو `ExternalContent` أو غيرهما) عند تغليفه. فإذا أُتلف الكائن أو استُبدل، يفشل أي استدعاء يستخدم مرجعه ويطرح الاستثناء `WasmInvalidHandleException` ("Handle ... is stale").

## مراحل البناء [#build-time-summary]

أثناء البناء باستخدام CCK، يجمع `WasmBuildProcessor` جميع مكوّنات `WasmBehaviour` والنصوص البرمجية المدرجة في `CCKWasmProjectDescriptor`، ثم يولّد `WasmModule.csproj` ويشغّل `dotnet publish` ويضع الناتج `Assets/WasmModule.wasm` في `WasmVMAnchor` على جذر المحتوى. وتفصّل صفحة [عملية البناء](build-pipeline.md) هذه الخطوات.

## المصدر [#source]

| النوع | دوره |
| --- | --- |
| `WasmManager` | `Config` و`Engine` والرابطان وخيط مؤقّت الحِقب. |
| `BindingManager` | `BindWorld` و`BindProp` و`BindManualShared`. |
| `RegisterBindings` | التسجيل عبر `BindWorld` و`BindProp` لكل نوع. |
| `WasmVM` | Store وذاكرة التخزين المؤقّت للوحدات ورصيد الحوسبة وإضافة التنفيذات الصورية. |
| `WasmAccessManager` | جدول المراجع وتحديد النطاق. |
| `WasmScriptingBridge` | اختيار الرابط حسب نوع المحتوى. |

## صفحات ذات صلة [#related]

تعرض صفحة [دورة حياة الوحدة في وقت التشغيل](runtime-lifecycle.md) مراحل عمل الوحدة من التحميل حتى إنهاء التشغيل، وتوضّح صفحة [الأذونات](permissions.md) كيف يتحقّق الربط من المالك والنطاق. وترد ميزانية الحوسبة وضوابط الوسائط والحصص في صفحة [الحدود](limits.md).
