---
title: "AvatarAPI"
description: "الاسم العمومي AvatarAPI وكائن Avatar للوصول إلى بيانات الأفاتار، ومنها معرّفه وطوله وعظامه ومعاملات Animator وصورته."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

يتيح الاسم العمومي `AvatarAPI` الوصول إلى أفاتار اللاعب المحلي عبر `AvatarAPI.LocalAvatar`، وإلى الأفاتار الذي يعمل عليه النص البرمجي عبر `AvatarAPI.CurrentAvatar`. ومن كائن [Avatar](#avatar) يمكن قراءة معرّف الأفاتار وطوله وعظام هيكله البشري ومعاملات مكوّن Animator، فضلًا عن طلب صورته. وترد الاستدعاءات الراجعة عند التحميل والإزالة في قسم [أحداث الأفاتار](./events#avatar-events).

## الخصائص على مستوى النوع [#static-properties]

| الاسم | الوصف |
| --- | --- |
| `LocalAvatar : Avatar` | الشخصية الافتراضية للاعب المحلي. |
| `CurrentAvatar : Avatar` | الشخصية الافتراضية التي يعمل عليها هذا النص البرمجي. تتوفّر في النصوص البرمجية للشخصيات الافتراضية فقط. تتلقّى النصوص الأخرى خطأ في صلاحية الوصول. |

## Avatar [#avatar]

يتوفّر كائن `Avatar` إما عبر `AvatarAPI`، وإما عبر الخاصية `Player.Avatar` على كائن [Player](./player-api#player).

### الخصائص [#properties]

| الخاصية | الوصف |
| --- | --- |
| `AvatarID : string` | معرّف أصل الشخصية الافتراضية. |
| `Wearer : Player` | كائن [Player](./player-api#player) الذي يمثّل اللاعب الذي يرتدي الشخصية الافتراضية. |
| `IsLoaded : bool` | ما إذا كانت هناك شخصية افتراضية محمّلة. |
| `IsHuman : bool` | ما إذا كان Animator للشخصية الافتراضية يستخدم هيكلًا بشريًا. |

### الطول [#height]

| الدالة | الوصف |
| --- | --- |
| `GetHeight() : float` | طول الشخصية الافتراضية. تُرجع الدالة ارتفاع نقطة الرؤية إذا لم تكن هناك شخصية افتراضية محمّلة. |
| `GetInitialHeight() : float` | الطول الابتدائي للشخصية الافتراضية. تُرجع الدالة `1.6` إذا لم تكن هناك شخصية افتراضية محمّلة. |

### العظام [#bones]

| الدالة | الوصف |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | ما إذا كانت الشخصية الافتراضية تحتوي على هذه العظمة من الهيكل البشري. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | موضع العظمة بإحداثيات العالم، أو `nil` إذا لم تكن موجودة. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | دوران العظمة بإحداثيات العالم، أو `nil` إذا لم تكن موجودة. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | القيمتان معًا، أو `nil` إذا لم تكن العظمة موجودة. |

يتوفّر التعداد `HumanBodyBones` في وحدة `UnityEngine`، ومن قيمه `UnityEngine.HumanBodyBones.Head`.

### معاملات Animator [#animator-parameters]

| الدالة | الوصف |
| --- | --- |
| `HasParameter(string parameterName) : bool` | ما إذا كان Animator للشخصية الافتراضية يحتوي على هذا المعامل. |
| `GetParameterAsBool(string parameterName) : bool` | قيمة المعامل بصيغة منطقية، أو `nil` إذا لم يكن موجودًا. |
| `GetParameterAsInt(string parameterName) : int` | قيمة المعامل في صورة عدد صحيح، أو `nil` إذا لم يكن موجودًا. |
| `GetParameterAsFloat(string parameterName) : float` | قيمة المعامل بصيغة عشرية، أو `nil` إذا لم يكن موجودًا. |
| `SetParameter(string parameterName, bool/int/float value) : void` | تضبط الدالة المعامل بعد تحويل القيمة إلى نوعه الفعلي. |

تخضع الدالة `SetParameter` لقواعد [دوال ضبط المعاملات](/avatars/parameter-setters/) الأخرى، فتتجاهل من دون تنبيه أي محاولة لضبط [المعاملات الأساسية](/avatars/animator-parameters/) مثل `MovementX` أو `GestureLeft`، إذ تقتصر هذه المعاملات على القراءة. وعلى أفاتار اللاعب المحلي، يمرّ الاستدعاء عبر `PlayerSetup.ChangeAnimatorParam`، فتصل قيم المعاملات المتزامنة إلى اللاعبين الآخرين وتُحدَّث قائمة AAS. أما إذا كان الأفاتار للاعب بعيد، فتقتصر تغييرات القيمة على العميل المحلي.

:::note[قريبًا في public-nightly]
اعتبارًا من النسخة 27075534 (2026-12-02)، لا تُحدث الدالة `SetParameter` أي تغيير في معامل يقبل عددًا بفاصلة عائمة أو عددًا صحيحًا أو قيمة منطقية إذا طابقت القيمة المطلوبة آخر قيمة كتبتها اللعبة إلى ذلك المعامل، حتى لو تغيّرت قيمته في مكوّن Animator مباشرةً في الأثناء، مثلًا باستدعاء دالة ضبط في `Animator` من Lua. وتُستثنى المعاملات من نوع Trigger، إذ تُفعَّل مجددًا مع كل استدعاء. وإذا كان المطلوب إعادة تطبيق قيمة سبق ضبطها، فيلزم عدم الجمع بين طريقتَي الكتابة على المعامل نفسه. وترد التفاصيل في صفحة [دوال ضبط المعاملات](/avatars/parameter-setters/).
:::

يجيز التحقّق من صلاحية الوصول ضبط المعاملات بصرف النظر عن نوع النص البرمجي أو هوية المالك، لذا يمكن لنص برمجي تابع لعالم أو عنصر قابل للاستدعاء أن يضبط معاملات الأفاتار المحلي أيضًا.

### صورة الأفاتار [#avatar-picture]

يتطلّب الحصول على الصورة تنزيلها أولًا، لذلك لا تُرجع الدالة `RequestImage` قيمة، بل تستدعي الدالة الممرّرة إليها عند اكتمال الطلب. ويبيّن [مثال الملف الشخصي للاعب وصورة الأفاتار](../examples/player-profile-picture) طريقة استخدامها.

| الدالة | الوصف |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | تطلب صورة الشخصية الافتراضية. مرّر `true` لتلقّي `Texture` بدلًا من `Texture2D`. |
| `callback(texture, avatarId)` | تتلقّى دالتك النسيج، أو `nil` عند فشل التنزيل، ومعرّف الشخصية الافتراضية. |
