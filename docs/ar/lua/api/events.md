---
title: "الأحداث"
description: "الدوال التي تستدعيها اللعبة في نصوص Lua في ChilloutVR، بما فيها أحداث Unity وأحداث اللعبة، وتوقيت تنفيذها ومهلها وما يحدث عند وقوع خطأ فيها."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

لمعالجة حدث، تُعرّف دالة عمومية تحمل اسم الحدث، فتستدعيها اللعبة عند وقوعه. تنقسم الأحداث إلى مجموعتين، أحداث Unity مثل `Start` و`Update` والاستدعاءات الراجعة للتصادم وحيّز التشغيل، وهي صادرة من مكوّن `CVR Lua ClientBehaviour` نفسه، وأحداث اللعبة التي تخصّ اللاعبين والأفاتارات والعناصر القابلة للاستدعاء والاتصال بالجلسة والتبديل بين أوضاع الواقع الافتراضي.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## تعرّف اللعبة على دوال الأحداث [#how-the-game-finds-your-functions]

تفحص اللعبة الدوال العمومية للنص البرمجي مرة واحدة فور انتهاء تنفيذ الشيفرة الموجودة في المستوى الأعلى منه. ولا تستدعي إلا دوال الأحداث الموجودة في تلك اللحظة، لذا تُعرّف هذه الدوال في المستوى الأعلى من الملف. وأي دالة حدث لم تكن موجودة عند انتهاء تنفيذ تلك الشيفرة، مثل دالة تُعرّف داخل `Start`، لن تُستدعى أبدًا. يجب أن تكون دوال الأحداث عمومية، فلا تُستدعى دالة معرّفة بصيغة `local function Update()`.

تُنفّذ معظم الأحداث فقط ما دام المكوّن نشطًا ومفعّلًا. أما `Awake` و`Start` و`OnEnable` و`OnDisable` و`OnDestroy` و`OnApplicationQuit` فتتبع قواعد Unity المعتادة. وإذا كان GameObject غير نشط عند التحميل، فلا يُنفّذ النص البرمجي عليه إطلاقًا، حتى شيفرته في المستوى الأعلى، إلى أن يُفعّل الكائن للمرة الأولى.

تمرّر أحداث كثيرة في Unity كائنات من Unity، مثل `Collider` في `OnTriggerEnter` أو `Collision` في `OnCollisionEnter`. ولكي تصل هذه الكائنات إلى الدالة، يلزم تحميل الوحدة التي تنتمي إليها أنواعها، وذلك عادةً بوضع `UnityEngine = require("UnityEngine")` في مطلع النص البرمجي.

تبدأ أحداث اللعبة بالوصول عند تنفيذ دالة `Start` الخاصة بالمكوّن. لا يُطلق الحدث `OnPlayerJoined` للاعبين الموجودين في الجلسة قبل تلك اللحظة، لذا يمكن قراءة `PlayerAPI.RemotePlayers` داخل `Start` عند الحاجة إلى قائمة تشمل الجميع.

