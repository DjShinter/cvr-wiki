---
title: LocalPlayer.CharacterController
description: "Через CVR.LocalPlayer.CharacterController скрипт WASM может читать и менять параметры движения, прыжков и гравитации, а также позицию локального игрока."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "8da854d90f06"
---

С помощью `CVR.LocalPlayer.CharacterController` можно менять движение локального игрока, например создавать зоны пониженной гравитации и трамплины, телепортировать и ускорять игрока. В этом статическом классе 138 функций хоста. Одни отвечают за форму коллайдера, контакт с опорой и параметры ходьбы, падения, полёта, плавания и прыжков, другие позволяют прикладывать силы, телепортировать игрока и переопределять гравитацию.

Привязки класса доступны скриптам и миров, и предметов. Для методов чтения проверок доступа нет, а методы изменения проверяют только контекст владельца с маской `Any`, поэтому в этой сборке менять движение локального игрока может любой скрипт предмета. Когда игра выгружает мир, все эти настройки сбрасываются.

## Типы и привязки [#where-it-lives]

| Уровень | Тип |
| --- | --- |
| API C# для компиляции скриптов | `CVR.LocalPlayer` |
| Привязки хоста в CCK | `WasmScripting.LocalPlayerCharacterControllerBindings` |
| Привязки хоста в игре | `LocalPlayerCharacterControllerBindings` |
| Игровая обёртка, к которой обращаются привязки | `CVRCharacterController` |

В модуле `CVR` имена импортов строятся по схеме `CharacterController_fn_<Method>_<n>`, поэтому двум перегрузкам `TeleportTo` соответствуют импорты `CharacterController_fn_TeleportTo_1` и `CharacterController_fn_TeleportTo_2`.

## Условия доступа [#access]

| Методы | Владелец | Область доступа | Где работают |
| --- | --- | --- | --- |
| Методы чтения (`Get*`, `Is*`, `Was*`, `Has*`), а также `ConstrainVectorToPlane` и `ConstrainDirectionToPlane` | без проверки | без проверки | В любом скрипте |
| Остальные методы (запись, силы, телепортация, `Reset`) | Any | Any | В скриптах миров и предметов на всех клиентах. В этой сборке скриптам аватаров вызов запрещён |

Оба компоновщика привязывают класс целиком через `BindingManager.BindManualShared`. В этой сборке методы изменения доступны скрипту мира и скриптам предметов, причём для предметов действие методов не ограничено клиентом игрока, который разместил предмет. Если скрипт предмета вызывает `SetMaxWalkSpeed`, настройки контроллера локального игрока меняются на каждом клиенте, где загружен этот предмет. Чтобы вызов действовал только на игрока, разместившего предмет, добавьте в скрипт проверку, например `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

При выгрузке мира `WorldManager.OnWorldUnloaded` вызывает `CVRCharacterController.Reset()` и восстанавливает остальное глобальное состояние, поэтому изменения настроек контроллера не переносятся в следующий мир. Сам скрипт тоже может вызвать `Reset()`.

## Коллайдер и контакт с опорой [#collider-and-grounding]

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

## Движущиеся платформы и физическое взаимодействие [#platforms-and-physics-interaction]

| Члены типа |
| --- |
| `Get/SetImpartPlatformMovement(bool)`, `Get/SetImpartPlatformRotation(bool)`, `Get/SetImpartPlatformVelocity(bool)` |
| `Get/SetEnablePhysicsInteraction(bool)`, `Get/SetPushForceScale(float)` |
| `IgnoreCollision(Collider collider, bool ignore)` |

## Параметры скорости и трения [#speeds-and-friction]

| Режим | Члены типа |
| --- | --- |
| Ходьба | `Get/SetMaxWalkSpeed`, `Get/SetMinAnalogWalkSpeed`, `Get/SetMaxAcceleration`, `Get/SetBrakingDecelerationWalking`, `Get/SetGroundFriction` |
| Падение | `Get/SetMaxFallSpeed`, `Get/SetBrakingDecelerationFalling`, `Get/SetFallingLateralFriction`, `GetFallingTime`, `Get/SetAirControl` |
| Полёт | `Get/SetMaxFlySpeed`, `Get/SetBrakingDecelerationFlying`, `Get/SetFlyingFriction` |
| Плавание | `Get/SetMaxSwimSpeed`, `Get/SetBrakingDecelerationSwimming`, `Get/SetSwimmingFriction`, `Get/SetBuoyancy` |
| Переопределение параметров торможения | `Get/SetUseSeparateBrakingFriction`, `Get/SetBrakingFriction`, `Get/SetUseSeparateBrakingDeceleration`, `Get/SetBrakingDeceleration` |
| Сила давления на опору | `Get/SetApplyStandingDownwardForce`, `Get/SetStandingDownwardForceScale` |
| Чтение скорости | `GetSpeed()`, `GetForwardSpeed()`, `GetSidewaysSpeed()` |

## Прыжки [#jumping]

| Члены типа |
| --- |
| `Get/SetCanEverJump(bool)`, `Get/SetJumpMaxCount(int)`, `Get/SetJumpImpulse(float)` |
| `Get/SetJumpMaxHoldTime(float)`, `Get/SetJumpMaxPreGroundedTime(float)`, `Get/SetJumpMaxPostGroundedTime(float)` |
| `GetJumpInputHoldTime()`, `GetJumpForceTimeRemaining()`, `GetJumpCurrentCount()` |

## Силы и скорость [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Передайте в `forceMode` нужное значение из `UnityEngine.ForceMode`, приведённое к целому числу.

## Позиция, поворот и телепортация [#position-rotation-and-teleport]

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

`SignalDiscontinuity()` увеличивает счётчик, по которому другие системы определяют, сохраняется ли непрерывность движения локального игрока. Если позиция изменена вручную, этот вызов позволяет пропустить интерполяцию между прежней и новой позициями. `TeleportTo` перемещает игрока через собственный механизм телепортации контроллера.

## Гравитация и блокировка движения [#gravity-and-immobilize]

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

В `alignmentMode` передаётся целочисленное значение режима из игрового перечисления `GravitySystem.PlayerAlignmentMode`. Для режимов Auto, Disabled, Instantly и Custom используются значения `0`, `1`, `2` и `3` соответственно. В режиме Custom скорость выравнивания задаёт `customAlignmentSpeed`.

`SetImmobilized` устанавливает в контроллере именованную блокировку движения, поэтому её можно применять одновременно с блокировками, которые накладывают другие системы игры.

`Reset()` возвращает значения по умолчанию для предельного наклона, высоты шага, опоры на краю, скорости, трения и прыжков, а также отменяет переопределение гравитации и снимает блокировку движения.

## Пример зоны пониженной гравитации [#example]

Когда игрок входит в зону пониженной гравитации, скрипт меняет параметры прыжка и гравитации только на клиенте этого игрока, а при выходе из зоны сбрасывает их.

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

## См. также [#related]

Остальные функции модуля `CVR` описаны в разделе [Функции хоста CVR](cvr-bindings.md). API [CVR Input](cvr-input.md) управляет движением через ввод, минуя контроллер персонажа. Правила доступа приведены в разделе [Разрешения](../permissions.md).
