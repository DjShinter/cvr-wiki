---
title: التحكّم في حركة اللاعب المحلي عبر LocalPlayer.CharacterController
description: "يتيح CVR.LocalPlayer.CharacterController لنصوص WASM قراءة إعدادات حركة اللاعب المحلي وقفزه وجاذبيته وضبطها، إلى جانب قراءة موضعه وتغييره."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

يُستخدم `CVR.LocalPlayer.CharacterController` لتغيير طريقة حركة اللاعب المحلي، مثل خفض الجاذبية في منطقة، أو إنشاء منصّات للقفز، أو نقل اللاعب آنيًا، أو زيادة سرعته. وهو صنف ساكن يضمّ 138 دالة مضيف تُعنى بشكل مكوّن Collider وحالة الاستقرار على الأرض، وتضبط المشي والسقوط والطيران والسباحة، وتغطّي كذلك القفز والقوى والنقل الآني واستبدال الجاذبية.

تتوفّر دوال الصنف لنصوص العوالم والعناصر القابلة للاستدعاء على السواء. فدوال القراءة تعمل من دون التحقّق من صلاحية الوصول، ودوال التعديل تكتفي بفحص قناع المالك `Any`، ولذلك يستطيع أي نص برمجي في عنصر قابل للاستدعاء تغيير حركة اللاعب المحلي في هذه النسخة. وتعود الإعدادات كلّها إلى قيمها الأصلية عند إلغاء تحميل العالم.

## الأنواع التي تنفّذ الواجهة [#where-it-lives]

| الطبقة | النوع |
| --- | --- |
| واجهة C# التي تُصرّف نصك البرمجي بالاعتماد عليها | `CVR.LocalPlayer` |
| عمليات ربط المضيف في CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| عمليات ربط المضيف في اللعبة | `LocalPlayerCharacterControllerBindings` |
| الصنف المغلّف في اللعبة الذي تستدعيه عمليات الربط | `CVRCharacterController` |

تحمل استيرادات الوحدة `CVR` أسماء تتبع النمط `CharacterController_fn_<Method>_<n>`، ومنه تأتي تسميتا صيغتَي التحميل الزائد للدالة `TeleportTo`، وهما `CharacterController_fn_TeleportTo_1` و`CharacterController_fn_TeleportTo_2`.

## صلاحية الوصول [#access]

| الفئة | المالك | النطاق | التأثير |
| --- | --- | --- | --- |
| دوال القراءة (`Get*`، `Is*`، `Was*`، `Has*`) و`ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | بلا قناع | بلا قناع | تعمل من أي نص برمجي |
| بقية الدوال (الضبط والقوى والنقل الآني و`Reset`) | Any | Any | تعمل من نصوص العوالم والعناصر القابلة للاستدعاء على كل عميل. تُرفض استدعاءاتها من نصوص الشخصيات الافتراضية في هذه البنية |

تربط اللعبة الصنف كاملًا عبر `BindingManager.BindManualShared` في كلتا أداتَي الربط، وتتيح هذه النسخة دوال التعديل لنصوص العوالم والعناصر القابلة للاستدعاء، حتى حين يعمل نص العنصر على عميل لاعب لم يستدعه. فإذا استدعى نص العنصر الدالة `SetMaxWalkSpeed`، غيّر الاستدعاء إعدادات وحدة التحكّم في حركة اللاعب المحلي على كل عميل حمّل العنصر. ولقصر التأثير على اللاعب الذي استدعى العنصر، يلزم تقييد الاستدعاء بشرط مثل `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

عند إلغاء تحميل العالم، تستدعي `WorldManager.OnWorldUnloaded` الدالة `CVRCharacterController.Reset()` وتستعيد بقية الحالة العمومية، وبذلك تبقى تعديلات الحركة محصورة في العالم الذي أُجريت فيه. ويمكن للنصوص البرمجية أيضًا استدعاء `Reset()`.

## شكل مكوّن Collider وحالة الاستقرار على الأرض [#collider-and-grounding]

