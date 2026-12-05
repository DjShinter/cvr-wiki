---
title: دورة الحياة في وقت التشغيل
description: كيف يبدأ نص WASM البرمجي في CVR من الوحدة المرتبطة بمكوّن WasmVMAnchor، وكيف يتلقّى الأحداث من المضيف حتى إنهاء التشغيل.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

تبدأ دورة حياة النص البرمجي من مكوّن `WasmVMAnchor` على جذر المحتوى، فهو يحمل أصل `WasmModuleAsset` المصرّف. عند تحميل المحتوى، تضيف CVR مكوّن `WasmVM`، وتحمّل الوحدة أو تصرّفها، ثم تنشئ مثيلًا منها باستخدام رابط العوالم أو رابط العناصر القابلة للاستدعاء. بعدها تستدعي `scripting_create_instance` و`scripting_deserialize_instance` لكل مكوّن تشغيل. ومن تلك اللحظة، يمرّر المضيف أحداث Unity والفيزياء واللعبة إلى النص البرمجي عبر الدوال المصدّرة `scripting_call_*`.

## المراحل

1. أثناء البناء، تصرّف [عملية البناء](build-pipeline.md) شيفرة C# إلى `Assets/WasmModule.wasm`، وتستبدل كل مكوّن `WasmBehaviour` بمكوّن `WasmRuntimeBehaviour`، وتملأ حقول `WasmVMAnchor` (`behaviourInfos` و`moduleAsset` و`definedGameEvents` و`bindingVersion`).
2. عند تحميل المحتوى، يربط `WasmScriptingBridge` مسارَين للتهيئة. تمرّ العناصر القابلة للاستدعاء والشخصيات الافتراضية بمهمّة تحميل المحتوى (`SetupWasmOnGameObject`)، التي تستدعي `WasmVM.Setup` باستخدام `WasmManager.PropLinker`. أمّا في العالم، فتعمل `SetupWasmInScene` بعد حدث تحميل المشهد، وتستخدم `WasmManager.WorldLinker` لإعداد كل مكوّنات `WasmRuntimeBehaviour` التي جُمعت أثناء تصفية العالم.
3. عند إعداد الآلة الافتراضية، تُحمّل الوحدة ويُنشأ كائن Store ومثيل للوحدة. ثم تُستدعى دوال التهيئة المصدّرة، ويُنشأ كل مكوّن تشغيل وتُستعاد بياناته المحفوظة بالتسلسل.
4. عند إرسال الأحداث، تصل الاستدعاءات الراجعة من Unity على `WasmVM` و`WasmRuntimeBehaviour` وأحداث لعبة CVR إلى الدوال المقابلة في البيئة الضيفة.
5. عند إنهاء التشغيل، تحرّر `WasmVM.OnDestroy` موارد Store وModule. وعند الخروج من اللعبة، تحرّر `WasmManager.OnDestroy` موارد الرابطين وEngine وConfig.

إذا تأخّرت معالجة العالم وكانت `FilteredInCVRWorldAwake` تساوي false، يتخطّى الوسيط الإعداد بالكامل ويسجّل الرسالة "World processing was done late, WASM will not be available for this world."

## إعداد كل آلة افتراضية

إليك نسخة مختصرة من `WasmVM.Setup` في `WasmVM`.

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

بالنسبة إلى العناصر القابلة للاستدعاء والشخصيات الافتراضية، يجري تحميل الوحدة وإضافة التنفيذات الصورية في مهمة تعمل على خيط تحميل المحتوى. ويجري إنشاء المثيل وكل استدعاء للبيئة الضيفة على خيط التنفيذ الرئيسي. يُسجَّل أي استثناء يقع أثناء الإعداد وتُضبط علامة `IsCrashed` على الآلة الافتراضية.

### المخزن المؤقّت للوحدات

