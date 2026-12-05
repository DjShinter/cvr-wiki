---
title: LocalPlayer.CharacterController
description: "CVR.LocalPlayer.CharacterController позволяет скрипту WASM получать и менять параметры движения и прыжков, гравитацию и позицию локального игрока."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

Используйте `CVR.LocalPlayer.CharacterController`, чтобы менять движение локального игрока, например в зонах пониженной гравитации, на трамплинах, при телепортации или ускорении. У этого статического класса 138 функций хоста. Они управляют формой коллайдера, контактом с опорой, настройками ходьбы, падения, полёта и плавания, прыжками, силами, телепортацией и переопределением гравитации.

Привязки доступны скриптам миров и предметов. Методы чтения обходятся без проверки доступа, а методы изменения проверяют только владельца с маской `Any`. Поэтому в этой сборке любой скрипт предмета может менять движение локального игрока. При выгрузке мира все настройки сбрасываются.

## Где искать

| Уровень | Тип |
| --- | --- |
| API C# для компиляции скриптов | `CVR.LocalPlayer` |
| Привязки хоста в CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Привязки хоста в игре | `LocalPlayerCharacterControllerBindings` |
| Игровая обёртка, к которой обращаются привязки | `CVRCharacterController` |

Импорты находятся в модуле `CVR` и называются по схеме `CharacterController_fn_<Method>_<n>`. Например, у двух перегрузок `TeleportTo` имена `CharacterController_fn_TeleportTo_1` и `CharacterController_fn_TeleportTo_2`.

## Доступ

| Методы | Владелец | Область доступа | Где работают |
| --- | --- | --- | --- |
| Методы чтения (`Get*`, `Is*`, `Was*`, `Has*`), а также `ConstrainVectorToPlane` и `ConstrainDirectionToPlane` | без проверки | без проверки | В любом скрипте |
| Остальные методы (запись, силы, телепортация, `Reset`) | Any | Any | В скриптах миров и предметов на всех клиентах. В этой сборке скриптам аватаров вызов запрещён |

Весь класс привязан в обоих компоновщиках (`BindingManager.BindManualShared`). В этой сборке методы изменения доступны как скриптам мира, так и всем копиям скрипта предмета. Например, вызов `SetMaxWalkSpeed` в скрипте предмета выполняется на каждом клиенте, где загружен этот предмет, и меняет контроллер соответствующего игрока. Чтобы вызов действовал только на игрока, разместившего предмет, добавьте свою проверку, например `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

При выгрузке мира `WorldManager.OnWorldUnloaded` вызывает `CVRCharacterController.Reset()` и восстанавливает остальные глобальные настройки. Благодаря этому ваши значения не переносятся в следующий мир. Скрипты тоже могут вызвать `Reset()`.

## Коллайдер и контакт с опорой

| Члены типа | Примечания |
| --- | --- |
| `GetColliderCenterWorld()`, `GetColliderCenterLocal()`, `GetColliderRadius()`, `GetColliderHeight()`, `GetWorldCenter()` | Только для чтения |
| `GetMovementRadius()` / `SetMovementRadius(float)`, `GetMovementHeight()` / `SetMovementHeight(float)` | |
| `GetSlopeLimit()` / `SetSlopeLimit(float)`, `GetSlopeLimitOverride()` / `SetSlopeLimitOverride(bool)` | `Reset` возвращает ограничение наклона к 70 |
| `GetStepOffset()` / `SetStepOffset(float)` | `Reset` восстанавливает значение 0,3681 |
| `GetPerchOffset()` / `SetPerchOffset(float)`, `GetPerchAdditionalHeight()` / `SetPerchAdditionalHeight(float)` | `Reset` восстанавливает значения 0,5 и 0,4 |
| `GetCollisionLayers()` / `SetCollisionLayers(int layerMask)` | |
| `GetConstrainToGround()` / `SetConstrainToGround(bool)`, `IsConstrainedToGround()`, `IsGroundConstraintPaused()`, `PauseGroundConstraint(float seconds = 0.1f)`, `GetUnconstrainedTimer()` | Временно снимите привязку к опоре перед подбрасыванием игрока |
| `IsOnGround()`, `WasOnGround()`, `IsOnWalkableGround()`, `WasOnWalkableGround()`, `IsGrounded()`, `WasGrounded()`, `GetLandedVelocity()` | `Was*` возвращает состояние на предыдущем шаге симуляции |
| `GetPlaneConstraintNormal()`, `SetPlaneConstraint(Vector3)`, `ResetPlaneConstraint()`, `IsConstrainedToPlane()`, `ConstrainVectorToPlane(Vector3)`, `ConstrainDirectionToPlane(Vector3)` | Ограничивают движение плоскостью |

## Платформы и физическое взаимодействие

| Члены типа |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Скорость и трение

| Режим | Члены типа |
| --- | --- |
| Ходьба | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Падение | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Полёт | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Плавание | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Переопределение параметров торможения | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Сила давления на опору | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Чтение скорости | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Прыжки

| Члены типа |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Силы и скорость

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

В `forceMode` передайте целочисленное значение из `UnityEngine.ForceMode`.

## Позиция, поворот и телепортация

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

`SignalDiscontinuity()` увеличивает счётчик версии непрерывного движения локального игрока. Так другие системы пропустят интерполяцию через скачок позиции, который вы задали вручную. `TeleportTo` использует встроенный механизм телепортации контроллера.

## Гравитация и блокировка движения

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

Параметр `alignmentMode` принимает целочисленное значение из игрового перечисления `GravitySystem.PlayerAlignmentMode`. Режимы: `0` Auto, `1` Disabled, `2` Instantly и `3` Custom (использует `customAlignmentSpeed`).

`SetImmobilized` устанавливает в контроллере именованную блокировку движения, которая действует независимо от блокировок других систем.

`Reset()` восстанавливает исходные параметры наклона, шага, опоры на краю, скорости, трения и прыжков, сбрасывает переопределение гравитации и снимает блокировку движения.

## Пример

Эта зона пониженной гравитации меняет параметры прыжка и гравитации для вошедшего игрока только на его клиенте. При выходе из зоны настройки сбрасываются.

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

## Связанные страницы

На странице [Функции хоста CVR](cvr-bindings.md) описаны остальные члены модуля `CVR`. С помощью [CVR Input](cvr-input.md) вы можете управлять движением через ввод. См. также [Разрешения](../permissions.md).
