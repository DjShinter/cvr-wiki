---
title: الأحداث
description: أحداث Unity والفيزياء والتصيير ولعبة CVR التي يمكن لمكوّن WasmBehaviour معالجتها، والأحداث التي لا تُطلق، وكيفية ترتيب التنفيذ.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

يتلقّى WasmBehaviour حدثًا إذا عرّفت فيه دالة مثيل يحمل اسمها إحدى قيم التعداد `UnityEvents` أو `GameEvents`. تكتشف عملية البناء هذه الدوال بالاستبطان، فلا يصل إلى نصك البرمجي أي حدث لم تعرّف دالته. هناك ستة أحداث من Unity لا تتجاوز التنفيذ الصوري ولا تُطلق أبدًا. وتضيف CVR أحداثًا لما بعد المرحلة (`PostUpdate` و`PostLateUpdate` و`PostFixedUpdate`) تعمل بعد أن تنتهي جميع النصوص البرمجية في Unity وCVR من المرحلة المقابلة.

## كيف تُكتشف الأحداث

عندما تبني المحتوى باستخدام CCK، تمرّ الدالتان `WasmBuildProcessor.ScanForUnityEvents` و`ScanForGameEvents` على قيم التعدادين `UnityEvents` و`GameEvents` وتبحثان عن دالة بكل اسم.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

هذا المقتطف من `WasmBuildProcessor` (الدالتان `ScanForUnityEvents` و`ScanForGameEvents`). تعتمد المطابقة على الاسم وحده، وتشير الشيفرة إلى أن تحسينها عمل مؤجّل. يشمل الفحص الدوال العامة والخاصة، لكنه لا يتحقّق من أنواع المعاملات. لذلك قد تستقبل دالة تحمل الاسم الصحيح وسائط لا تطابق معاملاتها وقت التشغيل. استخدم التوقيعات أدناه كما هي.

يُخزّن قناع بتات الأحداث المكتشفة في `WasmBehaviourInfo.definedEvents` لكل مكوّن تشغيل، ويُخزّن اتحاد أقنعة `definedGameEvents` من جميع مكوّنات التشغيل على جذر المحتوى في `WasmVMAnchor.definedGameEvents`. عند تهيئة الآلة الافتراضية، تشترك `WasmVM.InitializeEvents` في مفوّضات `WasmGameEvents` الموجودة في ذلك الاتحاد فقط. ويرفق `WasmRuntimeBehaviour` مكوّنات `BaseEventForwarder` (مثل `OnAnimatorIKForwarder` و`OnRenderImageForwarder`) لأحداث Unity التي ينفّذها مكوّن التشغيل فقط. لا يحمّلك الحدث الذي لا تستخدمه أي تكلفة وقت التشغيل.

## أحداث دورة الحياة في Unity

| الحدث | التوقيع | ملاحظات |
| --- | --- | --- |
| `Awake` | `void Awake()` | قبل `Start`. |
| `Start` | `void Start()` | بعد استعادة الحالة المحفوظة بالتسلسل. |
| `Update` | `void Update()` | في كل إطار. |
| `LateUpdate` | `void LateUpdate()` | بعد الحركات. |
| `FixedUpdate` | `void FixedUpdate()` | خطوة محاكاة فيزيائية. في CVR تتكيّف قيمة `Time.fixedDeltaTime` مع معدل تحديث الشاشة (من 30 إلى 144 هرتز)، فيتفاوت معدل الخطوات بينما تظل مدّة الخطوة منتظمة. |
| `OnEnable` | `void OnEnable()` | عند تفعيل مكوّن التشغيل. |
| `OnDisable` | `void OnDisable()` | عند تعطيل مكوّن التشغيل. |
| `OnDestroy` | `void OnDestroy()` | قبل إزالة المكوّن وتحرير موارده. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | قبل أخذ لقطة من الحالة. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | بعد استعادة الحالة. |

### أحداث ما بعد المرحلة

