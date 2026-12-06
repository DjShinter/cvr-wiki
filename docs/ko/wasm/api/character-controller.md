---
title: LocalPlayer.CharacterController
description: "WASM 스크립트에서 CVR.LocalPlayer.CharacterController로 로컬 플레이어의 이동, 점프, 중력, 위치 값을 조회하고 조정하는 방법입니다."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

`CVR.LocalPlayer.CharacterController`로 로컬 플레이어의 이동을 제어하면 저중력 구역이나 점프대를 만들거나, 플레이어를 텔레포트시키고 이동 속력을 높일 수 있습니다. 이 정적 클래스는 콜라이더 모양과 접지 상태를 다루고 걷기, 낙하, 비행, 수영을 조정하는 기능부터 점프, 힘 적용, 텔레포트, 중력 재정의까지 호스트 함수 138개를 제공합니다.

이 클래스는 월드와 프롭 스크립트에 모두 바인딩됩니다. 읽기 접근자는 접근 검사를 하지 않고 상태를 바꾸는 함수도 소유자 마스크 `Any`만 검사하므로, 현재 빌드에서는 어떤 프롭 스크립트에서든 로컬 플레이어의 이동을 바꿀 수 있습니다. 이렇게 바꾼 설정은 월드가 언로드될 때 모두 초기화됩니다.

## 구현 위치 [#where-it-lives]

| 구현 계층 | 타입 |
| --- | --- |
| 스크립트 컴파일에 쓰는 C# API | `CVR.LocalPlayer` |
| CCK 호스트 바인딩 | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| 게임 호스트 바인딩 | `LocalPlayerCharacterControllerBindings` |
| 게임에서 바인딩이 호출하는 래퍼 | `CVRCharacterController` |

`CVR` 모듈은 임포트 이름에 `CharacterController_fn_<Method>_<n>` 형식을 사용하므로, `TeleportTo`의 두 오버로드는 각각 `CharacterController_fn_TeleportTo_1`과 `CharacterController_fn_TeleportTo_2`로 임포트됩니다.

## 접근 권한 [#access]

| 종류 | 소유자 | 범위 | 동작 |
| --- | --- | --- | --- |
| 읽기 접근자(`Get*`, `Is*`, `Was*`, `Has*`)와 `ConstrainVectorToPlane` / `ConstrainDirectionToPlane` | 없음 | 없음 | 모든 스크립트에서 호출할 수 있습니다. |
| 나머지 함수(설정자, 힘 적용, 텔레포트, `Reset`) | Any | Any | 어느 클라이언트에서든 월드와 프롭 스크립트로 호출할 수 있습니다. 현재 빌드에서 아바타 스크립트가 호출하면 접근이 거부됩니다. |

두 링커는 `BindingManager.BindManualShared`로 클래스 전체를 바인딩합니다. 현재 빌드에서는 월드 스크립트는 물론, 프롭을 소환하지 않은 플레이어의 클라이언트에서 실행되는 프롭 스크립트도 상태를 바꾸는 함수를 호출할 수 있습니다. 가령 프롭 스크립트에서 `SetMaxWalkSpeed`를 호출하면 해당 프롭을 로드한 모든 클라이언트에서 함수가 실행되어 각 클라이언트의 로컬 플레이어 컨트롤러가 바뀝니다. 소환한 플레이어에게만 적용하려면 `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`처럼 스크립트에서 조건을 확인한 뒤 호출합니다.

월드가 언로드될 때 `WorldManager.OnWorldUnloaded`가 `CVRCharacterController.Reset()`을 호출하고 다른 전역 상태도 복원하므로 이동 설정을 바꿔도 다음 월드에는 영향을 주지 않습니다. 스크립트에서 `Reset()`을 직접 호출해 설정을 되돌릴 수도 있습니다.

## 콜라이더와 접지 [#collider-and-grounding]

| 멤버 | 참고 |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | 읽기 전용 |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset`을 호출하면 경사 한도가 70으로 돌아갑니다. |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset`을 호출하면 단차 오프셋이 0.3681로 돌아갑니다. |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset`을 호출하면 두 값이 각각 0.5와 0.4로 돌아갑니다. |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | 플레이어를 위로 띄우기 전에 지면 제약을 잠시 풀어 둡니다. |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` 계열 함수는 직전 시뮬레이션 스텝의 상태를 반환합니다. |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | 지정한 평면 안에서만 움직이도록 제한합니다. |

## 발판과 물리 상호작용 [#platforms-and-physics-interaction]

| 멤버 |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## 이동 속력과 마찰 [#speeds-and-friction]

| 이동 모드와 설정 | 멤버 |
| --- | --- |
| 걷기 | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| 낙하 | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| 비행 | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| 수영 | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| 제동 설정 재정의 | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| 지면에 서 있을 때 아래로 가하는 힘 | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| 속력 조회 | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## 점프 [#jumping]

| 멤버 |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## 힘과 속도 [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

`forceMode`에는 사용할 `UnityEngine.ForceMode`의 정수 값을 넘깁니다.

## 위치, 회전, 텔레포트 [#position-rotation-and-teleport]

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

`SignalDiscontinuity()`는 로컬 플레이어의 연속성 버전을 올려, 위치를 직접 바꿔 순간 이동시켰을 때 다른 시스템이 이동 전후의 위치를 보간하지 않도록 합니다. `TeleportTo`는 컨트롤러 자체의 텔레포트 로직을 거칩니다.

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

`alignmentMode`에는 게임의 `GravitySystem.PlayerAlignmentMode`에 해당하는 정수 값을 넘깁니다. 값은 Auto가 `0`, Disabled가 `1`, Instantly가 `2`, Custom이 `3`이며, Custom 모드는 `customAlignmentSpeed`를 사용합니다.

`SetImmobilized`로 컨트롤러에 거는 이동 잠금에는 별도의 이름이 붙으므로, 다른 시스템이 같은 플레이어에게 건 잠금도 그대로 유지됩니다.

`Reset()`을 호출하면 경사 한도, 단차 오프셋, 가장자리 접지 설정, 이동 속력, 마찰, 점프 설정이 기본값으로 돌아가며, 중력 재정의와 이동 잠금도 해제됩니다.

## 예제 [#example]

이 예제에서는 플레이어가 저중력 구역에 들어오면 해당 플레이어의 클라이언트에서만 점프와 중력 설정이 바뀌고, 구역을 벗어나면 기본값으로 돌아갑니다.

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

## 관련 문서 [#related]

`CVR` 모듈의 나머지 기능은 [CVR 호스트 함수](cvr-bindings.md)에 나와 있습니다. 이동을 입력으로 제어하는 방법은 [CVR 입력](cvr-input.md)에서, 스크립트의 접근 조건은 [권한](../permissions.md)에서 다룹니다.
