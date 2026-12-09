---
title: دوال مضيف CVR
description: جميع استيرادات وحدة WASM في CVR، من Player وAvatar وAvatarPoint وLocalPlayer إلى Networking وPortal وProp وWasmUtils وWorld وWorldSettings وWorldPermissions وFileStorage، مع بيان أدوات الربط التي تتيحها وطريقة التحقّق من صلاحية الوصول.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

تمرّ جميع استدعاءات النصوص البرمجية لدوال اللعبة الخاصة بـCVR عبر وحدة الاستيراد `CVR`، من التعامل مع اللاعبين والعناصر القابلة للاستدعاء إلى الاتصال عبر الشبكة وتخزين الملفات. وتضمّ الوحدة 226 دالة مضيف كُتبت يدويًا، منها `Player_fn_GetUserId_1`. يقتصر ربط World وWorldSettings وWorldPermissions وFileStorage على نصوص العوالم، بينما تتوفّر بقية الدوال لنصوص العوالم والعناصر القابلة للاستدعاء والأفاتارات. وتتحقّق دوال التعديل من المالك والنطاق، في حين تعمل معظم دوال القراءة من دون استدعاء `CheckAccess`.

تغطّي الجداول التالية استخدام CCK 4.0.3-Preview.2-WASM (وحدة WASM 0.0.86) مع نسخة اللعبة public-scripting المؤرّخة في 2026-12-08 (معرّف النسخة 27217775)، وهي الإصدار المستقر 2026.4.0 الذي يدعم البرمجة النصية. تستورد وحدة CCK دوال اللعبة البالغ عددها 226 بأسمائها نفسها، وتصرّح أيضًا بـ12 استيرادًا من نمط `CVRClone_*` تغيب تعريفاتها من اللعبة. لذلك يمكن تصريف الشيفرة التي تستخدم `CVR.CVRClone`، لكن التنفيذ يظلّ صوريًا في جميع السياقات، كما تبيّن صفحة [الواجهات غير المتاحة](not-exposed.md#in-the-module-but-not-callable).

## طريقة قراءة الجداول [#conventions]

تنتمي الاستيرادات كلّها إلى الوحدة `CVR`، وتتّبع أسماؤها النمطين `<Type>_fn_<Method>_<n>` و`<Type>_get_<Property>_<n>` المبيّنين في [مرجع واجهة البرمجة](index.md#import-naming).

يعرض عمود «واجهة C#» العضو المستخدم في الشيفرة، وفق تعريفه في التنفيذ الصوري الذي يوفّره CCK ضمن نطاقَي الأسماء `CVR` و`WasmScripting` في `Assembly-CSharp.dll`. ويعرض عمودا «المالك» و«النطاق» القناعين اللذين تمرّرهما الدالة إلى `CheckAccess(owner, scope, targetScope)`، وتشير `none` (بلا قناع) إلى أن الدالة تعمل من دون استدعاء `CheckAccess`. وعندما تتحقّق الدالة من قناع النطاق بمقارنته بنطاق مرجع مُمرَّر إليها، يرد اسم الوسيط إلى جانب القناع، كما في `Self (target)`. ويبيّن سطر إتاحة الربط تحت كل عنوان ما إذا كان القسم متاحًا عبر أداتَي الربط، إحداهما للعوالم والأخرى للعناصر القابلة للاستدعاء والأفاتارات، أم يقتصر على نصوص العوالم. فإذا ورد استيراد مخصّص للعوالم في نص عنصر قابل للاستدعاء أو أفاتار، أعاد التنفيذ الصوري للاستيراد قيمة افتراضية.

وتطرح كل دالة الاستثناء `InvalidOperationException` عند استدعائها من خارج خيط التنفيذ الرئيسي في Unity.

ينطبق على هذه الجداول قيد الأفاتارات الموضّح في [مرجع واجهة البرمجة](index.md#world-linker-versus-prop-linker). فسياق المالك لنص الأفاتار في هذه النسخة هو `None`، ولذلك يطرح كل استدعاء من نص أفاتار الاستثناء `WasmAccessDeniedException` إذا تحقّق من قناع المالك، حتى عندما يكون القناع `Any`. والدوال التي تعمل من نص أفاتار هي الواردة في الصفوف الموسومة بـ`none` (بلا قناع) وحدها.

## Player [#player]

يتاح النوع `CVR.Player` في C# عبر أداتَي الربط.

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | بلا قناع | بلا قناع | تشمل القائمة اللاعب المحلي |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | بلا قناع | بلا قناع | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | تعيد `Guid.Empty` ما لم يمنح العالم الإذن `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | تعمل بصرف النظر عن أذونات العالم |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | بلا قناع | بلا قناع | معرّف من نوع `short` يُستخدم لتحديد مستلِمي رسائل الشبكة |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | بلا قناع | بلا قناع | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | بلا قناع | بلا قناع | تعيد `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | بلا قناع | بلا قناع | تعيد `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | بلا قناع | بلا قناع | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | بلا قناع | بلا قناع | |
| `Player_fn_GetGravity_1` | `GetGravity()` | بلا قناع | بلا قناع | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | تطرح الاستثناء `NotImplementedException` |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | تطرح الاستثناء `NotImplementedException` |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | بلا قناع | بلا قناع | تعيد `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | بلا قناع | بلا قناع | تعيد `CVR.Prop[]` |

يُحرَّك اللاعب المحلي بدوال [LocalPlayer.CharacterController](character-controller.md)، ومنها `TeleportTo` و`SetPosition`، عوضًا عن دوال `SetOrigin*` الواردة في الجدول.

## LocalPlayer [#localplayer]

يتاح النوع `CVR.LocalPlayer` في C# عبر أداتَي الربط، ويضمّ الصنف المتداخل `LocalPlayer.CharacterController` دوال الحركة والفيزياء الخاصة باللاعب المحلي. وترد تفاصيل هذه الدوال في صفحة [LocalPlayer.CharacterController](character-controller.md).

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | بلا قناع | بلا قناع | مرجع `Player` للاعبك المحلي |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | بلا قناع | بلا قناع | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | بلا قناع | بلا قناع | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (الكاميرا) | تخفي رأس الشخصية المحلية من منظور الكاميرا المحدّدة. يجب أن تكون الكاميرا داخل محتواك |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

لم تعد الدوال `LocalPlayer.SetPosition` و`SetVelocity` و`SetRotation` و`SetImmobilized` و`IgnoreCollision` متاحة في `LocalPlayer`، لذا يستلزم ترحيل النصوص البرمجية القديمة الانتقال إلى الدوال البديلة في `LocalPlayer.CharacterController`.

## Avatar [#avatar]

يتاح النوع `CVR.Avatar` في C# عبر أداتَي الربط.

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | بلا قناع | بلا قناع | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | بلا قناع | بلا قناع | تعيد الشخصية الافتراضية التي يعمل عليها النص البرمجي، أو `null` إذا كان يعمل خارج شخصية افتراضية |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | بلا قناع | بلا قناع | |
| `Avatar_fn_GetName_1` | `GetName()` | بلا قناع | بلا قناع | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | بلا قناع | بلا قناع | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | بلا قناع | بلا قناع | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | بلا قناع | بلا قناع | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | لا يقيّد النطاق هذه الدالة. يمكنك استدعاؤها لأي شخصية افتراضية من نص عالم أو عنصر قابل للاستدعاء |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | بلا قناع | بلا قناع | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

يتاح النوع `CVR.AvatarPoint` في C# عبر أداتَي الربط، وتعيده الدالتان `Player.GetViewPoint()` و`GetVoicePoint()`. وتعمل دوال هذا النوع كلّها من دون استدعاء `CheckAccess`.

| Import | C# API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (في إحداثيات العالم) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (في إحداثيات العالم) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

يبيّن الجدول التالي توقيعات الدوال كما تعرّفها وحدة CCK.

| C# API | القيمة المعادة | What the game returns |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | مكوّن Transform المرجعي، أو `null` إذا لم يكن للشخصية الافتراضية مكوّن مرجعي (راجع الشرح أدناه) |
| `Vector3 GetPointPosition()` | الموضع في إحداثيات العالم | موضع مكوّن Transform المرجعي أو موضع النقطة البديلة عند غيابه |
| `Vector3 GetLocalPointPosition()` | الموضع في الإحداثيات المحلية | الموضع نسبةً إلى عظم الرأس لنقطة الرؤية، أو إلى العظم الذي تتبعه نقطة صدور الصوت |
| `Vector3 GetRelativePointPosition()` | `Vector3` | موضع النقطة مطروحًا منه موضع جذر الشخصية الافتراضية |
| `Quaternion GetPointRotation()` | الدوران في إحداثيات العالم | |
| `Quaternion GetLocalPointRotation()` | الدوران في الإحداثيات المحلية | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | دوران النقطة نسبةً إلى دوران جذر الشخصية الافتراضية |
| `Vector3 GetPointForward()`، `GetPointRight()`، `GetPointUp()` | الاتجاهات في إحداثيات العالم | محاور مكوّن Transform المرجعي أو محاور النقطة البديلة عند غيابه |

يتولّى `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` و`AvatarHeadPoint` في `Assembly-CSharp.dll` إنشاء نقطتَي الرؤية وصدور الصوت. فعند تحميل الأفاتار، تنشئ اللعبة مكوّن Transform مرجعيًا لنقطة الرؤية يتفرّع من عظمة الرأس، بينما يتفرّع المكوّن المرجعي لنقطة صدور الصوت من العظمة التي يحدّدها إعداد Voice Parent في الأفاتار. وتضع اللعبة كل مكوّن في موضع النقطة التي يمثّلها، وتضبط دورانه بحيث يشير محوره الأمامي إلى الاتجاه الذي يواجهه الأفاتار في وضعية الراحة. لذلك تتحرّك نقطة الرؤية وتدور مع عظمة الرأس، وتميل إلى أعلى أو أسفل بقدر ميل العظمة نفسها. ولمطابقة علامة التصويب بدقّة، يُؤخذ اتجاه التصويب من الكاميرا عبر `Camera.main`، وفق ما توضّحه صفحة [كاميرات CVR](cvr-camera.md#the-players-view-cameramain).

إذا كان الأفاتار بلا هيكل بشري أو كان مؤشّر إخفاء النقطة مفعّلًا، وهو مؤشّر لا تضبطه النسخة الحالية من اللعبة، تستند دوال القراءة كلّها إلى نقطة بديلة تقع على ارتفاع 1.6 متر فوق كائن اللاعب وتتّخذ دورانه، فيخلو متّجهها الأمامي من الميل الرأسي. ويقع مكوّنا Transform، المرجعي والبديل، على كائنَي لعبة يحملان الوسم `ABI_INTERNAL_OBJECT`. ويحمل مرجعا الكائنين النطاق `ExternalContent`، مما يتيح قراءة بياناتهما فقط.

## Prop [#prop]

يتاح النوع `CVR.Prop` في C# عبر أداتَي الربط، وهو صنف يغلّف `CVRSpawnable`.

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | بلا قناع | بلا قناع | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | بلا قناع | بلا قناع | تعيد العنصر القابل للاستدعاء الذي يعمل عليه النص البرمجي، أو `null` إذا كان يعمل خارج عنصر من هذا النوع |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | بلا قناع | بلا قناع | |
| `Prop_fn_GetName_1` | `GetName()` | بلا قناع | بلا قناع | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | بلا قناع | بلا قناع | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | بلا قناع | بلا قناع | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | بلا قناع | بلا قناع | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (الهدف) | تستدعي `CVRSpawnable.Delete()`. تعمل من نصوص العوالم ومن نص العنصر على عميل اللاعب الذي استدعاه |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (الهدف) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | بلا قناع | بلا قناع | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (الهدف) | |

حتى مع القناع «Any (الهدف)»، يفشل التحقّق إذا كان نطاق مرجع الهدف `None`، كما في حالة أصل من نوع Prefab.

## Portal [#portal]

يتاح النوع `CVR.Portal` في C# عبر أداتَي الربط.

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | بلا قناع | بلا قناع | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | بلا قناع | بلا قناع | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (الهدف) | يُتجاهل الاستدعاء إذا فقدت البوابة صلاحيتها |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (الهدف) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | بلا قناع | بلا قناع | |
| `Portal_get_Spawner_1` | `Spawner` | بلا قناع | بلا قناع | |
| `Portal_get_RootObject_1` | `RootObject` | بلا قناع | بلا قناع | |
| `Portal_get_RootTransform_1` | `RootTransform` | بلا قناع | بلا قناع | |

## Networking [#networking]

يتاح النوع `WasmScripting.Networking` في C# عبر أداتَي الربط، وتعمل دواله كلّها من دون استدعاء `CheckAccess`. وتوضّح صفحة [الاتصال عبر الشبكة](../networking.md) آلية تبادل الرسائل وحدود الإرسال.

| Import | واجهة C# | Notes |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` أو `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | يتلقّى المضيف `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. يتولّى الضيف إعادة الرسالة إلى المرسِل محليًا. لا يضيف المضيف أي رسالة موجّهة إلى العميل المحلي إلى الطابور |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | تعيد القيمة المنطقية True إذا كانت إضافة الرسالة سترفع حجم الطابور فوق 262144 بايت، أو إذا تجاوزت الرسالة وحدها حدّ الدفعة البالغ 8128 بايت بعد احتساب 15 بايت من الترويسات |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | قيمة عدّاد بايتات الإرسال الحالي مقسومة على 32768، دون تقييد الناتج بنطاق |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | تنفيذ صوري في بنية اللعبة الحالية يعيد المرجع الخام `0` بدل البحث عن مالك الجلسة. لذا يحصل الضيف على صنف مغلّف `Player` لا يمثّل لاعبًا فعليًا، ولا يتحقّق الشرط `GetInstanceOwner() == LocalPlayer.PlayerObject` أبدًا. استخدم طريقة اختيار أدنى معرّف شبكة الموضّحة في [الاتصال عبر الشبكة](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | زمن الاستجابة بالملّي ثانية |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | تعيد `0` في بنية اللعبة هذه |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | توقيت Unix الحالي بالملّي ثانية مطروحًا منه وقت بدء التشغيل، أي إنه يساوي عمليًا توقيت Unix الحالي في هذه البنية |

تصل الرسائل عبر الدالة `CVR_Networking_OnReceiveMessage` التي تصدّرها الوحدة الضيفة، ويتلقّاها النص البرمجي عبر المفوّض `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

يتاح النوع `WasmScripting.WasmUtils` في C# عبر أداتَي الربط. وتستدعي وحدة WASM التابعة لـCCK الدوال `WasmUtils_fn_IsDestroyed_1` و`WasmUtils_fn_AddWasmBehaviour_1` و`WasmUtils_fn_CrashVM_1` داخليًا، إذ يخلو `CVR.CCK.Wasm` من تنفيذ صوري عام يتيح استدعاءها من نص برمجي. وتتوزّع هذه الدوال لدى المضيف بين `WasmScripting.UtilBindings` و`WasmScripting.WasmUtilsBindings`.

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | بلا قناع | بلا قناع | نطاق المرجع كما يراه المضيف |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | بلا قناع | بلا قناع | سياق المالك لهذه الآلة الافتراضية |
| `WasmUtils_fn_IsDestroyed_1` | بيئة التشغيل | بلا قناع | بلا قناع | تعيد القيمة المنطقية True إذا زال الكائن المغلّف. تُجري `ProxyExtensions.IsDestroyed()` الفحص نفسه في المحرّر باستخدام C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | بيئة التشغيل | Any | Self (GameObject) | تضيف `WasmRuntimeBehaviour` وتستدعي `LateInitialize` مع معرّف مكوّن التشغيل |
| `WasmUtils_fn_CrashVM_1` | بيئة التشغيل | بلا قناع | بلا قناع | تضع علامة تعطّل على الآلة الافتراضية وتطرح استثناءً |

تجيب الوحدة الضيفة مباشرةً عن استدعاء `WasmUtils.GetObjectContext()`، لذا تعمل الدالة من دون استيراد من المضيف.

## World [#world]

يتاح النوع `CVR.World` في C# عبر أداة ربط العوالم وحدها.

| Import | واجهة C# | Notes |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | تطرح الاستثناء `NotImplementedException` في بنية اللعبة هذه |
| `World_get_Name_1` | `Name` | تطرح الاستثناء `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | تطرح الاستثناء `NotImplementedException` |

## WorldSettings [#worldsettings]

يتاح النوع `CVR.WorldSettings` في C# عبر أداة ربط العوالم وحدها، وترد تفاصيله في صفحة [إعدادات العالم](world-settings.md).

| Import | واجهة C# | المالك | النطاق | Calls |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

يتاح النوع `WasmScripting.WorldPermissions` في C# عبر أداة ربط العوالم وحدها. ويتولّى `WasmScripting.WorldPermissionsBindings` ربط النوع بالمضيف في CCK واللعبة على السواء، كما توضّح صفحة [أذونات العالم](../world-permissions.md).

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | تقرأ مجموعة الأذونات المطلوبة من ذاكرة الضيف وقد تعرض مطالبة بمنحها |

تعود مجموعة الأذونات الممنوحة عبر الدالة `CVR_WorldPermissions_OnWorldPermissionsChanged` التي تصدّرها الوحدة الضيفة، وتُقرأ من الخاصية `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

يتاح النوع `WasmScripting.FileStorage` في C# عبر أداة ربط العوالم وحدها. وتتحقّق كل دالة من القناعَين `(Any, Any)`، ثم يطرح `FileStorageManager` استثناءً إذا لم يكن العالم حاصلًا على الإذن `FileStorageApiAllowed`. وترد التفاصيل في صفحة [تخزين الملفات](../file-storage.md).

| Import | C# API |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## واجهات CVR خارج الوحدة [#not-in-the-cvr-module]

تقع عدة واجهات مرتبطة بـCVR خارج هذه الوحدة. تعتمد `CVR.CVRInput` على قراءة بنية بيانات يكتبها المضيف في ذاكرة الوحدة الضيفة، لذا تعمل من دون دوال مضيف خاصة بها، كما تبيّن صفحة [إدخال CVR](cvr-input.md). ويوفّر CCK تنفيذًا صوريًا لـ`CVR.CVRCamera`، في حين تخلو نسخة اللعبة هذه من دوال مضيف لها، وفق صفحة [كاميرات CVR](cvr-camera.md). أمّا `Debug.Log*` و`Object.Destroy` و`Object.Instantiate` و`GameObject.GetComponent*` و`AddComponent`، فلها ربط مكتوب يدويًا في وحدة الاستيراد `UnityEngine`، ويَرِد تنفيذه ضمن نطاق الأسماء `WasmScripting.Bindings.Manual` في `Assembly-CSharp.dll`. وترد التفاصيل في صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx).

## المصدر [#source]

| Code | Role |
| --- | --- |
| نطاق الأسماء `WasmScripting` في `Assembly-CSharp.dll` | نُسخ ربط المضيف في CCK. |
| التنفيذ الصوري في CCK ضمن نطاقَي الأسماء `CVR` و`WasmScripting` (`Assembly-CSharp.dll`) | واجهة C# التي تُصرّف نصك البرمجي بالاعتماد عليها. |
| `PlayerBindings`، `WasmScripting.LocalPlayerBindings`، `WasmScripting.AvatarBindings`، `WasmScripting.PropBindings`، `WasmScripting.PortalBindings`، `WasmScripting.NetworkingBindings`، `WasmScripting.UtilBindings`، `WasmScripting.WasmUtilsBindings`، `WasmScripting.WorldBindings`، `WasmScripting.WorldSettingsBindings`، `WasmScripting.WorldPermissionsBindings`، `WasmScripting.FileStorageBindings` | نُسخ الربط داخل اللعبة. |
| `BindingManager` | يحدّد المجموعات التي يتيحها كل رابط. |
| `WasmNetworkManager` | يدير طابور رسائل الشبكة وحدود الإرسال. |

## صفحات ذات صلة [#related]

يفصّل [مرجع واجهة البرمجة](index.md) توزيع الاستيرادات على أداتَي الربط وآلية التحقّق من صلاحية الوصول. وترد تفاصيل حركة اللاعب وشروط الوصول في صفحتَي [LocalPlayer.CharacterController](character-controller.md) و[الأذونات](../permissions.md).
