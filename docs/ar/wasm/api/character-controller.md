---
title: التحكّم في حركة اللاعب المحلي عبر LocalPlayer.CharacterController
description: "تتيح لك CVR.LocalPlayer.CharacterController قراءة قيم حركة اللاعب المحلي وقفزه وجاذبيته وموضعه وضبطها من نص WASM برمجي."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

استخدم `CVR.LocalPlayer.CharacterController` لتغيير طريقة حركة اللاعب المحلي، مثل إنشاء مناطق منخفضة الجاذبية أو منصات قفز أو نقل اللاعب آنيًا أو زيادة سرعته. يعمل الصنف على مستوى النوع ويضم 138 دالة مضيف تتيح لك ضبط شكل Collider والاستقرار على الأرض والمشي والسقوط والطيران والسباحة، والتحكّم في القفز والقوى والنقل الآني، واستبدال الجاذبية.

يُربط الصنف بنصوص العوالم والعناصر القابلة للاستدعاء على السواء. تعمل دوال القراءة دون التحقق من صلاحية الوصول، وتتحقّق دوال التعديل من قناع المالك `Any` فقط. لذا يمكن لأي نص برمجي في عنصر قابل للاستدعاء تغيير حركة اللاعب المحلي في هذه البنية. تُستعاد الإعدادات كلها عند إلغاء تحميل العالم.

## الأنواع التي تنفّذ الواجهة

| الطبقة | النوع |
| --- | --- |
| واجهة C# التي تُصرّف نصك البرمجي بالاعتماد عليها | `CVR.LocalPlayer` |
| عمليات ربط المضيف في CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| عمليات ربط المضيف في اللعبة | `LocalPlayerCharacterControllerBindings` |
| الصنف المغلّف في اللعبة الذي تستدعيه عمليات الربط | `CVRCharacterController` |

تجد الاستيرادات في الوحدة `CVR` بأسماء تتبع النمط `CharacterController_fn_<Method>_<n>`. فمثلًا، اسمَا صيغتي التحميل الزائد للدالة `TeleportTo` هما `CharacterController_fn_TeleportTo_1` و`CharacterController_fn_TeleportTo_2`.

## صلاحية الوصول

| الفئة | المالك | النطاق | التأثير |
| --- | --- | --- | --- |
| دوال القراءة (`Get*`، `Is*`، `Was*`، `Has*`) و`ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | بلا قناع | بلا قناع | تعمل من أي نص برمجي |
| بقية الدوال (الضبط والقوى والنقل الآني و`Reset`) | Any | Any | تعمل من نصوص العوالم والعناصر القابلة للاستدعاء على كل عميل. تُرفض استدعاءاتها من نصوص الشخصيات الافتراضية في هذه البنية |

يربط الرابطان الصنف بالكامل عبر `BindingManager.BindManualShared`. وتسمح بنية اللعبة لدوال التعديل بالعمل من نصوص العناصر القابلة للاستدعاء على عملاء غير عميل اللاعب الذي استدعى العنصر. فإذا استدعى نص العنصر `SetMaxWalkSpeed`، نُفّذ الاستدعاء على كل عميل حمّل العنصر، وتغيّرت وحدة التحكّم الخاصة باللاعب المحلي على كل عميل. إذا أردت قصر التأثير على اللاعب الذي استدعى العنصر، أضف شرطًا للاستدعاء، مثل `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

تستدعي `WorldManager.OnWorldUnloaded` الدالة `CVRCharacterController.Reset()` وتستعيد بقية الحالة العمومية، فلا تنتقل تعديلاتك إلى العالم التالي. ويمكنك أيضًا استدعاء `Reset()` من نصك البرمجي.

## Collider والاستقرار على الأرض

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

## المنصات والتفاعل الفيزيائي

| الأعضاء |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## السرعة والاحتكاك

| وضع الحركة أو الإعداد | الأعضاء |
| --- | --- |
| المشي | `Get/SetMaxWalkSpeed`، `Get/SetMinAnalogWalkSpeed`، `Get/SetMaxAcceleration`، `Get/SetBrakingDecelerationWalking`، `Get/SetGroundFriction` |
| السقوط | `Get/SetMaxFallSpeed`، `Get/SetBrakingDecelerationFalling`، `Get/SetFallingLateralFriction`، `GetFallingTime`، `Get/SetAirControl` |
| الطيران | `Get/SetMaxFlySpeed`، `Get/SetBrakingDecelerationFlying`، `Get/SetFlyingFriction` |
| السباحة | `Get/SetMaxSwimSpeed`، `Get/SetBrakingDecelerationSwimming`، `Get/SetSwimmingFriction`، `Get/SetBuoyancy` |
| إعدادات الكبح البديلة | `Get/SetUseSeparateBrakingFriction`، `Get/SetBrakingFriction`، `Get/SetUseSeparateBrakingDeceleration`، `Get/SetBrakingDeceleration` |
| القوة المؤثّرة نحو الأسفل عند الوقوف | `Get/SetApplyStandingDownwardForce`، `Get/SetStandingDownwardForceScale` |
| قراءة السرعة | `GetSpeed()`، `GetForwardSpeed()`، `GetSidewaysSpeed()` |

## القفز

| الأعضاء |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## القوى والسرعة المتّجهة

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

مرّر في `forceMode` العدد الصحيح المقابل للقيمة في التعداد `UnityEngine.ForceMode`.

## الموضع والدوران والنقل الآني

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

تزيد `SignalDiscontinuity()` رقم إصدار استمرارية حركة اللاعب المحلي كي تتجنّب الأنظمة الأخرى استيفاء المواضع بين نقطتين نقلت اللاعب بينهما يدويًا. وتستخدم `TeleportTo` آلية النقل الآني الخاصة بوحدة التحكّم.

## الجاذبية وتثبيت اللاعب في مكانه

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

مرّر في `alignmentMode` العدد الصحيح المقابل للقيمة في تعداد اللعبة `GravitySystem.PlayerAlignmentMode`. القيم هي `0` للوضع Auto، و`1` للوضع Disabled، و`2` للوضع Instantly، و`3` للوضع Custom الذي يستخدم `customAlignmentSpeed`.

تضع `SetImmobilized` قفلًا باسم محدّد على وحدة التحكّم. بهذا يمكنك تثبيت اللاعب في مكانه مع إبقاء أقفال الأنظمة الأخرى نافذة.

تستعيد `Reset()` القيم الافتراضية للميل وإزاحة الخطوة وإعدادات الوقوف على الحواف والسرعة والاحتكاك والقفز، وتلغي استبدال الجاذبية وتحرّر قفل التثبيت.

## مثال

تغيّر هذه المنطقة منخفضة الجاذبية إعدادات القفز والجاذبية لكل لاعب يدخلها على عميله وحده، وتستعيد القيم الافتراضية عند خروجه منها.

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

## صفحات ذات صلة

تجد بقية دوال الوحدة `CVR` في صفحة [دوال مضيف CVR](cvr-bindings.md). وتشرح صفحة [إدخال CVR](cvr-input.md) كيف تحرّك اللاعب عبر المدخلات بدلًا من وحدة التحكّم. راجع أيضًا [الأذونات](../permissions.md).
