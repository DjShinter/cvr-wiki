---
title: "PlayerAPI"
description: "المتغيّر العمومي PlayerAPI وكائن Player لقوائم اللاعبين وقيم Animator الأساسية والمواضع، والتحكّم في حركة اللاعب المحلي ونقله آنيًا وضبط الحركيات العكسية لديه."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

يعرض `PlayerAPI` لاعبي الجلسة في صورة كائنات [Player](#player). ويتيح كل كائن معرفة هوية اللاعب وقيم Animator الأساسية ومواضعه. تتوفّر للاعب المحلي أيضًا إمكانات الحركة والنقل الآني والطيران وتبديل الأفاتار وضبط أوزان الحركيات العكسية، ولا يعمل بعضها إلا لدى مالك المحتوى، كما تخضع الحركة لإعدادات اللاعب نفسه. ولا يحرّك كل عميل إلا لاعبه المحلي، فلا يستطيع نص برمجي تحريك اللاعبين الآخرين بالقوة. وترد الاستدعاءات الراجعة عند الانضمام والمغادرة في [أحداث اللاعبين](./events#player-events).

## الدوال على مستوى النوع [#static-functions]

| الاسم | الوصف |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | اللاعب الذي يطابق اسمه اسم المستخدم المحدّد تمامًا (مع مراعاة حالة الأحرف)، أو `nil`. |
| `FindPlayerByUserId(string userId) : Player` | اللاعب صاحب معرّف المستخدم المحدّد، أو `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | أقرب لاعب (محلي أو بعيد) إلى `position`، أو `nil` إذا لم يكن هناك لاعب ضمن مسافة تقارب 3 كم. |
| `IsFriendsWith(string userId) : bool` | ما إذا كان اللاعب المحلي صديقًا للمستخدم المحدّد. وتكون القيمة أيضًا `true` عند تمرير معرّف اللاعب المحلي نفسه. |

## الخصائص على مستوى النوع [#static-properties]

| الاسم | الوصف |
| --- | --- |
| `LocalPlayer : Player` | اللاعب المحلي. |
| `AllPlayers : List<Player>` | جميع اللاعبين، بمن فيهم اللاعب المحلي. |
| `RemotePlayers : List<Player>` | جميع اللاعبين البعيدين. |
| `PlayerCount : int` | عدد اللاعبين، بمن فيهم اللاعب المحلي. |

## Player [#player]

يمثّل كائن `Player` اللاعب المحلي أو لاعبًا بعيدًا، وتعمل الأعضاء الواردة في هذا القسم في الحالتين. يلزم التحقّق من صلاحية مرجع اللاعب المحفوظ سابقًا باستخدام `IsValid(player)` قبل استعماله، إذ يفقد المرجع صلاحيته عند مغادرة اللاعب.

### الخصائص [#properties]

| الاسم | الوصف |
| --- | --- |
| `IsLocal : bool` | ما إذا كان الكائن يمثّل اللاعب المحلي. |
| `IsRemote : bool` | ما إذا كان الكائن يمثّل لاعبًا بعيدًا. |
| `Username : string` | اسم المستخدم الخاص باللاعب. |
| `UserID : string` | معرّف مستخدم اللاعب. يُعتمد هذا المعرّف للتعرّف على اللاعب بدلًا من اسم المستخدم. |
| `Avatar : Avatar` | كائن [Avatar](./avatar-api#avatar) الخاص باللاعب. |
| `Spawnables : List<Spawnable>` | العناصر التي استدعاها اللاعب (انظر [Spawnable](./spawnable-api#spawnable)). |
| `Core` | [المعاملات الأساسية](#core-parameters) للاعب. |
| `IsNameplateActive : bool` | ما إذا كانت لوحة اسم هذا اللاعب ظاهرة بحسب إعداد لوحات أسماء اللاعبين المحليين أو البعيدين. |

### المعاملات الأساسية [#core-parameters]

تتيح `Player.Core` الوصول للقراءة فقط إلى القيم الأساسية في مكوّن Animator للأفاتار. وتتحكّم اللعبة في هذه القيم لتحريك الأفاتار، لذا قد تختلف عن مدخلات اللاعب الخام. ويشرح مرجع [معاملات Animator](/avatars/animator-parameters/) كيفية توليد كل قيمة.

| الاسم | الوصف |
| --- | --- |
| `Core.MovementX : float` | قيمة الحركة الجانبية، من `-1.0` إلى `1.0`. |
| `Core.MovementY : float` | قيمة الحركة على المحور الأمامي، من `-1.0` إلى `1.0`. |
| `Core.GestureLeft : float` | إيماءة اليد اليسرى، من `-1.0` إلى `6.0`. وتمثّل القيم من `0.0` إلى `1.0` درجة انغلاق القبضة المتدرّجة. انظر [قيم الإيماءات](#gesture-values). |
| `Core.GestureLeftIdx : float` | إيماءة اليد اليسرى مقرّبة إلى أقرب عدد صحيح. |
| `Core.GestureRight : float` | إيماءة اليد اليمنى ضمن النطاق نفسه. |
| `Core.GestureRightIdx : float` | إيماءة اليد اليمنى مقرّبة إلى أقرب عدد صحيح. |
| `Core.Crouching : bool` | اللاعب في وضع القرفصاء. |
| `Core.Prone : bool` | اللاعب منبطح. |
| `Core.Flying : bool` | اللاعب يطير (أو يستخدم التحكّم في وضع انعدام الجاذبية). |
| `Core.Sitting : bool` | اللاعب جالس. |
| `Core.Swimming : bool` | اللاعب يسبح. |
| `Core.Grounded : bool` | اللاعب مستقرّ على الأرض (وتكون القيمة صحيحة أيضًا أثناء السباحة أو الجلوس أو الإيقاف المؤقت). |
| `Core.AFK : bool` | اللاعب غائب (عند نزع نظّارة الواقع الافتراضي مع تفعيل رصد الغياب، أو عند تفعيل خيار AFK). |
| `Core.Toggle : int` | حالة التبديل المختارة، من `0` إلى `7`. |
| `Core.Emote : int` | الحركة التعبيرية المطلوب تشغيلها، من `0` (بلا حركة) إلى `8`. تعود القيمة لدى اللاعب المحلي إلى `0` خلال 0.1 ثانية من ضبطها. |
| `Core.CancelEmote : bool` | تكون القيمة صحيحة عندما يلزم إيقاف حركة تعبيرية، مثلًا عند تحرّك اللاعب. |
| `Core.VisemeIdx : int` | فهرس شكل الفم الصوتي الحالي، من `0` إلى `14`. انظر [قيم أشكال الفم الصوتية](#viseme-values). |
| `Core.VisemeLoudness : float` | شدّة الصوت لشكل الفم الصوتي، من `0.0` إلى `1.0`. |
| `Core.DistanceTo : float` | المسافة إلى اللاعب المحلي بالأمتار. وتساوي دائمًا `0.0` للاعب المحلي نفسه. |

تتبع قيمتا `Core.GestureLeftIdx` و`Core.GestureRightIdx` قيمة الإيماءة بعد تقريبها، حتى عند غياب معامل بالاسم المطابق في وحدة التحكّم في حركة الأفاتار. وتكون قيمة `Core.CancelEmote` لدى اللاعبين البعيدين عادةً `true` فقط عند تحرّك اللاعب أثناء تشغيل حركة تعبيرية، و`false` في سائر الحالات. وقد تفرض اللعبة القيمة `true` حتى التحديث المعتاد التالي عند إعادة إظهار الأفاتار أو قرب تشغيل حركة الموت في القتال. وقبل 2026.4.0، كانت اللعبة تحدّث قيمتَي `Idx` فقط إذا عرّفتهما وحدة التحكّم.

#### قيم الإيماءات [#gesture-values]

تطابق هذه القيم تعداد CCK المسمّى `ABI.CCK.Scripts.CVRCommon.GestureIndex` في `Assembly-CSharp.dll`.

| القيمة | الإيماءة |
| --- | --- |
| `-1` | يد مفتوحة |
| `0` | وضع محايد |
| من `0` إلى `1` | قبضة متدرّجة (القيمة `1` تعني قبضة مغلقة بالكامل) |
| `2` | الإبهام إلى أعلى |
| `3` | إشارة المسدس باليد |
| `4` | الإشارة بالسبّابة |
| `5` | إشارة النصر (السلام) |
| `6` | إشارة الروك أند رول |

تشرح صفحة [إيماءات اليد](/avatars/hand-gestures/) كيفية توليد هذه القيم باستخدام كل جهاز إدخال.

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
| --- | --- |
| `GetPosition() : Vector3` | الموضع الحالي للاعب بإحداثيات العالم. |
| `GetRotation() : Quaternion` | الدوران الحالي للاعب بإحداثيات العالم. |
| `GetForward(): Vector3` | متّجه الاتجاه الأمامي للاعب. |

### نقطتا الرؤية والصوت [#view-and-voice-points]

| الاسم | الوصف |
| --- | --- |
| `GetViewPointPosition() : Vector3` | موضع نقطة الرؤية في العالم. |
| `GetViewPointRotation() : Quaternion` | دوران نقطة الرؤية في العالم. |
| `GetVoicePointPosition() : Vector3` | موضع نقطة الصوت في العالم. |
| `GetVoicePointRotation() : Quaternion` | دوران نقطة الصوت في العالم. |

عندما يعرض العميل المحلي لاعبًا بعيدًا باستخدام نسخة Lookalike أو المجسّم البديل، تقرأ الدوال الأربع نقطتَي الرؤية والصوت من النموذج المعروض، فتتبعان رأسه.

### الجاذبية [#gravity]

| الاسم | الوصف |
| --- | --- |
| `GetGravity() : Vector3` | متّجه الجاذبية المؤثّرة حاليًا في اللاعب. |
| `GetGravityDirection() : Vector3` | اتجاه الجاذبية المؤثّرة في اللاعب. |

### صورة الملف الشخصي [#profile-picture]

يتطلّب الحصول على الصورة تنزيلها أولًا، لذا لا تُعيد `RequestProfileImage` قيمة، بل تستدعي الدالة الممرّرة إليها عند اكتمال الطلب. ويوضّح [مثال صورة الملف الشخصي للاعب وصورة الأفاتار](../examples/player-profile-picture) العملية كاملةً.

| الاسم | الوصف |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | تطلب صورة الملف الشخصي للاعب. يتيح تمرير `true` وسيطًا ثانيًا تلقّي `Texture` بدلًا من `Texture2D` (وهو مطلوب عند استخدام `Material.SetTexture`). |
| `callback(texture, userId)` | تُستدعى مع النسيج (أو `nil` إذا فشل التنزيل) ومعرّف مستخدم اللاعب. |

### لوحة الاسم [#nameplate]

| الاسم | الوصف |
| --- | --- |
| `GetNameplatePosition() : Vector3` | موضع لوحة الاسم فوق اللاعب بإحداثيات العالم. |

## اللاعب المحلي [#local-player]

لا تُعيد الأعضاء التالية قيمًا إلا للاعب المحلي. وعند استخدامها مع لاعب بعيد، تعيد دوال القراءة `nil` ولا تنفّذ سائر الدوال أي إجراء.

### أذونات استدعاء الدوال [#who-can-call-what]

يُطبّق شرطان إضافيان إلى جانب [قواعد السياق](./context-and-permissions).

تعمل الدوال المخصّصة للمالك (`Respawn` و`SetFlight` و`SetImmobilized` و`SwitchAvatar` و`SetBodyControl*`) فقط عندما يكون اللاعب المحلي مالكًا للمحتوى الذي ينتمي إليه النص البرمجي. ويشمل ذلك أي نص برمجي في عالم، أو نصًا على أفاتار لدى عميل اللاعب الذي يستخدمه (`IsWornByMe`)، أو نصًا على عنصر قابل للاستدعاء لدى عميل اللاعب الذي استدعاه (`IsSpawnedByMe`). وفي أي سياق آخر، يتسبّب الاستدعاء في الخطأ `Access to method Respawn denied in a OTHER owner context.` ويتوقّف النص البرمجي.

يمكن لأي نص برمجي استدعاء دوال الحركة (`SetPosition` و`SetRotation` و`SetControllerVelocity` و`AddForce` و`LaunchCharacter` و`ResetAllForces` و`PauseGroundConstraint` و`TeleportPlayerTo`)، لكن اللعبة لا تنفّذها إلا إذا سمح إعداد الحركة دون مدخلات المستخدم لدى اللاعب (move without user input) بمصدر النص. وتُسمح دائمًا نصوص العوالم والعناصر التي يستدعيها العالم. أما نصوص الأفاتارات والعناصر القابلة للاستدعاء فتخضع لهذا الإعداد، ويسمح افتراضيًا بالمحتوى الذي يستخدمه أو يستدعيه اللاعب المحلي أو أحد أصدقائه. إضافةً إلى ذلك، لا تعمل `AddForce` و`LaunchCharacter` و`ResetAllForces` و`PauseGroundConstraint` ومعظم صيغ التحميل الزائد للدالة `TeleportPlayerTo` من الأفاتارات والعناصر إلا إذا كان العالم يسمح بالطيران. وعندما يبدو أنّ استدعاء دالة حركة من أفاتار لا يُحدث أي أثر، يبدأ التحقّق من هذين الإعدادين.

### الخصائص [#properties-1]

| الاسم | الوصف |
| --- | --- |
| `IsAuthenticated : bool` | ما إذا كان اللاعب قد اجتاز المصادقة. |
| `IsUsingVR : bool` | ما إذا كان اللاعب يستخدم الواقع الافتراضي. |
| `ImmersionDepth : float` | درجة غمر اللاعب في الماء، من `0` (غير مغمور) إلى `1` (مغمور بالكامل). |
| `IsImmobilized : bool` | ما إذا كان اللاعب مثبّتًا في مكانه. |
| `IsFlying : bool` | ما إذا كان اللاعب يطير. |
| `IsFlyingWithNoClip : bool` | ما إذا كان اللاعب يطير دون تصادم. |
| `IsFlightAllowed : bool` | ما إذا كان العالم الحالي يسمح بالطيران. |

### الدوال [#methods]

| الاسم | الوصف |
| --- | --- |
| `GetHeadingOffset() : float` | الزاوية بين الاتجاه الأمامي لمساحة اللعب والاتجاه الأمامي الحالي للاعب. |
| `GetPlaySpaceScale() : float` | نسبة ارتفاع الأفاتار إلى طول اللاعب الحقيقي. |
| `GetPlaySpaceOffset() : Vector3` | الإزاحة المحلية من مركز مساحة اللعب إلى موضع اللاعب. |
| `GetControllerVelocity() : Vector3` | السرعة المتّجهة الحالية لمتحكّم اللاعب. |

### الحركة [#movement]

| الاسم | الوصف |
| --- | --- |
| `Respawn() : void` | تعيد ظهور اللاعب. للمالك فقط. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | تضبط حالتي الطيران وتجاوز التصادم. للمالك فقط. |
| `SetImmobilized(bool isImmobilized) : void` | تثبّت اللاعب في مكانه أو تحرّره. للمالك فقط. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | تؤثّر في اللاعب بقوة. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | تقذف اللاعب بسرعة متّجهة محدّدة. |
| `ResetAllForces() : void` | تلغي جميع القوى المؤثّرة في اللاعب. |
| `PauseGroundConstraint() : void` | تعلّق قيد ملازمة الأرض لمدة 0.1 ثانية حتى يتمكّن اللاعب من مغادرتها. |
| `SetControllerVelocity(Vector3 velocity) : void` | تضبط سرعة متحكّم اللاعب. |
| `SetPosition(Vector3 worldPosition) : void` | تنقل اللاعب دون استيفاء تدريجي أو تثبيت على الأرض أو احتفاظ بالسرعة. يتيح [النقل الآني](#teleportation) تحكّمًا أدقّ. |
| `SetRotation(Quaternion worldRotation) : void` | تغيّر دوران اللاعب بالطريقة نفسها. |

### النقل الآني [#teleportation]

| الاسم | الوصف |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | تنقل اللاعب آنيًا إلى موضع معيّن مع إمكانية تطبيق فرق في الدوران. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | تنقل اللاعب آنيًا إلى موضع ودوران بزوايا أويلر. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | تنقل اللاعب آنيًا إلى موضع ودوران. تتجاوز هذه الصيغة التحقّق من سماح العالم بالطيران. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | تنقل اللاعب آنيًا إلى موضع مكوّن Transform واتجاهه. |

### إدارة الأفاتار [#avatar-management]

| الاسم | الوصف |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | تحمّل أفاتارًا للاعب المحلي. تُعيد `false` خلال فترة الانتظار المشتركة بين عمليات تبديل الأفاتار، ومدّتها 3 ثوانٍ. للمالك فقط. |

### التحكّم في الحركيات العكسية [#ik-control]

#### الخصائص [#properties-2]

| الاسم | الوصف |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | المحور المحلي لعظمة اليد اليسرى المتّجه من المعصم إلى راحة اليد. |
| `IKLeftPalmToThumbAxis : Vector3` | المحور المحلي لعظمة اليد اليسرى المتّجه من راحة اليد إلى الإبهام. |
| `IKRightWristToPalmAxis : Vector3` | المحور المناظر من المعصم إلى راحة اليد اليمنى. |
| `IKRightPalmToThumbAxis : Vector3` | المحور المناظر من راحة اليد اليمنى إلى الإبهام. |

#### الدوال [#methods-1]

تتراوح جميع الأوزان من `0.0` إلى `1.0`، وتقتصر هذه الدوال كلّها على المالك.

| الاسم | الوصف |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | وزن الرأس في نظام التحكّم في الجسم. |
| `SetBodyControlPelvisWeight(float value) : void` | وزن الحوض في نظام التحكّم في الجسم. |
| `SetBodyControlLeftArmWeight(float value) : void` | وزن الذراع اليسرى في نظام التحكّم في الجسم. |
| `SetBodyControlRightArmWeight(float value) : void` | وزن الذراع اليمنى في نظام التحكّم في الجسم. |
| `SetBodyControlLeftLegWeight(float value) : void` | وزن الساق اليسرى في نظام التحكّم في الجسم. |
| `SetBodyControlRightLegWeight(float value) : void` | وزن الساق اليمنى في نظام التحكّم في الجسم. |
| `SetBodyControlLocomotionWeight(float value) : void` | وزن التنقّل في نظام التحكّم في الجسم. |
