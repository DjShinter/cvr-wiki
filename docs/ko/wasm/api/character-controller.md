---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController로 로컬 플레이어의 이동 속력, 마찰, 점프, 중력, 힘, 텔레포트, 이동 잠금 상태를 조회하고 조정하는 방법과 모든 시그니처, Reset()이 복원하는 값을 설명합니다."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "1618d0a92b50"
---

`CVR.LocalPlayer.CharacterController`로 로컬 플레이어의 이동을 제어할 수 있습니다. 저중력 구역, 점프대, 이동 속력 증가, 텔레포트를 구현하거나 수영과 비행을 조정할 때 사용합니다. 멤버 138개를 제공하는 정적 클래스이며, 해당 코드를 실행하는 클라이언트의 로컬 플레이어에게 항상 적용됩니다.

## 지원 콘텐츠 유형과 적용 대상 [#where-it-works-and-whom-it-moves]

모든 읽기 접근자(`Get*`, `Is*`, `Was*`, `Has*`, 그리고 `ConstrainVectorToPlane`과 `ConstrainDirectionToPlane`)는 월드, 프롭, 아바타 스크립트에서 동작합니다. 값을 변경하는 기능(설정자, 힘 적용, 텔레포트, `PauseGroundConstraint`, `Reset`)은 월드와 프롭 스크립트에서 동작하며, 현재 게임 빌드의 아바타 스크립트에서는 예외가 발생합니다.

