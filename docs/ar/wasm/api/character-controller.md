---
title: LocalPlayer.CharacterController
description: "يقرأ LocalPlayer.CharacterController إعدادات حركة اللاعب المحلي ويضبطها: السرعات والاحتكاك والقفز والجاذبية والقوى والنقل الآني وتثبيت اللاعب في مكانه."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

يغيّر `CVR.LocalPlayer.CharacterController` طريقة حركة اللاعب على هذا الحاسوب، ويُستخدم لإنشاء مناطق منخفضة الجاذبية ومنصّات القفز وزيادة السرعة والنقل الآني وضبط السباحة والطيران. وهو صنف ساكن يضمّ 138 عضوًا ويؤثّر دائمًا في اللاعب المحلي للعميل الذي ينفّذ سطر الشيفرة.

## أنواع المحتوى المدعومة واللاعب المتأثّر [#where-it-works-and-whom-it-moves]

تعمل جميع دوال القراءة (`Get*` و`Is*` و`Was*` و`Has*`، وكذلك `ConstrainVectorToPlane` و`ConstrainDirectionToPlane`) في نصوص العوالم والعناصر القابلة للاستدعاء والأفاتارات. وتعمل جميع الدوال التي تُحدث تغييرًا (دوال الضبط والقوى والنقل الآني و`PauseGroundConstraint` و`Reset`) في نصوص العوالم والعناصر القابلة للاستدعاء، وتطرح استثناءً في نصوص الأفاتارات في نسخة اللعبة الحالية.

تغيّر الاستدعاءات حالة اللاعب المحلي وحده، لكن نصوص العوالم تعمل على جميع العملاء ونصوص العناصر القابلة للاستدعاء تعمل على كل عميل يسمح بتشغيلها. لذا فإن استدعاء `SetMaxWalkSpeed(6f)` دون شرط في عنصر قابل للاستدعاء يغيّر سرعة كل لاعب يشغّل عميله نص العنصر، كلٌّ على عميله. ولا تقصر اللعبة هذه الاستدعاءات على العالم أو اللاعب الذي استدعى العنصر. لذا يلزم تقييدها بشروط في النص البرمجي، مثل المقارنة `player == LocalPlayer.PlayerObject` في حدث حيّز التشغيل، وفحص `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` في عنصر قابل للاستدعاء يُفترض أن يؤثّر في اللاعب الذي استدعاه وحده (يعيد هذا الاستدعاء في العالم `Any` دون `Self`).

عندما يغادر اللاعب العالم، تستدعي اللعبة `Reset()`، فتظلّ التعديلات محصورة في العالم الذي أُجريت فيه. وداخل العالم نفسه تبقى التعديلات إلى أن تُستعاد القيم السابقة أو تُستدعى `Reset()` أو تُنفّذ إحدى دوال الضبط في `CVRWorld` (كما هو موضّح أدناه). تُقاس المسافات بالأمتار، والسرعات بالأمتار في الثانية، والمدد بالثواني، كما هو معتاد في Unity.

## إعدادات الحركة في العالم [#the-worlds-movement-settings]

