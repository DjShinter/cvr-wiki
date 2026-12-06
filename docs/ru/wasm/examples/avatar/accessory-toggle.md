---
title: "Аватар: переключение аксессуаров"
description: "Два способа переключать аксессуары аватара в текущей сборке игры. Переключатель в Advanced Settings работает без кода, а скрипт на прикрепляемом предмете перебирает аксессуары и синхронизирует выбор у всех зрителей."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

В текущей сборке скрипт на самом аватаре не может менять видимость объектов, поэтому в примере показаны два способа переключения аксессуаров, доступные сейчас. В первом случае аксессуаром управляет переключатель в разделе Advanced Settings компонента `CVR Avatar`, а состояние синхронизирует игра. Во втором аксессуары находятся в предмете, который крепится к аватару. Игрок, разместивший предмет, перебирает аксессуары кнопкой спринта, а скрипт рассылает выбранное значение с режимом доставки `Reliable`. Если копия предмета загружается у зрителя позже, она запрашивает текущее состояние у игрока, разместившего предмет.

## Ограничения скриптов на аватаре [#why-the-script-is-not-on-the-avatar]

В текущей сборке игры есть три ограничения, каждое из которых само по себе не даёт переключать аксессуары из скрипта аватара.

Корневой объект аватара не получает контекст владельца, поэтому при любом обращении с проверкой доступа возникает исключение `WasmAccessDeniedException`. В частности, проверка выполняется при обращении к `GameObject.SetActive`, `Renderer.enabled` и `transform`, так что скрипт не может изменить даже дочерние объекты своего аватара.

`WasmUtils.GetOwnerContext()` на всех клиентах возвращает `None`, по которому нельзя отличить игрока, использующего аватар, от зрителей. Сравнение результата `Avatar.GetCurrentAvatar().GetWearer()` с `LocalPlayer.PlayerObject` позволяет их различить, поскольку ни один из этих вызовов не проверяет доступ.

Сообщения от игрока, использующего аватар, не доходят до остальных копий этого аватара. Сетевой идентификатор каждой виртуальной машины зависит от имени её корневого объекта. На клиентах зрителей аватар находится под объектом игрока, имя которого соответствует идентификатору пользователя. На клиенте самого игрока этот объект называется `_PLAYERLOCAL`, поэтому локальная копия получает другой сетевой идентификатор. Остальные клиенты отбрасывают пакеты с этим идентификатором либо передают их скрипту собственного аватара получателя, если такой скрипт есть. Между собой зрители могут обмениваться сообщениями, поскольку у их копий аватара совпадают сетевые идентификаторы.

