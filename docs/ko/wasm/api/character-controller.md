---
title: LocalPlayer.CharacterController
description: "WASM 스크립트에서 CVR.LocalPlayer.CharacterController로 로컬 플레이어의 이동, 점프, 중력, 위치를 읽고 조정하는 방법을 설명합니다."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

`CVR.LocalPlayer.CharacterController`를 사용하면 로컬 플레이어의 움직임을 바꿔 저중력 구역, 점프대, 텔레포트, 이동 속도 증가 효과 등을 만들 수 있습니다. 이 정적 클래스에는 콜라이더 형태, 접지 상태, 걷기, 낙하, 비행, 수영, 점프, 힘, 텔레포트, 중력 재정의를 다루는 호스트 함수가 138개 있습니다.

월드와 프롭 스크립트에 모두 바인딩됩니다. 접근자는 접근 검사를 건너뛰고 상태를 변경하는 함수는 소유자 마스크 `Any`만 검사하므로, 현재 빌드에서는 어떤 프롭 스크립트든 로컬 플레이어의 움직임을 바꿀 수 있습니다. 월드가 언로드되면 모든 설정이 초기화됩니다.

## 구현 위치

| 계층 | 타입 |
| --- | --- |
| 컴파일에 사용하는 C# API | `CVR.LocalPlayer` |
| CCK 호스트 바인딩 | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| 게임 호스트 바인딩 | `LocalPlayerCharacterControllerBindings` |
| 바인딩이 호출하는 게임 래퍼 | `CVRCharacterController` |

임포트는 `CVR` 모듈에 있으며 이름은 `CharacterController_fn_<Method>_<n>` 형식을 따릅니다. 예를 들어 `TeleportTo`의 두 오버로드는 `CharacterController_fn_TeleportTo_1`과 `CharacterController_fn_TeleportTo_2`입니다.

## 접근 권한

| 종류 | 소유자 | 범위 | 동작 |
| --- | --- | --- | --- |
| 접근자(`Get*`, `Is*`, `Was*`, `Has*`) 및 `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | 없음 | 없음 | 모든 스크립트에서 사용할 수 있습니다 |
| 그 외 함수(설정자, 힘 적용, 텔레포트, `Reset`) | Any | Any | 모든 클라이언트에서 월드와 프롭 스크립트로 호출할 수 있습니다. 현재 빌드에서는 아바타 스크립트의 호출이 거부됩니다 |

두 링커 모두 클래스 전체를 바인딩합니다(`BindingManager.BindManualShared`). 이 빌드에서는 프롭을 소환하지 않은 플레이어의 클라이언트에서도 상태를 변경하는 함수를 호출할 수 있습니다. 예를 들어 프롭 스크립트에서 `SetMaxWalkSpeed`를 호출하면 프롭을 로드한 모든 클라이언트에서 실행되고, 각 플레이어의 로컬 컨트롤러가 바뀝니다. 프롭을 소환한 플레이어에게만 적용하려면 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`처럼 조건을 직접 검사한 뒤 호출하세요.

`WorldManager.OnWorldUnloaded`는 `CVRCharacterController.Reset()`을 호출하고 다른 전역 상태도 복원하므로 변경한 설정이 다음 월드로 이어지지 않습니다. 스크립트에서 `Reset()`을 직접 호출할 수도 있습니다.

## 콜라이더와 접지

| 멤버 | 참고 |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | 읽기 전용 |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset`은 경사 한도를 70으로 되돌립니다 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset`은 오프셋을 0.3681로 되돌립니다 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset`은 두 값을 각각 0.5와 0.4로 되돌립니다 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | 플레이어를 위로 띄우기 전에 지면 제약을 일시 정지하세요 |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*`는 이전 시뮬레이션 스텝의 상태를 확인합니다 |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | 이동을 한 평면으로 제한합니다 |

## 발판과 물리 상호작용

| 멤버 |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## 속도와 마찰

| 구분 | 멤버 |
| --- | --- |
| 걷기 | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| 낙하 | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| 비행 | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| 수영 | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| 제동 설정 재정의 | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| 접지 시 아래로 가하는 힘 | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| 속도 조회 | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## 점프

| 멤버 |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## 힘과 속도

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

`forceMode`에는 `UnityEngine.ForceMode`에 해당하는 정수 값을 넘기세요.

## 위치, 회전, 텔레포트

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

`SignalDiscontinuity()`는 로컬 플레이어의 연속성 버전을 올립니다. 위치를 직접 바꿔 갑자기 이동시켰을 때 다른 시스템이 변경 전후 위치를 보간하지 않도록 이 메서드를 호출하세요. `TeleportTo`는 컨트롤러 자체의 텔레포트 처리를 거칩니다.

## 중력과 이동 잠금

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

`alignmentMode`에는 게임의 `GravitySystem.PlayerAlignmentMode`에 해당하는 정수 값을 넘기세요. `0`은 Auto, `1`은 Disabled, `2`는 Instantly, `3`은 Custom입니다. Custom에서는 `customAlignmentSpeed`를 사용합니다.

`SetImmobilized`는 컨트롤러에 이름이 붙은 잠금을 겁니다. 플레이어의 이동을 막는 다른 시스템의 잠금도 함께 유지됩니다.

`Reset()`은 경사 한도, 단차 오프셋, 가장자리 접지 설정, 속도, 마찰, 점프 값을 기본값으로 되돌리고 중력 재정의를 해제한 뒤 이동 잠금을 풉니다.

## 예제

이 저중력 구역은 들어온 플레이어의 점프와 중력을 해당 플레이어의 클라이언트에서만 바꾸고, 구역을 벗어나면 원래 값으로 되돌립니다.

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

## 관련 문서

[CVR 호스트 함수](cvr-bindings.md)에서는 `CVR` 모듈의 나머지 기능을 다룹니다. [CVR 입력](cvr-input.md)을 사용하면 컨트롤러를 직접 조작하지 않고 입력으로 움직임을 제어할 수 있습니다. [권한](../permissions.md)도 참고하세요.
