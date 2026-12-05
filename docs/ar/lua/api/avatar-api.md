---
title: "AvatarAPI"
description: "المتغيّر العمومي AvatarAPI وكائن Avatar للوصول إلى معرّف الشخصية الافتراضية وطولها وعظامها ومعاملات Animator وصورتها."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

يتيح لك `AvatarAPI` الوصول إلى شخصيتين افتراضيتين. تعطيك `AvatarAPI.LocalAvatar` شخصية اللاعب المحلي، وتعطيك `AvatarAPI.CurrentAvatar` الشخصية التي يعمل عليها النص البرمجي. يتيح لك كائن [Avatar](#avatar) قراءة معرّف الشخصية وطولها وعظام هيكلها البشري ومعاملات Animator، وطلب صورتها. تجد الاستدعاءات الراجعة للتحميل والإزالة في [أحداث الشخصية الافتراضية](./events#avatar-events).

## خصائص على مستوى النوع

| الاسم | الوصف |
| --- | --- |
| `LocalAvatar : Avatar` | الشخصية الافتراضية للاعب المحلي. |
| `CurrentAvatar : Avatar` | الشخصية الافتراضية التي يعمل عليها هذا النص البرمجي. تتوفّر في النصوص البرمجية للشخصيات الافتراضية فقط. تتلقّى النصوص الأخرى خطأ في صلاحية الوصول. |

## Avatar

تحصل على كائن `Avatar` من `AvatarAPI` أو من `Player.Avatar` على كائن [Player](./player-api#player).

### الخصائص

| الخاصية | الوصف |
| --- | --- |
| `AvatarID : string` | معرّف أصل الشخصية الافتراضية. |
| `Wearer : Player` | كائن [Player](./player-api#player) الذي يمثّل اللاعب الذي يرتدي الشخصية الافتراضية. |
| `IsLoaded : bool` | ما إذا كانت هناك شخصية افتراضية محمّلة. |
| `IsHuman : bool` | ما إذا كان Animator للشخصية الافتراضية يستخدم هيكلًا بشريًا. |

### الطول

| الدالة | الوصف |
| --- | --- |
| `GetHeight() : float` | طول الشخصية الافتراضية. تُرجع الدالة ارتفاع نقطة الرؤية إذا لم تكن هناك شخصية افتراضية محمّلة. |
| `GetInitialHeight() : float` | الطول الابتدائي للشخصية الافتراضية. تُرجع الدالة `1.6` إذا لم تكن هناك شخصية افتراضية محمّلة. |

### العظام

| الدالة | الوصف |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | ما إذا كانت الشخصية الافتراضية تحتوي على هذه العظمة من الهيكل البشري. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | موضع العظمة بإحداثيات العالم، أو `nil` إذا لم تكن موجودة. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | دوران العظمة بإحداثيات العالم، أو `nil` إذا لم تكن موجودة. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | القيمتان معًا، أو `nil` إذا لم تكن العظمة موجودة. |

يأتي `HumanBodyBones` من وحدة `UnityEngine`. من أمثلته `UnityEngine.HumanBodyBones.Head`.

### معاملات Animator

| الدالة | الوصف |
| --- | --- |
| `HasParameter(string parameterName) : bool` | ما إذا كان Animator للشخصية الافتراضية يحتوي على هذا المعامل. |
| `GetParameterAsBool(string parameterName) : bool` | قيمة المعامل بصيغة منطقية، أو `nil` إذا لم يكن موجودًا. |
| `GetParameterAsInt(string parameterName) : int` | قيمة المعامل في صورة عدد صحيح، أو `nil` إذا لم يكن موجودًا. |
| `GetParameterAsFloat(string parameterName) : float` | قيمة المعامل بصيغة عشرية، أو `nil` إذا لم يكن موجودًا. |
| `SetParameter(string parameterName, bool/int/float value) : void` | تضبط الدالة المعامل بعد تحويل القيمة إلى نوعه الفعلي. |

تتبع `SetParameter` قواعد [دوال ضبط المعاملات](/avatars/parameter-setters/) الأخرى نفسها. [المعاملات الأساسية](/avatars/animator-parameters/) مثل `MovementX` أو `GestureLeft` للقراءة فقط، فتتجاهل الدالة محاولات ضبطها دون تنبيه. عندما تستدعي الدالة على شخصية اللاعب المحلي، يمرّ الاستدعاء عبر `PlayerSetup.ChangeAnimatorParam`، فتصل المعاملات المتزامنة إلى اللاعبين الآخرين وتُحدَّث قائمة AAS. أما على شخصية لاعب بعيد، فلا تتغيّر القيمة إلا على عميلك.

:::note[Coming in public-nightly]
منذ البنية 27075534 (2026-12-02)، يتجاهل `SetParameter` طلب ضبط معامل عشري أو صحيح أو منطقي إذا طابقت القيمة آخر قيمة كتبتها اللعبة لذلك المعامل، حتى لو تغيّر Animator مباشرةً بين العمليتين، مثلًا باستدعاء دالة ضبط في `Animator` من Lua. تعمل معاملات التشغيل عند كل استدعاء. إذا أردت أن يؤثّر ضبط القيمة نفسها مجددًا، فاستخدم طريقة كتابة واحدة للمعامل. تجد التفاصيل في [دوال ضبط المعاملات](/avatars/parameter-setters/).
:::

يسمح التحقق من صلاحية الوصول بأي نوع من النصوص البرمجية وأي مالك، لذا يمكنك ضبط معاملات الشخصية المحلية من نص برمجي على عالم أو عنصر قابل للاستدعاء أيضًا.

### صورة الشخصية الافتراضية

يجب تنزيل الصورة أولًا، لذا لا تُرجع `RequestImage` قيمة، وتستدعي دالتك عند انتهاء الطلب. يوضّح [مثال الملف الشخصي للاعب وصورة شخصيته الافتراضية](../examples/player-profile-picture) طريقة استخدامها.

| الدالة | الوصف |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | تطلب صورة الشخصية الافتراضية. مرّر `true` لتلقّي `Texture` بدلًا من `Texture2D`. |
| `callback(texture, avatarId)` | تتلقّى دالتك النسيج، أو `nil` عند فشل التنزيل، ومعرّف الشخصية الافتراضية. |