لا يمكن لنص برمجي آخر استدعاء دوال الأحداث عبر `CallGlobalFunction`، إذ تؤدّي محاولة ذلك إلى إيقاف النص المستهدَف بخطأ، كما تشرح صفحة [مكوّن تشغيل Lua](./lua-behaviour#methods).

يمكن أيضًا لمكوّن CVR Interactable في عالم أو عنصر قابل للاستدعاء استدعاء الدوال. يُضاف إجراء Lua Function Call، ثم يُسحب GameObject الذي يحمل مكوّن `CVR Lua ClientBehaviour` إلى حقل Lua Behaviour، ويُكتب اسم الدالة في Global Function Name. تستدعي اللعبة تلك الدالة العمومية دون وسائط وبمهلة قدرها ثانية واحدة مثل الأحداث. وإذا لم يعرّف النص البرمجي الاسم فلا يحدث شيء، أما إذا كان الاسم لدالة حدث معرّفة فيه، فيتوقّف النص مع الخطأ `... is a Game Event function, and can't be manually called!`. تسرد صفحة [CVR Interactable](/cck/components/cvr-interactable) المشغّلات التي يمكنها تنفيذ هذا الإجراء.

## ترتيب بدء التشغيل [#startup-order]

1. تُنفّذ الشيفرة الموجودة في المستوى الأعلى من النص البرمجي قبل وصول أول حدث إليه مباشرةً (عادةً `Awake` عند تفعيل الكائن). ضع استدعاءات `require` والثوابت وتعريفات الدوال في هذا المستوى.
2. تُنفّذ `Awake`، ثم `OnEnable`، ثم `Start`.
3. تُنفّذ `Update` و`LateUpdate` و`FixedUpdate` في كل إطار أو خطوة محاكاة فيزيائية بحسب الدالة، ما دام المكوّن مفعّلًا، وتصل الأحداث الأخرى عند وقوعها.
4. تُنفّذ `OnDisable` و`OnDestroy` عند تعطيل الكائن أو إلغاء تحميل المحتوى.

## المهل الزمنية [#time-limits]

| الشيفرة | المهلة |
| --- | --- |
| شيفرة المستوى الأعلى من النص البرمجي | 5 ثوانٍ |
| كل استدعاء لحدث، مثل استدعاء واحد لدالة `Update` | ثانية واحدة |
| كل استدعاء لدالة `CallGlobalFunction` | ثانية واحدة |

إذا تجاوز تنفيذ الشيفرة المهلة، تتوقّف مع الخطأ `Method <name> took too long to execute.` (ويظهر `RunScript` في موضع الاسم لشيفرة المستوى الأعلى)، وتسري القواعد الواردة في القسم التالي. المهلة كافية للنصوص البرمجية المعتادة، ولا تُستنفد إلا بحلقة لا تنتهي أو بمهمة كبيرة جدًا في إطار واحد. يمكن توزيع المهام الكبيرة على عدة إطارات.

## أخطاء وقت التشغيل [#when-something-goes-wrong]

يؤدّي وقوع خطأ في Lua أثناء تنفيذ حدث إلى إيقاف النص البرمجي نهائيًا. يشمل ذلك الاستدعاءات المرفوضة، ومحاولة استدعاء قيمة `nil`، واستدعاء `error(...)`، وفشل `assert`، وتجاوز المهلة. تسجّل اللعبة `Script Runtime Exception (Deferred): ` متبوعةً بالرسالة ورقم السطر، وتعطّل المكوّن ولا تستدعي أي دالة في النص مجددًا. لا يمكن للنصوص البرمجية التقاط الأخطاء لأن `pcall` و`xpcall` غير متاحتين. يظلّ النص متوقّفًا حتى يُحمّل المحتوى من جديد بإعادة استدعاء العنصر أو إعادة تحميل الأفاتار أو الانضمام إلى العالم مجددًا.

يُسجّل الخطأ في شيفرة المستوى الأعلى بصيغة `Script Runtime Exception: ...`، أو بصيغة `Syntax Error: ...` إذا تعذّر تحليل الشيفرة نحويًا. عند وقوع خطأ نحوي، لا يُنفّذ أي جزء من النص البرمجي. أما عند وقوع خطأ في وقت التشغيل، فيتوقّف تنفيذ شيفرة المستوى الأعلى عند سطر الخطأ. وتظلّ الدوال المعرّفة قبله قابلة للاستدعاء استجابةً للأحداث، في حين لا يكون لما بعده وجود.

لا تظهر للاعبين رسالة عند توقّف النص البرمجي. ويمكن العثور على الخطأ في `Player.log` في سطر يبدأ بـ `[Lua]`، وفي وحدة تحكّم Lua في القائمة الرئيسية للعبة. لذا يفيد فحص أحدهما عندما يبدو أن النص البرمجي لا يفعل شيئًا.

## أحداث اللعبة [#game]

### أحداث اللاعبين [#player-events]

| الحدث | الوصف |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (الوسائط: [Player](player-api#player)) | يُستدعى عند انضمام لاعب بعيد إلى الجلسة. |
| `OnPlayerLeft(remotePlayer)` (الوسائط: [Player](player-api#player)) | يُستدعى عند مغادرة لاعب بعيد للجلسة. |

### أحداث الأفاتارات [#avatar-events]

| الحدث | الوصف |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | يُستدعى عند تحميل أفاتار اللاعب المحلي. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | يُستدعى عند إزالة أفاتار اللاعب المحلي. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | يُستدعى عند تحميل أفاتار لاعب بعيد. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (الوسائط: [Avatar](avatar-api#avatar)، [Player](player-api#player)) | يُستدعى عند إزالة أفاتار لاعب بعيد. |

تُطلق هذه الأحداث الأربعة للأفاتارات الفعلية فقط. ولا تُطلقها نسخة [Lookalike](/avatars/lookalikes) أو المجسّم البديل الذي يمثّل اللاعب أثناء تحميل أفاتاره أو عند حظره أو تعذّر تحميله لدى العميل. لذا لا يصل حدث التحميل إلى العميل إذا لم يُحمّل الأفاتار لديه قط. قبل الإصدار 2026.6.0، كانت اللعبة تطلق هذه الأحداث أيضًا للمجسّم الذي يظهر بدلًا من الأفاتار المحظور أو الذي تعذّر تحميله. ويظلّ أفاتار اللاعب البعيد الذي تخفيه اللعبة بسبب المسافة أو الحدّ الأقصى لعدد الأفاتارات المعروضة محسوبًا ضمن الأفاتارات المحمّلة حتى يبقى مخفيًا مدة 60 ثانية (القيمة الافتراضية). بعدها تلغي اللعبة تحميله وتطلق `OnRemotePlayerAvatarClear`، ثم تطلق `OnRemotePlayerAvatarLoaded` مجددًا بعد إظهاره واكتمال إعادة تحميله.

عندما ينتظر أفاتار لاعب بعيد وصول أول وضعية للاعب وإعدادات أفاتاره، يبقى غير نشط طوال فترة الانتظار. ولا تُطلق اللعبة `OnRemotePlayerAvatarLoaded` إلا عند انتهائها. وإذا وصلت مجموعة كاملة من المعاملات المتزامنة أثناء الانتظار، تتحقّق اللعبة من مطابقتها لتخطيط الأفاتار قبل تنفيذ الحدث، ولا تطبّقها إلا إذا تطابقت معه. لذلك لا يدلّ الحدث على نجاح مزامنة المعاملات.

### أحداث الجلسة [#instances-events]

| الحدث | الوصف |
| --- | --- |
| `OnInstanceConnected()` | عند اتصال العميل بجلسة عبر الشبكة. |
| `OnInstanceDisconnected()` | عند قطع العميل اتصاله بجلسة عبر الشبكة. |
| `OnInstanceConnectionLost()` | عند فقدان العميل الاتصال بجلسة عبر الشبكة. |
| `OnInstanceConnectionRecovered()` | عند استعادة الاتصال بالجلسة. |

### أحداث العناصر القابلة للاستدعاء [#spawnable-events]

| الحدث | الوصف |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (الوسائط: [Spawnable](spawnable-api#spawnable)، [Player](player-api#player)) | عند استدعاء عنصر قابل للاستدعاء. |
| `OnSpawnableDestroyed(spawnable, spawner)` (الوسائط: [Spawnable](spawnable-api#spawnable)، [Player](player-api#player)) | عند حذف عنصر قابل للاستدعاء. |

### أحداث تبديل وضع الواقع الافتراضي [#vr-mode-switch-events]

| الحدث | الوصف |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | في الإطار السابق لبدء التبديل بين وضع سطح المكتب والواقع الافتراضي. وقد يفشل التبديل بعد ذلك. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | في الإطار التالي لنجاح التبديل. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | في الإطار التالي لفشل التبديل. |

## أحداث Unity [#unity]

يمرّر المكوّن رسائل `MonoBehaviour` في Unity إلى النص البرمجي بالأسماء نفسها.

### أحداث عامة [#general-events]

| الحدث | الوصف |
| --- | --- |
| `Awake()` | يُستدعى مرة واحدة عند تحميل مثيل النص البرمجي. |
| `Start()` | يُستدعى مرة واحدة قبل أول استدعاء لدالة `Update`. |
| `Update()` | يُستدعى في كل إطار. |
| `FixedUpdate()` | يُستدعى عند كل خطوة محاكاة فيزيائية. |
| `LateUpdate()` | يُستدعى في كل إطار بعد جميع استدعاءات `Update`. |
| `OnEnable()` | يُستدعى عندما يصبح المكوّن مفعّلًا ونشطًا. |
| `OnDisable()` | يُستدعى عند تعطيل المكوّن. |
| `OnDestroy()` | يُستدعى عند إزالة المكوّن، كما يحدث عند إلغاء تحميل المحتوى. |

:::note
يضبط ChilloutVR معدل تحديث الفيزياء حسب معدل تحديث النظّارة في الواقع الافتراضي أو معدل الإطارات المستهدف في وضع سطح المكتب، ضمن نطاق من 30 إلى 144 هرتز، ويخفّضه عند بطء الإطارات. لذلك يختلف معدل تنفيذ `FixedUpdate` من لاعب إلى آخر، ويُراعى الضرب في قيمة `UnityEngine.Time.fixedDeltaTime` بدل افتراض مدة ثابتة للخطوة.
:::

### أحداث ذات ترتيب تنفيذ خاص [#special-execution-order-events]

| الحدث | الوصف |
| --- | --- |
| `OnPostFixedUpdate()` | مماثل لـ `FixedUpdate()`، لكنه يُنفّذ بعد جميع استدعاءات `FixedUpdate()` الأخرى في الإطار. |
| `OnPostUpdate()` | مماثل لـ `Update()`، لكنه يُنفّذ بعد جميع استدعاءات `Update()` الأخرى في الإطار. |
| `OnPostLateUpdate()` | مماثل لـ `LateUpdate()`، لكنه يُنفّذ بعد جميع استدعاءات `LateUpdate()` الأخرى في الإطار. |

### أحداث التصادم [#collision-events]

| الحدث | الوصف |
| --- | --- |
| `OnCollisionEnter(collision)` | عندما يبدأ مكوّن Collider أو Rigidbody هذا بملامسة مكوّن آخر من أحد النوعين. |
| `OnCollisionStay(collision)` | يُستدعى في كل خطوة محاكاة فيزيائية يستمرّ فيها التلامس. |
| `OnCollisionExit(collision)` | عند انتهاء التلامس. |
| `OnCollisionEnter2D(collision)` | نظير `OnCollisionEnter` للفيزياء ثنائية الأبعاد. |
| `OnCollisionStay2D(collision)` | نظير `OnCollisionStay` للفيزياء ثنائية الأبعاد. |
| `OnCollisionExit2D(collision)` | نظير `OnCollisionExit` للفيزياء ثنائية الأبعاد. |
| `OnControllerColliderHit(hit)` | لا يمكن استخدامه من Lua في نسخة اللعبة الحالية. يتعذّر على اللعبة تمرير بيانات الاصطدام إلى Lua، لذا يؤدّي تعريف هذه الدالة إلى إيقاف النص البرمجي عند أول اصطدام لمكوّن `CharacterController` على هذا الكائن بمكوّن Collider. |

### أحداث حيّز التشغيل [#trigger-events]

| الحدث | الوصف |
| --- | --- |
| `OnTriggerEnter(other)` | عند دخول مكوّن Collider إلى حيّز التشغيل هذا. |
| `OnTriggerStay(other)` | يُستدعى في كل خطوة محاكاة فيزيائية لكل مكوّن Collider داخل الحيّز. |
| `OnTriggerExit(other)` | عند خروج مكوّن Collider من هذا الحيّز. |
| `OnTriggerEnter2D(collision)` | نظير `OnTriggerEnter` للفيزياء ثنائية الأبعاد. |
| `OnTriggerStay2D(collision)` | نظير `OnTriggerStay` للفيزياء ثنائية الأبعاد. |
| `OnTriggerExit2D(collision)` | نظير `OnTriggerExit` للفيزياء ثنائية الأبعاد. |

### أحداث الفأرة [#mouse-events]

| الحدث | الوصف |
| --- | --- |
| `OnMouseDown()` | عند الضغط على زر الفأرة والمؤشّر فوق مكوّن Collider. |
| `OnMouseDrag()` | أثناء استمرار الضغط على زر الفأرة بعد الضغط عليه فوق مكوّن Collider. |
| `OnMouseEnter()` | عند دخول مؤشّر الفأرة في نطاق مكوّن Collider. |
| `OnMouseExit()` | عند خروج مؤشّر الفأرة من نطاق مكوّن Collider. |
| `OnMouseOver()` | يُستدعى في كل إطار يكون فيه مؤشّر الفأرة فوق مكوّن Collider. |
| `OnMouseUp()` | عند إفلات زر الفأرة. |
| `OnMouseUpAsButton()` | عند إفلات زر الفأرة فوق مكوّن Collider نفسه الذي كان المؤشّر فوقه عند الضغط على الزرّ. |

### أحداث التطبيق [#application-events]

| الحدث | الوصف |
| --- | --- |
| `OnApplicationQuit()` | يُستدعى قبل الخروج من اللعبة. |
| `OnApplicationPause(pause)` | عند توقّف اللعبة مؤقتًا أو استئنافها العمل. |
| `OnApplicationFocus(focus)` | عند اكتساب نافذة اللعبة التركيز أو فقدانه. |

### أحداث Animator [#animator-events]

| الحدث | الوصف |
| --- | --- |
| `OnAnimatorMove()` | يُستدعى عند حدوث حركة في مكوّن `Animator`. |
| `OnAnimatorIK(layerIndex)` | يُستدعى عندما يهيّئ مكوّن `Animator` الحركيات العكسية (IK). |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | عند الدخول في حالة حركة لها سلوك `StateMachineCallbackSender` من CCK يشير إلى هذا النص البرمجي. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | عند الخروج من تلك الحالة. |

يعثر `StateMachineCallbackSender` على النص البرمجي المستقبِل عبر مسار نسبي إلى مكوّن Animator. وفي أفاتارات اللاعبين البعيدين والعناصر التي استدعاها لاعب آخر، لا يمرّر الاستدعاء الراجع إلا إذا كان خيار `localOnly` معطّلًا.

### أحداث الجسيمات [#particle-events]

| الحدث | الوصف |
| --- | --- |
| `OnParticleCollision(other)` | عند اصطدام جسيم بمكوّن Collider. |
| `OnParticleSystemStopped()` | عند انتهاء عمر جميع جسيمات النظام وعدم توليد أي جسيمات جديدة بعد ذلك. |
| `OnParticleTrigger()` | عندما تستوفي الجسيمات شروط وحدة Trigger. |
| `OnParticleUpdateJobScheduled()` | عند اكتمال جدولة مهمة تحديث نظام الجسيمات. |

### أحداث Transform [#transform-events]

| الحدث | الوصف |
| --- | --- |
| `OnTransformParentChanged()` | عند تغيّر كائن يعلو مكوّن Transform في التسلسل الهرمي، سواء مباشرةً أم بصورة غير مباشرة. |
| `OnTransformChildrenChanged()` | عند تغيّر قائمة الكائنات الفرعية. |
| `OnBeforeTransformParentChanged()` | يُستدعى قبل تغيير الكائن الأعلى مباشرةً. |

### أحداث التصيير [#rendering-events]

| الحدث | الوصف |
| --- | --- |
| `OnBecameVisible()` | عندما يصبح مكوّن التصيير مرئيًا لإحدى الكاميرات. |
| `OnBecameInvisible()` | عندما يصبح مكوّن التصيير غير مرئي لأي كاميرا. |
| `OnWillRenderObject()` | يُستدعى لكل كاميرا تصيّر الكائن. |
| `OnRenderObject()` | يُستدعى بعد تصيير إحدى الكاميرات للمشهد. |
| `OnPreCull()` | يُستدعى قبل أن تحدّد الكاميرا ما ستستبعده من تصيير المشهد. |
| `OnPreRender()` | يُستدعى قبل أن تصيّر الكاميرا المشهد. |
| `OnPostRender()` | يُستدعى بعد انتهاء الكاميرا من التصيير. |
| `OnRenderImage(source, destination)` | يُستدعى بعد انتهاء الكاميرا من التصيير، مع تمرير نسيجي التصيير للمصدر والوجهة. |
| `OnDrawRuntimeGizmos()` | يُستدعى عندما ترسم اللعبة العلامات المرئية في وقت التشغيل. ولا تعمل استدعاءات الرسم في [DebugAPI](./debug-api) إلا داخل هذه الدالة. |

### أحداث Canvas [#canvas-events]

| الحدث | الوصف |
| --- | --- |
| `OnCanvasGroupChanged()` | عند تغيّر مكوّن `CanvasGroup`. |
| `OnRectTransformRemoved()` | عند إزالة مكوّن `RectTransform`. |
| `OnRectTransformDimensionsChange()` | عند تغيّر حجم مكوّن `RectTransform`. |

### أحداث المفاصل [#joint-events]

| الحدث | الوصف |
| --- | --- |
| `OnJointBreak(breakForce)` | عند انكسار مفصل على GameObject نفسه. |
| `OnJointBreak2D(joint)` | عند انكسار مكوّن `Joint2D` على GameObject نفسه. |