호출은 로컬 플레이어에게만 적용되지만 월드 스크립트는 모든 클라이언트에서, 프롭 스크립트는 실행을 허용한 모든 클라이언트에서 동작합니다. 따라서 프롭에서 조건 없이 `SetMaxWalkSpeed(6f)`를 호출하면 해당 프롭의 스크립트를 실행하는 모든 플레이어에게 각자의 클라이언트에서 변경 사항이 적용됩니다. 게임은 이러한 호출을 월드나 프롭을 소환한 플레이어로 제한하지 않습니다. 스크립트에서 직접 조건을 확인해야 합니다. 트리거 이벤트에서는 `player == LocalPlayer.PlayerObject`를 비교하고, 프롭을 소환한 플레이어에게만 적용하려면 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`를 확인합니다(월드에서는 이 호출이 `Any`를 반환하며 `Self`를 반환하지 않습니다).

플레이어가 월드를 떠날 때 게임이 `Reset()`을 호출하므로 조정한 값이 다음 월드에 영향을 주지 않습니다. 같은 월드에서는 값을 직접 되돌리거나 `Reset()`을 호출하거나 `CVRWorld`의 설정자가 실행될 때까지 유지됩니다(아래 참고). Unity의 다른 기능과 마찬가지로 거리의 단위는 미터, 속력은 초당 미터, 시간은 초입니다.

## 월드의 이동 설정 [#the-worlds-movement-settings]

월드의 `CVRWorld` 컴포넌트도 같은 값 중 일부를 설정합니다([CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity) 참고). Advanced Settings를 켜면 Base Movement Speed가 걷기, 수영, 비행 속력을 설정하고 Jump Height가 점프 충격량을 설정합니다. 점프 충격량은 높이에 36을 곱한 값의 제곱근으로, 기본 높이인 1에서는 6, 높이가 2이면 약 8.5가 됩니다. Advanced Settings를 끄면 컴포넌트는 2와 6을 설정합니다. 월드를 로드할 때 설정값을 적용하고, UnityEvent에서 `ApplyMovementSettings` 또는 `CVRWorld`의 설정자(`SetBaseMovementSpeed`, `SetJumpHeight`, `SetGravity` 등)를 호출할 때마다 다시 적용합니다. 이때 스크립트에서 설정한 네 값이 덮어써집니다.

`Reset()`을 호출해도 `CVRWorld`에 설정한 값으로 돌아가지는 않습니다. 아래 표에 나오는 게임 기본값이 적용됩니다. 이동 설정을 따로 지정한 월드에서는 값을 바꾸기 전에 읽기 접근자로 기존 값을 읽고 나중에 직접 복원합니다.

속력 설정값은 기본 속력입니다. 플레이어가 달리는 동안에는 걷기와 수영 속력에 월드의 Sprint Multiplier(기본값 2)가 곱해집니다. 전신 트래킹을 사용하는 경우를 제외하면 웅크리거나 엎드린 상태에서는 각각 Crouch와 Prone 배율(0.5와 0.3)이 대신 적용됩니다. 옆으로 이동하거나 공중에 있을 때는 각각 Strafe와 In-Air Movement 배율이 적용됩니다. 비행 속력에는 Fly Multiplier(기본값 5)가 곱해지며(VR에서는 VR Fast Flight를 켜지 않은 한 점프 입력을 누르고 있는 동안에만 적용), 달리기 입력 중에는 2.5가 추가로 곱해집니다. 따라서 기본 배율에서 `SetMaxFlySpeed(10f)`를 호출하면 데스크톱 플레이어는 50m/s, 달리기 입력 중에는 125m/s로 비행할 수 있습니다. 게임 설정에서 Scale Movement Speed with Avatar Scale을 켠 플레이어의 모든 속력에는 0.05에서 1 사이로 제한한 `LocalPlayer.GetPlaySpaceScale()` 값도 곱해지므로 작은 아바타에서는 느리게 이동합니다.

## 콜라이더와 접지 [#collider-and-ground]

| 설정 | 읽기 | 쓰기 | `Reset()` 설정값 |
| --- | --- | --- | --- |
| 콜라이더 중심 | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| 콜라이더 크기 | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| 이동 중심 | `Vector3 GetWorldCenter()` | | |
| 이동 캡슐 | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | 초기화하지 않음 |
| 경사 한도(도 단위) | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| 경사 한도 재정의 | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| 단차 높이 | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| 가장자리 접지 오프셋 | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| 가장자리 접지 추가 높이 | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| 플레이어와 충돌하는 레이어 | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | 초기화하지 않음 |
| 플레이어가 지면에 붙어 있도록 제한 | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| 접지 상태(읽기 전용) | 의미 |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | 현재 또는 직전 이동 스텝에 지면과 접촉했는지 여부 |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | 경사 한도 이내의 지면과 접촉했는지 여부 |
| `bool IsGrounded()`, `bool WasGrounded()` | 걸을 수 있는 지면에 서 있는지 여부 |
| `Vector3 GetLandedVelocity()` | 마지막 착지 시의 속도 |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | 지면 제약 상태 |

`void PauseGroundConstraint(float seconds = 0.1f)`는 지정한 시간 동안 플레이어가 지면을 벗어날 수 있게 합니다. 플레이어를 발사하거나 위로 밀어 올리기 직전에 호출해야 컨트롤러가 플레이어를 지면에 붙잡아 두지 않습니다.

| 평면 제약 | 의미 |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | 해당 법선을 가진 평면 안에서만 이동하도록 제한합니다. 예를 들어 측면 시점에는 `Vector3.forward`를 사용합니다. |
| `void ResetPlaneConstraint()` | 제약을 해제합니다. `Reset()`으로도 해제됩니다. |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | 현재 제약 상태 |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | 지정한 벡터를 해당 평면에 투영합니다. |

## 발판과 물리 오브젝트 [#platforms-and-physics-objects]

| 설정 | 읽기 | 쓰기 | `Reset()` 설정값 |
| --- | --- | --- | --- |
| 발밑의 발판을 따라 이동 | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| 발판을 따라 회전 | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| 발판을 벗어날 때 발판의 속도 유지 | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| 리지드바디 밀기 | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| 미는 힘의 크기 | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

`void IgnoreCollision(Collider collider, bool ignore)`는 플레이어가 특정 콜라이더를 통과하거나 다시 충돌하도록 설정합니다.

## 이동 속력과 마찰 [#speeds-and-friction]

| 설정 | 읽기 | 쓰기 | `Reset()` 설정값 |
| --- | --- | --- | --- |
| 걷기 속력 | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| 아날로그 입력 시 최소 걷기 속력 | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| 가속도 | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| 걸을 때의 제동 감속도 | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| 지면 마찰 | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| 낙하 속력 한도 | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| 낙하 중 제동 감속도 | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| 낙하 중 횡방향 마찰 | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| 공중 이동 제어 | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| 비행 속력 | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| 비행 중 제동 감속도 | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| 비행 마찰 | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| 수영 속력 | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| 수영 중 제동 감속도 | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| 수영 마찰 | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| 부력 | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| 별도의 제동 마찰 사용 | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| 제동 마찰 | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| 별도의 제동 감속도 사용 | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| 제동 감속도 | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| 플레이어가 서 있는 표면에 아래 방향으로 힘 적용 | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| 아래 방향으로 미는 힘의 크기 | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

현재 이동 상태는 `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()`, `float GetFallingTime()`으로 읽을 수 있습니다.

## 점프 [#jumping]

| 설정 | 읽기 | 쓰기 | `Reset()` 설정값 |
| --- | --- | --- | --- |
| 점프 허용 | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| 착지 전까지 가능한 점프 횟수 | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| 점프 강도 | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| 점프 높이가 증가하는 최대 입력 유지 시간 | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| 착지 전에 미리 누른 점프 입력을 인정하는 시간 | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| 지면을 벗어난 뒤에도 점프 입력을 인정하는 시간 | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

`float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()`, `int GetJumpCurrentCount()`는 진행 중인 점프의 상태를 반환합니다. 플레이어가 이단 점프를 할 수 있게 하려면 `SetJumpMaxCount(2)`를 호출합니다.

## 힘과 속도 [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

`forceMode`에는 `UnityEngine.ForceMode`를 `int`로 캐스팅해 넘깁니다. `(int)ForceMode.Force`는 0, `Impulse`는 1, `VelocityChange`는 2, `Acceleration`은 5입니다. `LaunchCharacter`는 플레이어의 속도에 `launchVelocity`를 더합니다. 각 플래그가 설정되어 있으면 해당 방향(수직 또는 수평)의 속도를 더하는 대신 교체합니다.

다음 점프대는 트리거 콜라이더에 붙이는 월드 스크립트입니다. 발판에 올라선 플레이어를 해당 플레이어의 클라이언트에서 위로 발사합니다.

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

## 위치, 회전, 텔레포트 [#position-rotation-and-teleport]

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

`GetPosition()`은 플레이어의 위치를 반환합니다. 데스크톱에서는 플레이어 오브젝트의 위치, VR에서는 헤드셋 바로 아래의 바닥 지점입니다. `GetRotation()`은 데스크톱에서는 플레이어 오브젝트의 회전, VR에서는 헤드셋이 향하는 방향을 반환합니다.

| 호출 | 기능 |
| --- | --- |
| `TeleportTo` | 플레이어의 위치를 `position`으로 옮기고 힘과 발판 정보를 초기화합니다. `preserveVelocity`가 true가 아니면 속도를 0으로 설정합니다. `updateGround`는 새 위치에서 지면을 찾습니다. `interpolate: false`이면 다른 플레이어에게 즉시 순간 이동하는 모습이 보입니다. `true`이면 회전값을 받지 않는 오버로드는 이동을 부드럽게 보간하지만 회전값을 받는 오버로드는 항상 순간 이동으로 표시합니다. |
| `MoveTo`, `OffsetBy` | 플레이어를 `position`으로 옮기거나 `offset`만큼 이동시키며 속도는 유지합니다. |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | 컨트롤러의 값을 직접 설정합니다. `TeleportTo`와 `MoveTo`에서 적용하는 VR 위치 보정이 없으므로 VR에서는 플레이 공간 오프셋만큼 위치가 어긋납니다. |
| `SignalDiscontinuity()` | 다른 방식으로 순간 이동시킨 경우 다른 플레이어의 클라이언트에 이동 전후의 위치를 보간하지 않도록 알립니다. |

`TeleportTo`, `MoveTo`, `OffsetBy`는 대상 위치가 월드 원점에서 50,000m를 넘게 떨어져 있거나 숫자가 아닌 값을 포함하면 이동을 거부합니다. 플레이어를 이동시키는 대신 로그에 `Attempted to teleport further than the maximum allowed bounds.` 또는 `Attempted to move player further than the maximum allowed bounds.`를 기록합니다.

## 중력과 이동 잠금 [#gravity-and-immobilize]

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

`SetOverrideGravity`는 중력 구역의 중력을 포함해 플레이어에게 작용하는 중력을 재정의하며, `ResetOverrideGravity()`를 호출할 때까지 유지됩니다. `alignmentMode`는 중력 방향에 맞춰 플레이어를 어떻게 회전시킬지 지정합니다. `0`은 자동, `1`은 회전하지 않음, `2`는 즉시 회전, `3`은 `customAlignmentSpeed`에 지정한 속력으로 회전합니다.

`SetImmobilized(true)`는 별도의 이동 잠금을 걸어 플레이어를 제자리에 고정하며, 게임 자체의 다른 이동 잠금에는 영향을 주지 않습니다. 이 클라이언트의 월드와 모든 로드된 프롭의 스크립트가 이 잠금 하나를 공유합니다. 그중 어느 스크립트라도 `SetImmobilized(false)` 또는 `Reset()`을 호출하면 잠금이 풀리므로 프롭에서 월드가 고정한 플레이어의 잠금을 해제할 수도 있습니다. `GetImmobilize()`는 공유 잠금이 걸려 있으면 `1`, 다른 이유로만 잠겨 있으면 `2`, 잠금이 없으면 `0`을 반환합니다. 월드에서 플레이어를 계속 고정해야 한다면 `GetImmobilize()`로 상태를 확인하고 잠금을 다시 설정합니다.

`Reset()`은 위 표의 값으로 설정하고 중력 재정의와 평면 제약을 해제하며 스크립트가 공유하는 이동 잠금도 풉니다. 이동 캡슐과 충돌 레이어는 변경하지 않습니다.

## 예제 [#example]

다음 저중력 구역은 트리거 콜라이더에 붙이는 월드 스크립트입니다. 구역에 들어온 플레이어의 점프와 중력을 해당 플레이어의 클라이언트에서 바꾸고, 구역을 벗어나면 원래 상태로 돌립니다.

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

Build & Test로 구역을 직접 테스트합니다. Build & Test로 월드를 실행하면 혼자 있는 로컬 테스트 인스턴스에 들어갑니다. 두 번째 플레이어가 직접 구역에 들어갔을 때에만 영향을 받는지 확인하려면 월드를 업로드한 뒤 두 번째 클라이언트로 같은 인스턴스에 참가합니다.

## 관련 문서 [#related]

[CVR API](cvr-bindings.md#localplayer)에서는 `LocalPlayer`의 나머지 기능을 설명하며, 여기에는 `Respawn()`도 포함됩니다. [CVR 입력](cvr-input.md)에서는 컨트롤러 대신 입력으로 이동을 제어하는 기능을 다루며, [이벤트](../events.md)에서 트리거 이벤트 목록을 확인할 수 있습니다.