Полный список вызовов, доступных скриптам на аватаре, приведён в [примерах для аватаров](index.md#current-state-on-402-preview3-wasm44).

## Переключатель в Advanced Settings без скрипта [#without-a-script-advanced-settings-toggle]

Если нужно только показывать и скрывать аксессуары, достаточно переключателей. Так можно настроить любое число аксессуаров без кода.

Выберите корневой объект аватара и откройте компонент `CVR Avatar`. Разверните **Advanced Settings**, добавьте запись типа **Toggle** и задайте ей имя, например `Hat`. Оставьте **Default Value** выключенным, если при загрузке аватара шляпа должна быть скрыта. В разделе **Autogeneration Options** добавьте шляпу в список **GameObject Targets**. Когда все аксессуары будут настроены, нажмите **Create Controller**, чтобы CCK создал слои и параметры Animator.

В игре переключатель появится в разделе Advanced Settings аватара в меню Quick Menu. Игра синхронизирует параметр, поэтому его состояние одинаково у всех зрителей, включая тех, кто подключится позже. Если одновременно должен отображаться только один аксессуар, создайте запись типа **Dropdown** с отдельным вариантом для каждого аксессуара.

## Прикрепляемый предмет со скриптом [#with-a-script-a-wearable-accessory-prop]

Используйте скрипт, если аксессуары нужно переключать, например, кнопкой, по таймеру или в ответ на действия других игроков. У предметов есть возможности, которых здесь не хватает аватару. Контекст владельца равен `Self` на клиенте игрока, разместившего предмет, и `Other` на остальных клиентах. Вызов `SetActive` для дочерних объектов предмета работает на всех клиентах, а сетевой идентификатор у всех копий предмета совпадает.

### Настройка иерархии предмета в сцене [#scene-setup-prop-hierarchy]

Создайте пустой корневой объект с компонентом `CVR Spawnable` и добавьте к нему дочерние объекты с аксессуарами, например со шляпами, очками и хвостом. При загрузке предмета оставьте эти объекты неактивными, чтобы скрипт сам включил аксессуар с выбранным индексом. Добавьте на корневой объект `CVR Attachment`. В поле **Attachment Type** выберите Bone, а в поле **Bone Type** выберите Head или другую кость, к которой должны крепиться аксессуары. Добавьте коллайдер и `CVR Pickup Object`, чтобы предмет можно было взять и отпустить у нужной кости. Затем добавьте на корневой объект компонент `AccessoryToggle` и заполните массив `accessories[]`.

После размещения предмета возьмите его и подержите у нужной кости, чтобы прикрепить к аватару. С этого момента предмет будет следовать за аватаром на всех клиентах.

### Основные фрагменты кода [#code-highlights]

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

### Отслеживание нажатия в скрипте [#why-the-press-is-detected-by-hand]

В текущем модуле CCK оба метода, `WasPressedThisFrame` и `WasReleasedThisFrame`, возвращают true как при нажатии, так и при отпускании кнопки. За одно нажатие аксессуар сменился бы дважды, поэтому скрипт сохраняет в `_wasDown` состояние кнопки на предыдущем кадре и переключает аксессуар только в кадре нажатия. Подробности приведены в разделе [об особенностях CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Ввод игрока, разместившего предмет [#why-only-the-spawner-reads-input]

В каждой виртуальной машине `CVRInput` отражает ввод игрока на том клиенте, где она работает. Так, нажатие кнопки спринта на клиенте зрителя означает, что кнопку нажал сам зритель. Метод `Update` обрабатывает ввод только в контексте владельца `Self`, а на остальных клиентах сразу завершается. Этот контекст получает только клиент игрока, разместившего предмет, поэтому переключать аксессуары может лишь этот игрок.

### Проверка отправителя [#why-verify-the-sender]

Хотя отправить `MSG_SET_INDEX` может любой клиент, каждая копия предмета принимает сообщение только от игрока, которого возвращает `Prop.GetCurrentProp().GetSpawner()`. Так другие игроки не могут изменить выбранный аксессуар.

### Синхронизация состояния по запросу зрителя [#why-viewers-ask-for-the-state]

У зрителя, подключившегося позже, предмет загружается уже после последней рассылки, поэтому её данные до этого клиента не доходят. Чтобы игроку, разместившему предмет, не приходилось угадывать, когда зритель будет готов, копия предмета у зрителя сама отправляет ему запрос `MSG_REQUEST` из `Start`. Ответ получает только этот зритель. Запрос исходит из его виртуальной машины и может дойти до получателя лишь после того, как она будет готова принять ответ.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

Прочитайте контекст владельца один раз в `Start` и обрабатывайте ввод только при подходящем значении. Используйте режим доставки `Reliable`, поскольку пропущенное изменение внешнего вида заметно, а повторная отправка требует мало ресурсов. Для каждого `MSG_SET_INDEX` проверяйте отправителя и приводите полученный индекс к допустимому диапазону перед использованием. Благодаря атрибуту `[WasmSerialized]` у поля `activeIndex` скрипт в игре получает начальный выбор аксессуара, заданный в окне Inspector. Метод `Cycle` помечен атрибутом `[ExternallyVisible]`, поэтому его можно вызвать из компонента `CVR Interactable` или с кнопки интерфейса на предмете. Сработает только вызов игрока, разместившего предмет.

В текущей сборке оставьте скрипт на предмете. Если перенести его на корневой объект аватара, `SetActive` выбросит исключение, проверка владельца не пройдёт, а сообщения от игрока, использующего аватар, будут отброшены. Попытку переключить объект за пределами предмета отклонит проверка области доступа. Отправляйте сообщения только по необходимости, как в примере, где рассылка идёт из `Cycle` и в ответ на запрос, без отправки в каждом `Update`. Избегайте `Debug.Log` в часто выполняемом коде, поскольку каждая запись в журнал требует вызова хоста.

## Валидатор [#validator]

Вставьте скрипт в [валидатор](../../validator.mdx) и выберите контекст **Prop**. В скрипте нет вызовов, доступных только в мирах. В контексте **Avatar** валидатор укажет, что `GameObject.SetActive` выбрасывает исключение. Именно поэтому скрипт размещён на предмете.

## Варианты расширения примера [#extending-it]

Для именованных комплектов замените `int activeIndex` номером комплекта, по которому скрипт выбирает группу дочерних объектов. Для переключения жестом считывайте `CVRInput.GripLeft` и `CVRInput.GripRight` и вызывайте `Cycle` при нужном сочетании. Для звукового сопровождения выбора аксессуара однократно воспроизводите аудиоклип через дочерний объект с компонентом `AudioSource` из метода `Apply`.

## Полный исходный код [#full-source]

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

## См. также [#related]

В [примерах для аватаров](/wasm/examples/avatar/) перечислены вызовы, доступные скриптам аватаров в текущей сборке, а [руководство по скриптам для предметов](/wasm/prop-scripting/) описывает ввод и владение предметами. В примере [«Бросок кубика»](/wasm/examples/prop/dice-roller/) тоже используется синхронизация по запросу. Правила чтения и записи ввода приведены на странице [CVR Input](../../api/cvr-input.md), модель доступа описана на странице [«Разрешения»](../../permissions.md).
