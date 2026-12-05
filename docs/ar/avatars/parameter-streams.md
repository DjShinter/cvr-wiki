---
title: "تدفّقات المعاملات"
description: "مرجع لقيم CVRParameterStreamEntry.Type، وهي مصادر البيانات التي يستطيع CVRParameterStream تمريرها وقت التشغيل إلى معامل في Animator أو مخزن متغيّرات أو قيمة عشرية مخصّصة أو Animator لشخصية افتراضية."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "52b56a6678ba"
---

يُمرّر مكوّن `CVRParameterStream` بيانات اللعبة إلى محتواك، مثل الوقت وحالة النظّارة وزمن الاستجابة والسرعة والصحة. يقرأ كل مدخل أحد المصادر أدناه ويكتب الناتج في معامل في Animator، أو في `CVRVariableBuffer`، أو في قيمة عشرية مخصّصة لعنصر قابل للاستدعاء، أو في معامل في Animator لشخصية افتراضية. تسرد الجداول كل قيم التعداد `CVRParameterStreamEntry.Type` ومعرّفاتها الرقمية. يحفظ Unity هذه المعرّفات بالتسلسل، لذا تجد فجوات في ترقيمها.

## كيف يعمل مدخل التدفّق

يحتوي كل مدخل على الحقول الآتية.

| الحقل | الغرض |
|---|---|
| `type` | مصدر البيانات الذي تريد قراءته (انظر الجداول أدناه). |
| `targetType` | `Animator` أو `VariableBuffer` أو `AvatarAnimator` أو `CustomFloat`. |
| `applicationType` | طريقة تطبيق القيمة، مثل `Override` و`AddToCurrent` و`MultiplyWithStatic` و`Clamp` و`Remap` و`CompareEquals`. |
| `staticValue` (وحتى `staticValue4`) | القيم التي تستخدمها أوضاع الجمع والضرب والمقارنة والتقييد وتحويل النطاق. |
| `parameterName` و`target` | وجهة الكتابة. |

تُنفّذ `CVRParameterStreamEntry.CheckUpdate(stream, slowUpdate)` عند كل تحديث في Unity (أو عند كل تحديث بطيء إذا كان الهدف من نوع `VariableBuffer`). تقرأ الدالة المصدر في المتغيّر المحلي `value` (أو `intValue` إذا كان المصدر يولّد قيمة بذرية)، ثم تطبّق الوضع الذي اخترته وتكتب الناتج.

تختلف طريقة الكتابة بحسب الهدف. لا يكتب `AvatarAnimator` إلا إذا كان التدفّق تابعًا لشخصية اللاعب المحلي نفسه. وتتم الكتابة عبر `PlayerSetup.ChangeAnimatorParam`، فتُتخطّى المعاملات الأساسية وتصل المعاملات المتزامنة إلى اللاعبين الآخرين (راجع [طرق ضبط المعاملات](/avatars/parameter-setters/)). ويكتب `Animator` مباشرةً في مكوّن `Animator` في Unity، بينما يكتب `CustomFloat` في `syncValues` للعنصر القابل للاستدعاء.

## مصادر البيانات

### الوقت

| المعرّف | المصدر | الوصف |
|---|---|---|
| `0` | `TimeSeconds` | عدد الثواني منذ منتصف الليل بالتوقيت المحلي. |
| `10` | `TimeSecondsUtc` | عدد الثواني منذ منتصف الليل بالتوقيت العالمي المنسّق (UTC). |
| `11` | `DateTimeSecondsUtc` | الثواني المنقضية منذ 1970-01-01 بالتوقيت العالمي المنسّق (على غرار توقيت Unix). |

### النظّارة وتركيز النافذة والتقريب

| المعرّف | المصدر | الوصف |
|---|---|---|
| `20` | `DeviceMode` | `1` في وضع الواقع الافتراضي، و`0` في وضع سطح المكتب. |
| `30` | `HeadsetOnHead` | `1` ما دام مستشعر القرب يستشعر ارتداء النظّارة. |
| `31` | `GameFocused` | `1` ما دامت نافذة اللعبة هي النافذة النشطة. |
| `40` | `ZoomFactor` | معامل التقريب الحالي، بما في ذلك التقريب عبر المنظار. |
| `50` | `ZoomFactorCurve` | قيمة `ZoomFactor` بعد تطبيق منحنى عليها. |
| `130` | `TimeSinceHeadsetRemoved` | `Time.time - HeadsetLastOnHead` بالثواني. |
| `131` | `TimeSinceGameUnfocused` | `Time.time - LastFocusChangeTime` بالثواني. |
| `132` | `TimeSinceAFK` | `Time.time - TimeAFKStarted` خلال حالة الغياب، و`0` في غير ذلك. |

