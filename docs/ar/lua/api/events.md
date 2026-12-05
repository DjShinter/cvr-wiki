---
title: "الأحداث"
description: "الاستدعاءات الراجعة في Lua التي تمرّرها أحداث MonoBehaviour في Unity وأحداث اللعبة في CVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

لمعالجة حدث، عرّف دالة عمومية تحمل اسمه، وستستدعيها اللعبة. تنقسم الأحداث إلى مجموعتين. تشمل أحداث اللعبة اللاعبين والشخصيات الافتراضية والاتصال بالجلسة والعناصر القابلة للاستدعاء والتبديل إلى وضع الواقع الافتراضي أو الخروج منه. يمرّر مكوّن `CVRLuaClientBehaviour` أحداث Unity ما دام نشطًا ومفعّلًا.

عرّف دوال الأحداث على أنها دوال عمومية. لا يستطيع نص برمجي آخر استدعاءها عبر `CallGlobalFunction`.

## اللعبة

### أحداث اللاعبين

| الحدث | الوصف |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(الوسائط: [Player](player-api#player)) | يُستدعى عند انضمام لاعب بعيد إلى الجلسة. |
| `OnPlayerLeft(remotePlayer)` <br>(الوسائط: [Player](player-api#player)) | يُستدعى عند مغادرة لاعب بعيد الجلسة. |

### أحداث الشخصيات الافتراضية

| الحدث | الوصف |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | يُستدعى عند تحميل الشخصية الافتراضية للاعب المحلي. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | يُستدعى عند إزالة الشخصية الافتراضية للاعب المحلي. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | يُستدعى عند تحميل الشخصية الافتراضية للاعب بعيد. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | يُستدعى عند إزالة الشخصية الافتراضية للاعب بعيد. |

:::note[Coming in public-nightly]
بدءًا من البنية 27128313 (2026-12-03)، تظلّ الشخصية البعيدة غير نشطة بينما تنتظر اللعبة استلام أول وضعية لمن يرتديها وإعدادات شخصيته الافتراضية. لا يقع الحدث `OnRemotePlayerAvatarLoaded` إلا بعد انتهاء الانتظار. إذا وصلت مجموعة كاملة من المعاملات المتزامنة أثناء الانتظار، تتحقق اللعبة من تطابقها مع تخطيط المزامنة للشخصية قبل وقوع الحدث، ولا تطبّقها إلا إذا تطابقت. لذا لا يكفي وقوع الحدث لمعرفة ما إذا كانت المعاملات قد تزامنت.
:::

### أحداث الجلسة

| الحدث | الوصف |
| --- | --- |
| `OnInstanceConnected()` | يُستدعى عند اتصالك بجلسة عبر الشبكة. |
| `OnInstanceDisconnected()` | يُستدعى عند قطع اتصالك بجلسة عبر الشبكة. |
| `OnInstanceConnectionLost()` | يُستدعى عند فقدان الاتصال بجلسة عبر الشبكة. |
| `OnInstanceConnectionRecovered()` | يُستدعى عند استعادة الاتصال بالجلسة. |

### أحداث العناصر القابلة للاستدعاء

| الحدث | الوصف |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(الوسائط: [Spawnable](spawnable-api#spawnable)، [Player](player-api#player)) | يُستدعى عند استدعاء العنصر. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(الوسائط: [Spawnable](spawnable-api#spawnable)، [Player](player-api#player)) | يُستدعى عند حذف عنصر قابل للاستدعاء. |

### أحداث تبديل وضع الواقع الافتراضي

| الحدث | الوصف |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | يُستدعى في الإطار الذي يسبق تهيئة أدوات تحميل XR. قد يفشل التبديل بعد ذلك. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | يُستدعى في الإطار الذي يلي تهيئة أدوات تحميل XR، ما يعني أن التبديل نجح. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | يُستدعى في الإطار الذي يلي فشل التبديل. |

## Unity

تصل معظم أحداث MonoBehaviour في Unity إلى نص Lua. عالجها بتعريف دوال تحمل الأسماء التالية.

### أحداث عامة

| الحدث | الوصف |
| --- | --- |
| `Awake()` | يُستدعى أثناء تحميل مثيل مفعّل من النص البرمجي. |
| `Start()` | يُستدعى في الإطار الذي يُفعّل فيه النص البرمجي، قبل أول استدعاء لأي دالة `Update`. |
| `Update()` | يُستدعى في كل إطار ما دام النص البرمجي مفعّلًا. |
| `FixedUpdate()` | يُستدعى لإجراء حسابات الفيزياء. |
| `LateUpdate()` | يُستدعى في كل إطار ما دام النص البرمجي مفعّلًا. |
| `OnEnable()` | يُستدعى عندما يصبح الكائن مفعّلًا ونشطًا. |
| `OnDisable()` | يُستدعى عند تعطيل النص البرمجي. |
| `OnDestroy()` | يُستدعى عند إزالة النص البرمجي. |

:::note
يضبط ChilloutVR قيمة `UnityEngine.Time.fixedDeltaTime` وفق معدل التحديث المستهدف، وهو معدل تحديث النظّارة في OpenXR ومعدل الإطارات المستهدف في الحالات الأخرى. ويقيّد المعدل ضمن نطاق من 30 Hz إلى 144 Hz، لذا يعتمد معدل تحديث الفيزياء على إعدادات اللاعب.
:::

### أحداث ذات ترتيب تنفيذ خاص

| الحدث | الوصف |
| --- | --- |
| `OnPostFixedUpdate()` | يعمل مثل `FixedUpdate()`، لكن يأتي دوره بعد تنفيذ سائر أحداث `FixedUpdate()` في Unity. |
| `OnPostUpdate()` | يعمل مثل `Update()`، لكن يأتي دوره بعد تنفيذ سائر أحداث `Update()` في Unity. |
| `OnPostLateUpdate()` | يعمل مثل `LateUpdate()`، لكن يأتي دوره بعد تنفيذ سائر أحداث `LateUpdate()` في Unity. |

### أحداث التصادم

| الحدث | الوصف |
| --- | --- |
| `OnCollisionEnter(collision)` | يُستدعى عندما يبدأ مكوّن Collider أو Rigidbody على هذا الكائن بملامسة مكوّن Collider أو Rigidbody آخر. |
| `OnCollisionStay(collision)` | يُستدعى مرةً في كل إطار لكل مكوّن Collider أو Rigidbody يلامس مكوّن Collider أو Rigidbody آخر. |
| `OnCollisionExit(collision)` | يُستدعى عندما يتوقف مكوّن Collider أو Rigidbody على هذا الكائن عن ملامسة مكوّن Collider أو Rigidbody آخر. |
| `OnCollisionEnter2D(collision)` | يُستدعى عندما يلامس مكوّن Collider قادم مكوّن Collider على هذا الكائن (الفيزياء ثنائية الأبعاد فقط). |
| `OnCollisionStay2D(collision)` | يُستدعى في كل إطار يظلّ فيه مكوّن Collider على كائن آخر ملامسًا لمكوّن Collider على هذا الكائن (الفيزياء ثنائية الأبعاد فقط). |
| `OnCollisionExit2D(collision)` | يُستدعى عندما يتوقّف مكوّن Collider على كائن آخر عن ملامسة مكوّن Collider على هذا الكائن (الفيزياء ثنائية الأبعاد فقط). |
| `OnControllerColliderHit(hit)` | يُستدعى عندما يصطدم مكوّن `CharacterController` على هذا الكائن بمكوّن Collider أثناء الحركة. |

### أحداث حيّز التشغيل

| الحدث | الوصف |
| --- | --- |
| `OnTriggerEnter(other)` | يُستدعى عندما يتصادم كائن GameObject مع كائن GameObject آخر. |
| `OnTriggerStay(other)` | يُستدعى مرةً في كل خطوة محاكاة فيزيائية لكل مكوّن Collider آخر يلامس حيّز التشغيل. |
| `OnTriggerExit(other)` | يُستدعى عندما يتوقّف مكوّن Collider الآخر عن ملامسة حيّز التشغيل. |
| `OnTriggerEnter2D(collision)` | يُستدعى عندما يدخل كائن آخر حيّز تشغيل يحدّده مكوّن Collider على هذا الكائن (الفيزياء ثنائية الأبعاد فقط). |
| `OnTriggerStay2D(collision)` | يُستدعى في كل إطار يكون فيه كائن آخر داخل حيّز تشغيل يحدّده مكوّن Collider على هذا الكائن (الفيزياء ثنائية الأبعاد فقط). |
| `OnTriggerExit2D(collision)` | يُستدعى عندما يغادر كائن آخر حيّز تشغيل يحدّده مكوّن Collider على هذا الكائن (الفيزياء ثنائية الأبعاد فقط). |

### أحداث الفأرة

| الحدث | الوصف |
| --- | --- |
| `OnMouseDown()` | يُستدعى عندما يضغط المستخدم زر الفأرة بينما يكون المؤشّر فوق مكوّن Collider. |
| `OnMouseDrag()` | يُستدعى ما دام المستخدم يضغط زر الفأرة بعد النقر فوق مكوّن Collider. |
| `OnMouseEnter()` | يُستدعى عندما يدخل مؤشّر الفأرة حدود مكوّن Collider. |
| `OnMouseExit()` | يُستدعى عندما يغادر مؤشّر الفأرة حدود مكوّن Collider. |
| `OnMouseOver()` | يُستدعى في كل إطار ما دام مؤشّر الفأرة فوق مكوّن Collider. |
| `OnMouseUp()` | يُستدعى عندما يحرّر المستخدم زر الفأرة. |
| `OnMouseUpAsButton()` | يُستدعى عند تحرير زر الفأرة فوق مكوّن Collider نفسه الذي كان المؤشّر فوقه عند الضغط. |

### أحداث التطبيق

| الحدث | الوصف |
| --- | --- |
| `OnApplicationQuit()` | يُستدعى قبل إغلاق التطبيق. |
| `OnApplicationPause(pause)` | يُستدعى عندما يتوقّف التطبيق مؤقتًا عند فقدان التركيز أو يستأنف العمل عند استعادته. |
| `OnApplicationFocus(focus)` | يُستدعى عندما تكتسب نافذة اللعبة التركيز أو تفقده. |

### أحداث Animator

| الحدث | الوصف |
| --- | --- |
| `OnAnimatorMove()` | يُستدعى عندما يحرّك مكوّن `Animator` الكائن. |
| `OnAnimatorIK(layerIndex)` | يُستدعى لضبط الحركة العكسية (IK) ضمن نظام الحركة. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | يُستدعى عند دخول حالة حركة تستخدم `StateMachineCallbackSender` من CCK، إذا كان المرسِل يشير إلى هذا النص البرمجي. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | يُستدعى عند الخروج من تلك الحالة. |

يعثر `StateMachineCallbackSender` على النص البرمجي المستقبِل باستخدام مسار نسبي إلى مكوّن Animator. على الشخصيات البعيدة والعناصر التي استدعاها لاعب آخر، لا يمرّر الاستدعاء الراجع إلا إذا كان الخيار `localOnly` معطّلًا.

### أحداث الجسيمات

| الحدث | الوصف |
| --- | --- |
| `OnParticleCollision(other)` | يُستدعى عندما يصطدم جسيم بمكوّن Collider. |
| `OnParticleSystemStopped()` | يُستدعى عند انتهاء عمر كل الجسيمات في النظام وتوقّف توليد جسيمات جديدة. |
| `OnParticleTrigger()` | يُستدعى عندما يستوفي أي جسيم في مكوّن Particle System الشروط المحدّدة في وحدة Trigger. |
| `OnParticleUpdateJobScheduled()` | يُستدعى عند جدولة مهمة التحديث المدمجة في مكوّن Particle System. |

### أحداث Transform

| الحدث | الوصف |
| --- | --- |
| `OnTransformParentChanged()` | يُستدعى عند تغيّر أصل مباشر أو غير مباشر لمكوّن Transform. |
| `OnTransformChildrenChanged()` | يُستدعى عند تغيّر قائمة العناصر الفرعية لمكوّن Transform. |
| `OnBeforeTransformParentChanged()` | يُستدعى قبل تغيّر أصل مكوّن Transform. |

### أحداث التصيير

| الحدث | الوصف |
| --- | --- |
| `OnBecameVisible()` | يُستدعى عندما يصبح مكوّن التصيير مرئيًا لأي كاميرا. |
| `OnBecameInvisible()` | يُستدعى عندما لا يعود مكوّن التصيير مرئيًا لأي كاميرا. |
| `OnWillRenderObject()` | يُستدعى لكل كاميرا ترى الكائن، بشرط ألا يكون من عناصر واجهة المستخدم. |
| `OnRenderObject()` | يُستدعى بعد أن تصيّر الكاميرا المشهد. |
| `OnPreCull()` | يُستدعى قبل أن تستبعد الكاميرا من المشهد العناصر التي لن تصيّرها. |
| `OnPreRender()` | يُستدعى قبل أن تصيّر الكاميرا المشهد. |
| `OnPostRender()` | يُستدعى بعد أن تنتهي الكاميرا من تصيير المشهد. |
| `OnRenderImage(source, destination)` | يُستدعى بعد أن تنتهي الكاميرا من التصيير، ويتيح لك تعديل صورتها النهائية. |
| `OnDrawRuntimeGizmos()` | يُستدعى عندما ترسم اللعبة العلامات المرئية في وقت التشغيل. لا تعمل دوال الرسم في [DebugAPI](./debug-api) إلا داخل هذا الحدث. |

### أحداث Canvas

| الحدث | الوصف |
| --- | --- |
| `OnCanvasGroupChanged()` | يُستدعى عند تغيّر مكوّن CanvasGroup. |
| `OnRectTransformRemoved()` | يُستدعى عند إزالة مكوّن RectTransform. |
| `OnRectTransformDimensionsChange()` | يُستدعى عند تغيّر أبعاد مكوّن RectTransform. |

### أحداث المفاصل

| الحدث | الوصف |
| --- | --- |
| `OnJointBreak(breakForce)` | يُستدعى عند انكسار مفصل متصل بكائن GameObject نفسه. |
| `OnJointBreak2D(joint)` | يُستدعى عند انكسار مكوّن `Joint2D` متصل بكائن GameObject نفسه. |
