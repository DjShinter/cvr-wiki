---
title: دوال مضيف CVR
description: جميع استيرادات وحدة WASM الخاصة بـCVR (Player وAvatar وAvatarPoint وLocalPlayer وNetworking وPortal وProp وWasmUtils وWorld وWorldSettings وWorldPermissions وFileStorage)، مع بيان الروابط التي تتيحها وكيف تتحقّق من صلاحية الوصول.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

تمرّ الدوال الخاصة بـCVR التي يمكنك استدعاؤها من نص برمجي عبر وحدة الاستيراد `CVR`، سواء كنت تتعامل مع اللاعبين أو العناصر القابلة للاستدعاء أو الشبكة أو تخزين الملفات. تضم الوحدة 226 دالة مضيف مكتوبة يدويًا، بأسماء مثل `Player_fn_GetUserId_1`. يقتصر ربط World وWorldSettings وWorldPermissions وFileStorage على نصوص العوالم، فيما تتاح البقية للعوالم والعناصر القابلة للاستدعاء والشخصيات الافتراضية. تتجاوز معظم دوال القراءة `CheckAccess`، وتفحص دوال التعديل المالك والنطاق.

تصف الجداول أدناه CCK 4.0.3-Preview.2-WASM (وحدة WASM 0.0.86) مع بنية اللعبة public-scripting بتاريخ 2026-11-28 (البنية 27001621). تستورد وحدة CCK كل دالة من دوال اللعبة الـ226 بالاسم نفسه. وتصرّح أيضًا بـ12 استيرادًا من نمط `CVRClone_*` لا تعرّفها اللعبة. لذا يمكنك تصريف الشيفرة التي تستخدم `CVR.CVRClone`، لكنك تحصل على تنفيذ صوري في كل السياقات (راجع [الواجهات غير المتاحة](not-exposed.md#in-the-module-but-not-callable)).

## اصطلاحات الجداول

ترد جميع الاستيرادات ضمن الوحدة `CVR`، وتتبع أسماؤها النمطين `<Type>_fn_<Method>_<n>` و`<Type>_get_<Property>_<n>` (راجع [مرجع واجهة البرمجة](index.md#import-naming)).

يعرض عمود واجهة C# العضو الذي تكتبه في شيفرتك، كما يصرّح به التنفيذ الصوري في نطاقَي الأسماء `CVR` و`WasmScripting` في CCK (`Assembly-CSharp.dll`). ويعرض عمودا المالك والنطاق القناعين اللذين تُمرّرهما الدالة إلى `CheckAccess(owner, scope, targetScope)`. تعني علامة `none` (بلا قناع) أن الدالة لا تستدعي `CheckAccess`. إذا طابقت الدالة قناع النطاق مع مرجع مُمرّر إليها، يذكر الجدول اسم الوسيط، مثل `Self (target)`. يبيّن سطر الروابط تحت كل عنوان ما إذا كان الاستيراد متاحًا لكلا الرابطين، أي رابط العوالم ورابط العناصر القابلة للاستدعاء الذي يشمل الشخصيات الافتراضية أيضًا، أو لرابط العوالم وحده. إذا استخدمت استيرادًا مخصّصًا للعوالم في نص عنصر قابل للاستدعاء أو شخصية افتراضية، ينفّذ استدعاؤه تنفيذًا صوريًا يعيد قيمة افتراضية.

تطرح كل دالة أيضًا الاستثناء `InvalidOperationException` إذا استدعيتَها من خارج خيط التنفيذ الرئيسي في Unity.

ضع في الحسبان قيد الشخصيات الافتراضية الموضّح في [مرجع واجهة البرمجة](index.md#world-linker-versus-prop-linker). سياق المالك لنص الشخصية الافتراضية هو `None` في هذه البنية. لذا يطرح كل استدعاء يتحقّق من قناع المالك الاستثناء `WasmAccessDeniedException` عند تشغيله من نص شخصية افتراضية، حتى إذا كان القناع `Any`. يمكنك من نص الشخصية الافتراضية تشغيل الصفوف الموسومة بـ`none` (بلا قناع) فقط.

## Player

الربط متاح لكلا الرابطين. نوع C# هو `CVR.Player`.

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

لتحريك اللاعب المحلي، استخدم دوال [LocalPlayer.CharacterController](character-controller.md)، مثل `TeleportTo` و`SetPosition`، بدلًا من دوال `SetOrigin*` أعلاه.

## LocalPlayer

الربط متاح لكلا الرابطين. نوع C# هو `CVR.LocalPlayer`. يتحكّم الصنف المتداخل `LocalPlayer.CharacterController` في حركة اللاعب المحلي وفيزيائه. تجد تفاصيله في صفحة [LocalPlayer.CharacterController](character-controller.md).

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | بلا قناع | بلا قناع | مرجع `Player` للاعبك المحلي |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | بلا قناع | بلا قناع | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | بلا قناع | بلا قناع | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (الكاميرا) | تخفي رأس الشخصية المحلية من منظور الكاميرا المحدّدة. يجب أن تكون الكاميرا داخل محتواك |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

إذا كنت تحدّث نصًا برمجيًا قديمًا، فقد أُزيلت الدوال `LocalPlayer.SetPosition` و`SetVelocity` و`SetRotation` و`SetImmobilized` و`IgnoreCollision` من `LocalPlayer`. تجد بدائلها في `LocalPlayer.CharacterController`.

## Avatar

الربط متاح لكلا الرابطين. نوع C# هو `CVR.Avatar`.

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

## AvatarPoint

الربط متاح لكلا الرابطين. نوع C# هو `CVR.AvatarPoint`، وهو النوع الذي تعيده الدالتان `Player.GetViewPoint()` و`GetVoicePoint()`. تعمل كل هذه الدوال دون استدعاء `CheckAccess`.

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

إليك توقيعات الدوال كما تصرّح بها وحدة CCK.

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

ينشئ `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` و`AvatarHeadPoint` في `Assembly-CSharp.dll` هذه النقاط. عند تحميل الشخصية الافتراضية، تنشئ اللعبة مكوّن Transform مرجعيًا لنقطة الرؤية تابعًا لعظم الرأس. أمّا نقطة صدور الصوت فتتبع العظم الذي تحدّده إعدادات الصوت في الشخصية. تضع اللعبة المكوّن عند موضع الرؤية أو صدور الصوت وتضبط دورانه ليطابق اتجاهه الأمامي اتجاه الشخصية في وضعية الراحة. لذلك تتحرّك نقطة الرؤية وتدور مع عظم الرأس، وتميل معه إلى أعلى أو أسفل بقدر ميله. إذا أردت أن يطابق التصويب علامة التصويب بدقّة، فاستخدم `Camera.main` (راجع [كاميرات CVR](cvr-camera.md#the-players-view-cameramain)).

إذا كانت الشخصية الافتراضية غير بشرية الهيئة أو وُسمت النقطة بأنها مخفية، تستخدم دوال القراءة كلها نقطة بديلة تعلو كائن اللاعب بـ1.6 m وتأخذ دورانه، فيبقى متّجه الاتجاه الأمامي بلا ميل رأسي. لا تضبط بنية اللعبة الحالية علم الإخفاء هذا. كائنا اللعبة اللذان يحملان مكوّنَي Transform، المرجعي والبديل، موسومان بـ`ABI_INTERNAL_OBJECT`. يحمل مرجعا الكائنين النطاق `ExternalContent`، فتستطيع قراءة بياناتهما فقط.

## Prop

الربط متاح لكلا الرابطين. نوع C# هو `CVR.Prop`، وهو صنف مغلّف لـ`CVRSpawnable`.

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

عند فحص الهدف بقناع «Any (الهدف)»، ترفض الدالة المرجع إذا كان نطاقه `None` (أي إذا كان أصلًا من نوع Prefab).

## Portal

الربط متاح لكلا الرابطين. نوع C# هو `CVR.Portal`.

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

## Networking

الربط متاح لكلا الرابطين. نوع C# هو `WasmScripting.Networking`. تعمل هذه الدوال كلها دون استدعاء `CheckAccess`. راجع [الاتصال عبر الشبكة](../networking.md) لمعرفة كيفية تبادل الرسائل وحدود الإرسال.

| Import | واجهة C# | Notes |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` أو `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | يتلقّى المضيف `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. يتولّى الضيف إعادة الرسالة إلى المرسِل محليًا. لا يضيف المضيف أي رسالة موجّهة إلى العميل المحلي إلى الطابور |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | تعيد القيمة المنطقية True إذا كانت إضافة الرسالة سترفع حجم الطابور فوق 262144 بايت، أو إذا تجاوزت الرسالة وحدها حدّ الدفعة البالغ 8128 بايت بعد احتساب 15 بايت من الترويسات |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | قيمة عدّاد بايتات الإرسال الحالي مقسومة على 32768، دون تقييد الناتج بنطاق |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | تنفيذ صوري في بنية اللعبة الحالية يعيد المرجع الخام `0` بدل البحث عن مالك الجلسة. لذا يحصل الضيف على صنف مغلّف `Player` لا يمثّل لاعبًا فعليًا، ولا يتحقّق الشرط `GetInstanceOwner() == LocalPlayer.PlayerObject` أبدًا. استخدم طريقة اختيار أدنى معرّف شبكة الموضّحة في [الاتصال عبر الشبكة](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | زمن الاستجابة بالملّي ثانية |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | تعيد `0` في بنية اللعبة هذه |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | توقيت Unix الحالي بالملّي ثانية مطروحًا منه وقت بدء التشغيل، أي إنه يساوي عمليًا توقيت Unix الحالي في هذه البنية |

تصل الرسائل الواردة عبر الدالة التي يصدّرها الضيف `CVR_Networking_OnReceiveMessage`. ويتلقّاها نصك البرمجي عبر المفوّض `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

الربط متاح لكلا الرابطين. نوع C# هو `WasmScripting.WasmUtils`. الدوال `WasmUtils_fn_IsDestroyed_1` و`WasmUtils_fn_AddWasmBehaviour_1` و`WasmUtils_fn_CrashVM_1` بلا تنفيذ صوري عام في `CVR.CCK.Wasm` الخاص بـCCK. تستدعيها وحدة WASM في CCK داخليًا، ولا تستدعيها شيفرتك مباشرةً. وتتوزّع هذه الدوال لدى المضيف بين `WasmScripting.UtilBindings` و`WasmScripting.WasmUtilsBindings`.

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | بلا قناع | بلا قناع | نطاق المرجع كما يراه المضيف |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | بلا قناع | بلا قناع | سياق المالك لهذه الآلة الافتراضية |
| `WasmUtils_fn_IsDestroyed_1` | بيئة التشغيل | بلا قناع | بلا قناع | تعيد القيمة المنطقية True إذا زال الكائن المغلّف. تُجري `ProxyExtensions.IsDestroyed()` الفحص نفسه في المحرّر باستخدام C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | بيئة التشغيل | Any | Self (GameObject) | تضيف `WasmRuntimeBehaviour` وتستدعي `LateInitialize` مع معرّف مكوّن التشغيل |
| `WasmUtils_fn_CrashVM_1` | بيئة التشغيل | بلا قناع | بلا قناع | تضع علامة تعطّل على الآلة الافتراضية وتطرح استثناءً |

يجيب الضيف بنفسه عن استدعاء `WasmUtils.GetObjectContext()`، لذا لا تستورد الدالة شيئًا من المضيف.

## World

الربط مخصّص للعوالم. نوع C# هو `CVR.World`.

| Import | واجهة C# | Notes |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | تطرح الاستثناء `NotImplementedException` في بنية اللعبة هذه |
| `World_get_Name_1` | `Name` | تطرح الاستثناء `NotImplementedException` |
| `World_get_ContentId_1` | `ContentId` | تطرح الاستثناء `NotImplementedException` |

## WorldSettings

الربط مخصّص للعوالم. نوع C# هو `CVR.WorldSettings`. راجع [إعدادات العالم](world-settings.md).

| Import | واجهة C# | المالك | النطاق | Calls |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

الربط مخصّص للعوالم. نوع C# هو `WasmScripting.WorldPermissions`. يربط المضيف هذا النوع عبر `WasmScripting.WorldPermissionsBindings` في CCK وفي اللعبة. راجع [أذونات العالم](../world-permissions.md).

| Import | واجهة C# | المالك | النطاق | Notes |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | تقرأ مجموعة الأذونات المطلوبة من ذاكرة الضيف وقد تعرض مطالبة بمنحها |

تعود مجموعة الأذونات الممنوحة عبر الدالة التي يصدّرها الضيف `CVR_WorldPermissions_OnWorldPermissionsChanged`، ويمكنك قراءتها من `WorldPermissions.CurrentPermissions`.

## FileStorage

الربط مخصّص للعوالم. نوع C# هو `WasmScripting.FileStorage`. تتحقّق كل دالة من `(Any, Any)`، ثم يطرح `FileStorageManager` استثناءً إذا لم يكن لدى العالم الإذن `FileStorageApiAllowed`. راجع [تخزين الملفات](../file-storage.md).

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

## واجهات خارج الوحدة CVR

بعض واجهات CVR خارج هذه الوحدة. تقرأ `CVR.CVRInput` بنية يكتبها المضيف في ذاكرة الضيف، لذا تعمل دون دوال مضيف خاصة بها (راجع [إدخال CVR](cvr-input.md)). يوفّر CCK تنفيذًا صوريًا لـ`CVR.CVRCamera`، وتخلو هذه البنية من دوال المضيف الخاصة بها (راجع [كاميرات CVR](cvr-camera.md)). ترتبط `Debug.Log*` و`Object.Destroy` و`Object.Instantiate` و`GameObject.GetComponent*` / `AddComponent` يدويًا في وحدة الاستيراد `UnityEngine`، ونُفّذت في نطاق الأسماء `WasmScripting.Bindings.Manual` ضمن `Assembly-CSharp.dll` (راجع [الأنواع والأعضاء المربوطة](bindings-surface.mdx)).

## المصدر

| Code | Role |
| --- | --- |
| نطاق الأسماء `WasmScripting` في `Assembly-CSharp.dll` | نُسخ ربط المضيف في CCK. |
| التنفيذ الصوري في CCK ضمن نطاقَي الأسماء `CVR` و`WasmScripting` (`Assembly-CSharp.dll`) | واجهة C# التي تُصرّف نصك البرمجي بالاعتماد عليها. |
| `PlayerBindings`، `WasmScripting.LocalPlayerBindings`، `WasmScripting.AvatarBindings`، `WasmScripting.PropBindings`، `WasmScripting.PortalBindings`، `WasmScripting.NetworkingBindings`، `WasmScripting.UtilBindings`، `WasmScripting.WasmUtilsBindings`، `WasmScripting.WorldBindings`، `WasmScripting.WorldSettingsBindings`، `WasmScripting.WorldPermissionsBindings`، `WasmScripting.FileStorageBindings` | نُسخ الربط داخل اللعبة. |
| `BindingManager` | يحدّد المجموعات التي يتيحها كل رابط. |
| `WasmNetworkManager` | يدير طابور رسائل الشبكة وحدود الإرسال. |

## صفحات ذات صلة

يشرح [مرجع واجهة البرمجة](index.md) توزيع الاستيرادات بين الرابطين وكيفية التحقّق من صلاحية الوصول. راجع أيضًا [LocalPlayer.CharacterController](character-controller.md) و[الأذونات](../permissions.md).
