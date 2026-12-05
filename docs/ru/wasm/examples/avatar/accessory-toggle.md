---
title: "Аватар: переключение аксессуаров"
description: "Два способа переключать аксессуары аватара в текущей сборке игры: переключатель в Advanced Settings без скрипта или прикрепляемый предмет со скриптом, который перебирает аксессуары и синхронизирует их у всех зрителей."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

В текущей сборке игры скрипт на самом аватаре ничего не может показать или скрыть. В этом примере используются два рабочих способа. Без кода за показ аксессуара отвечает переключатель в Advanced Settings компонента `CVR Avatar`, а его состояние синхронизирует игра. В варианте со скриптом аксессуары находятся в предмете, который крепится к вашему аватару. Игрок, разместивший предмет, перебирает аксессуары кнопкой спринта. Выбор рассылается сообщением типа `Reliable`. Если копия предмета загрузилась у зрителя позже, она запрашивает текущее состояние у разместившего её игрока.

## Почему скрипт размещён вне аватара

В текущей сборке игры у скрипта аватара есть три ограничения. Каждого из них достаточно, чтобы переключение аксессуаров через скрипт не работало.

Во-первых, корневой объект аватара не получает контекст владельца. Поэтому любой член типа, который проверяет доступ, выбрасывает исключение `WasmAccessDeniedException`. Проверка есть в `GameObject.SetActive`, `Renderer.enabled` и `transform`, так что скрипт не может менять даже дочерние объекты своего аватара.

Во-вторых, `WasmUtils.GetOwnerContext()` возвращает `None` на каждом клиенте. По этому значению скрипт не может отличить игрока, который носит аватар, от зрителя. Сравнение `Avatar.GetCurrentAvatar().GetWearer()` с `LocalPlayer.PlayerObject` работает, поскольку оба вызова обходятся без проверки доступа.

В-третьих, сообщения от игрока, который носит аватар, не доходят до остальных копий аватара. Каждая виртуальная машина получает сетевой идентификатор из имени своего корневого объекта. На других клиентах ваш аватар находится под объектом игрока, названным по вашему идентификатору пользователя. На вашем клиенте этот объект называется `_PLAYERLOCAL`. Поэтому сетевой идентификатор вашей копии отличается от идентификатора остальных копий. Пакеты с этим идентификатором другие клиенты отбрасывают или передают скрипту собственного аватара получателя, если у него есть такой скрипт. Зрители могут обмениваться сообщениями друг с другом, потому что у их копий один идентификатор.

