---
title: Порт HnFClimbing
description: Порт HnFClimbing от HeroesNFools (VRChat Udon) на CVR WASM, в котором лазание по стенам реализовано через оси хвата CVRInput и точку обзора головы.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing позволяет игрокам в VR взбираться по стенам. Скрипт определяет хват по вводу с контроллера и привязывает движение игрока к движению руки, которой он ухватился за стену. В CVR WASM скрипту доступны оси хвата (`CVRInput.GripLeft`, `CVRInput.GripRight`), но нет доступа к Transform рук, поэтому порт использует точку обзора головы (`Player.GetViewPoint()`) и перемещает игрока через `LocalPlayer.CharacterController`. Захват других игроков в порт не вошёл, поскольку требует доступа к их костям.

## Возможности порта [#what-ports-and-what-doesnt]

| Возможность | Перенесена? |
| --- | --- |
| Определение хвата | Да, через `CVRInput.GripLeft` / `GripRight` |
| Определение входа в триггер стены и выхода из него | Да, через `OnPlayerTriggerEnter` / `OnPlayerTriggerExit` |
| Движение игрока во время хвата | Частично. Вместо руки используется точка обзора головы, а игрок перемещается через `LocalPlayer.CharacterController.SetPosition` |
| Шкала выносливости и её восстановление | Да, достаточно числовых расчётов |
| HUD на руке | Частично. HUD крепится к голове, поскольку Transform рук недоступны |
| Синхронизация масштаба игрока | Частично. В CVR нет события изменения масштаба аватара |
| Захват других игроков за кости | Нет доступа к костям удалённых игроков |
| Настройка высоты прыжка | Возможна через `LocalPlayer.CharacterController.SetJumpImpulse`, в порт не включена |

## Устройство порта [#port-strategy]

Когда любой игрок входит в зону срабатывания триггера стены, компонент стены получает событие `OnPlayerTriggerEnter(Player player)`. Скрипт учитывает только локального игрока (`LocalPlayer.PlayerObject`) и хранит в `insideTrigger` признак того, что игрок находится в этой зоне. Если при вызове `Update` установлен `insideTrigger` и значение оси хвата выше порога, скрипт измеряет смещение точки обзора головы относительно позиции игрока, которую возвращает `LocalPlayer.CharacterController.GetPosition()`. Затем скрипт сдвигает игрока на величину изменения этого смещения в противоположном направлении. Отсчёт от позиции игрока позволяет исключить из расчёта движение, которое задаёт сам скрипт.

Пока игрок держится за стену, скрипт в каждом кадре обнуляет скорость, чтобы игрок не падал под действием гравитации, затем вызывает `LocalPlayer.CharacterController.SetPosition(..., false)` и `SignalDiscontinuity()`. Во время хвата выносливость расходуется, а в остальное время восстанавливается.

HUD (`HnFStaminaBar`) при каждом вызове `LateUpdate` обновляет своё положение относительно головы по формуле `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Настройка `renderOnLeftHand` не вошла в порт, поскольку скрипт не может привязать HUD к Transform руки.

## Подключение [#wiring]

1. Добавьте коллайдер с `IsTrigger = true` и компонент `HnFClimbing` на стену, по которой можно лазать.
2. Создайте отдельный корневой объект HUD и добавьте к нему `HnFStaminaBar`. В полях `currentStaminaOutput` и `maxStaminaOutput` укажите компоненты `Text` в мировых координатах и заполните `staminaGraphicAnimator`, если для шкалы выносливости используется Animator. Затем перетащите компонент HUD в поле `HnFClimbing.staminaBar`.
3. Укажите порог хвата `GripThreshold` (для начала подойдёт 0.75), запас выносливости `MaxStamina` в секундах непрерывного хвата и скорость её восстановления `StaminaRecoveryRate`.

## Исходный код [#source]

В порт входят скрипты [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) и [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