### العينان وشكل الفم الصوتي

| المعرّف | المصدر | الوصف |
|---|---|---|
| `60` / `70` | `EyeMovementLeftX` / `EyeMovementLeftY` | `EyeAngleInOut` و`EyeAngleDownUp` للعين اليسرى. |
| `80` / `90` | `EyeMovementRightX` / `EyeMovementRightY` | القيمتان المقابلتان للعين اليمنى. |
| `100` / `110` | `EyeBlinkingLeft` / `EyeBlinkingRight` | `blinkProgressLeft` و`blinkProgressRight`. |
| `120` | `VisemeLevel` | `LipSyncManager._visemeLoudness`. |

### قياسات الشخصية الافتراضية

| المعرّف | المصدر | الوصف |
|---|---|---|
| `400` | `AvatarHeight` | طول الشخصية الافتراضية بعد المعايرة التلقائية. |
| `401` | `AvatarUpright` | الضرب القياسي لمتّجه الأعلى في الشخصية الافتراضية ومتّجه الأعلى في إحداثيات العالم. |
| `140` | `TimeSinceLocalAvatarLoaded` | `Time.time - timeAvatarLoaded`. |

### حالة اللاعب المحلي

| المعرّف | المصدر | الوصف |
|---|---|---|
| `150` | `LocalWorldDownloadPercentage` | نسبة تقدّم التنزيل (`0..1`) أثناء التحميل. |
| `160` | `LocalFPS` | `1f / Time.deltaTime`. |
| `170` | `LocalPing` | `NetworkManager.GameNetworkPing`. |
| `180` | `LocalPlayerCount` | `NetworkPlayers.Count + 1`، ويشملك في العدّ. |
| `190` / `200` | `LocalTimeSinceFirstWorldJoin` / `LocalTimeSinceWorldJoin` | الثواني المنقضية منذ دخول أول عالم في جلسة اللعب، ومنذ دخول العالم الحالي. |
| `210` | `LocalPlayerMuted` | حالة كتم الميكروفون، مع مراعاة تشغيل تحويل النص إلى كلام. |
| `220` | `LocalPlayerHudEnabled` | الإعداد `GeneralShowHud`. |
| `230` | `LocalPlayerNameplatesEnabled` | `ShouldDisplayRemoteNameplate()`. |
| `240` | `LocalPlayerHeight` | `playerHeight`. |
| `250` / `251` | `LocalPlayerLeftControllerType` / `LocalPlayerRightControllerType` | قيمة من التعداد `eXRControllerType`. |
| `260` | `LocalPlayerFullBodyEnabled` | `BodySystem.FullBodyActive`. |

### الزناد وزر الإمساك والكائن الممسوك

| المعرّف | المصدر | الوصف |
|---|---|---|
| `270` / `280` | `TriggerLeftValue` / `TriggerRightValue` | `interactLeftValue` و`interactRightValue`. قيمة اليسار متاحة في الواقع الافتراضي فقط. |
| `290` / `300` | `GripLeftValue` / `GripRightValue` | `gripLeftValue` و`gripRightValue`. قيمة اليسار متاحة في الواقع الافتراضي فقط. |
| `310` / `320` | `GrippedObjectLeft` / `GrippedObjectRight` | `1` إذا كنت تمسك كائنًا باليد المعنيّة. |

### Transform

تقرأ هذه المصادر بيانات Transform لكائن GameObject الذي تعيّنه في `target`.

| المعرّف | المصدر | الوصف |
|---|---|---|
| `500` / `501` / `502` | `TransformGlobalPositionX/Y/Z` | الموضع في إحداثيات العالم. |
| `510` / `511` / `512` | `TransformGlobalRotationX/Y/Z` | زوايا أويلر في إحداثيات العالم. |
| `520` / `521` / `522` | `TransformLocalPositionX/Y/Z` | الموضع في الإحداثيات المحلية. |
| `530` / `531` / `532` | `TransformLocalRotationX/Y/Z` | زوايا أويلر في الإحداثيات المحلية. |

### حيّز السائل

مع مرجع `Avatar` تقرأ هذه المصادر من `BetterBetterCharacterController`، ومع مرجع `Spawnable` تقرأ من `FluidInfluencer` المرتبط به.

