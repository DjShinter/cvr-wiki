---
title: Перенос примеров UdonSharp на CVR WASM
description: "Шесть коротких примеров на UdonSharp из документации VRChat и их порты на CVR WASM, от вращения куба до обмена данными между компонентами."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

С этих шести фрагментов кода на UdonSharp обычно знакомятся со скриптами для миров VRChat. Для каждого примера рядом с оригиналом приведена версия для CVR WASM и пояснение к изменениям.

## 1. Вращение куба [#1-spinning-cube]

Куб вращается вокруг оси Y со скоростью 90°/с. Этот пример перенести проще всего, поскольку меняется только базовый класс. Исходный код на UdonSharp:

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

Версия для CVR WASM:

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

Вместо `UdonSharpBehaviour` используется `WasmBehaviour`. Класс нужно объявить как `partial`, поскольку CCK при сборке генерирует остальную часть класса.

Исходный код: [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Настройки игрока [#2-player-settings]

Теперь этот пример можно перенести почти напрямую. Скрипты миров VRChat настраивают движение игрока методами `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` и `SetGravityStrength` у `VRCPlayerApi`. В CVR контроллер локального игрока доступен через `LocalPlayer.CharacterController` и предоставляет методы `SetJumpImpulse`, `SetMaxWalkSpeed` и `SetOverrideGravity`. Отдельного метода для задания скорости бега нет. Кроме того, порт сбрасывает настройки контроллера в `OnDestroy`. Для сравнения, вызовы в UdonSharp:

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Ближайший аналог в CVR WASM:

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

Метод `SetOverrideGravity` принимает режим ориентации игрока по направлению гравитации в виде `int`: `0` соответствует Auto, `1` соответствует Disabled, `2` соответствует Instantly, `3` соответствует Custom. Последний аргумент задаёт скорость изменения ориентации для режима Custom. Эти настройки игрока доступны в скриптах миров и предметов. По окончании игрового процесса вызовите `LocalPlayer.CharacterController.Reset()`, чтобы вернуть игроку обычные параметры движения.

Исходный код: [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Взаимодействие с объектом [#3-interact]

При нажатии на игровой объект скрипт его отключает. Реализация на UdonSharp:

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

В CVR WASM:

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

В CVR нет переопределяемого метода `Interact()`. Добавьте на объект компонент CCK `CVRInteractable` с действием `OnInteractDown` и операцией `MethodCall`. Назначьте в событии UnityEvent этой операции вызов `OnInteracted`. Метод должен быть `public` и иметь атрибут `[ExternallyVisible]`. На странице [Перенастройка событий Unity](../../unity-events-rewiring.md) описано, как настроенные в Inspector события вызывают методы скрипта.

Исходный код: [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Телепортация игрока [#4-teleport-player]

При нажатии локальный игрок телепортируется в точку, заданную компонентом Transform. В UdonSharp:

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

В CVR WASM:

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

Вызов `Networking.LocalPlayer.TeleportTo(...)` заменяется на `LocalPlayer.CharacterController.TeleportTo(...)`. В CVR нет аргумента для ориентации при появлении. Можно задать, нужно ли интерполировать перемещение, заново привязать игрока к опоре и сохранить текущую скорость. Настройте вызов через `CVRInteractable` по аналогии с примером взаимодействия с объектом.

Исходный код: [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Получение списка игроков [#5-get-players]

Скрипт выводит список всех игроков в экземпляре мира. В UdonSharp:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

В CVR WASM:

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

Различия между двумя вариантами:

| UdonSharp | CVR WASM |
| --- | --- |
| Вызывающий код выделяет массив на максимально возможное число игроков | `Player.GetAllPlayers()` возвращает новый массив `Player[]` нужного размера |
| Свойство `.displayName` | Метод `.GetUsername()` |
| Пустые элементы нужно пропускать вручную | Пустых элементов нет, но дополнительная проверка почти ничего не стоит |

Для получения списка без локального игрока используйте `Player.GetRemotePlayers()`.

Исходный код: [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Обмен данными между компонентами [#6-cross-behaviour-communication]

Пример на Udon показывает четыре приёма: чтение поля другого компонента, вызов его метода, рассылку всем игрокам и отправку сообщения владельцу (в CVR это игрок, которого скрипт выбирает для управления общим состоянием). Первые две операции в WASM выполняются обычным кодом C#, сетевые сообщения по-прежнему отправляются явно.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (прямой доступ к полю, оба компонента находятся в одном модуле WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + байт тега |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

В порте два компонента (`CommsExample`, `AnotherExample`) находятся в одном файле. Каждый подписывается на `Networking.OnReceiveMessage` и определяет обработчик по первому байту сообщения, в котором записан тег. Метод `CommsExample.DoStuff()` рассылает `MSG_NETWORK_EVENT_STUFF`. При получении сообщения `NetworkEventStuff()` меняет `other.publicBoolean`, вызывает `other.RunMethod()` и отправляет `MSG_DO_OWNER_STUFF` игроку, управляющему общим состоянием. В CVR у отдельных объектов нет владельца, а `Networking.GetInstanceOwner()` в текущей сборке игры не возвращает реального игрока, поэтому `GetAuthority()` выбирает из `Player.GetAllPlayers()` игрока с наименьшим сетевым идентификатором. На всех клиентах это один и тот же игрок (схема описана на странице [Сетевой обмен](/wasm/networking#authority-patterns)).

Для порта приходится писать больше кода, чем для версии на Udon. По умолчанию в модуле нет рефлексии, поэтому при обработке сетевого сообщения скрипт сам выбирает метод по байту тега. Сообщения записываются с помощью `BufferWriter`, а считываются через `BufferReader`.

Исходный код: [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## Проверка примеров [#testing-the-snippets]

Все примеры представляют собой скрипты для мира. Добавьте скрипт на игровой объект в тестовом мире, настройте нужный ему `CVR Interactable` или поля и выберите Build & Test в окне сборки CCK. Эффект вращения куба, настройки игрока, взаимодействия и телепортации виден сразу, а пример получения списка игроков выводит имена в журнал игры (см. [Журналы игры](/logs/)). Сетевую часть примера обмена данными между компонентами можно проверить только со вторым клиентом в том же экземпляре мира, поэтому для него загрузите мир.
