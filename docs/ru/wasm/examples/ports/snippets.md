---
title: Порты фрагментов кода UdonSharp
description: "Шесть коротких примеров UdonSharp из документации VRChat и их порты на CVR WASM: от вращения куба до обмена данными между компонентами."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

Здесь собраны шесть фрагментов кода UdonSharp, с которых обычно начинают знакомство со скриптами для миров VRChat. Рядом с каждым примером показан порт на CVR WASM и объяснено, что изменилось.

## 1. Вращающийся куб

Куб вращается вокруг оси Y со скоростью 90°/с. Это самый простой порт в подборке: меняется только базовый класс. Исходный вариант на UdonSharp выглядит так.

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

Вариант на CVR WASM выглядит так.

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

Вместо `UdonSharpBehaviour` используется `WasmBehaviour`. Объявите класс с модификатором `partial`, чтобы к нему присоединилась часть, которую создаёт генератор привязок.

Исходный файл [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. Настройки игрока

Этот пример можно перенести почти без изменений. В скриптах миров VRChat параметры игрока задают методами `SetJumpImpulse`, `SetWalkSpeed`, `SetRunSpeed` и `SetGravityStrength` из `VRCPlayerApi`. В CVR локальный контроллер персонажа доступен через `LocalPlayer.CharacterController`. У него есть методы `SetJumpImpulse`, `SetMaxWalkSpeed` и `SetOverrideGravity`, а отдельного метода записи скорости бега нет. Порт также сбрасывает настройки контроллера в `OnDestroy`. Так выглядят вызовы в UdonSharp.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

Ближайший аналог в CVR WASM выглядит так.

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

В `SetOverrideGravity` режим ориентации игрока передаётся как `int`. В игре у `GravitySystem.PlayerAlignmentMode` четыре значения: `Auto` (0), `Disabled` (1), `Instantly` (2) и `Custom` (3).

Исходный файл [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. Взаимодействие с объектом

При нажатии на GameObject он отключается. Пример на UdonSharp выглядит так.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

Вариант на CVR WASM выглядит так.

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

В CVR нет переопределения `Interact()`. Добавьте на объект компонент CCK `CVRInteractable` с действием `OnInteractDown` и операцией `MethodCall`. В её UnityEvent укажите метод `OnInteracted`. Объявите его `public` и добавьте атрибут `[ExternallyVisible]`. Как постоянные вызовы попадают в модуль WASM, описано на странице [Перенастройка событий Unity](../../unity-events-rewiring.md).

Исходный файл [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. Телепортация игрока

При нажатии локальный игрок телепортируется к заданному Transform. Вариант на UdonSharp выглядит так.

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

Вариант на CVR WASM выглядит так.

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

Замените `Networking.LocalPlayer.TeleportTo(...)` на `LocalPlayer.CharacterController.TeleportTo(...)`. В CVR у этого метода нет аргумента для ориентации при появлении. Вы можете указать, нужна ли интерполяция, нужно ли заново привязать игрока к опоре и сохранить его текущую скорость. Подключите вызов через `CVRInteractable`, как в примере с взаимодействием.

Исходный файл [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. Получение списка игроков

Этот пример выводит список всех игроков в экземпляре мира. Вариант на UdonSharp выглядит так.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

Вариант на CVR WASM выглядит так.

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

Различия между вариантами приведены в таблице.

| UdonSharp | CVR WASM |
| --- | --- |
| Вызывающий код выделяет массив на максимально возможное число игроков | `Player.GetAllPlayers()` возвращает новый `Player[]` нужного размера |
| Свойство `.displayName` | Метод `.GetUsername()` |
| Пустые элементы нужно пропускать вручную | Пустых элементов нет, но дополнительная проверка почти ничего не стоит |

Чтобы получить всех, кроме себя, используйте `Player.GetRemotePlayers()`.

Исходный файл [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. Обмен данными между компонентами

В примере Udon показаны четыре приёма: чтение поля другого компонента, вызов его метода, рассылка всем и отправка сообщения владельцу. В CVR роль владельца выполняет игрок, которому скрипт поручает управлять общим состоянием. Первые два приёма в WASM сводятся к обычному C#, а сетевые сообщения по-прежнему нужно отправлять явно.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (прямой доступ к полю, оба компонента находятся в одном модуле WASM) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` + байт тега |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

В порте два компонента (`CommsExample`, `AnotherExample`) находятся в одном файле. Каждый подписывается на `Networking.OnReceiveMessage` и обрабатывает сообщения по первому байту, в котором записан тег. Метод `CommsExample.DoStuff()` рассылает `MSG_NETWORK_EVENT_STUFF`. При получении сообщения `NetworkEventStuff()` меняет `other.publicBoolean`, вызывает `other.RunMethod()` и отправляет `MSG_DO_OWNER_STUFF` игроку, который управляет общим состоянием. В CVR у отдельных объектов нет владельца, а `Networking.GetInstanceOwner()` в текущей сборке игры не возвращает реального игрока. Поэтому `GetAuthority()` выбирает игрока с наименьшим сетевым идентификатором из `Player.GetAllPlayers()`. На всех клиентах это будет один и тот же игрок. Схема описана на странице [Сетевой обмен](/wasm/networking#authority-patterns).

Кода здесь больше, чем в варианте на Udon. Рефлексия в модуле по умолчанию отключена, поэтому метод, который обработает сетевое сообщение, выбирает сам скрипт по байту тега. Формируйте сообщения через `BufferWriter` и читайте через `BufferReader`.

Исходный файл [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