| الحدث | التوقيع | الوصف |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | يعمل بعد انتهاء جميع استدعاءات `Update` في Unity والمشاهد. |
| `PostLateUpdate` | `void PostLateUpdate()` | يعمل بعد انتهاء جميع استدعاءات `LateUpdate`، بما فيها الحركة العكسية للشخصية المحلية والحركة العكسية عبر الشبكة. هذا أنسب موضع لقراءة الوضعية النهائية للاعب. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | يعمل بعد انتهاء جميع استدعاءات `FixedUpdate`. |

تضيف CVR هذه الأحداث لتتيح لنص WASM البرمجي العمل بعد انتهاء بقية العمليات في المرحلة. للمشاهد المحمّلة تحميلًا إضافيًا تفصيل يؤثّر في توقيت هذه الأحداث، تجده في [ترتيب التنفيذ](#execution-order).

## أحداث الفيزياء

| الحدث | التوقيع | ملاحظات |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | حيّز تشغيل ثلاثي الأبعاد (3D). يشير `other` إلى مكوّن Collider الذي دخل الحيّز. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | في كل إطار ما دام مكوّن Collider داخل الحيّز. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | الصيغة ثنائية الأبعاد (2D). |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | تلامس أجسام صلبة في ثلاثة أبعاد (3D). |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | الصيغة ثنائية الأبعاد (2D). |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | وحدة التحكّم في الشخصية. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## أحداث التصيير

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

## أحداث الفأرة

| الحدث | التوقيع |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

يتعرّف CCK على هذه الأسماء، لكن البنية الحالية للعبة لا ترسل أحداثها لأي نوع من المحتوى، سواء على سطح المكتب أو في الواقع الافتراضي. يرسل Unity رسائل `OnMouse*` إلى المكوّنات التي تنفّذها فقط، بينما لا ينفّذ مكوّن اللعبة `WasmScripting.WasmRuntimeBehaviour` (في `Assembly-CSharp.dll`) أيًا منها ولا يملك مكوّنًا لتمريرها. لمعالجة النقرات، اقرأ `CVRInput.InteractRight` و`CVRInput.GripRight` وافحص الإصابة بشعاع من منظور اللاعب (انظر [دليل برمجة العناصر القابلة للاستدعاء](prop-scripting.md#raycasting-from-a-prop))، أو استخدم `CVRInteractable` أو زر واجهة من نوع `Button` يستدعي دالة تحمل السمة `[ExternallyVisible]` (انظر [إعادة توصيل أحداث Unity](unity-events-rewiring.md)).

## أحداث الحركة والصوت والتحويلات

| الحدث | التوقيع |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## أحداث اللاعبين

تُطلق أحداث حيّز التشغيل والتصادم لأي لاعب يعبر حيّز تشغيل أو يصطدم بكائن داخل جذر محتوى النص البرمجي. تتلقّى هذه الأحداث وسيطًا واحدًا، لذا لا تحدّد لك حيّز التشغيل أو مكوّن Collider المعني. إن احتجت إلى معرفة ذلك، فاستخدم حدث Unity `OnTriggerEnter(Collider)` على كائن GameObject الذي يحمل حيّز التشغيل، واقتصر في معالجته على مكوّنات Collider الخاصة باللاعبين.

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

## أحداث العناصر القابلة للاستدعاء

تمرّر أحداث حيّز التشغيل والتصادم لهذه العناصر مرجع `Prop` إلى جانب `Collider` أو `Collision` من Unity. يفيدك ذلك عندما يدخل عنصر واحد أكثر من حيّز تشغيل في محتواك.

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

## أحداث البوابات

| الحدث | التوقيع |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## أحداث الشبكة

| الحدث | التوقيع | ملاحظات |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | يُطلق عندما يفيد تحديث معلومات خادم اللعبة بتغيّر مالك الجلسة (`GSInfoHandler.OnGSInfoUpdate`). يُرسل عبر `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. يقتصر إطلاقه على لحظة التغيّر، وفي البنية الحالية للعبة لا تُرجع `Networking.GetInstanceOwner()` لاعبًا فعليًا. لذلك يتعذّر على النص البرمجي معرفة المالك قبل أول تغيير. تجنّب استخدامه لاختيار صاحب سلطة التحكّم أو نقلها. تشرح صفحة [الشبكة](networking.md#authority-patterns) طريقة الاختيار اعتمادًا على أدنى معرّف شبكة. |
| `OnInputReady` | `void OnInputReady()` | يُطلق في كل إطار إدخال. يُرسل عبر `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. ينسخ المضيف `CVRInputStruct` الحالي إلى ذاكرة الضيف قبل إرسال الحدث. إذا استبدلت المدخلات بواسطة `CVRInput.Set*` داخل الحدث، فلن تقرأ اللعبة القيم البديلة إلا من الآلة الافتراضية للعالم. انظر [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | يُطلق فقط في الآلات الافتراضية للعوالم (`gameObject.scene.buildIndex == -1`). يُرسل عبر `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`، الذي يتلقّى وسيطًا واحدًا دون قائمة مكوّنات التشغيل التي تستخدمها الأحداث الأخرى. يمرّر موزّع الاستدعاءات في البيئة الضيفة الحدث على كل مكوّن تشغيل عرّف الدالة. |

عليك الاشتراك في `OnReceiveMessage` بنفسك، إذ لا يُكتشف هذا الحدث بالاسم.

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

يمرّر المضيف حمولات البيانات الواردة إلى دالة التصدير `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` في البيئة الضيفة (عبر `WasmVM.CallOnReceiveMessage`)، ويحوّل التعريف الوسيط ذلك إلى استدعاء للمفوّض أعلاه. تشرح صفحة [الشبكة](networking.md) بقية الآلية.

## الأحداث المحظورة صراحةً

الأحداث `OnServerInitialized()` و`OnConnectedToServer()` و`OnGUI()` و`OnApplicationQuit()` و`OnApplicationFocus(bool)` و`OnApplicationPause(bool)` لها تنفيذ صوري فارغ في `WasmScripting.WasmBehaviour` داخل `#if !CVR_SCRIPTING_ENVIRONMENT`. يصرّفها Unity، لكنها لا تُرسل وقت التشغيل، لذا لن يترتّب على تعريفها أي أثر. استخدم `OnEnable` و`OnDisable` و`OnDestroy` للتعامل مع دورة الحياة.

## ترتيب التنفيذ

### `[DefaultExecutionOrder]`

لا تغيّر هذه السمة توقيت تشغيل نصوصك البرمجية بالنسبة إلى Unity أو أنظمة CVR الأخرى. يرسل المضيف كل مرحلة تحديث وكل حدث لعبة يشمل الآلة الافتراضية في استدعاء واحد يحمل مراجع جميع مكوّنات التشغيل النشطة مأخوذة من مجموعة غير مرتّبة. لذا تحدّد بيئة التشغيل الضيفة ترتيب المكوّنات داخل الآلة الواحدة، وشيفرة تلك البيئة خارج نطاق المصادر المرجعية. إذا احتجت إلى تنفيذ عملين بترتيب محدّد، فاجعل مكوّن التشغيل الأول يستدعي الثاني مباشرةً.

### أحداث ما بعد المرحلة والمشاهد المحمّلة تحميلًا إضافيًا

يطبّق Unity ترتيب التنفيذ لكل مشهد على حدة. عند تحميل المشاهد تحميلًا إضافيًا، يكمل كل مشهد مرحلته قبل أن يبدأ المشهد التالي.

| الترتيب | المشهد | ما يُنفّذ |
| --- | --- | --- |
| 1 | مشهد العالم (النشط) | `FixedUpdate` ثم `Update` ثم `LateUpdate` |
| 2 | مشهد الشخصيات البعيدة والعناصر القابلة للاستدعاء والبوابات (محمّل تحميلًا إضافيًا) | `FixedUpdate` ثم `Update` ثم `LateUpdate` |
| 3 | الشخصية المحلية و`CVRFrameDriver` | يُطلق `FixedUpdate` حدث `PostFixedUpdate` لكل مشترك حسب ترتيب الاشتراك، ويُطلق `Update` حدث `PostUpdate`، ويُطلق `LateUpdate` حدث `PostLateUpdate` |

يفيدك هذا الترتيب عند قراءة الوضعية النهائية للاعب، لأن `PostLateUpdate` هو الحدث الوحيد الذي يأتي بعد تطبيق الحركة العكسية للشخصية المحلية والحركة العكسية عبر الشبكة معًا. وإذا أردت تعديل حالة مشتركة سيقرأها مشهد آخر في الإطار التالي، فاستخدم أحداث ما بعد المرحلة أيضًا.

لا تحتاج معظم النصوص البرمجية إلى مراعاة هذا الترتيب. إن احتجت إليه، فاقرأ [توثيق ترتيب التنفيذ في Unity](https://docs.unity3d.com/Manual/ExecutionOrder.html) إلى جانب هذا القسم.

## أحداث يعرّفها النص البرمجي ويمكن ربطها بالواجهة عبر UnityEvent

يمكن لأي دالة عامة في `WasmBehaviour` أن تكون هدفًا لاستدعاء دائم من نوع `UnityEvent` في Unity، مثل `Button.onClick` أو `Slider.onValueChanged`. عند البناء، يُعاد توصيل الاستدعاء الدائم إلى `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`، الذي يستدعي دالة تصدير من نوع `scripting_call_trigger_script_event*` (انظر [إعادة توصيل أحداث Unity](unity-events-rewiring.md)). يدعم هذا الربط أنواع الوسائط الآتية.

| النوع | دالة الضبط | دالة إطلاق الحدث |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

يتحوّل الاستدعاء الدائم الذي لا يتلقّى وسيطًا إلى `TriggerScriptEvent("Method")`.

## المصدر

| المصدر | المحتويات |
| --- | --- |
| `UnityEvents` | تعداد من نوع long يحمل السمة `[Flags]` وفيه 47 علمًا، بواقع بت واحد لكل حدث من Unity. |
| `GameEvents` | تعداد من نوع long يحمل السمة `[Flags]` وفيه 22 علمًا، بواقع بت واحد لكل حدث من أحداث لعبة CVR. |
| `ScriptEvent` | تعداد من نوع `int` بلا أعلام، يحتوي على القيم التي تُمرّر إلى `scripting_call_event`. تشغل أحداث Unity المعرّفات من 0 إلى 49، وتشغل أحداث اللعبة المعرّفات من 200 إلى 221. |
| `WasmRuntimeBehaviour` | استدعاءات راجعة من `MonoBehaviour` في Unity تُوجّه إلى الآلة الافتراضية. |
| `WasmVM` | `InitializeEvents`، ودوال `Call*` لكل حدث، و`CallGlobalOnPlayerEvent` و`CallOnReceiveMessage` و`CallOnWorldPermissionsChanged`. |

أصناف `*Forwarder` في `WasmScripting.Proxies` هي مكوّنات تمرير الأحداث من جهة المحرّك لأحداث Unity التسعة (`OnAnimatorIK` و`OnAnimatorMove` و`OnAudioFilterRead` و`OnCollisionStay` و`OnParticleCollision` و`OnRenderImage` و`OnRenderObject` و`OnTriggerStay` و`OnWillRenderObject`) التي يرفق لها `WasmRuntimeBehaviour` هذه المكوّنات عند الحاجة.

## صفحات ذات صلة

توضّح صفحة [دورة حياة بيئة التشغيل](runtime-lifecycle.md) أين تبحث الآلة الافتراضية عن دالة التصدير لكل حدث. وتشرح صفحة [الأذونات](permissions.md) لماذا قد يرمي استدعاء دالة مربوطة من داخل أي حدث استثناء `WasmAccessDeniedException`. لربط عناصر الواجهة بدوال النص البرمجي، راجع [إعادة توصيل أحداث Unity](unity-events-rewiring.md)، ولمعرفة تكلفة الاستدعاءات داخل دوال الأحداث، راجع [الأداء](performance.md).
