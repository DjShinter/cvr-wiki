---
title: Перенос скриптов с UdonSharp на CVR WASM
description: "Справочник для создателей контента VRChat по переносу базовых классов, событий, сетевого обмена, владения объектами и ввода из UdonSharp в CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

При переходе с VRChat на ChilloutVR большая часть знаний об UdonSharp по-прежнему пригодится. UdonSharp компилирует ограниченное подмножество C# в байткод Udon для VRChat. При работе со скриптами CVR WASM доступен почти весь язык C#, код компилируется в WebAssembly, а игра выполняет его в песочнице с ограничением времени каждого вызова. В обоих случаях скрипт наследуется от базового класса компонента. Ему доступны API наподобие `Player`, события игроков, предметов и мира, а также обмен сетевыми сообщениями.

Основных различий два. Udon самостоятельно синхронизирует поля, а в WASM любое общее состояние приходится передавать явными сообщениями. Кроме того, WASM поддерживает обобщения, LINQ, наследование, try/catch и двоичную сериализацию, которых нет в Udon. Таблицы соответствий ниже помогут переносить скрипты по частям.

Сравнение основано на UdonSharp (https://github.com/vrchat-community/UdonSharp) и классах `CVR` и `WasmScripting`, с которыми компилируются скрипты CVR. Эти классы входят в модуль WASM пакета CCK.

## Общая архитектура [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Базовый класс | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (обязателен модификатор `partial`) |
| Среда выполнения | Собственная стековая виртуальная машина Udon | WebAssembly в песочнице с ограничением времени каждого вызова (см. [Ограничения](limits.md#compute-budget)) |
| Подмножество языка | Подмножество C# без обобщений, LINQ и try/catch. Большинство делегатов недоступно | Почти весь C# с предварительной компиляцией (обобщения, LINQ, try/catch, асинхронный код в одном потоке) |
| Результат компиляции | Код на ассемблере Udon, сохранённый в `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Число скриптов на объект | По одному `UdonSharpBehaviour` на компонент | Один модуль скриптов на единицу контента (мир, предмет или аватар), общий для всех её компонентов WASM, с единым лимитом времени выполнения и одним сетевым каналом |
| Рефлексия | Эмулируется с помощью заглушек, которые создаёт компилятор | По умолчанию отключена. Включите `enableReflection` в `CCKWasmProjectDescriptor`, при этом размер модуля увеличится |
| Потоки | Один поток | Один поток без рабочих потоков |

Подробнее об устройстве CVR WASM рассказано на страницах [Архитектура](architecture.md), [Жизненный цикл среды выполнения](runtime-lifecycle.md) и [Создание скрипта WASM](authoring.md).

## Соответствие базовых классов [#base-class-mapping]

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

При объявлении класса легко забыть модификатор `partial`. Он обязателен для классов, наследуемых от `WasmBehaviour`, поскольку CCK генерирует вторую часть класса, которая восстанавливает значения из окна Inspector и передаёт события обработчикам (см. [Создание компонента WASM](authoring.md#create-a-behaviour)).

## Основные понятия [#concepts]

| Понятие | UdonSharp | CVR WASM |
| --- | --- | --- |
| Локальный игрок | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Удалённые игроки | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Отображаемое имя игрока | `player.displayName` | `player.GetUsername()` |
| Постоянный идентификатор пользователя | `player.userId` (устарел в общедоступном API, может меняться между сеансами) | `player.GetUserId()`, требуется разрешение мира `AccessUserIdentity` |
| Сетевой идентификатор | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Уничтоженные объекты | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` или `obj.IsDestroyed()`. Скрипт мира может изменять любые объекты в сцене своего мира. |
| Проверка владельца | `Networking.IsOwner(gameObject)` или `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Отдельные игровые объекты не имеют владельцев. В мире каждый клиент самостоятельно выбирает одного и того же игрока для управления общим состоянием, по наименьшему сетевому идентификатору (см. [Управление общим состоянием](networking.md#authority-patterns)). В текущей сборке игры `Networking.GetInstanceOwner()` не возвращает реального игрока. Для предмета проверка выполняется выражением `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (игрок, разместивший предмет) |
| Передача владения | `Networking.SetOwner(player, gameObject)` | Встроенного аналога нет. Если управление определяется по наименьшему сетевому идентификатору, при выходе управляющего игрока управление автоматически передаётся в `OnPlayerLeft`. |
| Запись в журнал | `Debug.Log(...)` | `Debug.Log(...)`, запись в файл журнала игры `Player.log` (см. [Ошибки компиляции и отладка](errors-and-debugging.md#where-the-log-is)) |

Полный API для работы с игроками приведён в разделе [Player справочника API CVR](api/cvr-bindings.md#player), а правила владения и области доступа описаны на странице [Разрешения и контроль доступа](permissions.md).

## Обработчики событий [#event-callbacks]

| Событие UdonSharp | Аналог в CVR WASM | Примечания |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Те же имена | В WASM также есть `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` для выполнения кода после систем Unity и CVR (см. [Порядок выполнения](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Те же имена | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Отличается тип параметра |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Обратите внимание на суффикс `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | В CVR у обработчика один аргумент, который не указывает, в какой коллайдер вошёл игрок. При этом событие Unity `OnTriggerEnter(Collider)` никогда не срабатывает для коллайдеров игроков. Размещайте каждую зону срабатывания триггера на отдельном игровом объекте с собственным скриптом (см. [События игроков](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | То же имя | Событие физики Unity, работает точно так же |
| `OnCollisionEnter(Collision)` | То же имя | |
| `OnPickup`, `OnDrop` (VRCPickup) | Прямого аналога нет | В CVR взаимодействие настраивается через `CVRPointer` / `CVRInteractable` и постоянные вызовы UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Аналога нет | Udon синхронизирует данные автоматически, а в CVR скрипт явно отправляет и принимает сообщения через `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | Событие `OnInstanceOwnerChange(CVR.Player)` есть, но в текущей сборке игры `Networking.GetInstanceOwner()` не возвращает реального игрока. Назначайте управление по наименьшему сетевому идентификатору и передавайте его в `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: считывайте `CVRInput.GetButtonDown(CVRButton.Jump)` в `Update` или подпишитесь на `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Прямого аналога нет | Считывайте `LocalPlayer.PlayerObject.GetCurrentHeight()` и самостоятельно вычисляйте разницу с предыдущим значением |
| `OnStationEntered(VRCPlayerApi)` | Прямого аналога нет | В CVR используются компоненты стульев и сидений, встроенного API станций нет |
| `VRCPlayerApi.IsUserInVR()` | Прямого аналога нет. Определить режим приблизительно можно через `LocalPlayer.GetPlaySpaceOffset()`: в режиме без VR игра всегда возвращает нулевое смещение, а в VR оно становится ненулевым, когда игрок перемещается в игровой зоне. Если игрок в VR неподвижно стоит точно в центре отслеживания, значение также равно нулю. |

Полный перечень событий CVR приведён на странице [События](events.md).

## Сетевой обмен [#networking]

Наиболее заметно две системы различаются в работе с сетью.

### Синхронизация общего состояния в Udon [#networked-state-udons-approach]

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

Udon сам определяет формат данных при передаче, расписание сериализации и порядок синхронизации для игроков, подключившихся позже. В CVR эту часть нужно реализовать в скрипте.

### Синхронизация общего состояния в CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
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

В CVR нужно разработать протокол, выбрать SendType и проверить, что отправитель управляет общим состоянием. Команда CVR считает эту особенность преимуществом: объём сетевого трафика предсказуем и обмен данными не происходит без ведома автора скрипта. Однако приходится писать больше вспомогательного кода. Полная реализация приведена в [примере сетевого счётчика](examples/06-networked-counter.md), упаковка данных описана на странице [BufferReader и BufferWriter](api/buffer-reader-writer.md), а лимиты и условия отбрасывания сообщений приведены в разделе [Сетевой обмен](networking.md).

### Модель владения [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Уровень владения | Отдельный `GameObject` | Встроенного механизма нет. Скрипт выбирает одного управляющего игрока на весь экземпляр мира |
| Получение владения | `Networking.SetOwner(player, gameObject)` | Невозможно, общим состоянием управляет игрок с наименьшим сетевым идентификатором |
| Отказ от владения | Неявно при отключении | Неявно при отключении, в `OnPlayerLeft` управление принимает игрок со следующим по величине сетевым идентификатором |
| Проверка | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Собственные вспомогательные методы `GetAuthority()` / `IsAuthority()` на основе `Player.GetAllPlayers()` |
| Событие передачи управления | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, выходящий игрок передаётся как исключение из списка кандидатов |

В CVR есть владелец экземпляра мира, но API скриптов в текущей сборке игры не позволяет его получить. `Networking.GetInstanceOwner()` служит заглушкой и не возвращает реального игрока, а `OnInstanceOwnerChange` срабатывает только при смене владельца. Поэтому оба варианта не подходят для определения игрока, управляющего общим состоянием. В разделе [Управление общим состоянием](networking.md#authority-patterns) описан заменяющий их метод выбора по наименьшему сетевому идентификатору. Сетевые идентификаторы одинаковы на всех клиентах, но порядок элементов `Player.GetAllPlayers()` различается, поэтому назначать роли по позиции в списке нельзя.

Для проверки, принадлежит ли предмет локальному игроку, используется `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Это означает, что именно он разместил предмет. Для скриптов аватаров в текущем клиенте контекст владельца всегда равен `None` (см. [Разрешения и контроль доступа](permissions.md)).

### Пользовательские события между клиентами [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Для отправки сообщения только управляющему игроку получите его с помощью собственного метода `GetAuthority()` и передайте `new short[] { owner.GetNetworkId() }` в параметр `playerIds`.

## Ввод [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (работает в U#, хотя VRC ограничивает его использование) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)`, для обнаружения нажатия сравнивается с `WasButtonDown` (в текущем модуле CCK `WasPressedThisFrame` срабатывает и при отпускании) |
| События ввода VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Считывайте `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` и другие значения из `Update` |
| Ввод через `UdonInputEventArgs.floatValue` | Записывайте значение через `CVRInput.SetMovement(...)`. Изменение действует только при вызове из скрипта мира |

На странице [Ввод CVR](api/cvr-input.md) описано, когда обновляются значения ввода и какие скрипты могут их записывать.

## Хранилище [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Постоянное сохранение данных мира | Встроенного механизма нет, обходной путь через URL/VRCString с внешними сервисами | `WasmScripting.FileStorage`: только для скриптов миров, с разрешения игрока и в пределах выбранной им квоты |
| Сохранение данных отдельно для каждого игрока | Встроенного механизма нет | Уже предусмотрено в указанном выше хранилище: файлы находятся на компьютере каждого игрока, поэтому сохранения изначально индивидуальны |
| Состояние в пределах сеанса | Поля `[UdonSynced]` | Обычные поля, значения которых каждый клиент хранит у себя, и `Networking.SendMessage` для передачи этих значений другим клиентам |

Для долгосрочного хранения данных отдельного мира хранилище CVR заметно упрощает работу. См. раздел [Файловое хранилище](file-storage.md) и примеры [Idle-игра](examples/world/idle.md) и [RPG](examples/world/rpg.md).

## HTTP и внешний ввод-вывод [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Веб-запросы | `VRCImageDownloader` / `VRCStringDownloader`, с ограничениями и проверкой доменов | В текущей сборке игры HTTP API для скриптов нет. Разрешения мира `HttpApiAllowed` и `HttpAllowedDomains` существуют, но их значения лишь сохраняются. См. [Разрешения мира](world-permissions.md). |
| Загрузка текстур по URL | `VRCImageDownloader.DownloadImage` | Пока невозможна. Включайте текстуры в ресурсы мира |
| Низкоуровневые сокеты | Недоступны | Недоступны |

## Возможности языка [#language-features]

| Возможность | UdonSharp | CVR WASM |
| --- | --- | --- |
| Обобщения (`List<T>`, `Dictionary<K,V>`) | Частично: только встроенные обобщённые типы, собственные не поддерживаются | Полностью поддерживаются (через NativeAOT) |
| LINQ | Не поддерживается | Полностью поддерживается |
| `try` / `catch` / `finally` | Ограничены или отключены | Полностью поддерживаются. Перехватывайте `Exception` и получайте исходное исключение через `e.GetBaseException()`, поскольку ошибки игры и сборки Debug могут менять тип исключения (см. [Исключения в скрипте](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | Не поддерживаются | Компилируются, но весь код выполняется в одном потоке, поэтому параллельного выполнения нет |
| Собственные классы (кроме компонентов) | Через `[System.Serializable]` с особыми правилами | Пометьте класс или структуру `[System.Serializable]` и `partial`. Каждое поле должно поддерживать сериализацию, иначе весь тип пропускается (см. [Сериализация](serialization.md#your-own-classes-and-structs)). Класс с `[WasmSerialized]` также проходит сборку, но Unity не показывает и не сохраняет поле. |
| Интерфейсы | Не поддерживаются | Поддерживаются |
| Наследование | Только прямое наследование от `UdonSharpBehaviour` (без промежуточных абстрактных типов) | Произвольная цепочка наследования, в том числе с промежуточными абстрактными типами |
| `struct` | Частично | Полностью поддерживается, включая структуры readonly и record struct |
| Делегаты / `Action` / `Func` | Не поддерживаются | Поддерживаются |
| Unsafe и указатели | Не поддерживаются | Допускаются. Указатели адресуют собственную память скрипта |
| Рефлексия | Эмулируется только для `GetProgramVariable` / `SendCustomEvent` | По умолчанию отключена, включается параметром `enableReflection` в `CCKWasmProjectDescriptor` |
| `Span<T>` / `ReadOnlySpan<T>` | Не поддерживаются | Полностью поддерживаются. Сетевые сообщения и содержимое файлов поступают в виде диапазонов |

Если в UdonSharp какое-либо ограничение мешает реализовать задачу, обычная реализация на C# чаще всего работает в WASM. Обратная ситуация встречается реже.

## Атрибуты [#attributes]

| Атрибут UdonSharp | Аналог в CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Аналога нет. Используйте явный обмен сетевыми сообщениями |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Неприменимо |
| `[FieldChangeCallback("PropertyName")]` | Реализуйте самостоятельно с помощью свойства, метод записи которого изменяет поле и выполняет дополнительные действия |
| `[RecursiveMethod]` | Не нужен, WASM поддерживает обычную рекурсию |
| `[SerializeField]` | Работает так же, как в Unity: закрытое поле появляется в окне Inspector, а его значение поступает в скрипт |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Поддерживаются, но удаляются из модуля WASM, если в проекте не задан символ условной компиляции `UNITY_EDITOR_ATTRIBUTES`. См. [Доступные атрибуты](api/available-attributes.md). |
| `[ExternallyVisible]` | Обязателен для любого метода, вызываемого игрой по имени: постоянными обработчиками UnityEvent (Button.onClick и т. д.) и действиями Method Call компонента `CVRInteractable`. Метод должен быть публичным и не принимать аргументов или принимать один аргумент типа `int`, `float`, `string`, `bool` или `Object`. Без атрибута вызов не выполняется и ошибка не выводится. События анимации не могут вызывать скрипт напрямую, поскольку игра удаляет все события анимации, кроме небольшого встроенного списка. Укажите для события имя `CustomTrigger` и добавьте `CVRInteractable` на объект с Animator, с действием On Custom Trigger и операцией Method Call. Обработчики событий жизненного цикла (`Start`, `Update`, ...) и игровых событий (`OnPlayerJoined`, `OnPlayerLeft`, ...) обнаруживаются по имени и этого атрибута не требуют. См. [Вызов скриптов из событий Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Типовые задачи при переносе [#common-porting-patterns]

### Счётчик с ручной синхронизацией [#manual-sync-counter]

Udon:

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

CVR (один управляющий игрок, с наименьшим сетевым идентификатором):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

В [примере сетевого счётчика](examples/06-networked-counter.md) по шагам разобрана схема управления общим состоянием.

### Табло со списком игроков [#player-list-scoreboard]

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

Метод `Player.GetAllPlayers()` работает в мирах, предметах и аватарах. Если список хранится длительное время, обновляйте его по игровым событиям `OnPlayerJoined` / `OnPlayerLeft` вместо постоянного опроса.

### Станции и стулья [#station--chair]

В Udon есть встроенные станции (`VRCStation`), а в CVR их нет. Используйте собственные компоненты CVR для стульев и сидений (`CVRSeat` из CCK) и привязывайте их к `WasmBehaviour` через UnityEvent. Скрипт WASM только обрабатывает событие UnityEvent, а самой посадкой управляет компонент.

## Возможности, требующие переработки при переносе [#things-that-dont-port-cleanly]

| Возможность Udon | Реализация в CVR |
| --- | --- |
| Сглаживание при синхронизации Udon | `[UdonSynced(UdonSyncMode.Linear)]` и `Smooth` интерполируют синхронизируемые числа с плавающей точкой. В CVR аналога нет, поэтому выполняйте интерполяцию самостоятельно по локальному времени и полученному состоянию. |
| Система взаимодействия VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | В CVR используются компоненты CCK `CVRPointer` / `CVRInteractable`, привязанные через постоянные вызовы UnityEvent. |
| Станции | Встроенных станций CVR нет. Используйте компоненты сидений из CCK. |
| Совместимость с Quest в VRChat | На все платформы скрипты WASM поставляются в одинаковом виде, отдельных вариантов для каждой платформы нет. |
| Загрузка по URL | В CVR пока нет HTTP API для скриптов, есть только соответствующие разрешения мира. Пока включайте загружаемые ресурсы в состав контента. |
| `OnPlayerHeldItemPickupDrop` | Аналога нет. |

## Возможности CVR, которых нет в Udon [#things-cvr-has-that-udon-doesnt]

| Возможность | Назначение |
| --- | --- |
| `FileStorage` | Постоянное хранение сохранений для каждого мира. |
| Широкая поддержка возможностей C# | Обобщения, LINQ, async и полноценная обработка исключений через try/catch. |
| События с точным порядком выполнения | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`, которые срабатывают после всех систем Unity и CVR. |
| `BufferWriter` / `BufferReader` | Компактная упаковка двоичных данных для сетевых сообщений. |
| API `WorldPermissions` | Возможности, которые игрок разрешает отдельно для каждого мира: получение реальных идентификаторов пользователей, файловое хранилище и его квота. |
| `CVRInput` с доступом на запись (только скрипты миров) | Программное управление вводом локального игрока. |
| Один модуль скриптов на единицу контента (вместо модуля на каждый компонент) | Компоненты WASM мира могут напрямую обмениваться состоянием, без отдельной программы для каждого из них. |
| Сохранение значений из Inspector при сборке | Значения полей из окна Inspector поступают в скрипт без рефлексии. |

## Возможен ли автоматический перенос кода? [#is-a-translation-layer-feasible]

Автоматически преобразовывать код UdonSharp в WASM непрактично из-за принципиальных различий между средами выполнения. Назначение владельца каждому игровому объекту в Udon не имеет прямого аналога в WASM. Способ замены зависит от выбранной модели управления общим состоянием: один игрок с наименьшим сетевым идентификатором, игрок, разместивший предмет, или распределённое одноранговое управление. Для каждого поля с `[UdonSynced]` нужно принять проектные решения (частота рассылки, передача изменений или снимка состояния, синхронизация игроков, подключившихся позже), которые автоматический преобразователь предугадать не может. Поскольку в Udon отключены обобщения, LINQ и try/catch, код Udon их не использует. При переносе в обратную сторону возникает риск нарушения работоспособности.

Переносить скрипты на практике можно вручную, сверяясь с этой страницей и примерами. В [примерах](/wasm/examples/) разобраны привычные по Udon задачи (счётчик нажатий, пошаговая игра, синхронизация общего состояния, файловое хранилище). [Валидатор скриптов](validator.mdx) обнаруживает наиболее частые ошибки при переносе с UdonSharp: обращения к свойствам (`player.displayName` вместо `player.GetUsername()`), вызовы API владения и использование типов без привязок.

## См. также [#related]

Устройство среды выполнения WASM описано на странице [Архитектура](architecture.md), а доступные для миров, предметов и аватаров вызовы и возможности доступа рассмотрены на странице [Разрешения и контроль доступа](permissions.md). Полный список событий с сигнатурами приведён в разделе [События](events.md), а отправка и приём сообщений описаны на странице [Сетевой обмен](networking.md). В разделе [Примеры](/wasm/examples/) собраны готовые к проверке решения типовых игровых задач, а на странице [Недоступные API](api/not-exposed.md) перечислены ограничения песочницы CVR.
