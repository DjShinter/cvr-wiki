---
title: LocalPlayer.CharacterController
description: "LocalPlayer.CharacterController читает и меняет параметры движения локального игрока: скорости, трение, прыжки, гравитацию, силы, телепортацию, блокировку."
tags: [wasm, api, player, movement]
source: "CVR.LocalPlayer.CharacterController (Assembly-CSharp.dll)"
sourceHash: "83fdd653a7cc"
---

С помощью `CVR.LocalPlayer.CharacterController` можно менять движение игрока на данном компьютере, например создавать зоны пониженной гравитации и трамплины, ускорять и телепортировать игрока, настраивать плавание и полёт. Этот статический класс содержит 138 членов и всегда действует на локального игрока того клиента, который выполняет вызов.

## Доступность и область действия [#where-it-works-and-whom-it-moves]

Все методы чтения (`Get*`, `Is*`, `Was*`, `Has*`, а также `ConstrainVectorToPlane` и `ConstrainDirectionToPlane`) работают в скриптах миров, предметов и аватаров. Все методы, меняющие состояние (методы записи, приложение сил, телепортация, `PauseGroundConstraint`, `Reset`), работают в скриптах миров и предметов, а в скриптах аватаров вызывают исключение в текущей сборке игры.

Вызовы меняют только локального игрока, но скрипты мира выполняются на каждом клиенте, а скрипты предмета на каждом клиенте, который разрешил их выполнение. Поэтому безусловный вызов `SetMaxWalkSpeed(6f)` в предмете изменит скорость каждого игрока, на клиенте которого выполняется этот скрипт. Игра не ограничивает эти вызовы миром или игроком, разместившим предмет. Добавьте нужную проверку в скрипт: в событии триггера сравните `player == LocalPlayer.PlayerObject`, а в предмете, который должен действовать только на разместившего его игрока, проверьте `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (в мире этот вызов возвращает `Any` вместо `Self`).

При выходе игрока из мира игра вызывает `Reset()`, поэтому изменённые параметры не переносятся в следующий мир. В пределах мира они сохраняются, пока скрипт не вернёт прежние значения, не вызовет `Reset()` или пока не выполнится метод записи `CVRWorld` (см. ниже). Как и везде в Unity, расстояние измеряется в метрах, скорость в метрах в секунду, время в секундах.

## Настройки движения в мире [#the-worlds-movement-settings]

Компонент мира `CVRWorld` записывает часть тех же значений (см. [CVRWorld](/cck/components/cvr-world#advanced-settings-movement-and-gravity)). Если включены Advanced Settings, поле Base Movement Speed задаёт скорость ходьбы, плавания и полёта, а Jump Height задаёт импульс прыжка, равный квадратному корню из произведения высоты на 36. При высоте по умолчанию 1 он равен 6, а при высоте 2 составляет примерно 8,5. Без Advanced Settings компонент записывает 2 и 6. Он записывает их при загрузке мира и каждый раз, когда UnityEvent вызывает `ApplyMovementSettings` или один из методов записи `CVRWorld`, например `SetBaseMovementSpeed`, `SetJumpHeight` или `SetGravity`. При этом все четыре значения, ранее заданные скриптом, заменяются.

Метод `Reset()` восстанавливает стандартные значения игры из таблиц ниже вместо значений `CVRWorld`. Если у мира собственные настройки движения, считайте значения методами чтения перед изменением и восстановите их самостоятельно.

В таблицах указаны базовые скорости. Во время бега скорость ходьбы и плавания умножается на Sprint Multiplier мира (по умолчанию 2). При приседании и положении лёжа вместо него действуют множители Crouch и Prone (0,5 и 0,3), кроме случаев отслеживания всего тела, а множители Strafe и In-Air Movement применяются при боковом движении и в воздухе. Скорость полёта умножается на Fly Multiplier (по умолчанию 5, в VR только при удержании кнопки прыжка, если игрок не включил VR Fast Flight) и ещё на 2,5 во время ускоренного движения. Поэтому при стандартных множителях `SetMaxFlySpeed(10f)` позволяет игроку в режиме без VR лететь со скоростью 50 м/с или 125 м/с при ускорении. Если игрок включил в настройках игры Scale Movement Speed with Avatar Scale, все скорости дополнительно умножаются на `LocalPlayer.GetPlaySpaceScale()` с ограничением от 0,05 до 1, поэтому с маленьким аватаром игрок движется медленнее.

## Коллайдер и контакт с опорой [#collider-and-ground]

| Настройка | Чтение | Запись | Значение после `Reset()` |
| --- | --- | --- | --- |
| Центр коллайдера | `Vector3 GetColliderCenterWorld()`, `Vector3 GetColliderCenterLocal()` | | |
| Размер коллайдера | `float GetColliderRadius()`, `float GetColliderHeight()` | | |
| Центр перемещения | `Vector3 GetWorldCenter()` | | |
| Капсула движения | `float GetMovementRadius()`, `float GetMovementHeight()` | `SetMovementRadius(float radius)`, `SetMovementHeight(float height)` | не сбрасывается |
| Предельный наклон в градусах | `float GetSlopeLimit()` | `SetSlopeLimit(float slopeLimit)` | `70` |
| Переопределение предельного наклона | `bool GetSlopeLimitOverride()` | `SetSlopeLimitOverride(bool value)` | `false` |
| Высота шага | `float GetStepOffset()` | `SetStepOffset(float stepOffset)` | `0.3681` |
| Смещение опоры на краю | `float GetPerchOffset()` | `SetPerchOffset(float perchOffset)` | `0.5` |
| Дополнительная высота опоры на краю | `float GetPerchAdditionalHeight()` | `SetPerchAdditionalHeight(float perchAdditionalHeight)` | `0.4` |
| Слои, с которыми сталкивается игрок | `int GetCollisionLayers()` | `SetCollisionLayers(int layerMask)` | не сбрасывается |
| Привязка игрока к опоре | `bool GetConstrainToGround()` | `SetConstrainToGround(bool value)` | `true` |

| Состояние контакта с опорой (только для чтения) | Значение |
| --- | --- |
| `bool IsOnGround()`, `bool WasOnGround()` | Контакт с опорой сейчас или на предыдущем шаге движения |
| `bool IsOnWalkableGround()`, `bool WasOnWalkableGround()` | Контакт с поверхностью в пределах допустимого наклона |
| `bool IsGrounded()`, `bool WasGrounded()` | Игрок стоит на поверхности, по которой можно ходить |
| `Vector3 GetLandedVelocity()` | Скорость при последнем приземлении |
| `bool IsConstrainedToGround()`, `bool IsGroundConstraintPaused()`, `float GetUnconstrainedTimer()` | Состояние привязки к опоре |

Метод `void PauseGroundConstraint(float seconds = 0.1f)` позволяет игроку оторваться от опоры на указанное время. Вызовите его непосредственно перед подбрасыванием или толчком игрока вверх, иначе контроллер удержит игрока на опоре.

| Ограничение движения плоскостью | Значение |
| --- | --- |
| `void SetPlaneConstraint(Vector3 planeNormal)` | Ограничивает движение плоскостью с указанной нормалью, например `Vector3.forward` для вида сбоку |
| `void ResetPlaneConstraint()` | Снимает ограничение. Метод `Reset()` тоже его снимает |
| `bool IsConstrainedToPlane()`, `Vector3 GetPlaneConstraintNormal()` | Текущее ограничение |
| `Vector3 ConstrainVectorToPlane(Vector3 vector)`, `Vector3 ConstrainDirectionToPlane(Vector3 direction)` | Проецируют переданные векторы на эту плоскость |

## Платформы и физические объекты [#platforms-and-physics-objects]

| Настройка | Чтение | Запись | Значение после `Reset()` |
| --- | --- | --- | --- |
| Перемещение вместе с платформой под ногами | `bool GetImpartPlatformMovement()` | `SetImpartPlatformMovement(bool value)` | `true` |
| Поворот вместе с платформой | `bool GetImpartPlatformRotation()` | `SetImpartPlatformRotation(bool value)` | `true` |
| Сохранение скорости платформы при сходе с неё | `bool GetImpartPlatformVelocity()` | `SetImpartPlatformVelocity(bool value)` | `true` |
| Толкание объектов с Rigidbody | `bool GetEnablePhysicsInteraction()` | `SetEnablePhysicsInteraction(bool value)` | `true` |
| Сила толчка | `float GetPushForceScale()` | `SetPushForceScale(float pushForceScale)` | `1` |

Метод `void IgnoreCollision(Collider collider, bool ignore)` позволяет игроку проходить сквозь указанный коллайдер или снова сталкиваться с ним.

## Скорость и трение [#speeds-and-friction]

| Настройка | Чтение | Запись | Значение после `Reset()` |
| --- | --- | --- | --- |
| Скорость ходьбы | `float GetMaxWalkSpeed()` | `SetMaxWalkSpeed(float maxWalkSpeed)` | `2` |
| Минимальная скорость ходьбы при аналоговом вводе | `float GetMinAnalogWalkSpeed()` | `SetMinAnalogWalkSpeed(float minAnalogWalkSpeed)` | `0` |
| Ускорение | `float GetMaxAcceleration()` | `SetMaxAcceleration(float maxAcceleration)` | `25` |
| Торможение при ходьбе | `float GetBrakingDecelerationWalking()` | `SetBrakingDecelerationWalking(float brakingDecelerationWalking)` | `25` |
| Трение об опору | `float GetGroundFriction()` | `SetGroundFriction(float groundFriction)` | `8` |
| Предельная скорость падения | `float GetMaxFallSpeed()` | `SetMaxFallSpeed(float maxFallSpeed)` | `40` |
| Торможение при падении | `float GetBrakingDecelerationFalling()` | `SetBrakingDecelerationFalling(float brakingDecelerationFalling)` | `0` |
| Боковое трение при падении | `float GetFallingLateralFriction()` | `SetFallingLateralFriction(float fallingLateralFriction)` | `0` |
| Управление в воздухе | `float GetAirControl()` | `SetAirControl(float airControl)` | `1` |
| Скорость полёта | `float GetMaxFlySpeed()` | `SetMaxFlySpeed(float maxFlySpeed)` | `2` |
| Торможение при полёте | `float GetBrakingDecelerationFlying()` | `SetBrakingDecelerationFlying(float brakingDecelerationFlying)` | `20` |
| Трение при полёте | `float GetFlyingFriction()` | `SetFlyingFriction(float flyingFriction)` | `0.5` |
| Скорость плавания | `float GetMaxSwimSpeed()` | `SetMaxSwimSpeed(float maxSwimSpeed)` | `2` |
| Торможение при плавании | `float GetBrakingDecelerationSwimming()` | `SetBrakingDecelerationSwimming(float brakingDecelerationSwimming)` | `4` |
| Трение при плавании | `float GetSwimmingFriction()` | `SetSwimmingFriction(float swimmingFriction)` | `0.5` |
| Плавучесть | `float GetBuoyancy()` | `SetBuoyancy(float buoyancy)` | `1` |
| Использование отдельного коэффициента трения при торможении | `bool GetUseSeparateBrakingFriction()` | `SetUseSeparateBrakingFriction(bool value)` | `false` |
| Трение при торможении | `float GetBrakingFriction()` | `SetBrakingFriction(float brakingFriction)` | `0` |
| Использование отдельного замедления при торможении | `bool GetUseSeparateBrakingDeceleration()` | `SetUseSeparateBrakingDeceleration(bool value)` | `false` |
| Замедление при торможении | `float GetBrakingDeceleration()` | `SetBrakingDeceleration(float brakingDeceleration)` | `0` |
| Приложение силы вниз к опоре игрока | `bool GetApplyStandingDownwardForce()` | `SetApplyStandingDownwardForce(bool value)` | `true` |
| Величина силы давления на опору | `float GetStandingDownwardForceScale()` | `SetStandingDownwardForceScale(float standingDownwardForceScale)` | `0.2` |

Текущие параметры движения можно считать методами `float GetSpeed()`, `float GetForwardSpeed()`, `float GetSidewaysSpeed()` и `float GetFallingTime()`.

## Прыжки [#jumping]

| Настройка | Чтение | Запись | Значение после `Reset()` |
| --- | --- | --- | --- |
| Разрешение прыжков | `bool GetCanEverJump()` | `SetCanEverJump(bool value)` | `true` |
| Число прыжков до приземления | `int GetJumpMaxCount()` | `SetJumpMaxCount(int jumpMaxCount)` | `1` |
| Сила прыжка | `float GetJumpImpulse()` | `SetJumpImpulse(float jumpImpulse)` | `6` |
| Максимальная длительность удержания кнопки для увеличения высоты прыжка | `float GetJumpMaxHoldTime()` | `SetJumpMaxHoldTime(float jumpMaxHoldTime)` | `0` |
| Допустимое время нажатия кнопки прыжка до приземления | `float GetJumpMaxPreGroundedTime()` | `SetJumpMaxPreGroundedTime(float jumpMaxPreGroundedTime)` | `0` |
| Допустимое время нажатия кнопки прыжка после отрыва от опоры | `float GetJumpMaxPostGroundedTime()` | `SetJumpMaxPostGroundedTime(float jumpMaxPostGroundedTime)` | `0` |

Методы `float GetJumpInputHoldTime()`, `float GetJumpForceTimeRemaining()` и `int GetJumpCurrentCount()` возвращают данные о текущем прыжке. Чтобы разрешить игроку двойной прыжок, вызовите `SetJumpMaxCount(2)`.

## Силы и скорость [#forces-and-velocity]

```csharp
public static void ClearAccumulatedForces();
public static void AddForce(Vector3 force, int forceMode);
public static void AddExplosionForce(float forceMagnitude, Vector3 origin, float explosionRadius, int forceMode);
public static void LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity, bool overrideLateralVelocity);
public static Vector3 GetVelocity();
public static void SetVelocity(Vector3 velocity);
```

Передайте в `forceMode` значение `UnityEngine.ForceMode`, приведённое к типу `int`: `(int)ForceMode.Force` соответствует 0, `Impulse` соответствует 1, `VelocityChange` соответствует 2, а `Acceleration` соответствует 5. Метод `LaunchCharacter` прибавляет `launchVelocity` к скорости игрока. Каждый из флагов позволяет вместо сложения заменить соответствующую составляющую скорости (вертикальную или горизонтальную).

Этот трамплин реализован скриптом мира на коллайдере-триггере. Скрипт подбрасывает каждого наступившего на него игрока на клиенте самого игрока.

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

## Позиция, поворот и телепортация [#position-rotation-and-teleport]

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

Метод `GetPosition()` возвращает позицию игрока: в режиме без VR это позиция объекта игрока, а в VR точка на полу под гарнитурой. Метод `GetRotation()` возвращает поворот объекта игрока в режиме без VR и ориентацию гарнитуры в VR.

| Вызов | Действие |
| --- | --- |
| `TeleportTo` | Переносит игрока в `position`, сбрасывает силы и связь с платформой, на которой он стоял, и обнуляет скорость, если `preserveVelocity` не равно true. Параметр `updateGround` позволяет найти опору на новом месте. При `interpolate: false` другие игроки видят мгновенное перемещение. При `true` перегрузка без поворота сглаживает движение для других игроков, а перегрузка с поворотом всегда перемещает игрока мгновенно |
| `MoveTo`, `OffsetBy` | Перемещают игрока в `position` или на величину `offset`, сохраняя скорость |
| `SetPosition`, `SetRotation`, `SetPositionAndRotation` | Напрямую изменяют контроллер без поправки для VR, которую выполняют `TeleportTo` и `MoveTo`, поэтому в VR итоговая позиция игрока отличается на величину смещения его игровой зоны |
| `SignalDiscontinuity()` | Указывает клиентам других игроков пропустить сглаживание скачка позиции, выполненного другим способом |

Методы `TeleportTo`, `MoveTo` и `OffsetBy` отклоняют целевую позицию, если она находится дальше 50 000 м от начала координат мира или содержит значение NaN. Вместо перемещения игрока они записывают в журнал сообщение `Attempted to teleport further than the maximum allowed bounds.` или `Attempted to move player further than the maximum allowed bounds.`.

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

Метод `SetOverrideGravity` заменяет гравитацию, действующую на игрока, включая гравитацию в зонах, до вызова `ResetOverrideGravity()`. Параметр `alignmentMode` задаёт способ ориентации игрока по направлению гравитации: `0` автоматически, `1` никогда, `2` мгновенно, `3` со скоростью `customAlignmentSpeed`.

Вызов `SetImmobilized(true)` удерживает игрока на месте отдельной блокировкой, которая действует наряду с собственными блокировками игры и не отменяет их. Все скрипты на этом клиенте, включая скрипты мира и всех загруженных предметов, используют одну общую блокировку. Вызов `SetImmobilized(false)` или `Reset()` из любого из них снимает её, поэтому предмет может освободить игрока, которого удерживает скрипт мира. Метод `GetImmobilize()` возвращает `1`, пока эта блокировка установлена, `2`, когда действуют только другие блокировки, и `0`, когда игрока ничто не удерживает. Если мир должен удерживать игрока на месте, проверяйте `GetImmobilize()` и устанавливайте блокировку заново.

Метод `Reset()` записывает значения из таблиц выше, отменяет переопределение гравитации, снимает ограничение движения плоскостью и общую блокировку движения скриптов. Капсула движения и слои столкновений сохраняются без изменений.

## Пример [#example]

Этот скрипт мира на коллайдере-триггере создаёт зону пониженной гравитации. При входе игрока в зону он меняет параметры прыжка и гравитацию на клиенте этого игрока, а при выходе восстанавливает их.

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

Проверьте работу зоны с помощью Build & Test. В этом режиме мир запускается локально в тестовом экземпляре, где находится только один игрок. Чтобы проверить, что зона действует на второго игрока только при его собственном входе в неё, загрузите мир и войдите в тот же экземпляр со второго клиента.

## См. также [#related]

Остальные члены `LocalPlayer`, включая `Respawn()`, описаны на странице [API CVR](cvr-bindings.md#localplayer). API [CVR Input](cvr-input.md) управляет движением через ввод, минуя контроллер, а на странице [События](../events.md) перечислены события триггеров.