تحسب `LoadCachedWasmModule` قيمة تجزئة لبايتات الوحدة باستخدام FNV-1a، ثم تبحث عن وحدة محفوظة بالتسلسل في مسار المخزن المؤقّت للمحتوى. إذا وجدتها، تحمّلها باستخدام `Module.DeserializeFile`، أو تقرؤها من مصفوفة بايتات باستخدام `Module.Deserialize` إذا كان العميل يعمل عبر Wine أو Proton. إذا لم تجدها، تصرّفها باستخدام `Module.FromBytes` وتكتب ناتج `module.Serialize()` في المخزن المؤقّت. وإذا تعذّرت قراءة المخزن، تلجأ إلى التصريف.

### إضافة التنفيذات الصورية

تمرّ `FillNonLinkedWithEmptyStubs` على الدوال التي تستوردها الوحدة وتضيف تنفيذًا صوريًا لكل استيراد لا يعرّفه الرابط. يصفّر هذا التنفيذ خانات النتيجة. بذلك يمكن تحميل وحدة لعنصر قابل للاستدعاء حتى إذا استوردت دالة مخصّصة للعوالم فقط، ويمكن أيضًا تشغيل وحدة مبنية بإصدار أحدث من CCK على عميل أقدم.

## إنشاء مثيل لكل مكوّن تشغيل

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

تمثّل `behaviourId` فهرس صنف مكوّن التشغيل في البنية. ترتّب `WasmBuildProcessor` الأصناف حسب قيمة تجزئة أسمائها باستخدام FNV-1a وترقّمها بدءًا من 0، ثم تستخدم البيئة الضيفة المعرّف لإنشاء مثيل من الصنف الفرعي المناسب. إذا حدث توقّف قسري لتنفيذ WASM أثناء أيّ من الاستدعاءين، يُسجَّل السطر "WasmVM threw a trap exception"، وتُضبط علامة `IsCrashed` ويُعطَّل مكوّن `WasmVM`.

تمرّ مكوّنات التشغيل التي تضيفها في وقت التشغيل باستخدام `WasmUtils.AddWasmBehaviour` عبر مسار آخر يستدعي `WasmRuntimeBehaviour.LateInitialize`.

## جدول الدوال المصدّرة للأحداث

تبحث `WasmVM.InitializeEvents` عن الدوال التالية التي تصدّرها البيئة الضيفة مرةً واحدةً وتحتفظ بمراجعها لإعادة استخدامها.

### دورة حياة Unity

تمرّ الأحداث التي تُرسل إلى كل مكوّن تشغيل على حدة، مثل `Awake` و`Start` و`OnEnable` و`OnDisable` و`OnDestroy` وأحداث التصيير والفأرة، عبر دالة مصدّرة واحدة هي `scripting_call_event(handle, scriptEventId)`. وتأتي قيمة `scriptEventId` من التعداد `WasmScripting.Enums.ScriptEvent`.

أمّا أحداث التحديث، فيصل كل استدعاء منها إلى جميع مكوّنات التشغيل النشطة.

| الدالة المصدّرة من البيئة الضيفة | موضع الاستدعاء |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

يشير `behavioursPtr` هنا إلى مصفوفة `long[count]` تضمّ مراجع مكوّنات التشغيل. يخصّص المضيف هذه المصفوفة في ذاكرة البيئة الضيفة عند كل استدعاء.

### الفيزياء

| الدالة المصدّرة من البيئة الضيفة | الحدث المقابل |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

تأتي قيمة `colliderTypeId` من `TypeMap` حتى تتمكّن البيئة الضيفة من تغليف نوع Collider الفعلي.

### أحداث النصوص البرمجية

تستخدم أحداث UnityEvents التي أُعيد توصيلها، وكذلك `TriggerScriptEvent`، الدوال التالية.

| الدالة المصدّرة من البيئة الضيفة | الوسيط |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | بلا وسيط |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | string |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | int |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | float |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | bool على هيئة i32 |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | كائن مغلّف |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | اشتراكات الأحداث لدى المضيف |

### أحداث اللعبة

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

لا يجري الاشتراك في حدث من أحداث اللعبة إلا إذا عرّفه أحد مكوّنات التشغيل في الوحدة (`WasmVMAnchor.definedGameEvents`). تجد القائمة الكاملة للأحداث المتاحة لك في صفحة [الأحداث](events.md).

