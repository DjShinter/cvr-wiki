---
title: "الأحداث"
description: "دوال Lua التي تستدعيها اللعبة استجابةً لأحداث MonoBehaviour في Unity وأحداث ChilloutVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

إذا عرّف النص البرمجي دالة عمومية تحمل اسم حدث، تستدعي اللعبة تلك الدالة لمعالجته. وتشمل أحداث اللعبة اللاعبين والأفاتارات والاتصال بالجلسة والعناصر القابلة للاستدعاء والتبديل إلى وضع الواقع الافتراضي أو الخروج منه، أما المجموعة الثانية فهي أحداث Unity التي يمرّرها مكوّن `CVRLuaClientBehaviour` ما دام نشطًا ومفعّلًا.

يشترط أن تكون دوال الأحداث عمومية، ومع ذلك لا يمكن لنص برمجي آخر استدعاؤها عبر `CallGlobalFunction`.

## أحداث اللعبة [#game]

### أحداث اللاعبين [#player-events]

| الحدث | الوصف |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(الوسائط: [Player](player-api#player)) | عند انضمام لاعب بعيد إلى الجلسة. |
| `OnPlayerLeft(remotePlayer)` <br>(الوسائط: [Player](player-api#player)) | عند مغادرة لاعب بعيد للجلسة. |

### أحداث الأفاتارات [#avatar-events]

| الحدث | الوصف |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | عند اكتمال تحميل أفاتار اللاعب المحلي. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | عند إزالة أفاتار اللاعب المحلي. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | عند اكتمال تحميل أفاتار لاعب بعيد. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | عند إزالة أفاتار لاعب بعيد. |

:::note[قريبًا في public-nightly]
بدءًا من النسخة 27128313 (2026-12-03)، يظلّ أفاتار اللاعب البعيد غير نشط ما دامت اللعبة تنتظر أول وضعية لذلك اللاعب وإعدادات أفاتاره، ولا تُطلق اللعبة الحدث `OnRemotePlayerAvatarLoaded` إلا بعد انتهاء الانتظار. وإذا وصلت عبر المزامنة مجموعة كاملة من المعاملات خلال تلك الفترة، قارنتها اللعبة بتخطيط مزامنة الأفاتار قبل إطلاق الحدث ولم تطبّقها إلا إذا طابقت التخطيط. لذا لا يكفي إطلاق الحدث للاستدلال على أن المعاملات قد تزامنت.
:::

### أحداث الجلسة [#instances-events]

| الحدث | الوصف |
| --- | --- |
| `OnInstanceConnected()` | عندما يتّصل العميل بجلسة عبر الشبكة. |
| `OnInstanceDisconnected()` | عندما يقطع العميل اتصاله بجلسة عبر الشبكة. |
| `OnInstanceConnectionLost()` | عندما يفقد العميل الاتصال بجلسة عبر الشبكة. |
| `OnInstanceConnectionRecovered()` | عندما يستعيد العميل اتصاله بالجلسة. |

### أحداث العناصر القابلة للاستدعاء [#spawnable-events]

| الحدث | الوصف |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(الوسائط: [Spawnable](spawnable-api#spawnable)، [Player](player-api#player)) | عند استدعاء عنصر قابل للاستدعاء. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(الوسائط: [Spawnable](spawnable-api#spawnable)، [Player](player-api#player)) | عند حذف العنصر القابل للاستدعاء. |

### أحداث تبديل وضع الواقع الافتراضي [#vr-mode-switch-events]

| الحدث | الوصف |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | في الإطار السابق لتهيئة أدوات تحميل XR، حين يظلّ التبديل عرضة للفشل. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | في الإطار التالي لتهيئة أدوات تحميل XR، وهو ما يدلّ على نجاح التبديل. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | في الإطار التالي لفشل التبديل. |

## أحداث Unity [#unity]

يمرّر المكوّن معظم أحداث MonoBehaviour في Unity إلى نص Lua، ويتطلّب التعامل معها تعريف دوال بالأسماء الواردة أدناه.

### أحداث عامة [#general-events]

| الحدث | الوصف |
| --- | --- |
| `Awake()` | أثناء تحميل مثيل مفعّل من النص البرمجي. |
| `Start()` | في إطار تفعيل النص البرمجي وقبل استدعاء أي دالة `Update` للمرة الأولى. |
| `Update()` | في كل إطار ما دام النص البرمجي مفعّلًا. |
| `FixedUpdate()` | عند إجراء حسابات الفيزياء. |
| `LateUpdate()` | في كل إطار ما دام النص البرمجي مفعّلًا. |
| `OnEnable()` | عندما يصبح الكائن مفعّلًا ونشطًا. |
| `OnDisable()` | عند تعطيل النص البرمجي. |
| `OnDestroy()` | عند إزالة النص البرمجي. |

:::note
يضبط ChilloutVR قيمة `UnityEngine.Time.fixedDeltaTime` استنادًا إلى معدل تحديث النظّارة في OpenXR أو معدل الإطارات المستهدف في الحالات الأخرى، بعد حصر المعدل بين 30 و144 هرتز. ولهذا يتوقّف معدل تحديث الفيزياء على إعدادات اللاعب.
:::

### أحداث بترتيب تنفيذ خاص [#special-execution-order-events]

| الحدث | الوصف |
| --- | --- |
| `OnPostFixedUpdate()` | يؤدّي وظيفة `FixedUpdate()`، ويأتي في ترتيب التنفيذ بعد جميع أحداث `FixedUpdate()` الأخرى في Unity. |
| `OnPostUpdate()` | يؤدّي وظيفة `Update()`، ويأتي في ترتيب التنفيذ بعد جميع أحداث `Update()` الأخرى في Unity. |
| `OnPostLateUpdate()` | يؤدّي وظيفة `LateUpdate()`، ويأتي في ترتيب التنفيذ بعد جميع أحداث `LateUpdate()` الأخرى في Unity. |

### أحداث التصادم [#collision-events]

| الحدث | الوصف |
| --- | --- |
| `OnCollisionEnter(collision)` | عندما يبدأ مكوّن Collider أو Rigidbody على هذا الكائن بملامسة مكوّن آخر من أيٍّ من النوعين. |
| `OnCollisionStay(collision)` | مرة واحدة في كل إطار لكل مكوّن Collider أو Rigidbody يظلّ ملامسًا لمكوّن آخر من أيٍّ من النوعين. |
| `OnCollisionExit(collision)` | عندما ينقطع التلامس بين مكوّن Collider أو Rigidbody على هذا الكائن ومكوّن آخر من أيٍّ من النوعين. |
| `OnCollisionEnter2D(collision)` | عند بدء التلامس بين مكوّن Collider على كائن آخر ومكوّن Collider على هذا الكائن، في الفيزياء ثنائية الأبعاد فقط. |
| `OnCollisionStay2D(collision)` | في كل إطار يستمرّ فيه التلامس بين مكوّن Collider على كائن آخر ومكوّن Collider على هذا الكائن، في الفيزياء ثنائية الأبعاد فقط. |
| `OnCollisionExit2D(collision)` | عند انتهاء التلامس بين مكوّن Collider على كائن آخر ومكوّن Collider على هذا الكائن، في الفيزياء ثنائية الأبعاد فقط. |
| `OnControllerColliderHit(hit)` | عندما يصطدم مكوّن `CharacterController` على هذا الكائن بمكوّن Collider أثناء الحركة. |

### أحداث حيّز التشغيل [#trigger-events]

| الحدث | الوصف |
| --- | --- |
| `OnTriggerEnter(other)` | عند تصادم GameObject مع آخر. |
| `OnTriggerStay(other)` | مرة واحدة في كل تحديث للفيزياء لكل مكوّن Collider آخر يظلّ على تماسّ مع حيّز التشغيل. |
| `OnTriggerExit(other)` | عند انتهاء تماسّ مكوّن Collider الآخر مع حيّز التشغيل. |
| `OnTriggerEnter2D(collision)` | عند دخول كائن آخر حيّز التشغيل الذي يحدّده مكوّن Collider المثبّت على هذا الكائن، في الفيزياء ثنائية الأبعاد فقط. |
| `OnTriggerStay2D(collision)` | في كل إطار يبقى فيه كائن آخر داخل حيّز التشغيل الذي يحدّده مكوّن Collider المثبّت على هذا الكائن، في الفيزياء ثنائية الأبعاد فقط. |
| `OnTriggerExit2D(collision)` | عند خروج كائن آخر من حيّز التشغيل الذي يحدّده مكوّن Collider المثبّت على هذا الكائن، في الفيزياء ثنائية الأبعاد فقط. |

### أحداث الفأرة [#mouse-events]

| الحدث | الوصف |
| --- | --- |
| `OnMouseDown()` | عند الضغط على زر الفأرة فيما يشير المؤشّر إلى مكوّن Collider. |
| `OnMouseDrag()` | ما دام زر الفأرة مضغوطًا بعد النقر على مكوّن Collider. |
| `OnMouseEnter()` | عند دخول مؤشّر الفأرة حدود مكوّن Collider. |
| `OnMouseExit()` | عند خروج مؤشّر الفأرة من حدود مكوّن Collider. |
| `OnMouseOver()` | في كل إطار يبقى فيه مؤشّر الفأرة ضمن حدود مكوّن Collider. |
| `OnMouseUp()` | عند إفلات زر الفأرة. |
| `OnMouseUpAsButton()` | عند إفلات زر الفأرة فيما يشير المؤشّر إلى مكوّن Collider نفسه الذي كان يشير إليه عند الضغط. |

### أحداث التطبيق [#application-events]

| الحدث | الوصف |
| --- | --- |
| `OnApplicationQuit()` | قبل إغلاق التطبيق. |
| `OnApplicationPause(pause)` | عندما يتوقّف التطبيق مؤقتًا لفقدان التركيز أو يستأنف عمله عند استعادته. |
| `OnApplicationFocus(focus)` | عندما ينتقل التركيز إلى نافذة اللعبة أو ينتقل منها. |

### أحداث Animator [#animator-events]

| الحدث | الوصف |
| --- | --- |
| `OnAnimatorMove()` | عندما يحرّك مكوّن `Animator` الكائن. |
| `OnAnimatorIK(layerIndex)` | عند إعداد الحركيات العكسية (IK) للحركة. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | عند دخول مكوّن Animator في حالة حركة تستخدم `StateMachineCallbackSender` من CCK، بشرط أن يشير المرسِل إلى هذا النص البرمجي. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | عند الخروج من الحالة نفسها. |

يحدّد `StateMachineCallbackSender` النص البرمجي المستقبِل بمسار نسبي يبدأ من مكوّن Animator. وإذا كان المرسِل على أفاتار لاعب بعيد أو على عنصر استدعاه لاعب آخر، فلا يمرّر الاستدعاء الراجع إلا عند تعطيل الخيار `localOnly`.

### أحداث الجسيمات [#particle-events]

| الحدث | الوصف |
| --- | --- |
| `OnParticleCollision(other)` | عند اصطدام جسيم بمكوّن Collider. |
| `OnParticleSystemStopped()` | عندما تنتهي أعمار جميع الجسيمات في النظام ولا يعود يولّد أي جسيمات جديدة. |
| `OnParticleTrigger()` | عندما يستوفي جسيم واحد على الأقل في مكوّن Particle System الشروط المحدّدة في وحدة Trigger. |
| `OnParticleUpdateJobScheduled()` | عند جدولة مهمة التحديث المدمجة في مكوّن Particle System. |

### أحداث مكوّن Transform [#transform-events]

| الحدث | الوصف |
| --- | --- |
| `OnTransformParentChanged()` | عند تغيّر كائن أصل لمكوّن Transform، سواء أكان أصلًا مباشرًا أم غير مباشر. |
| `OnTransformChildrenChanged()` | عند تغيّر قائمة الكائنات الفرعية لمكوّن Transform. |
| `OnBeforeTransformParentChanged()` | قبل تغيّر الكائن الأصل لمكوّن Transform. |

### أحداث التصيير [#rendering-events]

| الحدث | الوصف |
| --- | --- |
| `OnBecameVisible()` | عندما يصبح مكوّن التصيير مرئيًا لإحدى الكاميرات. |
| `OnBecameInvisible()` | حين لا يبقى مكوّن التصيير مرئيًا لأي كاميرا. |
| `OnWillRenderObject()` | لكل كاميرا يظهر لها الكائن، بشرط ألّا يكون الكائن عنصرًا من واجهة المستخدم. |
| `OnRenderObject()` | بعد تصيير الكاميرا للمشهد. |
| `OnPreCull()` | قبل أن تحدّد الكاميرا عناصر المشهد التي ستستبعدها من التصيير. |
| `OnPreRender()` | قبل أن تبدأ الكاميرا تصيير المشهد. |
| `OnPostRender()` | بعد انتهاء الكاميرا من تصيير المشهد. |
| `OnRenderImage(source, destination)` | بعد انتهاء الكاميرا من التصيير، مع إمكانية تعديل صورتها النهائية. |
| `OnDrawRuntimeGizmos()` | عندما ترسم اللعبة العلامات المرئية في وقت التشغيل، وهو الموضع الوحيد الذي تعمل فيه دوال الرسم في [DebugAPI](./debug-api). |

### أحداث مكوّن Canvas [#canvas-events]

| الحدث | الوصف |
| --- | --- |
| `OnCanvasGroupChanged()` | عند حدوث تغيير في مكوّن CanvasGroup. |
| `OnRectTransformRemoved()` | عند إزالة مكوّن RectTransform. |
| `OnRectTransformDimensionsChange()` | عند تغيّر أبعاد مكوّن RectTransform. |

### أحداث المفاصل [#joint-events]

| الحدث | الوصف |
| --- | --- |
| `OnJointBreak(breakForce)` | عند انكسار مفصل متصل بـ GameObject نفسه. |
| `OnJointBreak2D(joint)` | عند انكسار مكوّن `Joint2D` متصل بـ GameObject نفسه. |
