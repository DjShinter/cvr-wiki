---
title: Перенос примеров UdonSharp на CVR WASM
description: "Шесть коротких примеров из документации VRChat и их порты с UdonSharp на CVR WASM, от вращения куба до обмена данными между компонентами."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

С этих шести фрагментов кода на UdonSharp обычно начинают знакомство со скриптами для миров VRChat. Каждый оригинал приведён рядом с портом на CVR WASM и пояснением к изменениям.

## 1. Вращение куба [#1-spinning-cube]

Куб вращается вокруг оси Y со скоростью 90°/с. Это самый простой пример для переноса, поскольку достаточно сменить базовый класс. Ниже приведён оригинал на UdonSharp.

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

Тот же пример на CVR WASM.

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

В исходной версии класс скрипта наследуется от `UdonSharpBehaviour`, а в порте от `WasmBehaviour`. В порте класс нужно объявить с модификатором `partial`, поскольку остальную часть создаёт генератор привязок.

Код порта приведён в файле [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Настройки игрока [#2-player-settings]

Теперь этот пример переносится почти без изменений. Скрипты миров VRChat задают параметры движения игрока методами `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` и `SetGravityStrength` из `VRCPlayerApi`. В CVR у контроллера локального игрока, доступного через `LocalPlayer.CharacterController`, есть методы `SetJumpImpulse`, `SetMaxWalkSpeed` и `SetOverrideGravity`, но отдельного метода для задания скорости бега нет. В порте скрипт также сбрасывает настройки контроллера в `OnDestroy`. Для сравнения ниже приведены вызовы в UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Ближайшие аналоги этих вызовов в CVR WASM.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

Метод `SetOverrideGravity` принимает режим ориентации игрока в виде `int`. В игре режиму `GravitySystem.PlayerAlignmentMode` соответствуют значения `Auto` (0), `Disabled` (1), `Instantly` (2) и `Custom` (3).

Код порта приведён в файле [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Взаимодействие с объектом [#3-interact]

Скрипт выключает игровой объект при нажатии на него. Ниже приведена реализация на UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Обработчик нажатия в версии для CVR WASM.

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

В CVR метод `Interact()` переопределить нельзя. Добавьте на игровой объект компонент CCK `CVRInteractable` с действием `OnInteractDown` и операцией `MethodCall`, а в событии UnityEvent этой операции назначьте вызов `OnInteracted`. Чтобы событие UnityEvent могло вызвать метод, объявите его `public` и пометьте атрибутом `[ExternallyVisible]`. На странице [Перенастройка событий Unity](../../unity-events-rewiring.md) описано, как модуль WASM получает постоянные вызовы.

Код порта приведён в файле [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Телепортация игрока [#4-teleport-player]

При нажатии скрипт телепортирует локального игрока в точку, заданную компонентом Transform. Ниже приведена реализация на UdonSharp.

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

Та же телепортация в версии для CVR WASM.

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

При переносе замените `Networking.LocalPlayer.TeleportTo(...)` на `LocalPlayer.CharacterController.TeleportTo(...)`. Отдельного аргумента для ориентации при появлении в CVR нет, зато можно указать, следует ли интерполировать перемещение, заново привязать игрока к опоре и сохранить текущую скорость. Настройте вызов через `CVRInteractable` так же, как в примере с взаимодействием.

Код порта приведён в файле [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Получение списка игроков [#5-get-players]

Скрипт выводит список всех игроков в экземпляре мира. Ниже приведена реализация на UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Получение списка в версии для CVR WASM.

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

В таблице показано, как меняется работа с массивом и получение имён игроков.

| UdonSharp | CVR WASM |
| --- | --- |
| Вызывающий код выделяет массив на максимально возможное число игроков | `Player.GetAllPlayers()` возвращает новый `Player[]` нужного размера |
| Свойство `.displayName` | Метод `.GetUsername()` |
| Пустые элементы нужно пропускать вручную | Пустых элементов нет, но дополнительная проверка почти ничего не стоит |

Чтобы получить список только удалённых игроков, вызовите `Player.GetRemotePlayers()`.

Код порта приведён в файле [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Обмен данными между компонентами [#6-cross-behaviour-communication]

Пример Udon показывает, как прочитать поле другого компонента, вызвать его метод, разослать сообщение всем игрокам или отправить его владельцу. В CVR роль владельца выполняет игрок, которому скрипт поручает управлять общим состоянием. Для первых двух операций в WASM достаточно обычного кода C#, а сетевые сообщения по-прежнему нужно отправлять явно.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (прямой доступ к полю, оба компонента находятся в одном модуле WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + байт тега |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

В порте компоненты `CommsExample` и `AnotherExample` объявлены в одном файле. Оба подписываются на `Networking.OnReceiveMessage` и выбирают обработчик по тегу в первом байте сообщения. Метод `CommsExample.DoStuff()` рассылает `MSG_NETWORK_EVENT_STUFF`, а при получении этого сообщения метод `NetworkEventStuff()` меняет `other.publicBoolean`, вызывает `other.RunMethod()` и отправляет `MSG_DO_OWNER_STUFF` игроку, который управляет общим состоянием. У отдельных объектов в CVR нет владельца, а `Networking.GetInstanceOwner()` в текущей сборке игры не возвращает реального игрока, поэтому `GetAuthority()` выбирает из `Player.GetAllPlayers()` игрока с наименьшим сетевым идентификатором. На всех клиентах результат выбора совпадает. Подробности этой схемы приведены на странице [Сетевой обмен](/wasm/networking#authority-patterns).

Порту требуется больше кода, чем оригиналу на Udon. Поскольку рефлексия в модуле по умолчанию отключена, поиск метода по имени заменён явным сопоставлением байта тега с методом в коде скрипта. Для записи сообщений используется `BufferWriter`, а для чтения `BufferReader`.

Код порта приведён в файле [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