| المعرّف | المصدر | الوصف |
|---|---|---|
| `600` | `FluidVolumeSubmerged` | `1` إذا غُمرت الشخصية حتى الكتفين أو كان مكوّن FluidInfluencer داخل السائل. |
| `601` | `FluidVolumeDepth` | `GetImmersionDepth()` أو `GetDepth()`. |
| `602` | `FluidVolumeTimeSinceEntered` | الثواني المنقضية منذ حدث الدخول. |
| `603` | `FluidVolumeTimeSinceExit` | الثواني المنقضية منذ حدث الخروج. |

### الإدخال

| المعرّف | المصدر | الوصف |
|---|---|---|
| `1000` / `1001` / `1002` / `1003` / `1004` | `InputCarSteering` / `Accelerate` / `Brake` / `Handbrake` / `Boost` | إدخالات التحكّم في المركبة. |
| `1100` / `1101` | `InputMovementX` / `InputMovementY` | القيم الخام لـ`movementVector.x` و`.z`. |
| `1110` / `1111` | `InputLookX` / `InputLookY` | القيمة الخام لمحور النظر المعني. |
| `1120` | `InputJump` | `1` ما دمت تضغط زر القفز. |

### جلسة العالم

| المعرّف | المصدر | الوصف |
|---|---|---|
| `1400` | `CurrentInstanceType` | قيمة من التعداد `InstancePrivacyType`. |
| `1401` | `IsPrivateInstance` | `1` إذا كانت الجلسة خاصة. |
| `1402` | `IsPublicInstance` | `1` إذا كانت الجلسة غير خاصة. |
| `1403` | `IsGroupInstance` | `1` إذا كانت الجلسة تابعة لمجموعة. |

### Rigidbody

تقرأ هذه المصادر من Rigidbody المرتبط في `stream.rigidBody`.

| المعرّف | المصدر | الوصف |
|---|---|---|
| `1600` | `RigidBodySpeed` | `velocity.magnitude`. |
| `1601` / `1602` / `1603` | `RigidBodyVelocityX/Y/Z` | مركّبات السرعة في إحداثيات العالم. |
| `1604` / `1605` / `1606` | `RigidBodyLocalVelocityX/Y/Z` | مركّبات السرعة في الإحداثيات المحلية (`InverseTransformDirection`). |
| `1610` | `RigidBodyAcceleration` | `deltaVelocity.magnitude`. |
| `1611` / `1612` / `1613` | `RigidBodyAccelerationX/Y/Z` | مركّبات التسارع في إحداثيات العالم. |
| `1614` / `1615` / `1616` | `RigidBodyLocalAccelerationX/Y/Z` | مركّبات التسارع في الإحداثيات المحلية. |

### وحدات تحكّم العجلات

| المعرّف | المصدر | الوصف |
|---|---|---|
| `1700` | `WheelHubControllerForwardSpeed` | `GetForwardSpeed()`. |
| `1701` | `WheelHubControllerSpeedFactor` | `GetSpeedFactor()`. |
| `1710` | `WheelHubControllerGrounded` | `1` إذا لامست أي عجلة الأرض. |
| `1720` | `WheelControllerGrounded` | حالة ملامسة الأرض لكل عجلة على حدة. |
| `1721` | `WheelControllerRPM` | عدد الدورات في الدقيقة لكل عجلة على حدة. |

### القتال

| المعرّف | المصدر | الوصف |
|---|---|---|
| `1800` | `CurrentHealth` | `CombatSystem.currentHealth` للشخصية الافتراضية أو `objectHealth.currentHealth` للعنصر القابل للاستدعاء. |
| `1801` | `CurrentArmor` | قيمة الدرع من المكوّن المقابل، على غرار الصحة. |
| `1802` | `CurrentShield` | قيمة الحاجز الواقي من المكوّن المقابل، على غرار الصحة. |

### NavMesh Agent

| المعرّف | المصدر | الوصف |
|---|---|---|
| `1900` | `NavMeshAgentSpeed` | `velocity.magnitude`. |
| `1901` | `NavMeshAgentRemainingDistance` | `remainingDistance`. |
| `1902` | `NavMeshAgentHasPath` | `1` إذا كانت `hasPath` صحيحة. |
| `1903` | `NavMeshAgentOnOffMeshLink` | `1` إذا كان المكوّن على وصلة خارج شبكة الملاحة. |
| `1904` | `NavMeshAgentOffMeshLinkType` | نوع الوصلة النشطة إذا كانت صالحة. |