## تسلسل كل استدعاء

يمرّ إرسال كل حدث بأربع خطوات.

1. ينتهي الاستدعاء مبكرًا إذا ضُبطت علامة `IsCrashed`، أو إذا لم يكن أي مكوّن تشغيل نشطًا عند إرسال حدث تحديث أو حدث من أحداث اللعبة.
2. تُستدعى `StartEpochTimer()` لضبط `VMData.Current` وتجديد رصيد الحوسبة وتفعيل حدّ الميزانية (انظر [الحدود](limits.md#compute-budget)).
3. تُهيّأ الوسائط وتُنقل إلى ذاكرة البيئة الضيفة، ثم تُستدعى الدالة المصدّرة.
4. تُستدعى `StopEpochTimer()` لخصم الوقت المستغرق من الرصيد وتعليق خيط المؤقّت.

في هذه البنية، لا يُلتقط `TrapException` إلا أثناء الإعداد أو إنشاء المثيل أو استعادة البيانات المحفوظة بالتسلسل. وإذا حدث توقّف قسري أثناء حدث عادي، يظهر في سجل Unity من دون ضبط علامة تعطّل الآلة الافتراضية.

## مسار الاستثناءات

يغلّف كل ربط جسم دالته بكتلة `try`/`catch` ويمرّر الاستثناءات إلى `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

تسجّل `RaiseException` الاستثناء على أنه خطأ، وتبحث عن معرّف رقمي لنوعه بالمرور على الأنواع الأساسية، وتكتب الرسالة بترميز UTF-8 في ذاكرة البيئة الضيفة باستخدام `scripting_alloc`، ثم تستدعي `scripting_raise_exception(id, msgPtr, msgLen)`. في هذه البنية، لا تسجّل `BindingManager.Initialize` سوى `System.Exception` بالمعرّف 1، لذلك يتلقّى نصك البرمجي دائمًا استثناءً عامًا يحمل رسالة المضيف. إذا التقطت هذه الاستثناءات، فاستخدم نص الرسالة للتعرّف عليها.

## إنهاء التشغيل

يمرّر `WasmRuntimeBehaviour` حدث `OnDestroy` إلى البيئة الضيفة إذا عرّفه مكوّن التشغيل. ثم تضبط `WasmVM.OnDestroy` علامة `Disposed`، وتلغي الاشتراكات في أحداث الإطارات واللعبة والمدخلات وأذونات العالم، وتفصل معالجات أحداث المضيف، وتمسح `VMData.Current`، وتحرّر موارد Store وModule، وتستدعي `WasmNetworkManager.UnregisterVM`. وعند الخروج من اللعبة، تحرّر `WasmManager.OnDestroy` موارد الرابطين وEngine وConfig وتوقف خيط المؤقّت.

عند إلغاء تحميل العالم، تعيد `WasmGlobalStateGuards.RestoreAll()` أيضًا الحالة العمومية التي غيّرتها نصوص العالم البرمجية إلى قيمها السابقة (انظر [الحدود](limits.md#guards)).

## المصدر

| المصدر | المحتوى |
| --- | --- |
| `WasmVM` | الإعداد والمخزن المؤقّت للوحدات والأحداث ورصيد الحوسبة وإنهاء التشغيل |
| `WasmRuntimeBehaviour` | استدعاءات Unity الراجعة لكل مكوّن تشغيل |
| `VMData` | بيانات كل آلة افتراضية التي تقرؤها دوال الربط |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | إعداد الربط عند تحميل المحتوى واختيار الرابط |

## صفحات ذات صلة

تسرد صفحة [الأحداث](events.md) الأحداث المتاحة لك، وتوضّح صفحة [بنية WASM](architecture.md) كيفية ارتباط المكوّنات ببعضها، وتبيّن صفحة [الأذونات والتحكّم في الوصول](permissions.md) الاستثناءات التي قد تطرحها دوال الربط.
