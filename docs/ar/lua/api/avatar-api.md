---
title: "AvatarAPI"
description: "الاسم العمومي AvatarAPI وكائن Avatar للوصول إلى معرّف الأفاتار وطوله وعظامه ومعاملات Animator وصورته."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

يتيح `AvatarAPI` الوصول إلى أفاتارين، هما أفاتار اللاعب المحلي عبر `AvatarAPI.LocalAvatar` والأفاتار الذي يعمل عليه النص البرمجي عبر `AvatarAPI.CurrentAvatar`. يتيح كائن [Avatar](#avatar) قراءة معرّف الأفاتار وطوله وعظام هيكله البشري ومعاملات مكوّن Animator، وطلب صورته. ترد الاستدعاءات الراجعة عند التحميل والإزالة في قسم [أحداث الأفاتار](./events#avatar-events).

## الخصائص على مستوى النوع [#static-properties]

| الاسم | الوصف |
| --- | --- |
| `LocalAvatar : Avatar` | أفاتار اللاعب المحلي. |
| `CurrentAvatar : Avatar` | الأفاتار الذي يعمل عليه النص البرمجي الحالي. تتاح هذه الخاصية لنصوص الأفاتارات فقط. تؤدي قراءتها من نص في عنصر قابل للاستدعاء أو عالم إلى ظهور الخطأ `Access to property CurrentAvatar (get) denied in a PROP object context.` (أو `WORLD`) وتوقّف النص البرمجي. |

## Avatar [#avatar]

يُستمد كائن `Avatar` من `AvatarAPI` أو من الخاصية `Player.Avatar` في كائن [Player](./player-api#player).

### الخصائص [#properties]

| الخاصية | الوصف |
| --- | --- |
| `AvatarID : string` | معرّف أصل الأفاتار، أو سلسلة نصية فارغة في حال عدم تحميل أي أفاتار. |
| `Wearer : Player` | كائن [Player](./player-api#player) الذي يمثّل اللاعب الذي يستخدم الأفاتار. |
| `IsLoaded : bool` | حالة تحميل أفاتار اللاعب على العميل المحلي. تكون القيمة `false` أثناء تحميله، أو عند عرض نسخة Lookalike أو المجسّم البديل بسبب حظر الأفاتار أو تعذّر تحميله، وكذلك بعد إلغاء تحميل أفاتار مخفي (انظر [أحداث الأفاتار](./events#avatar-events)). |
| `IsHuman : bool` | تحدّد ما إذا كان مكوّن Animator في الأفاتار يستخدم هيكلًا بشريًا. |

### الطول [#height]

| الدالة | الوصف |
| --- | --- |
| `GetHeight() : float` | طول الأفاتار. تُرجع ارتفاع نقطة الرؤية في حال عدم تحميل أي أفاتار. |
| `GetInitialHeight() : float` | طول الأفاتار الأولي، أو `1.6` في حال عدم تحميل أي أفاتار. |

### العظام [#bones]

| الدالة | الوصف |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | تحدّد ما إذا كانت العظمة المحدّدة موجودة في الهيكل البشري للأفاتار. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | موضع العظمة في إحداثيات العالم، أو `nil` إذا لم تكن موجودة. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | دوران العظمة في إحداثيات العالم، أو `nil` إذا لم تكن موجودة. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | القيمتان معًا، أو `nil` إذا لم تكن العظمة موجودة. |

يأتي `HumanBodyBones` من الوحدة `UnityEngine`، كما في `UnityEngine.HumanBodyBones.Head`.

### معاملات Animator [#animator-parameters]

| الدالة | الوصف |
| --- | --- |
| `HasParameter(string parameterName) : bool` | تحدّد ما إذا كان المعامل موجودًا في مكوّن Animator الخاص بالأفاتار. |
| `GetParameterAsBool(string parameterName) : bool` | قيمة المعامل بصيغة منطقية، أو `nil` إذا لم يكن موجودًا. |
| `GetParameterAsInt(string parameterName) : int` | قيمة المعامل بصيغة عدد صحيح، أو `nil` إذا لم يكن موجودًا. |
| `GetParameterAsFloat(string parameterName) : float` | قيمة المعامل بصيغة عدد بفاصلة عائمة، أو `nil` إذا لم يكن موجودًا. |
| `SetParameter(string parameterName, bool/int/float value) : void` | تضبط قيمة المعامل بعد تحويلها إلى نوعه الفعلي. |

تخضع `SetParameter` للقواعد نفسها التي تخضع لها سائر [طرق ضبط المعاملات](/avatars/parameter-setters/). لذلك تكون [المعاملات الأساسية](/avatars/animator-parameters/) مثل `MovementX` أو `GestureLeft` للقراءة فقط، وتتجاهل اللعبة محاولة ضبطها دون إظهار خطأ. يعمل التغيير في أفاتار اللاعب المحلي كما لو حدث من القائمة، فتصل المعاملات المتزامنة إلى اللاعبين الآخرين وتظهر القيمة الجديدة في قسم Advanced Avatar Settings في القائمة السريعة والقائمة الرئيسية. أما عند ضبط معامل في أفاتار لاعب آخر، فلا تتغيّر قيمته إلا على العميل المحلي.

لا تُحدث `SetParameter` أي تغيير في معامل من نوع عدد بفاصلة عائمة أو عدد صحيح أو قيمة منطقية عندما تطابق القيمة آخر قيمة كتبتها اللعبة فيه، حتى لو تغيّر مكوّن Animator مباشرةً في الفترة بين الكتابتين (مثلًا بواسطة دالة ضبط في `Animator` من Lua). تُستثنى معاملات الإطلاق من هذه القاعدة، فهي تُطلَق مجددًا عند كل استدعاء. لضمان سريان القيمة عند تكرارها، يجب الاقتصار على إحدى طريقتَي الكتابة للمعامل نفسه. ترد التفاصيل في صفحة [طرق ضبط المعاملات](/avatars/parameter-setters/).

يمكن لأي نص برمجي استدعاء `SetParameter` بصرف النظر عن المحتوى الذي يتبعه ومالكه. لذلك تستطيع نصوص العوالم والعناصر القابلة للاستدعاء ضبط معاملات الأفاتار المحلي أيضًا. عند تفعيل خيار التشغيل، لا يعمل نص الأفاتار إلا لدى اللاعب الذي يستخدمه، فتُغيّر `AvatarAPI.CurrentAvatar.SetParameter(...)` أفاتار ذلك اللاعب وتصل معاملاته المتزامنة إلى اللاعبين الآخرين.

### صورة الأفاتار [#avatar-picture]

يلزم تنزيل الصورة أولًا، لذا لا تُرجع `RequestImage` أي قيمة، بل تستدعي الدالة المحدّدة عند اكتمال الطلب. يوضّح [مثال الملف الشخصي للاعب وصورة الأفاتار](../examples/player-profile-picture) طريقة استخدامها.

| الدالة | الوصف |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | تطلب صورة الأفاتار. عند تمرير `true` تكون النتيجة من نوع `Texture` بدلًا من `Texture2D`. |
| `callback(texture, avatarId)` | تُستدعى مع النسيج (أو `nil` إذا تعذّر التنزيل) ومعرّف الأفاتار. |
