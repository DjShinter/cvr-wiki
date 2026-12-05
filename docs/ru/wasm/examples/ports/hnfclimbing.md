---
title: Порт HnFClimbing
description: Порт HnFClimbing от HeroesNFools (VRChat Udon) на CVR WASM. Для лазания с хватом используются оси хвата CVRInput и точка обзора головы.
tags: [wasm, ports, udonsharp]
source: docs/examples/ports/HnFClimbing/HnFClimbing.cs
sourceHash: "ee74c00ee0ac"
---

HnFClimbing позволяет игрокам в VR карабкаться по стенам. Скрипт определяет хват по вводу с контроллера и привязывает движение игрока к руке, которой он ухватился за стену. В CVR WASM доступны оси хвата (`CVRInput.GripLeft`, `CVRInput.GripRight`), а Transform рук недоступны. Вместо руки порт использует точку обзора головы (`Player.GetViewPoint()`) и перемещает игрока через `LocalPlayer.CharacterController`. Возможность хватать других игроков убрана, поскольку для неё нужен доступ к их костям.

## Какие возможности удалось перенести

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

## Как устроен порт

`OnPlayerTriggerEnter(Player player)` вызывается на компоненте стены, когда любой игрок входит в её триггер. Скрипт учитывает только локального игрока (`LocalPlayer.PlayerObject`) и отслеживает `insideTrigger`. В `Update`, когда установлен `insideTrigger` и значение оси хвата выше порога, скрипт определяет положение точки обзора головы относительно `LocalPlayer.CharacterController.GetPosition()`. Затем он перемещает игрока на величину изменения этого смещения в обратную сторону. Отсчёт от позиции игрока исключает из расчёта перемещения, которые внёс сам скрипт.

На каждом кадре, пока игрок держится за стену, скрипт обнуляет скорость, чтобы гравитация не тянула игрока вниз, и вызывает `LocalPlayer.CharacterController.SetPosition(..., false)` и `SignalDiscontinuity()`. Во время хвата выносливость расходуется, а когда игрок отпускает стену, восстанавливается.

HUD (`HnFStaminaBar`) привязывается к голове на каждом `LateUpdate` по формуле `view.GetPointPosition()` + `view.GetPointRotation() * headOffset`. Настройку `renderOnLeftHand` из оригинала убрали, поскольку привязать HUD к Transform руки нельзя.

## Подключение

1. Добавьте на стену, по которой можно лазать, коллайдер с `IsTrigger = true` и компонент `HnFClimbing`.
2. Создайте отдельный корневой объект HUD с компонентом `HnFStaminaBar`. Назначьте `currentStaminaOutput` и `maxStaminaOutput` (компоненты `Text` в мировых координатах) и `staminaGraphicAnimator`, если он у вас есть. Затем перетащите компонент HUD в поле `HnFClimbing.staminaBar`.
3. Настройте `GripThreshold` (для начала подойдёт 0.75), `MaxStamina` (число секунд непрерывного хвата) и `StaminaRecoveryRate`.

## Исходный код

Порт состоит из файлов [`examples/ports/HnFClimbing/HnFClimbing.cs`](/assets/examples/ports/HnFClimbing/HnFClimbing.cs) и [`examples/ports/HnFClimbing/HnFStaminaBar.cs`](/assets/examples/ports/HnFClimbing/HnFStaminaBar.cs).
