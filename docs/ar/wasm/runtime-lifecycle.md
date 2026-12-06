---
title: دورة حياة النص البرمجي
description: مراحل تشغيل نص WASM في ChilloutVR، من تحميل الوحدة المرتبطة بمكوّن WasmVMAnchor وتمرير أحداث المضيف إليها إلى إنهاء التشغيل.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

تبدأ دورة حياة النص البرمجي عند مكوّن `WasmVMAnchor` على جذر المحتوى، حيث يوجد أصل الوحدة المصرّفة `WasmModuleAsset`. وعند تحميل المحتوى، تضيف لعبة ChilloutVR مكوّن `WasmVM`، وتحمّل الوحدة أو تصرّفها، ثم تنشئ مثيلًا منها باستخدام أداة ربط العوالم أو أداة ربط العناصر القابلة للاستدعاء. وبعد أن تستدعي اللعبة `scripting_create_instance` و`scripting_deserialize_instance` لكل مكوّن تشغيل، يتولّى المضيف تمرير أحداث Unity والفيزياء واللعبة إلى النص البرمجي باستدعاء الدوال المصدّرة `scripting_call_*`.

## مراحل دورة الحياة [#stages]

1. تُصرَّف شيفرة C# خلال [عملية البناء](build-pipeline.md) لإنتاج `Assets/WasmModule.wasm`، ويُزال كل مكوّن `WasmBehaviour` ليحلّ محلّه مكوّن `WasmRuntimeBehaviour`، وتُملأ حقول `WasmVMAnchor` (`behaviourInfos` و`moduleAsset` و`definedGameEvents` و`bindingVersion`).
2. يربط `WasmScriptingBridge` تهيئة WASM بمسارين لتحميل المحتوى. فالعناصر القابلة للاستدعاء والأفاتارات تمرّ بمهمّة تحميل المحتوى (`SetupWasmOnGameObject`) التي تستدعي `WasmVM.Setup` باستخدام أداة الربط `WasmManager.PropLinker`. أمّا في العوالم، فتعمل `SetupWasmInScene` بعد حدث تحميل المشهد، وتستخدم أداة الربط `WasmManager.WorldLinker` لإعداد مكوّنات `WasmRuntimeBehaviour` التي جُمعت أثناء تصفية العالم.
3. يبدأ إعداد الآلة الافتراضية بتحميل الوحدة وإنشاء كائن Store ومثيل من الوحدة، ثم تُستدعى دوال التهيئة المصدّرة، ويُنشأ كل مكوّن تشغيل وتُستعاد بياناته المتسلسلة.
4. تنتقل الأحداث إلى البيئة الضيفة باستدعاءات Unity الراجعة على `WasmVM` و`WasmRuntimeBehaviour`، وكذلك عند إرسال أحداث اللعبة.
5. ينتهي التشغيل بتحرير موارد Store وModule في `WasmVM.OnDestroy`، وعند الخروج من اللعبة تحرّر `WasmManager.OnDestroy` موارد أداتَي الربط وEngine وConfig.

إذا تأخّرت معالجة العالم، أي إذا كانت قيمة `FilteredInCVRWorldAwake` تساوي false، فإنّ وسيط الربط يسجّل الرسالة «World processing was done late, WASM will not be available for this world.» ويتجاوز الإعداد بالكامل.

## إعداد كل آلة افتراضية [#setup-per-vm]

تتولّى الدالة `WasmVM.Setup` إعداد مكوّن `WasmVM`، كما يبيّن هذا المقتطف المختصر منها.

```csharp
LoadCachedWasmModule(assetInfo, moduleAsset, out _module);
_store = new Store(WasmManager.Engine);
FillNonLinkedWithEmptyStubs(linker, _store, _module);
MTJobManager.RunOnMainThread("InitializeVM", () => {
    _accessManager = new WasmAccessManager(rootTransform);
    StartEpochTimer();
    _instance = linker.Instantiate(_store, _module);
    _data = new VMData { VM = this, AccessManager = _accessManager,
        Memory = _instance.GetMemory("memory"),
        GuestAlloc = _instance.GetFunction<int, int>("scripting_alloc"),
        GuestRaiseException = _instance.GetAction<int, int, int>("scripting_raise_exception") };
    _instance.GetAction("_initialize")?.Invoke();
    _instance.GetAction("scripting_initialize")?.Invoke();
    // look up scripting_create_instance / scripting_deserialize_instance
    InitializeEvents();
    WasmNetworkManager.RegisterVM(this);
    // CreateInstance for every behaviour, then DeserializeInstance for every behaviour
    StopEpochTimer();
}, true);
```

في حالة العناصر القابلة للاستدعاء والأفاتارات، تتولّى مهمّة تعمل في الخلفية ضمن محمّل المحتوى تحميل الوحدة وإضافة التنفيذات الصورية، بينما يجري إنشاء المثيل وتنفيذ جميع الاستدعاءات إلى البيئة الضيفة على خيط التنفيذ الرئيسي. وإذا وقع استثناء أثناء الإعداد، يُسجَّل وتُضبط على الآلة الافتراضية حالة التعطّل `IsCrashed`.