يضبط مكوّن `CVRWorld` في العالم بعض القيم نفسها (راجع [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). عند تفعيل Advanced Settings، يحدّد Base Movement Speed سرعة المشي والسباحة والطيران، ويحدّد Jump Height دفعة القفز التي تساوي الجذر التربيعي لحاصل ضرب الارتفاع في 36. فالارتفاع الافتراضي 1 يعطي دفعة قدرها 6، بينما يعطي الارتفاع 2 دفعة قدرها 8.5 تقريبًا. وعند تعطيل Advanced Settings يكتب المكوّن القيمتين 2 و6. ويكتب القيم عند تحميل العالم، ثم يعيد كتابتها كلما استُدعيت `ApplyMovementSettings` أو إحدى دوال ضبط `CVRWorld` مثل `SetBaseMovementSpeed` أو `SetJumpHeight` أو `SetGravity` عبر حدث UnityEvent، فتُستبدل القيم الأربع التي ضبطها النص البرمجي.

تعيد `Reset()` القيم إلى الإعدادات الافتراضية للعبة الواردة في الجداول أدناه دون الرجوع إلى قيم `CVRWorld`. وفي عالم له إعدادات حركة خاصة، يلزم قراءة القيم بدوال القراءة قبل تغييرها وإعادة ضبطها من النص البرمجي عند الحاجة.

السرعات المذكورة هي السرعات الأساسية. فعند ركض اللاعب، تُضرب سرعة المشي والسباحة في معامل Sprint Multiplier الخاص بالعالم (2 افتراضيًا). وفي وضع القرفصاء والانبطاح يُستخدم معاملا Crouch وProne (0.5 و0.3) على الترتيب، باستثناء حالة تتبّع الجسم بالكامل. وتُطبّق معاملات Strafe وIn-Air Movement عند تحرّك اللاعب جانبيًا أو وجوده في الهواء. وتُضرب سرعة الطيران في Fly Multiplier (5 افتراضيًا، وفي VR لا يُطبّق إلا أثناء استمرار الضغط على زر القفز ما لم يُفعّل اللاعب VR Fast Flight)، ثم في 2.5 إضافية أثناء الركض. لذا يتيح `SetMaxFlySpeed(10f)` للاعب في وضع سطح المكتب الطيران بسرعة 50 مترًا في الثانية، أو 125 مترًا في الثانية أثناء الركض، بالمعاملات الافتراضية. وعند تفعيل Scale Movement Speed with Avatar Scale في إعدادات اللعبة، تُضرب جميع سرعات اللاعب أيضًا في `LocalPlayer.GetPlaySpaceScale()` مع حصر القيمة بين 0.05 و1، فتبطؤ حركته عند استخدام أفاتار صغير.

## مكوّن Collider وحالة الأرض [#collider-and-ground]

| الإعداد | القراءة | الكتابة | القيمة بعد `Reset()` |
| --- | --- | --- | --- |
| مركز مكوّن Collider | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| حجم مكوّن Collider | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| مركز الحركة | `Vector3 GetWorldCenter()` | | |
| كبسولة الحركة | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | لا تتغيّر |
| حدّ الميل بالدرجات | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| تجاوز حدّ الميل | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| ارتفاع الدرجة | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| إزاحة الوقوف على الحواف | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| الارتفاع الإضافي للوقوف على الحواف | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| الطبقات التي يصطدم بها اللاعب | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | لا تتغيّر |
| ملازمة اللاعب للأرض | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| حالة الأرض (للقراءة فقط) | المعنى |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | ملامسة الأرض حاليًا أو في خطوة الحركة السابقة |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | ملامسة أرض ضمن حدّ الميل |
| `bool IsGrounded()`, `bool WasGrounded()` | الوقوف على أرض قابلة للمشي |
| `Vector3 GetLandedVelocity()` | السرعة المتّجهة عند آخر هبوط |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | حالة قيد ملازمة الأرض |

تتيح `void PauseGroundConstraint(float seconds = 0.1f)` للاعب مغادرة الأرض طوال المدة المحدّدة. ويجب استدعاؤها قبل إطلاق اللاعب أو دفعه نحو الأعلى مباشرةً، وإلا أبقته وحدة التحكّم ملازمًا للأرض.

| قيد المستوى | المعنى |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | حصر الحركة في المستوى الذي يحدّده المتّجه العمودي عليه، مثل `Vector3.forward` لمنظور جانبي |
| `void ResetPlaneConstraint()` | إلغاء القيد. وتلغيه `Reset()` أيضًا |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | القيد الحالي |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | إسقاط متّجهات النص البرمجي على ذلك المستوى |

## المنصّات والكائنات الفيزيائية [#platforms-and-physics-objects]

| الإعداد | القراءة | الكتابة | القيمة بعد `Reset()` |
| --- | --- | --- | --- |
| التحرّك مع المنصّة التي يقف عليها اللاعب | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| الدوران مع المنصّة | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| الاحتفاظ بسرعة المنصّة عند مغادرتها | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| دفع الأجسام الصلبة | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| شدّة الدفع | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

تتيح `void IgnoreCollision(Collider collider, bool ignore)` للاعب المرور عبر مكوّن Collider معيّن أو استئناف التصادم معه.

## السرعات والاحتكاك [#speeds-and-friction]

| الإعداد | القراءة | الكتابة | القيمة بعد `Reset()` |
| --- | --- | --- | --- |
| سرعة المشي | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| أدنى سرعة للمشي بالمدخلات التناظرية | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| التسارع | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| تباطؤ الكبح أثناء المشي | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| الاحتكاك مع الأرض | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| حدّ سرعة السقوط | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| تباطؤ الكبح أثناء السقوط | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| الاحتكاك الجانبي أثناء السقوط | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| التحكّم في الهواء | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| سرعة الطيران | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| تباطؤ الكبح أثناء الطيران | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| احتكاك الطيران | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| سرعة السباحة | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| تباطؤ الكبح أثناء السباحة | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| احتكاك السباحة | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| الطفو | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| استخدام احتكاك مستقلّ للكبح | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| احتكاك الكبح | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| استخدام تباطؤ مستقلّ للكبح | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| تباطؤ الكبح | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| الدفع نحو الأسفل على ما يقف عليه اللاعب | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| شدّة الدفع نحو الأسفل | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

يمكن قراءة الحركة الحالية بواسطة `float GetSpeed()` و`float GetForwardSpeed()` و`float GetSidewaysSpeed()` و`float GetFallingTime()`.

## القفز [#jumping]

| الإعداد | القراءة | الكتابة | القيمة بعد `Reset()` |
| --- | --- | --- | --- |
| السماح بالقفز | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| عدد القفزات قبل الهبوط | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| دفعة القفز | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| أقصى مدة لاستمرار الضغط بما يزيد ارتفاع القفزة | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| أقصى مدة قبل الهبوط يُحتسب خلالها ضغط زر القفز | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| أقصى مدة بعد مغادرة الأرض يُحتسب خلالها ضغط زر القفز | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

تصف الدوال `float GetJumpInputHoldTime()` و`float GetJumpForceTimeRemaining()` و`int GetJumpCurrentCount()` القفزة الجارية. ويُستخدم الاستدعاء `SetJumpMaxCount(2)` لإتاحة القفز المزدوج للاعب.

## القوى والسرعة المتّجهة [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

تُمرّر قيمة `forceMode` من التعداد `UnityEngine.ForceMode` بعد تحويلها إلى `int`. فقيمة `(int)ForceMode.Force` هي 0، وقيمة `Impulse` هي 1، وقيمة `VelocityChange` هي 2، وقيمة `Acceleration` هي 5. وتضيف `LaunchCharacter` قيمة `launchVelocity` إلى سرعة اللاعب المتّجهة، بينما يؤدّي تفعيل أي من المؤشّرين إلى استبدال المركّبة المقابلة من السرعة (الرأسية أو الجانبية).

في ما يلي نص برمجي لعالم يُضاف إلى مكوّن Collider مضبوط كحيّز تشغيل ليشكّل منصّة قفز تطلق كل لاعب يخطو عليها على عميله الخاص.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class JumpPad : WasmBehaviour
{
    public float launchSpeed = 12f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject) return;
        // Let go of the ground first, or the controller snaps the player back down.
        LocalPlayer.CharacterController.PauseGroundConstraint(0.2f);
        LocalPlayer.CharacterController.LaunchCharacter(transform.up * launchSpeed, true, false);
    }
}
```

## الموضع والدوران والنقل الآني [#position-rotation-and-teleport]

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void MoveTo(Vector3 position);
public static void OffsetBy(Vector3 offset);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

تعيد `GetPosition()` موضع اللاعب، أي موضع كائن اللاعب في وضع سطح المكتب، والنقطة على الأرض تحت خوذة VR في وضع الواقع الافتراضي. وتعيد `GetRotation()` دوران كائن اللاعب في وضع سطح المكتب واتجاه خوذة VR في الواقع الافتراضي.

| الاستدعاء | الوظيفة |
| --- | --- |
| `TeleportTo` | يضع اللاعب في الموضع `position`، ويمسح القوى والمنصّة التي كان يقف عليها ويصفّر السرعة ما لم تكن `preserveVelocity` تساوي true. وتحدّد `updateGround` الأرض عند الموضع الجديد. مع `interpolate: false` يرى اللاعبون الآخرون انتقال اللاعب آنيًا، ومع `true` تجعل الصيغة التي لا تتضمّن الدوران حركته سلسة لديهم، بينما تؤدّي الصيغة التي تتضمّن الدوران إلى انتقال آني دائمًا |
| `MoveTo`, `OffsetBy` | تنقل موضع اللاعب إلى `position` أو بمقدار `offset` مع الاحتفاظ بالسرعة المتّجهة |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | تضبط وحدة التحكّم مباشرةً دون تصحيح الموضع في VR الذي تُجريه `TeleportTo` و`MoveTo`، فينتهي اللاعب في VR بموضع منحرف بمقدار إزاحة مساحة لعبه |
| `SignalDiscontinuity()` | تبلّغ عملاء اللاعبين الآخرين بعدم تنعيم الانتقال الآني الذي أُجري بوسيلة أخرى |

ترفض `TeleportTo` و`MoveTo` و`OffsetBy` المواضع المستهدفة على مسافة تزيد على 50,000 متر من أصل إحداثيات العالم أو التي تحتوي على قيمة ليست عددًا، وتكتب في السجلّ الرسالة `Attempted to teleport further than the maximum allowed bounds.` أو `Attempted to move player further than the maximum allowed bounds.` دون تحريك اللاعب.

## الجاذبية وتثبيت اللاعب في مكانه [#gravity-and-immobilize]

```csharp
public static bool HasOverrideGravity();
public static Vector3 GetOverrideGravity();
public static int GetOverrideGravityAlignmentMode();
public static void SetOverrideGravity(Vector3 gravity, int alignmentMode, float customAlignmentSpeed);
public static void ResetOverrideGravity();
public static int GetImmobilize();
public static void SetImmobilized(bool isImmobilized);
public static void Reset();
```

تستبدل `SetOverrideGravity` الجاذبية التي يشعر بها اللاعب، بما فيها جاذبية مناطق الجاذبية، إلى حين استدعاء `ResetOverrideGravity()`. ويحدّد `alignmentMode` كيفية دوران اللاعب ليتوافق مع اتجاهها، بالقيمة `0` للمحاذاة التلقائية، و`1` لتعطيلها، و`2` للمحاذاة الفورية، و`3` للمحاذاة بالسرعة `customAlignmentSpeed`.

تثبّت `SetImmobilized(true)` اللاعب في مكانه بواسطة قفل مستقلّ عن الأسباب التي تثبّت اللعبة اللاعب من أجلها، وتظلّ أقفال اللعبة سارية. وتشترك جميع النصوص البرمجية على هذا العميل في القفل نفسه، سواء نصوص العالم أو العناصر القابلة للاستدعاء المحمّلة. لذا فإن استدعاء `SetImmobilized(false)` من أيّ منها أو استدعاء `Reset()` من أي نص يحرّر القفل، ويمكن بذلك لعنصر قابل للاستدعاء تحرير لاعب ثبّته العالم. وتعيد `GetImmobilize()` القيمة `1` ما دام هذا القفل مفعّلًا، و`2` إذا كان سبب التثبيت أمرًا آخر وحده، و`0` حين لا يكون اللاعب مثبّتًا. وإذا تطلّب العالم إبقاء اللاعب مثبّتًا، يلزم فحص `GetImmobilize()` وتفعيل القفل مجددًا.

تكتب `Reset()` القيم الواردة في الجداول السابقة، وتلغي استبدال الجاذبية وقيد المستوى، وتحرّر قفل تثبيت اللاعب المشترك بين النصوص البرمجية. وتبقى كبسولة الحركة وطبقات التصادم على حالها.

## مثال [#example]

في هذا المثال، يُضاف نص برمجي لعالم إلى مكوّن Collider مضبوط كحيّز تشغيل لإنشاء منطقة منخفضة الجاذبية. يغيّر النص القفز والجاذبية لكل لاعب يدخلها على عميله الخاص، ويستعيد القيم عند خروجه منها.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;
    public Vector3 gravity = new Vector3(0f, -3f, 0f);

    float savedJumpImpulse;
    bool inside;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || inside) return;   // each client only changes its own player
        inside = true;
        savedJumpImpulse = LocalPlayer.CharacterController.GetJumpImpulse();   // what CVRWorld or another script set
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(gravity, 0, 0f);   // 0 = Auto alignment
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !inside) return;
        inside = false;
        LocalPlayer.CharacterController.SetJumpImpulse(savedJumpImpulse);   // put back the value from before
        LocalPlayer.CharacterController.ResetOverrideGravity();
    }
}
```

يمكن اختبار المنطقة باستخدام Build & Test. يضع Build & Test اللاعب وحده في جلسة اختبار محلية، لذا للتأكّد من أن اللاعب الثاني لا يتأثّر إلا عند دخوله المنطقة بنفسه، يلزم رفع العالم والانضمام إلى الجلسة نفسها من عميل ثانٍ.

## صفحات ذات صلة [#related]

تغطي صفحة [واجهة CVR البرمجية](cvr-bindings.md#localplayer) بقية أعضاء `LocalPlayer`، بما فيها `Respawn()`. وتشرح صفحة [إدخال CVR](cvr-input.md) توجيه الحركة عبر المدخلات عوضًا عن وحدة التحكّم، بينما تعرض صفحة [الأحداث](../events.md) أحداث حيّز التشغيل.