| الأعضاء | ملاحظات |
| --- | --- |
| `GetColliderCenterWorld()`، `GetColliderCenterLocal()`، `GetColliderRadius()`، `GetColliderHeight()`، `GetWorldCenter()` | للقراءة فقط |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`، `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | تعيد `Reset` حدّ الميل إلى 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | تعيد `Reset` القيمة إلى 0.3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`، `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | تعيد `Reset` القيمتين إلى 0.5 و0.4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`، `IsConstrainedToGround()`، `IsGroundConstraintPaused()`، `PauseGroundConstraint(float seconds = 0.1f)`، `GetUnconstrainedTimer()` | علّق قيد ملازمة الأرض قبل دفع اللاعب إلى أعلى |
| `IsOnGround()`، `WasOnGround()`، `IsOnWalkableGround()`، `WasOnWalkableGround()`، `IsGrounded()`، `WasGrounded()`، `GetLandedVelocity()` | تقرأ دوال `Was*` حالة خطوة المحاكاة السابقة |
| `GetPlaneConstraintNormal()`، `SetPlaneConstraint(Vector3)`، `ResetPlaneConstraint()`، `IsConstrainedToPlane()`، `ConstrainVectorToPlane(Vector3)`، `ConstrainDirectionToPlane(Vector3)` | استخدمها لتقييد الحركة بمستوى |

## المنصات والتفاعل الفيزيائي [#platforms-and-physics-interaction]

| الأعضاء |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## السرعات والاحتكاك [#speeds-and-friction]

| وضع الحركة أو الإعداد | الأعضاء |
| --- | --- |
| المشي | `Get/SetMaxWalkSpeed`، `Get/SetMinAnalogWalkSpeed`، `Get/SetMaxAcceleration`، `Get/SetBrakingDecelerationWalking`، `Get/SetGroundFriction` |
| السقوط | `Get/SetMaxFallSpeed`، `Get/SetBrakingDecelerationFalling`، `Get/SetFallingLateralFriction`، `GetFallingTime`، `Get/SetAirControl` |
| الطيران | `Get/SetMaxFlySpeed`، `Get/SetBrakingDecelerationFlying`، `Get/SetFlyingFriction` |
| السباحة | `Get/SetMaxSwimSpeed`، `Get/SetBrakingDecelerationSwimming`، `Get/SetSwimmingFriction`، `Get/SetBuoyancy` |
| إعدادات الكبح البديلة | `Get/SetUseSeparateBrakingFriction`، `Get/SetBrakingFriction`، `Get/SetUseSeparateBrakingDeceleration`، `Get/SetBrakingDeceleration` |
| القوة المؤثّرة نحو الأسفل عند الوقوف | `Get/SetApplyStandingDownwardForce`، `Get/SetStandingDownwardForceScale` |
| قراءة السرعة | `GetSpeed()`، `GetForwardSpeed()`، `GetSidewaysSpeed()` |

## القفز [#jumping]

| الأعضاء |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## القوى والسرعة المتّجهة [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

يُمرَّر في `forceMode` العدد الصحيح المقابل لوضع القوة المطلوب في التعداد `UnityEngine.ForceMode`.

## الموضع والدوران والنقل الآني [#position-rotation-and-teleport]

```csharp
public static void TeleportTo(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity);
public static void TeleportTo(Vector3 position, bool interpolate, bool updateGround, bool preserveVelocity);
public static void OffsetBy(Vector3 offset);
public static void MoveTo(Vector3 position);
public static Vector3 GetPosition();
public static void SetPosition(Vector3 position, bool updateGround);
public static Quaternion GetRotation();
public static void SetRotation(Quaternion rotation);
public static void SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround);
public static void SignalDiscontinuity();
```

تزيد الدالة `SignalDiscontinuity()` رقم إصدار استمرارية حركة اللاعب المحلي كي تتعامل الأنظمة الأخرى مع التغيير اليدوي والمفاجئ في موضعه من دون استيفاء بين الموضعين، بينما تُجري `TeleportTo` النقل الآني بآلية وحدة التحكّم نفسها.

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

تُمرَّر في `alignmentMode` العدد الصحيح المقابل لوضع المحاذاة في تعداد اللعبة `GravitySystem.PlayerAlignmentMode`، وتكون القيمة `0` للوضع Auto، و`1` للوضع Disabled، و`2` للوضع Instantly، و`3` للوضع Custom الذي يستخدم `customAlignmentSpeed`.

تحجز الدالة `SetImmobilized` قفلًا باسم محدّد في وحدة التحكّم، فيظلّ تثبيت اللاعب من خلالها ممكنًا مع بقاء أقفال الأنظمة الأخرى سارية.

تعيد الدالة `Reset()` إعدادات الميل وإزاحة الخطوة والوقوف على الحواف والسرعة والاحتكاك والقفز إلى قيمها الافتراضية، كما تلغي استبدال الجاذبية وتحرّر قفل تثبيت اللاعب.

## مثال [#example]

في هذا المثال، تغيّر المنطقة منخفضة الجاذبية إعدادات القفز والجاذبية لكل لاعب يدخلها، ويقتصر التغيير على عميل ذلك اللاعب إلى أن يخرج منها فتعود الإعدادات إلى قيمها الافتراضية.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LowGravityZone : WasmBehaviour
{
    public float jumpImpulse = 8f;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
        LocalPlayer.CharacterController.SetOverrideGravity(new Vector3(0f, -3f, 0f), 0, 0f);
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player.GetNetworkId() != LocalPlayer.PlayerObject.GetNetworkId()) return;
        LocalPlayer.CharacterController.Reset(); // also clears the gravity override
    }
}
```

## صفحات ذات صلة [#related]

تعرض صفحة [دوال مضيف CVR](cvr-bindings.md) بقية دوال الوحدة `CVR`، بينما تشرح صفحة [إدخال CVR](cvr-input.md) تحريك اللاعب عبر المدخلات عوضًا عن وحدة التحكّم. وترد شروط الوصول في صفحة [الأذونات](../permissions.md).