### التخزين المؤقّت للوحدات [#module-cache]

تحسب `LoadCachedWasmModule` قيمة تجزئة لبايتات الوحدة بخوارزمية FNV-1a لتبحث عن النسخة المتسلسلة من الوحدة في مسار التخزين المؤقّت للمحتوى. فإن وجدتها حمّلتها باستخدام `Module.DeserializeFile`، أو حمّلتها من مصفوفة بايتات باستخدام `Module.Deserialize` إذا كان العميل يعمل عبر Wine أو Proton. وإن غابت النسخة المتسلسلة، تصرّف الدالة الوحدة باستخدام `Module.FromBytes` وتكتب ناتج `module.Serialize()` في المخزن المؤقّت، وتلجأ إلى التصريف أيضًا إذا تعذّرت القراءة من المخزن.

### إضافة التنفيذات الصورية [#stub-filling]

تفحص `FillNonLinkedWithEmptyStubs` الدوال التي تستوردها الوحدة، وتضيف لكل استيراد لا تعرّفه أداة الربط تنفيذًا صوريًا يصفّر الخانات المخصّصة للنتيجة. وبذلك تُحمَّل وحدة العنصر القابل للاستدعاء حتى لو استوردت دالة لا تتوفّر إلا في العوالم، ويمكن كذلك تشغيل وحدة بُنيت بإصدار أحدث من CCK على نسخة أقدم من العميل.

## إنشاء مثيل لكل مكوّن تشغيل [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

تحدّد قيمة `behaviourId` ترتيب صنف مكوّن التشغيل ضمن الأصناف الناتجة عن البناء. فمعالج البناء `WasmBuildProcessor` يرتّب الأصناف بحسب تجزئة أسمائها بخوارزمية FNV-1a، ويرقّمها بدءًا من 0 كي تستخدم البيئة الضيفة المعرّف لإنشاء مثيل من الصنف الفرعي المناسب. وإذا توقّف تنفيذ WASM قسرًا في أحد الاستدعاءين، تُسجَّل رسالة «WasmVM threw a trap exception»، وتُضبط حالة التعطّل `IsCrashed`، ويُعطَّل مكوّن `WasmVM`.

تُهيَّأ مكوّنات التشغيل المضافة في وقت التشغيل باستخدام `WasmUtils.AddWasmBehaviour` عبر مسار آخر يمرّ بالدالة `WasmRuntimeBehaviour.LateInitialize`.

## جدول الدوال المصدّرة للأحداث [#event-export-table]

تبحث `WasmVM.InitializeEvents` مرّة واحدة عن الدوال التالية التي تصدّرها البيئة الضيفة، ثم تحتفظ بمراجعها لإعادة استخدامها عند إرسال الأحداث.

### دورة حياة Unity [#unity-lifecycle]

تُرسَل بعض الأحداث إلى كل مكوّن تشغيل على حدة، ومنها `Awake` و`Start` و`OnEnable` و`OnDisable` و`OnDestroy` وأحداث التصيير والفأرة. وتمرّ هذه الأحداث كلّها عبر دالة مصدّرة واحدة، هي `scripting_call_event(handle, scriptEventId)`، ويُمرَّر إليها معرّف الحدث `scriptEventId` بقيمة من التعداد `WasmScripting.Enums.ScriptEvent`.

أمّا في أحداث التحديث، فيمرّر استدعاء واحد الحدث إلى جميع مكوّنات التشغيل النشطة.

| الدالة المصدّرة من البيئة الضيفة | موضع الاستدعاء |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

يشير `behavioursPtr` إلى مصفوفة `long[count]` تضمّ مراجع مكوّنات التشغيل، ويخصّصها المضيف في ذاكرة البيئة الضيفة لكل استدعاء.

### الفيزياء [#physics]

| الدالة المصدّرة من البيئة الضيفة | الحدث المقابل |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

تُستمدّ قيمة `colliderTypeId` من `TypeMap` ليتسنّى للبيئة الضيفة استخدام النوع المغلّف المطابق للنوع الفعلي لمكوّن Collider.

### أحداث النصوص البرمجية [#script-events]

تُستدعى الدوال التالية عند إطلاق UnityEvents بعد إعادة توصيلها، وكذلك عند استخدام `TriggerScriptEvent`.

| الدالة المصدّرة من البيئة الضيفة | الوسيط |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | بلا وسيط |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool على هيئة i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | كائن مغلّف |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | اشتراكات الأحداث لدى المضيف |

### أحداث اللعبة [#game-events]

