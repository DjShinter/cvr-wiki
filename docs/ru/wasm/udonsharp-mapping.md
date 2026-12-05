---
title: Соответствия между UdonSharp и CVR WASM
description: "Справочник для авторов контента VRChat, которые переносят скрипты на CVR WASM. Соответствия базовых классов, событий, сетевых вызовов, владения и ввода."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Если вы уже писали скрипты для VRChat, большая часть опыта с UdonSharp пригодится и здесь. UdonSharp компилирует ограниченное подмножество C# в байткод Udon для VRChat, а CVR WASM поддерживает больше возможностей C#, компилирует код в WebAssembly через NativeAOT и выполняет его в Wasmtime. В обоих случаях вы наследуете базовый класс компонента и получаете API наподобие `Player`, события игроков, предметов и миров, а также обмен сетевыми сообщениями.

Есть два важных различия. Udon сам синхронизирует поля, а в WASM для любого общего состояния нужно явно отправлять сообщения. Кроме того, WASM поддерживает обобщения, LINQ, наследование, try/catch и двоичную сериализацию. В Udon этих возможностей нет. По таблицам ниже можно переносить скрипт по частям.

Сравнение опирается на UdonSharp (https://github.com/vrchat-community/UdonSharp) и на классы-заглушки `CVR` и `WasmScripting` (`Assembly-CSharp.dll`), которые поставляются в пакете WASM для CCK.

## Общая архитектура

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Базовый класс | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (обязательно `partial`) |
| Среда выполнения | Собственная стековая виртуальная машина Udon | Wasmtime 34 с прерыванием по эпохам |
| Подмножество языка | Подмножество C# без обобщений, LINQ и try/catch. Большинство делегатов недоступно | Полный C# через NativeAOT (обобщения, LINQ, try/catch, асинхронный код в одном потоке) |
| Результат компиляции | Код на ассемблере Udon, сохранённый в `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Число скриптов на объект | По одному `UdonSharpBehaviour` на компонент | Одна виртуальная машина на корень контента (аватар, предмет или мир), общая для нескольких компонентов |
| Рефлексия | Эмулируется заглушками, которые создаёт компилятор | По умолчанию отключена (`<IlcDisableReflection>true</IlcDisableReflection>`). Её можно включить в настройках проекта |
| Потоки | Один поток | Один поток (потоки WASM отключены) |

Устройство CVR WASM подробнее описано в разделах [Архитектура](architecture.md), [Жизненный цикл среды выполнения](runtime-lifecycle.md) и [Создание скрипта WASM](authoring.md).

## Соответствие базовых классов

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

Не забудьте указать `partial` у подкласса `WasmBehaviour`. Этот модификатор обязателен, поскольку генератор кода добавляет вторую часть класса с кодом сериализации (см. [Создание скрипта WASM](authoring.md#create-a-behaviour)).

## Основные понятия

| Понятие | UdonSharp | CVR WASM |
| --- | --- | --- |
| Локальный игрок | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Удалённые игроки | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Отображаемое имя игрока | `player.displayName` | `player.GetUsername()` |
| Постоянный идентификатор пользователя | `player.userId` (устарел в общедоступном API, может меняться между сеансами) | `player.GetUserId()`, требуется разрешение мира `AccessUserIdentity` |
| Сетевой идентификатор | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Мир или сцена | `VRC.SDKBase.Utilities.IsValid(...)` | Для скрипта мира сцена всегда находится в области доступа Self. Данные мира можно получить через `CVR.World` |
| Проверка владельца | `Networking.IsOwner(gameObject)` или `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | У отдельных GameObject нет владельцев. В мире каждый клиент сам выбирает того же игрока для управления общим состоянием, по наименьшему сетевому идентификатору (см. [Управление общим состоянием](networking.md#authority-patterns)). В текущей сборке игры `Networking.GetInstanceOwner()` не возвращает реального игрока. В предмете проверяйте `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (игрок, разместивший предмет) |
| Передача владения | `Networking.SetOwner(player, gameObject)` | Прямого аналога нет. Если управление определяет наименьший сетевой идентификатор, при выходе управляющего игрока следующий принимает управление в `OnPlayerLeft` автоматически. |
| Запись в журнал | `Debug.Log(...)` | `Debug.Log(...)` (привязка задана вручную в `WasmScripting.Bindings.Manual.DebugLinks`) |

Полный API игрока приведён в разделе [Player в функциях хоста CVR](api/cvr-bindings.md#player). Правила владения и областей доступа описаны в разделе [Разрешения и контроль доступа](permissions.md).

## Обработчики событий

| Событие UdonSharp | Аналог в CVR WASM | Примечания |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Те же имена | В WASM также есть `PostUpdate`, `PostLateUpdate` и `PostFixedUpdate`. Они срабатывают после систем Unity и CVR (см. [Порядок выполнения](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Те же имена | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Тип параметра отличается |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Обратите внимание на суффикс `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | В CVR у обработчика один аргумент, по которому нельзя определить, какой триггер сработал. Для обработки событий конкретного триггера используйте `OnTriggerEnter(Collider)` из Unity (см. [События игроков](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | То же имя | Событие физики Unity, работает так же |
| `OnCollisionEnter(Collision)` | То же имя | |
| `OnPickup`, `OnDrop` (VRCPickup) | Прямого аналога нет | В CVR взаимодействие настраивается через `CVRPointer` или `CVRInteractable` и постоянные вызовы UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Аналога нет | Udon синхронизирует данные автоматически. В CVR используйте `Networking.SendMessage` для отправки и `OnReceiveMessage` для приёма |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | Событие `OnInstanceOwnerChange(CVR.Player)` есть, но в текущей сборке игры `Networking.GetInstanceOwner()` не возвращает реального игрока. Назначайте управление по наименьшему сетевому идентификатору и передавайте его в `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: проверяйте `CVRInput.GetButtonDown(CVRButton.Jump)` в `Update` или подпишитесь на `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Прямого аналога нет | Читайте `LocalPlayer.PlayerObject.GetCurrentHeight()` и сами сравнивайте с предыдущим значением |
| `OnStationEntered(VRCPlayerApi)` | Прямого аналога нет | Для сидений в CVR есть отдельные компоненты. Встроенного API станций нет |
| `VRCPlayerApi.IsUserInVR()` | Прямой привязки нет. Приблизительно определить режим можно через `LocalPlayer.GetPlaySpaceOffset()`. `PlayerSetup.GetPlayerPlaySpaceOffset` возвращает `Vector3.zero` при `isUsingVr == false`. На ПК без VR результат всегда нулевой, а в VR становится ненулевым, когда игрок смещается в игровой зоне. Если игрок в VR стоит точно в центре отслеживания, результат также будет нулевым. |

Полный перечень событий CVR приведён в разделе [События](events.md).

## Сетевой обмен

Сильнее всего различается работа с сетью.

### Общее состояние в Udon

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon сам задаёт формат данных при передаче, определяет момент сериализации и синхронизирует данные для игроков, подключившихся позже. В CVR эту логику вы пишете сами.

### Общее состояние в CVR

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

Вы задаёте протокол, выбираете SendType и проверяете, управляет ли отправитель общим состоянием. Команда CVR считает это преимуществом: расход трафика предсказуем, а обмен идёт только тогда, когда его запускает код. При этом приходится писать больше служебного кода. Полная версия приведена в примере [Сетевой счётчик](examples/06-networked-counter.md). Упаковка данных описана в разделе [BufferReader и BufferWriter](api/buffer-reader-writer.md), а лимиты и условия отбрасывания сообщений приведены в разделе [Сетевой обмен](networking.md).

### Модель владения

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Единица владения | Отдельный `GameObject` | Встроенного владения объектами нет. Скрипт выбирает одного игрока для управления общим состоянием всего экземпляра мира |
| Получение владения | `Networking.SetOwner(player, gameObject)` | Напрямую получить владение нельзя. Общим состоянием управляет игрок с наименьшим сетевым идентификатором |
| Отказ от владения | Автоматически при отключении | Автоматически при отключении. В `OnPlayerLeft` управление получает следующий игрок по возрастанию сетевого идентификатора |
| Проверка | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Собственные вспомогательные функции `GetAuthority()` / `IsAuthority()` на основе `Player.GetAllPlayers()` |
| Событие передачи управления | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Исключите уходящего игрока, переданного обработчику, из выбора |

В CVR у экземпляра мира есть владелец, но в текущей сборке его нельзя получить через API скриптов. Заглушка `Networking.GetInstanceOwner()` не возвращает реального игрока, а `OnInstanceOwnerChange` срабатывает только при смене владельца. Для выбора игрока, управляющего состоянием, они не подходят. В разделе [Управление общим состоянием](networking.md#authority-patterns) показано, как выбрать игрока по наименьшему сетевому идентификатору. Идентификаторы совпадают на всех клиентах, а порядок элементов в `Player.GetAllPlayers()` может различаться. При распределении ролей не опирайтесь на позицию в списке.

Чтобы узнать, ваш ли это предмет, проверьте `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Если условие выполнено, предмет разместили вы. В текущем клиенте у скриптов аватаров контекст владельца равен `None` (см. [Разрешения и контроль доступа](permissions.md)).

### Пользовательские события между клиентами

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Чтобы отправить событие только игроку, который управляет общим состоянием, получите его через свою функцию `GetAuthority()` и передайте `new short[] { owner.GetNetworkId() }` в параметр `playerIds`.

## Ввод

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (работает в U#, хотя VRC ограничивает его) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| События ввода VRC (`OnInputJump`, `OnInputMoveHorizontal` и другие) | Читайте `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` и другие значения из `Update` |
| Ввод задаётся через `UdonInputEventArgs.floatValue` | Записывайте значения через `CVRInput.SetMovement(...)`. Это работает только в скриптах мира |

В разделе [CVR Input](api/cvr-input.md) описано, как устроена двойная буферизация и какие скрипты могут записывать значения.

## Хранение данных

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Сохранение данных мира между сеансами | Встроенного способа нет. Обходной вариант использует URL/VRCString и внешние сервисы | `WasmScripting.FileStorage` доступно только в мирах. Квота выделяется отдельно каждому миру, файлы на диске шифруются |
| Сохранение данных отдельных игроков | Встроенного способа нет | То же хранилище. Разделяйте записи внутри файла сохранения по `Player.GetUserId()` |
| Состояние в рамках сеанса | Поля с `[UdonSynced]` | `[WasmSerialized]` на закрытых полях и `Networking.SendMessage` для синхронизации между клиентами |

Хранилище CVR позволяет сохранять данные между сеансами в пределах одного мира. См. [Файловое хранилище](file-storage.md) и примеры [Игра с пассивным накоплением ресурсов](examples/world/idle.md) и [RPG (одиночная игра)](examples/world/rpg.md).

## HTTP и внешний ввод-вывод

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Веб-запросы | `VRCImageDownloader` / `VRCStringDownloader` с ограничениями, в том числе по доменам | В этой сборке функций хоста для HTTP нет. Разрешения мира `HttpApiAllowed` и `HttpAllowedDomains` уже сохраняются. См. [Разрешения мира](world-permissions.md). |
| Загрузка текстур по URL | `VRCImageDownloader.DownloadImage` | Пока недоступна. Включайте текстуры в сборку мира |
| Необработанные сокеты | Недоступны | Недоступны |

## Возможности языка

| Возможность | UdonSharp | CVR WASM |
| --- | --- | --- |
| Обобщения (`List<T>`, `Dictionary<K,V>`) | Частичная поддержка. Доступны только встроенные обобщения | Полная поддержка через NativeAOT |
| LINQ | Не поддерживается | Полная поддержка |
| `try` / `catch` / `finally` | Ограниченная поддержка или отключено | Полная поддержка. Исключения передаются через границу WASM обратно хосту |
| `async` / `await` | Не поддерживается | Поддерживается на уровне C# в одном потоке. Продолжения выполняются в рамках того же вызова |
| Собственные классы, не относящиеся к компонентам | Через `[System.Serializable]` с отдельными правилами | Добавьте `[WasmSerialized]` к классу. Поля сериализуются по общим правилам |
| Интерфейсы | Не поддерживаются | Поддерживаются |
| Наследование | Только прямое наследование от `UdonSharpBehaviour`, без промежуточных абстрактных типов | Произвольная цепочка наследования, включая промежуточные абстрактные классы |
| `struct` | Частичная поддержка | Полная поддержка, включая структуры readonly и record struct |
| Делегаты / `Action` / `Func` | Не поддерживаются | Поддерживаются |
| Unsafe и указатели | Не поддерживаются | WASM блокирует эти возможности. Прямого доступа к указателям нет |
| Рефлексия | Эмулируется только для `GetProgramVariable` и `SendCustomEvent` | По умолчанию отключена (`IlcDisableReflection=true`). Её можно включить в настройках проекта |
| `Span<T>` / `ReadOnlySpan<T>` | Не поддерживаются | Полная поддержка. Широко используются в песочнице |

Если вы упёрлись в ограничение UdonSharp, обычный вариант на C# скорее всего заработает в WASM. При переносе в обратную сторону такое бывает реже.

## Атрибуты

| Атрибут UdonSharp | Аналог в CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Аналога нет. Явно отправляйте сетевые сообщения |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Неприменимо |
| `[FieldChangeCallback("PropertyName")]` | Оберните поле в свойство и поместите нужные действия в метод записи свойства |
| `[RecursiveMethod]` | Не нужен. WASM поддерживает обычную рекурсию |
| `[SerializeField]` | Работает так же, как в Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Поддерживаются, но удаляются из модуля WASM, если в проекте не задан символ условной компиляции `UNITY_EDITOR_ATTRIBUTES`. См. [Доступные атрибуты](api/available-attributes.md). |
| `[ExternallyVisible]` | Обязателен для методов, которые хост вызывает по имени, например для постоянных обработчиков UnityEvent (Button.onClick и подобных), `CVRInteractable` и событий анимации. Без атрибута вызов ничего не сделает и не сообщит об ошибке. Обработчики событий жизненного цикла (`Start`, `Update` и другие) и игровых событий (`OnPlayerJoined`, `OnPlayerLeft` и другие) ищутся по именам в перечислениях и обходятся без этого атрибута. См. [Перенастройка событий Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Типовые задачи при переносе

### Счётчик с ручной синхронизацией

В Udon:

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

В CVR (общим состоянием управляет игрок с наименьшим сетевым идентификатором):

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

Полный вариант для CVR приведён в примере [Сетевой счётчик](examples/06-networked-counter.md). По нему можно сравнить две реализации.

### Список игроков для табло

В Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

В CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` работает в мирах, предметах и аватарах. Если вы храните список, обновляйте его по игровым событиям `OnPlayerJoined` и `OnPlayerLeft`. Так не придётся опрашивать список снова и снова.

### Станции VRChat и сиденья CVR

В Udon есть встроенные станции (`VRCStation`). В CVR ту же задачу решают компоненты сидений, например `CVRSeat` из CCK. Свяжите их с `WasmBehaviour` через события UnityEvent. Посадкой управляет компонент сиденья. Скрипт WASM только обрабатывает UnityEvent.

## Что требует переработки при переносе

| Возможность Udon | Как это устроено в CVR |
| --- | --- |
| Сглаживание при синхронизации в Udon | `[UdonSynced(UdonSyncMode.Linear)]` и `Smooth` интерполируют синхронизируемые числа с плавающей точкой. В CVR аналога нет, поэтому интерполируйте значения сами, опираясь на локальное время и полученное состояние. |
| Система взаимодействий VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | В CVR используются компоненты CCK `CVRPointer` и `CVRInteractable`, настроенные через постоянные вызовы UnityEvent. |
| Станции | Встроенных станций в CVR нет. Используйте компоненты сидений CCK. |
| Совместимость с Quest в VRChat | Один и тот же скрипт WASM поставляется на все платформы. Отдельных вариантов для каждой платформы нет. |
| Загрузка по URL | В CVR пока есть только флаги разрешений мира для HTTP. Привязки HTTP ещё нет. Включите загружаемые ресурсы в сборку. |
| `OnPlayerHeldItemPickupDrop` | Аналога нет. |

## Возможности CVR, которых нет в Udon

| Возможность | Что она даёт |
| --- | --- |
| `FileStorage` | Данные сохранения хранятся между сеансами отдельно для каждого мира. |
| Более полная поддержка C# | Обобщения, LINQ, асинхронный код и полная поддержка try/catch. |
| События с более точным порядком выполнения | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` срабатывают после всех систем Unity и CVR. |
| `BufferWriter` / `BufferReader` | Компактная упаковка сетевых сообщений в двоичном виде. |
| API `WorldPermissions` | Дополнительные возможности с согласия пользователя: доступ к идентификаторам, HTTP и квота хранилища. |
| `CVRInput` с доступом на запись (только скрипты мира) | Программное управление вводом локального игрока. |
| Одна виртуальная машина на корень контента | Сотни компонентов мира могут работать с общим состоянием без затрат на отдельную виртуальную машину для каждого компонента. |
| Сериализация через генератор кода | В сравнении с синхронизацией через рефлексию в Udon генератор даёт более компактную реализацию. |

## Можно ли автоматизировать перенос?

Автоматический перевод кода с UdonSharp на WASM трудно применить на практике из-за различий в средах выполнения. У владения отдельными GameObject в Udon нет прямого аналога в WASM. Подход зависит от того, кто должен управлять общим состоянием: один игрок с наименьшим сетевым идентификатором, игрок, разместивший предмет, или все клиенты по одноранговой схеме. Для каждого поля с `[UdonSynced]` нужно решить, как часто рассылать данные, отправлять ли изменения относительно предыдущего состояния или полный снимок состояния и как синхронизировать игроков, подключившихся позже. Автоматический переводчик этого не определит. Udon не поддерживает обобщения, LINQ и try/catch, поэтому код Udon их не использует. Код WASM с такими возможностями может сломаться при переносе в обратную сторону.

Переносите скрипты вручную, сверяясь с этой страницей и примерами. В [примерах](/wasm/examples/) есть знакомые по Udon задачи, в том числе счётчик нажатий, пошаговая игра, синхронизация общего состояния и файловое хранилище. [Валидатор скриптов](validator.mdx) отмечает частые ошибки при переносе с UdonSharp, в том числе обращения к свойствам (`player.displayName` вместо `player.GetUsername()`), вызовы API владения и обращения к типам без привязок.

## См. также

В разделе [Архитектура](architecture.md) описано устройство среды выполнения WASM. В разделе [Разрешения и контроль доступа](permissions.md) разобраны различия между компоновщиками и проверки контекста владельца и области доступа. В разделе [События](events.md) приведён полный перечень событий с сигнатурами, а в разделе [Сетевой обмен](networking.md) описаны отправка и приём сообщений. В разделе [Примеры](/wasm/examples/) есть готовые к проверке решения типовых игровых задач. В разделе [Недоступные API](api/not-exposed.md) перечислено, что запрещает песочница CVR.
