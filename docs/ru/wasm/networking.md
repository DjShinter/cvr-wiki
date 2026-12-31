---
title: Сетевой обмен
description: "Обмен байтами между копиями скрипта WASM ChilloutVR на клиентах: надёжная и ненадёжная доставка, лимиты, управление состоянием, подключившиеся позже."
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

У каждого игрока в экземпляре мира работает собственная копия скрипта, и внесённые скриптом изменения сами по себе не синхронизируются. Метод `Networking.SendMessage` отправляет байты из одной копии скрипта в копии того же скрипта на клиентах других игроков, а через `Networking.OnReceiveMessage` скрипт получает то, что присылают остальные. Автор скрипта определяет, какие данные отправлять, кто управляет каждой частью состояния и как игроки, подключившиеся позже, получают актуальные данные. Сетевой обмен одинаково работает в мирах, предметах и аватарах и не требует разрешений. Для аватаров есть особенность, описанная в разделе [Скрипты аватаров](#avatar-scripts).

## API [#the-api]

В игре статические члены API находятся в классе `CVR.Networking`, а тип `SendType` тоже входит в пространство имён `CVR`. В версии API из CCK, которую Unity использует для компиляции скриптов, оба типа находятся в пространстве имён `WasmScripting`. Поэтому добавьте `using CVR;` и `using WasmScripting;` в начало скрипта с сетевым обменом и не указывайте полные имена пространств имён при обращении к этим типам.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| Член API | Назначение |
| --- | --- |
| `SendMessage` | Ставит байты в очередь на отправку другим копиям скрипта. Перегрузка с `BufferWriter` отправляет все записанные к этому моменту данные. Метод ничего не возвращает и не выбрасывает исключение при отбрасывании сообщения. |
| `OnReceiveMessage` | Вызывается один раз для каждого полученного сообщения с указанием отправившего его игрока. |
| `WillMessageBeDropped(size)` | Возвращает `true`, если сообщение размером `size` байт слишком велико или при его добавлении сейчас переполнится очередь. |
| `NetworkCloggedPercentage()` | Израсходованная доля лимита на всплеск трафика, от 0 до 1. |
| `Ping` | Задержка соединения локального клиента с игровым сервером в миллисекундах. |
| `GetServerStartTime()` | Возвращает 0 в текущей сборке игры. |
| `GetServerUptime()` | В текущей сборке игры возвращает время Unix в миллисекундах по собственным часам каждого игрока, поэтому использовать его как общие часы нельзя. |
| `GetInstanceOwner()` | В текущей сборке игры служит заглушкой и возвращает объект, который не соответствует реальному игроку. См. [Управление общим состоянием](#authority-patterns). |

Для упаковки и чтения блоков данных используйте [BufferWriter и BufferReader](api/buffer-reader-writer.md). Свойство `BufferWriter.Position` показывает число записанных байтов, а `Length` показывает размер самого буфера, который обычно больше. Поэтому для определения размера сообщения используйте `Position`.

## Отправка и приём [#sending-and-receiving]

Подпишитесь на событие в `Start`, отмените подписку в `OnDestroy` и начинайте каждое сообщение с байта тега, по которому получатель сможет определить формат следующих данных:

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

Событие `OnReceiveMessage` служит единым каналом для всего контента. Каждый подписанный на него компонент WASM мира получает все сообщения, поступающие миру. Это ещё одна причина использовать байт тега. У каждого предмета или аватара есть собственный канал, отдельный от канала мира.

Диапазон памяти `message` действителен только во время работы обработчика, поскольку после выхода из него память освобождается. Сразу считайте нужные данные или сохраните копию через `message.ToArray()`. Если обработчик выбрасывает исключение, оно перехватывается и записывается в журнал, а остальные обработчики этого сообщения пропускаются. Сообщения от игроков, ещё неизвестных локальному клиенту, отбрасываются до передачи скрипту.

## Получатели сообщений [#who-receives-a-message]

Сообщение поступает тому же контенту на других клиентах в экземпляре мира: скрипту мира или копиям конкретного размещённого предмета. Два отдельно размещённых экземпляра одного и того же предмета не получают сообщения друг друга.

| `playerIds` | Получатели |
| --- | --- |
| `null` или пустой массив | Все остальные игроки в экземпляре мира, у которых загружен этот контент и работает его скрипт. |
| Сетевые идентификаторы из `Player.GetNetworkId()` | Только указанные игроки. Из списка сначала удаляются собственный идентификатор отправителя и идентификаторы игроков, отсутствующих в экземпляре мира. Если список опустеет, сообщение отбрасывается. При указании более 28 идентификаторов отправляется несколько копий сообщения, и каждая расходует лимит трафика. |

Если фильтр контента Scripts удалил скрипт аватара или предмета на другом клиенте, там нет копии скрипта, которой можно передать сообщение, поэтому этот клиент ничего не получает (см. [На каких клиентах выполняется код](runtime-lifecycle.md#who-runs-your-code)). Настройте предмет или аватар так, чтобы без скрипта он сохранял приемлемый внешний вид и работоспособность.

Копия скрипта отправителя получает сообщение только при указании `loopback: true`. При локальной доставке обработчик вызывается сразу внутри `SendMessage`, а в качестве отправителя передаётся `LocalPlayer.PlayerObject`. Это происходит даже тогда, когда сообщение отбрасывается для всех остальных игроков.

## Надёжная и ненадёжная доставка [#reliable-or-unreliable]

| `SendType` | Доставка в текущей сборке игры |
| --- | --- |
| `Reliable` | Надёжная доставка средствами игры. Используйте для событий и состояния, которые обязательно должны дойти до получателя: нажатия кнопки, результата раунда, текущего состояния для нового игрока. |
| `Unreliable` | Ненадёжная доставка: сообщение может потеряться. Используйте для частых обновлений, при которых следующее значение заменяет предыдущее, например для координат, отправляемых несколько раз в секунду. |
| `UnreliableSequenced` | Отправляется точно так же, как `Unreliable`. Порядок сообщений не обеспечивается. |

Если при ненадёжной доставке важен порядок данных, добавьте в каждое сообщение порядковый номер и игнорируйте сообщения, которые старше уже полученных.

## Лимиты размера и скорости отправки [#size-and-rate-limits]

У каждой загруженной копии контента свой лимит трафика. Мир, каждый размещённый предмет и каждый аватар расходуют его независимо.

| Ограничение | Значение | При превышении |
| --- | --- | --- |
| Размер сообщения | 8113 байт блока данных | Сообщение отбрасывается при вызове `SendMessage` без ошибки и записи в журнале. |
| Постоянная скорость | 8 КБ в секунду | Сообщения ждут в очереди, пока снова не появится свободный запас. |
| Всплеск трафика | 32 КБ | Аналогично: отправка приостанавливается до пополнения запаса. |
| Очередь | 256 КБ | Новые сообщения отбрасываются при вызове `SendMessage` без уведомления. |

Сообщения в очереди сохраняют порядок, поэтому скопившиеся частые обновления задерживают и надёжно доставляемое событие, поставленное в очередь после них. Метод `WillMessageBeDropped(size)` заранее проверяет ограничения в первой и последней строках таблицы, но не учитывает лимит на всплеск трафика. Для этого проверяйте `NetworkCloggedPercentage()` и пропускайте необязательные обновления, пока значение остаётся высоким. Очередь также очищается при разрыве соединения и выгрузке контента.

Отправляйте небольшие частые сообщения с ненадёжной доставкой, передавайте состояние при его изменении вместо отправки в каждом кадре, а данные объёмом более примерно 8 КБ делите на пронумерованные части, из которых получатель сможет восстановить исходный блок данных.

## Группировка и отправка пакетов [#batching-and-flushing]

Метод `SendMessage` только ставит сообщение в очередь. Раз в сетевой тик (40 раз в секунду, если экземпляр мира не работает с другой частотой) игра отправляет данные из очереди, объединяя идущие подряд сообщения с одинаковым режимом доставки и одинаковыми получателями в пакеты размером примерно до 8 КБ. Заголовки каждого сообщения добавляют 4 байта, а каждого пакета 11 байт. Они также расходуют лимит трафика.

Каждый пакет адресуется тому же контенту на других клиентах по имени корневого объекта контента. У миров и предметов имена корневых объектов совпадают на всех клиентах, поэтому их копии находят друг друга.

### Скрипты аватаров [#avatar-scripts]

В текущей сборке игры этот механизм не позволяет всем копиям аватара находить друг друга. Аватар находится внутри объекта игрока, который его использует. На других клиентах этот объект называется по идентификатору пользователя, а на собственном клиенте игрока носит имя `_PLAYERLOCAL`. Поэтому адрес локальной копии аватара отличается от адреса остальных копий. Сообщения от локального аватара не доходят до его других копий, а сообщения, адресованные локальной копии, до неё не доходят. Копии на клиентах двух наблюдателей имеют одинаковый адрес и могут обмениваться сообщениями.

Каждый клиент присваивает собственному объекту игрока это же имя, поэтому сообщения от локальной копии аватара всё же имеют получателей. На каждом другом клиенте они поступают аватару, используемому этим игроком, если на аватаре есть скрипты, даже если это совсем другой аватар. Таким образом, скрипт аватара, подписанный на `OnReceiveMessage`, может получать сообщения от чужих аватаров. Начинайте каждое сообщение аватара с тега, который использует только этот аватар, проверяйте длину сообщения и игнорируйте неизвестные данные. Если аватару нужна сетевая логика, поместите её в предмет, который размещает аватар, как в примере [Переключение аксессуаров](/wasm/examples/avatar/accessory-toggle/).

## Управление общим состоянием [#authority-patterns]

Проще всего организовать общее состояние так, чтобы им управлял один игрок, который меняет его, а остальные только считывают. В мире эту роль естественно было бы отдать владельцу экземпляра мира, но в текущей сборке игры `Networking.GetInstanceOwner()` возвращает объект, который не соответствует реальному игроку, поэтому проверка `GetInstanceOwner() == LocalPlayer.PlayerObject` даёт отрицательный результат на всех клиентах. Событие `OnInstanceOwnerChange` тоже не помогает, поскольку срабатывает только при смене владельца, а до этого скрипту неизвестно, кто владеет экземпляром мира.

Рабочая схема позволяет каждому клиенту самостоятельно выбрать одного и того же игрока для управления общим состоянием. Метод `Player.GetAllPlayers()` возвращает список всех удалённых игроков и локального игрока, а сетевые идентификаторы назначаются сервером и поэтому совпадают на всех клиентах. Выберите игрока с наименьшим сетевым идентификатором, и все клиенты придут к одному результату без обмена сообщениями:

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Перед каждым изменением состояния проверяйте `IsAuthority()`, а на принимающей стороне применяйте состояние только при `sender == GetAuthority()`. При обработке `OnPlayerLeft` ушедший игрок ещё может оставаться в списке, поэтому передайте его как `ignore`. Если он управлял общим состоянием, игрок со следующим по величине идентификатором сразу пройдёт проверку и разошлёт свою копию состояния, сохраняя согласованность данных у всех игроков. Порядок элементов в `GetAllPlayers()` различается между клиентами, поэтому для распределения игроков по командам или определения порядка ходов сортируйте или сравнивайте их по сетевым идентификаторам. Не используйте позиции в списке.

| Контент | Кто должен управлять состоянием | Способ проверки |
| --- | --- | --- |
| Мир | Игрок с наименьшим сетевым идентификатором | Вспомогательные методы выше. |
| Предмет | Игрок, разместивший предмет | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` на клиенте игрока, разместившего предмет. При получении сообщения сравните `sender` с `Prop.GetCurrentProp().GetSpawner()`. |
| Аватар | Игрок, использующий аватар, с учётом описанной выше особенности аватаров | В текущей сборке игры `WasmUtils.GetOwnerContext()` возвращает для аватаров `None`, поэтому сравнивайте `Avatar.GetCurrentAvatar().GetWearer()` с `LocalPlayer.PlayerObject`. |

Для некоторых видов состояния удобнее две другие схемы. Если каждый игрок меняет только свои данные (например, свой счёт или место), отдельный управляющий игрок не нужен. Каждый игрок отправляет собственное значение, а получатели принимают его только от игрока, которому оно принадлежит. Если игроки отправляют отдельные действия («добавить очко»), передавайте их с надёжной доставкой игроку, управляющему общим состоянием. Он применяет действия по мере поступления и рассылает результат. Эта схема показана в примере в конце страницы.

## Игроки, подключившиеся позже [#late-joiners]

История сообщений не воспроизводится. Клиент, подключившийся позже, или позднее загруженная копия предмета получают только сообщения, отправленные после загрузки. Сообщения для контента, который клиент ещё не загрузил, отбрасываются. Поэтому при появлении нового игрока ему необходимо отправить текущее состояние.

В мире игрок, управляющий общим состоянием, делает это в `OnPlayerJoined`. При подключении нового игрока событие срабатывает на каждом клиенте, уже находящемся в экземпляре мира, как показано во вспомогательном методе выше. Копия предмета на клиенте нового игрока часто загружается чуть позже подключения, когда это событие уже прошло. Пусть такая копия сама запрашивает данные: отправьте из `Start` запрос игроку, разместившему предмет, и предусмотрите отправку ответа автору запроса. Это показано в примере скрипта предмета ниже.

## Проверка полученных данных [#checking-what-you-receive]

Любой игрок в экземпляре мира, у которого загружен контент, может отправить ему любые байты. Поэтому проверяйте содержимое каждого сообщения.

| Проверка | Причина |
| --- | --- |
| Отправитель | Принимайте общее состояние только от игрока, который им управляет, или игрока, разместившего предмет, а данные отдельного игрока только от него самого. |
| Длина и тег | Если сообщение короче ожидаемого, `BufferReader` выбрасывает `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain."). Проверяйте `Remaining` перед чтением или оберните операции чтения в `try`/`catch (Exception)`. |
| Каждое значение | Ограничивайте числа используемым диапазоном и отклоняйте индексы, выходящие за границы массивов. При выделении памяти под массивы или строки по указанному в сообщении размеру обязательно ограничивайте этот размер. |
| Допустимые действия | Никогда не позволяйте сообщению предоставлять отправителю возможности, которых у него не должно быть. |

## Тестирование [#testing]

Мир, запущенный через Build & Test, работает без подключения к сети. Перед загрузкой игра разрывает соединение и помещает игрока в локальный тестовый экземпляр мира (в его сведениях указано "You are currently in a local test instance."). Другие игроки не могут к нему подключиться, и отправляемые сообщения не выходят за пределы клиента. Проверяйте сетевой обмен в загруженном на сервер мире.

Используйте два клиента в одном экземпляре мира, на втором клиенте войдите в другую учётную запись. Записывайте в журнал каждую отправку и приём с сетевым идентификатором отправителя (`sender.GetNetworkId()`), затем проверьте ситуации, в которых возникают ошибки сетевых скриптов: подключение игрока после изменения состояния, выход игрока, управляющего состоянием, размещение предмета до подключения второго клиента, а для скриптов аватаров ещё и участие в обмене локальной копии аватара.

## Примеры [#examples]

Этот скрипт мира ведёт общий счёт. Любой игрок может нажать кнопку. Игрок, управляющий общим состоянием, применяет изменение и рассылает новый счёт остальным, отправляет актуальное значение новым участникам и передаёт управление при выходе.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

Этот скрипт предмета позволяет игроку, разместившему предмет, переключаться между дочерними объектами. Состояние меняется только на его копии предмета, а копия, загруженная позже, запрашивает у него состояние.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

В примерах [Сетевой счётчик](examples/06-networked-counter.md), [Пошаговая игра](examples/world/turn-based.md), [Сетевая RPG](examples/world/networked-rpg.md) и [Бросок игральной кости](examples/prop/dice-roller.md) эти же схемы применяются в более крупных скриптах.

## См. также [#related]

На странице [BufferWriter и BufferReader](api/buffer-reader-writer.md) описана упаковка данных, на странице [События](events.md) перечислены `OnPlayerJoined` и `OnPlayerLeft`, на странице [Скрипты WASM для предметов](prop-scripting.md) описана работа копий скрипта предмета на клиенте разместившего его игрока и на других клиентах, а на странице [Ограничения](limits.md) собраны все лимиты.