| الدالة المصدّرة من البيئة الضيفة | الحدث أو الغرض |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined` و`OnPlayerLeft` و`OnPlayerRespawned`، وأحداث أحياز التشغيل وتصادمات اللاعبين |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned` و`OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | أحداث أحياز التشغيل للعناصر القابلة للاستدعاء |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | أحداث تصادم العناصر القابلة للاستدعاء |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated` و`OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | يُرسل `OnInstanceOwnerChange` عند تغيّر مالك الجلسة فقط. لا تعيد `Networking.GetInstanceOwner()` لاعبًا فعليًا في بنية اللعبة الحالية، فتجنّب استخدامها لتحديد صاحب سلطة التحكّم (انظر [الاتصال عبر الشبكة](networking.md#authority-patterns)). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | رسالة واردة عبر الشبكة |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | للآلات الافتراضية الخاصة بالعوالم فقط |
| `CVR_Input_GetInputPointer() -> i32` | تُقرأ عند التهيئة مرة واحدة لمعرفة موضع كتابة المضيف لبنية `CVRInputStruct` |

يشترك المضيف في حدث من أحداث اللعبة إذا عرّفه مكوّن تشغيل واحد على الأقل في الوحدة، بحسب `WasmVMAnchor.definedGameEvents`. وترد القائمة الكاملة للأحداث التي يمكن معالجتها في النصوص البرمجية في صفحة [الأحداث](events.md).

## خطوات إرسال الأحداث [#per-call-sequence]

يتّبع المضيف الخطوات الأربع نفسها كلّما أرسل حدثًا.

1. يتوقّف المضيف قبل إرسال الحدث إذا كانت حالة التعطّل `IsCrashed` مضبوطة، أو إذا كان الحدث من أحداث التحديث أو اللعبة ولم يكن أيّ مكوّن تشغيل نشطًا.
2. يستدعي المضيف `StartEpochTimer()`، فتضبط `VMData.Current` وتجدّد رصيد الحوسبة وتفعّل العمل بحدّ الميزانية (ترد التفاصيل في [الحدود](limits.md#compute-budget)).
3. يهيّئ المضيف الوسائط وينقلها إلى ذاكرة البيئة الضيفة، ثم يستدعي الدالة المصدّرة.
4. يستدعي المضيف `StopEpochTimer()`، فتخصم الزمن المستغرق من الرصيد وتعلّق خيط المؤقّت.

في هذه النسخة، لا يلتقط المضيف `TrapException` إلا أثناء الإعداد أو إنشاء المثيل أو استعادة البيانات المتسلسلة. أمّا إذا توقّف تنفيذ WASM قسرًا أثناء معالجة حدث عادي، فيظهر الخطأ في سجلّ Unity من دون أن تدخل الآلة الافتراضية في حالة التعطّل.

## مسار الاستثناءات [#exception-flow]

تضع كل دالة ربط شيفرتها داخل كتلة `try`/`catch` لتمرير الاستثناءات إلى `WasmBindingUtils.RaiseException` كما في المثال.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

تسجّل `RaiseException` الاستثناء بصفته خطأ، وتبحث عن المعرّف الرقمي لنوعه عبر سلسلة الأنواع الأساسية. ثم تستخدم `scripting_alloc` لكتابة الرسالة بترميز UTF-8 في ذاكرة البيئة الضيفة وتستدعي `scripting_raise_exception(id, msgPtr, msgLen)`. وفي هذه النسخة، لا تسجّل `BindingManager.Initialize` سوى النوع `System.Exception` بالمعرّف 1، ولذلك يتلقّى النص البرمجي دائمًا استثناءً عامًا يحمل رسالة المضيف. وعند التقاط هذه الاستثناءات، يكون نصّ الرسالة هو أساس التمييز بينها، لأن النوع واحد.

## إنهاء التشغيل [#teardown]

يمرّر `WasmRuntimeBehaviour` الحدث `OnDestroy` إلى البيئة الضيفة إذا كان مكوّن التشغيل قد عرّفه. ثم تضبط الدالة `WasmVM.OnDestroy` المؤشّر `Disposed`، وتلغي الاشتراك في أحداث الإطارات وأحداث اللعبة والمدخلات وأذونات العالم، وتفصل معالجات أحداث المضيف. وتُفرغ الدالة `VMData.Current` قبل تحرير موارد Store وModule واستدعاء `WasmNetworkManager.UnregisterVM`. وعند الخروج من اللعبة، تحرّر `WasmManager.OnDestroy` موارد أداتَي الربط وEngine وConfig، وتوقف خيط المؤقّت.

وعند إلغاء تحميل العالم، تستعيد `WasmGlobalStateGuards.RestoreAll()` أيضًا القيم السابقة للحالة العمومية التي غيّرتها نصوص العالم البرمجية، كما توضّح صفحة [الحدود](limits.md#guards).

## مراجع الشيفرة [#source]

| المصدر | المحتوى |
| --- | --- |
| `WasmVM` | الإعداد والمخزن المؤقّت للوحدات والأحداث ورصيد الحوسبة وإنهاء التشغيل |
| `WasmRuntimeBehaviour` | استدعاءات Unity الراجعة لكل مكوّن تشغيل |
| `VMData` | بيانات كل آلة افتراضية التي تقرؤها دوال الربط |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | إعداد الربط عند تحميل المحتوى واختيار الرابط |

## صفحات ذات صلة [#related]

تجمع صفحة [الأحداث](events.md) الأحداث المتاحة لمؤلّفي النصوص البرمجية، وتوضّح صفحة [بنية WASM](architecture.md) علاقات الربط الثابتة بين المكوّنات. وتبيّن صفحة [الأذونات والتحكّم في الوصول](permissions.md) الاستثناءات التي قد تطرحها دوال الربط.
