---
title: "PlayerAPI"
description: "يتيح المتغيّر العمومي PlayerAPI وكائن Player الوصول إلى قوائم اللاعبين ومواضعهم وقيم Animator الأساسية، والتحكّم في حركة اللاعب المحلي ونقله آنيًا وضبط الحركيات العكسية لديه."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

يعرض `PlayerAPI` قائمة لاعبي الجلسة في صورة كائنات [Player](#player)، يتيح كلٌّ منها معرفة هوية اللاعب ومواضعه وقراءة القيم الأساسية في مكوّن Animator لأفاتاره. وتوفّر الواجهة للاعب المحلي أيضًا دوال للحركة والنقل الآني والتحكّم في الطيران وتبديل الأفاتار وضبط أوزان الحركيات العكسية، وتخضع معظم هذه الإمكانات لملكية المحتوى وإعدادات الحركة لدى اللاعب نفسه. وترد الاستدعاءات الراجعة عند الانضمام والمغادرة في [أحداث اللاعبين](./events#player-events).

## الدوال على مستوى النوع [#static-functions]

| الاسم | الوصف |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | اللاعب الذي يحمل اسم المستخدم المحدّد، أو `nil`. |
| `FindPlayerByUserId(string userId) : Player` | اللاعب الذي يحمل معرّف المستخدم المحدّد، أو `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | أقرب لاعب إلى `position`، سواء أكان محليًا أم بعيدًا. |
| `IsFriendsWith(string userId) : bool` | ما إذا كان المستخدم المحدّد من أصدقاء اللاعب المحلي. |

## الخصائص على مستوى النوع [#static-properties]

| الاسم | الوصف |
| --- | --- |
| `LocalPlayer : Player` | اللاعب المحلي. |
| `AllPlayers : List<Player>` | جميع اللاعبين، بمن فيهم اللاعب المحلي. |
| `RemotePlayers : List<Player>` | جميع اللاعبين البعيدين. |
| `PlayerCount : int` | عدد اللاعبين، بمن فيهم اللاعب المحلي. |

## Player [#player]

تُستخدم الأعضاء الواردة في هذا القسم مع كائن `Player` سواء كان يمثّل اللاعب المحلي أم لاعبًا بعيدًا. ولأن مرجع اللاعب يفقد صلاحيته عند مغادرته الجلسة، يُستخدم `IsValid(player)` للتحقّق من أيّ مرجع محفوظ قبل استعماله.

### الخصائص [#properties]

| الاسم | الوصف |
| --- | --- |
| `IsLocal : bool` | ما إذا كان هذا هو اللاعب المحلي. |
| `IsRemote : bool` | ما إذا كان هذا لاعبًا بعيدًا. |
| `Username : string` | اسم مستخدم اللاعب. |
| `UserID : string` | معرّف مستخدم اللاعب. اعتمد على هذا المعرّف عند التعرّف على اللاعب، فاسم المستخدم قابل للتغيير. |
| `Avatar : Avatar` | كائن [Avatar](./avatar-api#avatar) الخاص باللاعب. |
| `Spawnables : List<Spawnable>` | العناصر التي استدعاها اللاعب. انظر [Spawnable](./spawnable-api#spawnable). |
| `Core` | [المعاملات الأساسية](#core-parameters) للاعب. |
| `IsNameplateActive : bool` | ما إذا كانت لوحة اسم اللاعب ظاهرة بحسب إعداد عرض لوحات الأسماء للاعب المحلي أو البعيد. |

### المعاملات الأساسية [#core-parameters]

تتيح `Player.Core` الوصول إلى القيم الأساسية في مكوّن Animator للأفاتار للقراءة فقط. ولأن اللعبة تضبط هذه القيم لتحريك الأفاتار، فقد تختلف عن مدخلات اللاعب الخام. وترد طريقة تحديد كلّ قيمة في مرجع [معاملات Animator](/avatars/animator-parameters/).

| الاسم | الوصف |
| --- | --- |
| `Core.MovementX : float` | قيمة الحركة الجانبية من `-1.0` إلى `1.0`. |
| `Core.MovementY : float` | قيمة الحركة على المحور الأمامي من `-1.0` إلى `1.0`. |
| `Core.GestureLeft : float` | إيماءة اليد اليسرى من `-1.0` إلى `6.0`. تمثّل القيم من `0.0` إلى `1.0` درجة انغلاق القبضة المتدرّجة. انظر [قيم الإيماءات](#gesture-values). |
| `Core.GestureLeftIdx : float` | قيمة إيماءة اليد اليسرى مقرّبة إلى أقرب عدد صحيح. |
| `Core.GestureRight : float` | إيماءة اليد اليمنى ضمن النطاق نفسه. |
| `Core.GestureRightIdx : float` | قيمة إيماءة اليد اليمنى مقرّبة إلى أقرب عدد صحيح. |
| `Core.Crouching : bool` | اللاعب في وضع القرفصاء. |
| `Core.Prone : bool` | اللاعب منبطح. |
| `Core.Flying : bool` | اللاعب يطير أو يستخدم التحكّم في وضع انعدام الجاذبية. |
| `Core.Sitting : bool` | اللاعب جالس. |
| `Core.Swimming : bool` | اللاعب يسبح. |
| `Core.Grounded : bool` | اللاعب مستقرّ على الأرض. تكون القيمة صحيحة أيضًا أثناء السباحة أو الجلوس أو الإيقاف المؤقت. |
| `Core.AFK : bool` | اللاعب غائب. يحدث ذلك عند نزع نظّارة الواقع الافتراضي مع تفعيل رصد الغياب، أو عند تفعيل خيار AFK. |
| `Core.Toggle : int` | حالة التبديل المحدّدة من `0` إلى `7`. |
| `Core.Emote : int` | الحركة التعبيرية المطلوب تشغيلها من `0` (بلا حركة) إلى `8`. تعود القيمة لدى اللاعب المحلي إلى `0` خلال 0.1 ثانية من ضبطها. |
| `Core.CancelEmote : bool` | تكون القيمة صحيحة حين يلزم إيقاف الحركة التعبيرية، مثلًا عند تحرّك اللاعب. |
| `Core.VisemeIdx : int` | فهرس شكل الفم الصوتي الحالي من `0` إلى `14`. انظر [قيم أشكال الفم الصوتية](#viseme-values). |
| `Core.VisemeLoudness : float` | شدّة الصوت لشكل الفم من `0.0` إلى `1.0`. |
| `Core.DistanceTo : float` | المسافة إلى اللاعب المحلي بالأمتار. تكون دائمًا `0.0` للاعب المحلي نفسه. |

:::note[قريبًا في public-nightly]
منذ النسخة 27075534 (2026-12-02)، تعكس `Core.GestureLeftIdx` و`Core.GestureRightIdx` قيمة إيماءة كلّ يد بعد تقريبها، حتى عند غياب المعامل المطابق في وحدة التحكّم في حركة الأفاتار. وكان تحديث كلّ قيمة يقتصر سابقًا على وجود المعامل الذي يحمل اسمها. لدى اللاعب البعيد، تكون قيمة `Core.CancelEmote` عادةً `true` ما دام اللاعب يتحرّك أثناء تشغيل حركة تعبيرية، وتكون `false` في سائر الحالات. وقد تفرض اللعبة القيمة `true` حتى التحديث الدوري التالي عند إظهار الأفاتار مجددًا أو في توقيت مقارب لحركة موت اللاعب في القتال.
:::

#### قيم الإيماءات [#gesture-values]

تطابق قيم الإيماءات أعضاء التعداد `ABI.CCK.Scripts.CVRCommon.GestureIndex` الخاص بطقم CCK في `Assembly-CSharp.dll`.

| القيمة | الإيماءة |
| --- | --- |
| `-1` | يد مفتوحة |
| `0` | وضع محايد |
| من `0` إلى `1` | قبضة متدرّجة، والقيمة `1` تعني قبضة مغلقة بالكامل |
| `2` | الإبهام إلى أعلى |
| `3` | إشارة المسدس باليد |
| `4` | الإشارة بالسبّابة |
| `5` | إشارة النصر (السلام) |
| `6` | إشارة الروك أند رول |

ترد في [إيماءات اليد](/avatars/hand-gestures/) طريقة توليد هذه القيم لكل نوع من أجهزة الإدخال.

#### قيم أشكال الفم الصوتية [#viseme-values]

| الفهرس | شكل الفم الصوتي | الفهرس | شكل الفم الصوتي | الفهرس | شكل الفم الصوتي |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### الموضع والاتجاه [#position-and-orientation]

| الاسم | الوصف |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | موضع اللاعب الحالي بإحداثيات العالم. |
| `GetRotation() : Quaternion` | دوران اللاعب الحالي بإحداثيات العالم. |
| `GetForward(): Vector3` | متّجه الاتجاه الأمامي للاعب. |

### نقطتا الرؤية وصدور الصوت [#view-and-voice-points]

| الاسم | الوصف |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | موضع نقطة الرؤية بإحداثيات العالم. |
| `GetViewPointRotation() : Quaternion` | دوران نقطة الرؤية بإحداثيات العالم. |
| `GetVoicePointPosition() : Vector3` | موضع نقطة صدور الصوت بإحداثيات العالم. |
| `GetVoicePointRotation() : Quaternion` | دوران نقطة صدور الصوت بإحداثيات العالم. |

### الجاذبية [#gravity]

| الاسم | الوصف |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | متّجه الجاذبية الحالي المؤثّر في اللاعب. |
| `GetGravityDirection() : Vector3` | اتجاه الجاذبية المؤثّرة في اللاعب. |

### صورة الملف الشخصي [#profile-picture]

لأن الصورة تُنزَّل أولًا، لا تُرجع دالة `RequestProfileImage` قيمة، بل تستدعي الدالةَ المحدّدة لها عند اكتمال الطلب. ويعرض [مثال صورة الملف الشخصي للاعب وصورة الأفاتار](../examples/player-profile-picture) مراحل العملية كاملةً.

| الاسم | الوصف |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | تطلب صورة الملف الشخصي للاعب. مرّر `true` بوصفه الوسيط الثاني لتلقّي `Texture` بدلًا من `Texture2D`، كما تتطلّب `Material.SetTexture`. |
| `callback(texture, userId)` | تتلقّى دالتك النسيج، أو `nil` عند فشل التنزيل، ومعرّف مستخدم اللاعب. |

### لوحة الاسم [#nameplate]

| الاسم | الوصف |
| --- | --- |
| `GetNameplatePosition() : Vector3` | موضع لوحة الاسم فوق اللاعب بإحداثيات العالم. |

## اللاعب المحلي [#local-player]

تقتصر القيم التي ترجعها الأعضاء التالية على اللاعب المحلي. فعند استدعائها على لاعب بعيد، تُرجع دوال القراءة `nil` ولا يكون للدوال الأخرى أيّ أثر.

### شروط الاستدعاء [#who-can-call-what]

تخضع الاستدعاءات لشرطين إضافيين إلى جانب [قواعد السياق](./context-and-permissions).

لا تُتاح دوال المالك (`Respawn` و`SetFlight` و`SetImmobilized` و`SwitchAvatar` و`SetBodyControl*`) إلا إذا كان سياق المالك محليًا. وينطبق ذلك على أي نص برمجي في العالم، وعلى نصوص الأفاتار الذي يستخدمه اللاعب المحلي (`IsWornByMe`) أو العنصر الذي استدعاه (`IsSpawnedByMe`). ويؤدّي الاستدعاء من أي نص برمجي آخر إلى خطأ في صلاحية الوصول.

يمكن استدعاء دوال الحركة (`SetPosition` و`SetRotation` و`SetControllerVelocity` و`AddForce` و`LaunchCharacter` و`ResetAllForces` و`PauseGroundConstraint` و`TeleportPlayerTo`) من أي نص برمجي، لكنّ تطبيقها يتوقّف على المحتوى الذي يسمح له إعداد *الحركة دون إدخال من المستخدم* بتحريك اللاعب. وتسمح اللعبة دائمًا لنصوص العالم والعناصر التي يستدعيها العالم بتحريك اللاعب. أمّا نصوص الأفاتارات والعناصر القابلة للاستدعاء فتخضع لذلك الإعداد، الذي يسمح افتراضيًا بالأفاتارات التي يستخدمها اللاعب المحلي أو أحد أصدقائه، وبالعناصر التي يستدعيها أيٌّ منهم. ويشترط تشغيل `AddForce` و`LaunchCharacter` و`ResetAllForces` و`PauseGroundConstraint` ومعظم صيغ التحميل الزائد لدالة `TeleportPlayerTo` من أفاتار أو عنصر قابل للاستدعاء أن يسمح العالم أيضًا بالطيران. وعندما يبدو أن استدعاء دالة حركة من أفاتار اللاعب المحلي لا يُحدث أثرًا، يبدأ التحقّق بإعداد الحركة وسماح العالم بالطيران.

### الخصائص [#properties-1]

| الاسم | الوصف |
| --- | --- |
| `IsAuthenticated : bool` | ما إذا جرى التحقّق من هوية اللاعب. |
| `IsUsingVR : bool` | ما إذا كان اللاعب يستخدم الواقع الافتراضي. |
| `ImmersionDepth : float` | مدى غمر اللاعب في الماء، من `0` (خارج الماء) إلى `1` (مغمور بالكامل). |
| `IsImmobilized : bool` | ما إذا كان اللاعب ممنوعًا من الحركة. |
| `IsFlying : bool` | ما إذا كان اللاعب يطير. |
| `IsFlyingWithNoClip : bool` | ما إذا كان اللاعب يطير دون تصادم. |
| `IsFlightAllowed : bool` | ما إذا كان العالم الحالي يسمح بالطيران. |

### الدوال [#methods]

| الاسم | الوصف |
| --- | --- |
| `GetHeadingOffset() : float` | الزاوية بين الاتجاه الأمامي لمساحة اللعب والاتجاه الأمامي الحالي للاعب. |
| `GetPlaySpaceScale() : float` | نسبة طول الشخصية الافتراضية إلى طول اللاعب الحقيقي. |
| `GetPlaySpaceOffset() : Vector3` | الإزاحة المحلية من مركز مساحة اللعب إلى موضع اللاعب. |
| `GetControllerVelocity() : Vector3` | السرعة المتّجهة الحالية لوحدة تحكّم اللاعب. |

### الحركة [#movement]

| الاسم | الوصف |
| --- | --- |
| `Respawn() : void` | تعيد إظهار اللاعب. للمالك فقط. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | تضبط حالة الطيران وحالة تجاوز التصادم. للمالك فقط. |
| `SetImmobilized(bool isImmobilized) : void` | تمنع اللاعب من الحركة أو تسمح له بها مجددًا. للمالك فقط. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | تؤثّر بقوة في اللاعب. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | تقذف اللاعب بالسرعة المتّجهة المحدّدة. |
| `ResetAllForces() : void` | تلغي جميع القوى المؤثّرة في اللاعب. |
| `PauseGroundConstraint() : void` | تعلّق قيد ملازمة الأرض لمدة 0.1 ثانية كي يتمكّن اللاعب من مغادرتها. |
| `SetControllerVelocity(Vector3 velocity) : void` | تضبط السرعة المتّجهة لوحدة تحكّم اللاعب. |
| `SetPosition(Vector3 worldPosition) : void` | تنقل اللاعب دون استيفاء أو تثبيت على الأرض أو إبقاء سرعته. لمزيد من التحكّم، استخدم [النقل الآني](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | تدوّر اللاعب بالطريقة نفسها. |

### النقل الآني [#teleportation]

| الاسم | الوصف |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | تنقل اللاعب آنيًا إلى موضع محدّد، مع إمكانية تطبيق فرق في الدوران. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | تنقل اللاعب آنيًا إلى موضع ودوران محدّد بزوايا أويلر. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | تنقل اللاعب آنيًا إلى موضع ودوران محدّدين. تتجاوز هذه الصيغة التحقّق من سماح العالم بالطيران. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | تنقل اللاعب آنيًا إلى موضع مكوّن Transform واتجاهه. |

### إدارة الأفاتار [#avatar-management]

| الاسم | الوصف |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | تحمّل شخصية افتراضية للاعب المحلي. تُرجع `false` خلال مهلة الانتظار المشتركة لتبديل الشخصيات، ومدّتها 3 ثوانٍ. للمالك فقط. |

### التحكّم في الحركيات العكسية (IK) [#ik-control]

#### الخصائص [#properties-2]

| الاسم | الوصف |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | المحور المحلي لعظمة اليد اليسرى من المعصم نحو راحة اليد. |
| `IKLeftPalmToThumbAxis : Vector3` | المحور المحلي لعظمة اليد اليسرى من راحة اليد نحو الإبهام. |
| `IKRightWristToPalmAxis : Vector3` | المحور نفسه من المعصم نحو راحة اليد اليمنى. |
| `IKRightPalmToThumbAxis : Vector3` | المحور نفسه من راحة اليد اليمنى نحو الإبهام. |

#### الدوال [#methods-1]

تقبل هذه الدوال أوزانًا تتراوح بين `0.0` و`1.0`، ويقتصر استدعاؤها جميعًا على المالك.

| الاسم | الوصف |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | وزن التحكّم في الرأس ضمن نظام الجسم. |
| `SetBodyControlPelvisWeight(float value) : void` | وزن التحكّم في الحوض ضمن نظام الجسم. |
| `SetBodyControlLeftArmWeight(float value) : void` | وزن التحكّم في الذراع اليسرى ضمن نظام الجسم. |
| `SetBodyControlRightArmWeight(float value) : void` | وزن التحكّم في الذراع اليمنى ضمن نظام الجسم. |
| `SetBodyControlLeftLegWeight(float value) : void` | وزن التحكّم في الساق اليسرى ضمن نظام الجسم. |
| `SetBodyControlRightLegWeight(float value) : void` | وزن التحكّم في الساق اليمنى ضمن نظام الجسم. |
| `SetBodyControlLocomotionWeight(float value) : void` | وزن التحكّم في التنقّل ضمن نظام الجسم. |
