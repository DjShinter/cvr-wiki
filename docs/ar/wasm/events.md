---
title: الأحداث
description: ما يعالجه مكوّن WasmBehaviour من أحداث Unity والفيزياء والتصيير ولعبة CVR، والأحداث التي لا تُطلَق، وترتيب التنفيذ.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

يتلقّى مكوّن WasmBehaviour الحدث إذا تضمّن دالة مثيل يطابق اسمها إحدى قيم التعداد `UnityEvents` أو `GameEvents`. وتكتشف عملية البناء هذه الدوال بالاستبطان، فلا تصل إلى النص البرمجي إلا الأحداث التي عرّف لها دوال معالجة. وستة من أحداث Unity لها تنفيذ صوري ولا تُطلَق أبدًا. وتضيف لعبة CVR أحداثًا لما بعد المرحلة (`PostUpdate` و`PostLateUpdate` و`PostFixedUpdate`) تُنفَّذ بعد أن تُكمل جميع النصوص البرمجية في Unity وCVR المرحلة المقابلة.

## اكتشاف معالجات الأحداث [#how-detection-works]

عند البناء باستخدام CCK، تفحص الدالتان `WasmBuildProcessor.ScanForUnityEvents` و`ScanForGameEvents` قيم التعدادين `UnityEvents` و`GameEvents` بحثًا عن دالة تطابق كل اسم.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

يرد هذا المقتطف في `WasmBuildProcessor`، في الدالتين `ScanForUnityEvents` و`ScanForGameEvents`. وتعتمد المطابقة على الاسم وحده، وتشير الشيفرة إلى أن معالجة هذا القيد مؤجّلة. ويشمل الفحص الدوال العامة والخاصة من دون التحقّق من أنواع المعاملات، لذا قد تتلقّى دالة تحمل الاسم الصحيح وسائط من أنواع لا تطابق معاملاتها وقت التشغيل. ولهذا يلزم الالتزام بالتوقيعات الواردة أدناه حرفيًا.

تخزّن عملية البناء قناع بتّات الأحداث التي اكتشفتها لكل مكوّن تشغيل في `WasmBehaviourInfo.definedEvents`، وتجمع أقنعة `definedGameEvents` لجميع مكوّنات التشغيل على جذر المحتوى في `WasmVMAnchor.definedGameEvents`. وعند تهيئة الآلة الافتراضية، لا تشترك دالة `WasmVM.InitializeEvents` إلا في مفوّضات `WasmGameEvents` الواردة في القناع المجمّع، ولا يضيف `WasmRuntimeBehaviour` مكوّنات تمرير من نوع `BaseEventForwarder` (مثل `OnAnimatorIKForwarder` و`OnRenderImageForwarder`) إلا لأحداث Unity التي يعالجها مكوّن التشغيل. لذلك لا تترتّب على الأحداث غير المستخدمة أي تكلفة وقت التشغيل.

## أحداث دورة الحياة في Unity [#unity-lifecycle-events]

| الحدث | التوقيع | ملاحظات |
| --- | --- | --- |
| `Awake` | `void Awake()` | يُطلَق قبل `Start`. |
| `Start` | `void Start()` | يُطلَق بعد استعادة الحالة المتسلسلة. |
| `Update` | `void Update()` | يُطلَق في كل إطار. |
| `LateUpdate` | `void LateUpdate()` | يُطلَق بعد تطبيق الحركات. |
| `FixedUpdate` | `void FixedUpdate()` | يُطلَق مع كل خطوة في المحاكاة الفيزيائية. وتضبط لعبة CVR قيمة `Time.fixedDeltaTime` بحسب معدل تحديث الشاشة، من 30 إلى 144 هرتز، فيختلف معدل الخطوات باختلاف معدل التحديث وتظلّ مدّة الخطوة ثابتة عند المعدل نفسه. |
| `OnEnable` | `void OnEnable()` | يُطلَق عند تفعيل مكوّن التشغيل. |
| `OnDisable` | `void OnDisable()` | يُطلَق عند تعطيل مكوّن التشغيل. |
| `OnDestroy` | `void OnDestroy()` | يُطلَق قبل إنهاء تشغيل المكوّن. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | يُطلَق قبل أخذ لقطة من الحالة. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | يُطلَق بعد أن تُستعاد الحالة. |

### أحداث ما بعد المرحلة [#post-phase-events]