### مصادر أخرى

| المعرّف | المصدر | الوصف |
|---|---|---|
| `2000` | `LegIsOnGround` | حالة ملامسة الأرض لكل قدم على حدة عبر `CVRLeg.IsFootOnGround()`. |
| `3000` | `IsAnyMenuOpen` | `ViewManager.IsAnyMenuOpen`. |
| `3001` | `IsMainMenuOpen` | `ViewManager.IsViewShown`. |
| `3002` | `IsQuickMenuOpen` | `CVR_MenuManager.IsViewShown`. |
| `10000` | `ChatBoxIsTyping` | `LocalPlayerBubble.IsTypingIndicatorActive`. |

### القيم البذرية الثابتة والملكية

| المعرّف | المصدر | الوصف |
|---|---|---|
| `90000` | `SeedOwner` | ناتج CRC32 لمعرّف المستخدم المالك. للشخصية البعيدة يُستخدم `PlayerDescriptor.ownerId`، وللشخصية المحلية يُستخدم `ownerId` المحلي، وللعنصر القابل للاستدعاء يُستخدم `ownerId` الخاص به. تُخزّن النتيجة في `intValue` كي يعمل وضع `Mod` بالأعداد الصحيحة. |
| `90001` | `SeedInstance` | ناتج CRC32 لمعرّف `instanceId` الخاص بالعنصر القابل للاستدعاء. يخصّ هذا النوع من العناصر فقط. |
| `90010` | `IsOwner` | `1` إذا كان المشاهد هو مالك الشخصية الافتراضية أو العنصر القابل للاستدعاء. |

:::note[Coming in public-nightly]
بدءًا من البنية 27128313 (2026-12-03)، تتوفّر تسعة مصادر إضافية تقرأ ألوان اللاعب المالك، بقيمة من `0` إلى `1` لكل قناة. مصادر اللون الأساسي هي `OwnerPrimaryColorR` و`G` و`B` (من `90100` إلى `90102`)، ومصادر اللون الثانوي هي `OwnerSecondaryColorR` و`G` و`B` (من `90103` إلى `90105`)، ومصادر لون الانبعاث هي `OwnerEmissionColorR` و`G` و`B` (من `90106` إلى `90108`). يُحدَّد المالك من `PlayerDescriptor.ownerId` للشخصية الافتراضية (أو من `ownerId` المحلي إذا لم يكن لها معرّف مالك)، أو من `ownerId` للعنصر القابل للاستدعاء. إذا اختار المالك استخدام لونه الأساسي للانبعاث، يُقرأ ذلك اللون، وإلا فيُقرأ اللون الثانوي. عند استخدام مرجع `World`، تظلّ قيم هذه المصادر `0`، وتُقرأ ألوان ChilloutVR الافتراضية إذا غاب المالك عن الجلسة.
:::

## أوضاع تطبيق القيمة

| المعرّف | الوضع | الأثر |
|---|---|---|
| `0` | `Override` | `output = value` |
| `10` | `AddToCurrent` | `output = currentTargetValue + value` |
| `21` | `AddToStatic` | `output = staticValue + value` |
| `30` | `SubtractFromCurrent` | `output = currentTargetValue - value` |
| `41` | `SubtractFromStatic` | `output = staticValue - value` |
| `50` | `SubtractWithCurrent` | `output = value - currentTargetValue` |
| `61` | `SubtractWithStatic` | `output = value - staticValue` |
| `70` | `MultiplyWithCurrent` | `output = value * currentTargetValue` |
| `81` | `MultiplyWithStatic` | `output = value * staticValue` |
| `91` / `101` / `111` / `121` / `131` | `CompareLessThen` / `CompareLessThenEquals` / `CompareEquals` / `CompareMoreThenEquals` / `CompareMoreThen` | `output = (value <op> staticValue) ? 1 : 0` |
| `141` | `Mod` | `output = value % max(abs(staticValue), 0.0001)` (يستخدم الأعداد الصحيحة للقيم البذرية) |
| `151` | `Pow` | `output = pow(value, staticValue)` |
| `200` | `Clamp` | `output = clamp(value, staticValue, staticValue2)` |
| `201` | `Remap` | `output = remap(value, 0, 1, staticValue, staticValue2)` |
| `202` | `ClampRemap` | يقيّد القيمة أولًا ثم يحوّل نطاقها باستخدام القيم الأربع في `staticValue*` |