На странице [«Примеры для аватаров»](index.md#current-state-on-402-preview3-wasm44) перечислены вызовы, которые работают в скриптах аватара.

## Без скрипта: переключатель в Advanced Settings

Если вам нужно только показывать и скрывать аксессуары, воспользуйтесь этим способом. Он подходит для любого числа аксессуаров и не требует кода.

Выберите корневой объект аватара и откройте компонент `CVR Avatar`. Разверните **Advanced Settings**, добавьте элемент и задайте ему тип **Toggle** и имя, например `Hat`. Если шляпа должна быть скрыта при загрузке, оставьте **Default Value** выключенным. В разделе **Autogeneration Options** добавьте шляпу в **GameObject Targets**. Повторите это для каждого аксессуара, затем нажмите **Create Controller**, чтобы CCK создал слои и параметры Animator.

В игре переключатель появится в Advanced Settings аватара в Quick Menu. Игра синхронизирует параметр, поэтому все зрители увидят одно и то же состояние, в том числе игроки, которые подключатся позже. Если одновременно должен быть виден только один аксессуар, выберите тип **Dropdown** и добавьте по одному варианту на аксессуар.

## Со скриптом: прикрепляемый предмет с аксессуарами

Используйте скрипт, если вам нужна дополнительная логика, например переключение кнопкой или таймером либо реакция на действия других игроков. Предмет на клиенте разместившего его игрока получает контекст владельца `Self`, а на остальных клиентах получает `Other`. Вызов `SetActive` для дочерних объектов предмета работает у всех, и у всех копий предмета один сетевой идентификатор.

### Настройка сцены (иерархия предмета)

Создайте пустой корневой объект с компонентом `CVR Spawnable` и добавьте аксессуары (шляпы, очки, хвост) как дочерние объекты. Перед загрузкой оставьте их неактивными. Скрипт включит аксессуар с выбранным индексом. Добавьте на корневой объект `CVR Attachment`, задайте для **Attachment Type** значение Bone, а для **Bone Type** значение Head или выберите кость, к которой должны крепиться аксессуары. Добавьте коллайдер и `CVR Pickup Object`, чтобы предмет можно было взять и приложить к нужной кости. Затем добавьте на корневой объект компонент `AccessoryToggle` и заполните `accessories[]`.

Разместите предмет, возьмите его и подержите у нужной кости, чтобы закрепить. После этого он будет следовать за вашим аватаром на всех клиентах.

### Основные части кода

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Зачем отслеживать нажатие в самом скрипте

В текущем модуле CCK методы `WasPressedThisFrame` и `WasReleasedThisFrame` оба возвращают true при любом изменении состояния кнопки, то есть при нажатии и при отпускании. Одно нажатие переключило бы аксессуар дважды. Скрипт хранит состояние кнопки с предыдущего кадра в `_wasDown` и переключает аксессуар только на кадре, в котором кнопку нажали. Подробности приведены в разделе [«Ограничения CVR Input»](/wasm/api/cvr-input/#caveats-in-module-0086).

### Почему ввод читается только у игрока, который разместил предмет

В каждой виртуальной машине `CVRInput` содержит ввод пользователя на этом клиенте. Поэтому нажатие кнопки спринта у зрителя относится к самому зрителю. `Update` сразу завершается, если контекст владельца отличается от `Self`. Только клиент игрока, разместившего предмет, получает этот контекст, поэтому переключать свои аксессуары можете только вы.

### Зачем проверять отправителя

Любой клиент может отправить `MSG_SET_INDEX`. Каждая копия предмета принимает такое сообщение только от `Prop.GetCurrentProp().GetSpawner()`. Это не даёт другим игрокам менять ваши аксессуары.

### Зачем зрители запрашивают состояние

У зрителя, который подключился позже, предмет загружается уже после последней рассылки. Его копия предмета отправляет `MSG_REQUEST` из `Start` игроку, разместившему предмет, и тот отвечает только этому зрителю. Запрос отправляет сама виртуальная машина зрителя, поэтому к моменту отправки она уже готова принять ответ.

## Советы и частые ошибки

Считайте контекст владельца один раз в `Start` и обрабатывайте ввод только в нужном контексте. Отправляйте сообщения с типом `Reliable`: потерю обновления легко заметить, а повторная отправка обходится дёшево. Проверяйте отправителя каждого `MSG_SET_INDEX` и ограничивайте индекс допустимым диапазоном перед использованием. Атрибут `[WasmSerialized]` у поля `activeIndex` сохраняет для игры начальный выбор аксессуара, сделанный в Inspector. Метод `Cycle` помечен атрибутом `[ExternallyVisible]`, так что его можно вызвать из `CVR Interactable` или с кнопки интерфейса на предмете. Вызов сработает только у игрока, который разместил предмет.

Оставьте скрипт на предмете. В текущей сборке игры на аватаре `SetActive` выбрасывает исключение, проверка контекста владельца не проходит, а сообщения игрока, который носит аватар, отбрасываются. Переключать объекты за пределами предмета тоже нельзя, поскольку проверка области доступа отклонит вызов. Отправляйте сообщения редко. В примере они уходят только из `Cycle` и в ответ на запрос, а не при каждом `Update`. Уберите `Debug.Log` из часто выполняемых участков кода, потому что каждая запись требует вызова хоста.

## Валидатор

Вставьте скрипт в [валидатор](../../validator.mdx) и выберите контекст **Prop**. Все вызовы скрипта доступны предметам. Если переключиться на **Avatar**, валидатор покажет, что `GameObject.SetActive` выбрасывает исключение. Поэтому скрипт и размещён на предмете.

## Как развить пример

Чтобы сделать именованные комплекты, замените `int activeIndex` номером комплекта, который соответствует группе дочерних объектов. Для переключения жестом читайте `CVRInput.GripLeft` и `CVRInput.GripRight` и вызывайте `Cycle` при выбранной комбинации. Чтобы озвучить выбор аксессуара, запустите однократное воспроизведение через дочерний `AudioSource` в `Apply`.

## Полный код

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## См. также

На странице [«Примеры для аватаров»](/wasm/examples/avatar/) перечислены доступные сейчас вызовы, а в [руководстве по скриптам предметов](/wasm/prop-scripting/) описаны ввод и владение предметом. В примере [«Бросок кубика»](/wasm/examples/prop/dice-roller/) состояние синхронизируется по такому же запросу. Правила чтения и записи ввода приведены на странице [«CVR Input»](../../api/cvr-input.md), а модель доступа описана в разделе [«Разрешения»](../../permissions.md).