| الحدث | التوقيع | الوصف |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | يأتي بعد اكتمال جميع استدعاءات `Update` في Unity والمشهد. |
| `PostLateUpdate` | `void PostLateUpdate()` | يأتي بعد اكتمال جميع استدعاءات `LateUpdate`، بما فيها تطبيق الحركيات العكسية للأفاتار المحلي والحركيات العكسية عبر الشبكة، ولذلك فهو أنسب موضع لقراءة الوضعية النهائية للاعب. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | يأتي بعد اكتمال جميع استدعاءات `FixedUpdate`. |

تتيح أحداث ما بعد المرحلة التي تضيفها لعبة CVR لنص WASM البرمجي أن يعمل بعد اكتمال بقية العمليات في المرحلة نفسها، مع قيد يتعلّق بتحميل المشاهد تحميلًا إضافيًا، كما هو موضّح في [ترتيب التنفيذ](#execution-order).

## أحداث الفيزياء [#physics-events]

| الحدث | التوقيع | ملاحظات |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | دخول حيّز تشغيل ثلاثي الأبعاد، ويمثّل `other` مكوّن Collider الذي دخله. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | يُطلَق في كل إطار ما دام مكوّن Collider داخل حيّز التشغيل. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | نظير الحدث في الفيزياء ثنائية الأبعاد. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | تلامس أجسام صلبة في الفيزياء ثلاثية الأبعاد. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | نظير الحدث في الفيزياء ثنائية الأبعاد. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | اصطدام وحدة التحكّم في الشخصية. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## أحداث التصيير [#rendering-events]

| الحدث | التوقيع |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## أحداث الفأرة [#mouse-events]

| الحدث | التوقيع |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

يتعرّف CCK على هذه الأسماء، لكن النسخة الحالية من اللعبة لا ترسل أحداثها لأي نوع من المحتوى، سواء في وضع سطح المكتب أو في الواقع الافتراضي. فمحرّك Unity لا يرسل رسائل `OnMouse*` إلا إلى مكوّن ينفّذ دوالها، ومكوّن اللعبة `WasmScripting.WasmRuntimeBehaviour` (في `Assembly-CSharp.dll`) لا ينفّذ أيًّا منها ولا يضمّ مكوّنًا لتمريرها. ويمكن معالجة النقرات بقراءة `CVRInput.InteractRight` و`CVRInput.GripRight` وفحص الإصابة بشعاع من منظور اللاعب، كما يوضّح [دليل برمجة العناصر القابلة للاستدعاء](prop-scripting.md#raycasting-from-a-prop). ومن الخيارات أيضًا استخدام `CVRInteractable` أو مكوّن `Button` في الواجهة لاستدعاء دالة تحمل السمة `[ExternallyVisible]`، وفق ما توضّحه صفحة [إعادة توصيل أحداث Unity](unity-events-rewiring.md).

## أحداث الحركة والصوت وTransform [#animation-audio-and-transform-events]

| الحدث | التوقيع |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## أحداث اللاعبين [#player-events]

تُطلَق أحداث العبور والتصادم لأيّ لاعب يعبر حيّز تشغيل أو يصطدم بكائن داخل جذر المحتوى الذي ينتمي إليه النص البرمجي. ولأن كل حدث يمرّر وسيطًا واحدًا، فلا يحدّد حيّز التشغيل أو مكوّن Collider المعني. ولتحديده، يُستخدم حدث Unity `OnTriggerEnter(Collider)` على GameObject الذي يحمل حيّز التشغيل، مع قصر المعالجة فيه على مكوّنات Collider الخاصة باللاعبين.

| الحدث | التوقيع |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## أحداث العناصر القابلة للاستدعاء [#prop-events]

تمرّر أحداث العناصر القابلة للاستدعاء مرجع `Prop` ومعه `Collider` أو `Collision` من Unity، ما يتيح تمييز حيّز التشغيل المعني عندما يدخل العنصر أكثر من حيّز واحد ضمن المحتوى.

| الحدث | التوقيع |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## أحداث البوابات [#portal-events]

| الحدث | التوقيع |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## أحداث الاتصال عبر الشبكة [#networking-events]

| الحدث | التوقيع | ملاحظات |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | يُطلَق عندما يبيّن تحديث معلومات خادم اللعبة أن مالك الجلسة قد تغيّر (`GSInfoHandler.OnGSInfoUpdate`)، ويُرسَل عبر `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. ولا يُطلَق إلا عند حدوث تغيير، ومع أن `Networking.GetInstanceOwner()` متاحة في النسخة الحالية من اللعبة، فهي لا تُرجع لاعبًا فعليًا، فلا سبيل للنص البرمجي إلى معرفة المالك قبل أول تغيير. لذلك لا يصلح الحدث لاختيار صاحب سلطة التحكّم أو نقلها. وتشرح صفحة [الاتصال عبر الشبكة](networking.md#authority-patterns) طريقةً تعمل بالاعتماد على أدنى معرّف شبكة. |
| `OnInputReady` | `void OnInputReady()` | يُطلَق في كل إطار إدخال، ويُرسَل عبر `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` بعدما ينسخ المضيف البنية الحالية `CVRInputStruct` إلى ذاكرة البيئة الضيفة. ولا تقرأ اللعبة القيم التي تُضبط عبر `CVRInput.Set*` داخل الحدث إلا من الآلة الافتراضية للعالم. وترد التفاصيل في صفحة [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | يقتصر على الآلات الافتراضية للعوالم (`gameObject.scene.buildIndex == -1`)، ويُرسَل عبر `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` باستدعاء يتلقّى وسيطًا واحدًا، بينما تتلقّى الاستدعاءات الأخرى قائمة بمكوّنات التشغيل. ويُحيل موزّع الاستدعاءات في البيئة الضيفة الحدث على كل مكوّن تشغيل يعرّف الدالة. |

يتطلّب `OnReceiveMessage` اشتراكًا صريحًا من النص البرمجي، إذ لا يُكتشف بالاسم.

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

يمرّر المضيف حمولة البيانات الواردة إلى دالة التصدير `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` في البيئة الضيفة (عبر `WasmVM.CallOnReceiveMessage`)، ويحوّل التعريف الوسيط ذلك إلى استدعاء للمفوّض أعلاه. وتفصّل صفحة [الاتصال عبر الشبكة](networking.md) بقية آلية الإرسال والاستقبال.

## الأحداث المحظورة صراحةً [#explicitly-disallowed-events]

ترد الأحداث `OnServerInitialized()` و`OnConnectedToServer()` و`OnGUI()` و`OnApplicationQuit()` و`OnApplicationFocus(bool)` و`OnApplicationPause(bool)` بوصفها تعريفات صورية فارغة في `WasmScripting.WasmBehaviour` داخل `#if !CVR_SCRIPTING_ENVIRONMENT`. تُصرَّف هذه التعريفات في Unity، لكن لا أثر لها لأن اللعبة لا ترسل الأحداث وقت التشغيل. وللتعامل مع دورة الحياة، تتوفّر أحداث `OnEnable` و`OnDisable` و`OnDestroy`.

## ترتيب التنفيذ [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

لا تغيّر هذه السمة ترتيب تنفيذ النصوص البرمجية بالنسبة إلى Unity أو إلى أنظمة CVR الأخرى. يرسل المضيف كل مرحلة تحديث وكل حدث من أحداث اللعبة يشمل الآلة الافتراضية بأكملها في استدعاء واحد، يحمل مراجع جميع مكوّنات التشغيل النشطة من مجموعة غير مرتّبة. لذا تحدّد بيئة التشغيل الضيفة ترتيب المكوّنات داخل الآلة الواحدة، وتنفيذ هذه البيئة غير مشمول بالمصادر المرجعية. ولضمان ترتيب عمليّتين، يمكن للمكوّن الأول استدعاء الثاني مباشرةً، لأن الاعتماد على تنفيذ أحدهما قبل الآخر لا يضمن هذا الترتيب.

### أحداث ما بعد المرحلة والتحميل الإضافي للمشاهد [#post-phase-events-and-additive-scenes]

يطبّق Unity ترتيب التنفيذ على كل مشهد على حدة، فإذا حُمِّلت عدّة مشاهد تحميلًا إضافيًا أكمل كلّ مشهد المرحلة بكاملها قبل أن يبدأها المشهد التالي.

| الترتيب | المشهد | تسلسل الاستدعاءات |
| --- | --- | --- |
| 1 | مشهد العالم (النشط) | `FixedUpdate` ثم `Update` ثم `LateUpdate` |
| 2 | مشهد نسخ أفاتارات اللاعبين الآخرين والعناصر القابلة للاستدعاء والبوابات (مشهد إضافي) | `FixedUpdate` ثم `Update` ثم `LateUpdate` |
| 3 | الأفاتار المحلي و`CVRFrameDriver` | يُطلِق `FixedUpdate` حدث `PostFixedUpdate` للمشتركين واحدًا تلو الآخر بحسب ترتيب اشتراكهم، ثم يُطلِق `Update` حدث `PostUpdate`، ويُطلِق `LateUpdate` حدث `PostLateUpdate` |

عند قراءة الوضعية النهائية للاعب، يكون `PostLateUpdate` الموضع الوحيد الذي يضمن أن تطبيق الحركيات العكسية للأفاتار المحلي وتطبيق الحركيات العكسية عبر الشبكة قد اكتملا معًا. وتناسب أحداث ما بعد المرحلة أيضًا تحديث حالة مشتركة سيقرأها مشهد آخر في الإطار التالي.

لا تحتاج معظم النصوص البرمجية إلى مراعاة هذا الترتيب، وعند الحاجة إليه يُستعان بصفحة [ترتيب التنفيذ في Unity](https://docs.unity3d.com/Manual/ExecutionOrder.html) إلى جانب هذا القسم.

## ربط أحداث النص البرمجي بالواجهة عبر UnityEvent [#script-defined-events-reachable-from-unityevent-ui-bindings]

يمكن لأي دالة عامة في `WasmBehaviour` أن تكون هدفًا لاستدعاء دائم من نوع `UnityEvent` في Unity، كما في `Button.onClick` أو `Slider.onValueChanged`. وتعِيد عملية البناء توجيه الاستدعاء الدائم إلى `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`، الذي يستدعي دالة تصدير من عائلة `scripting_call_trigger_script_event*` كما تبيّن صفحة [إعادة توصيل أحداث Unity](unity-events-rewiring.md). ويقبل هذا الربط أنواع الوسائط الواردة في الجدول.

| النوع | دالة الضبط | دالة إطلاق الحدث |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

إذا كان الاستدعاء الدائم بلا وسيط، تعيد عملية البناء كتابته على صورة `TriggerScriptEvent("Method")`.

## المصدر [#source]

| المصدر | المحتوى |
| --- | --- |
| `UnityEvents` | تعداد من نوع long يحمل السمة `[Flags]` ويخصّص 47 بتًّا، بواقع بتّ واحد لكل حدث من Unity. |
| `GameEvents` | تعداد من نوع long يحمل السمة `[Flags]` ويخصّص 22 بتًّا، بواقع بتّ واحد لكل حدث من أحداث اللعبة. |
| `ScriptEvent` | تعداد من نوع `int` تُمرَّر قيمه فرادى إلى `scripting_call_event` من دون استخدامها كبتّات حالة. وتمتدّ معرّفات أحداث Unity من 0 إلى 49، ومعرّفات أحداث اللعبة من 200 إلى 221. |
| `WasmRuntimeBehaviour` | استدعاءات `MonoBehaviour` الراجعة في Unity التي تمرّر الأحداث إلى الآلة الافتراضية. |
| `WasmVM` | `InitializeEvents` ودوال `Call*` المخصّصة لكل حدث، إلى جانب `CallGlobalOnPlayerEvent` و`CallOnReceiveMessage` و`CallOnWorldPermissionsChanged`. |

تتولّى أصناف `*Forwarder` في `WasmScripting.Proxies` تمرير تسعة أحداث من Unity من جهة المحرّك (`OnAnimatorIK` و`OnAnimatorMove` و`OnAudioFilterRead` و`OnCollisionStay` و`OnParticleCollision` و`OnRenderImage` و`OnRenderObject` و`OnTriggerStay` و`OnWillRenderObject`)، ويضيف `WasmRuntimeBehaviour` مكوّنات التمرير هذه عند الحاجة.

## مراجع ذات صلة [#related]

توضح صفحة [دورة حياة بيئة التشغيل](runtime-lifecycle.md) أين تبحث الآلة الافتراضية عن دالة التصدير لكل حدث، وتشرح صفحة [الأذونات](permissions.md) لماذا قد يطرح استدعاء عضو مربوط من داخل أي معالج حدث استثناء `WasmAccessDeniedException`. وتتناول صفحة [إعادة توصيل أحداث Unity](unity-events-rewiring.md) ربط عناصر الواجهة بدوال النص البرمجي، فيما توضّح صفحة [الأداء](performance.md) تكلفة الاستدعاءات داخل معالجات الأحداث.
