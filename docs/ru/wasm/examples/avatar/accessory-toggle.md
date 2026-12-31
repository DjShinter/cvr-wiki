---
title: "Аватар: переключение аксессуаров"
description: "Переключение аксессуаров аватара в ChilloutVR через Advanced Settings без скрипта или прикрепляемый предмет со скриптом для синхронизации у зрителей."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "5f06f12b4ab4"
---

В этом примере на аватаре появляются и исчезают аксессуары (шляпы, очки, хвост). В текущей сборке игры скрипт на самом аватаре не может этого сделать. Есть два рабочих способа: переключатель в Advanced Settings аватара без единой строки кода и прикрепляемый к аватару предмет, скрипт которого перебирает аксессуары кнопкой спринта и синхронизирует выбор у зрителей, разрешивших выполнение скрипта.

## Ограничения скриптов на аватаре [#why-the-script-is-not-on-the-avatar]

В текущей сборке игры переключению аксессуаров из скрипта аватара мешают три ограничения. Даже одного из них было бы достаточно.

Во-первых, любой вызов, который читает или изменяет объект Unity, завершается ошибкой, даже если речь идёт о собственных дочерних объектах аватара. Обращения к `GameObject.SetActive`, `Renderer.enabled` и `transform` приводят к исключению с указанием причины, например `requires Self scope, the target object is ExternalContent.` при записи или `requires Any owner context, this script runs as None.` при чтении.

Во-вторых, `WasmUtils.GetOwnerContext()` возвращает `None` на всех клиентах, поэтому отличить игрока, использующего аватар, от зрителей этим способом нельзя. Зато можно сравнить результат `Avatar.GetCurrentAvatar().GetWearer()` со значением `LocalPlayer.PlayerObject`.

В-третьих, сетевые сообщения между копией аватара у самого игрока и копиями у всех остальных игроков не доходят в обоих направлениях. Копии аватара на клиентах двух зрителей могут обмениваться сообщениями, но игроку, который должен управлять выбором, такой обмен недоступен.

В разделе [примеры для аватаров](index.md#what-runs-on-an-avatar-today) перечислены вызовы, которые пока доступны скриптам аватаров.

## Переключатель Advanced Settings без скрипта [#without-a-script-advanced-settings-toggle]

Если требуется только показывать или скрывать объекты, воспользуйтесь этим способом. Он подходит для любого количества аксессуаров, не требует кода и работает также в основной ветке игры.

1. Выберите корневой объект аватара и откройте компонент `CVR Avatar`.
2. Разверните Advanced Settings и добавьте запись. Выберите тип Toggle, задайте имя, например `Hat`, и оставьте Default Value выключенным, если шляпа изначально должна быть скрыта.
3. В разделе Autogeneration Options добавьте шляпу в GameObject Targets.
4. Повторите настройку для каждого аксессуара и нажмите Create Controller, чтобы CCK создал слои и параметры Animator.

В игре переключатель появится в разделе Advanced Settings аватара в меню Quick Menu. Игра синхронизирует параметр, поэтому все зрители, включая подключившихся позже, видят одинаковое состояние. Если одновременно должен отображаться только один аксессуар, используйте запись типа Dropdown с отдельным вариантом для каждого аксессуара.

## Прикрепляемый предмет с аксессуарами и скриптом [#with-a-script-a-wearable-accessory-prop]

Используйте скрипт, когда нужна дополнительная логика, например переключение кнопкой, по таймеру или в ответ на действия других игроков. У предмета есть все необходимые возможности, которых здесь не хватает аватару. Вызов `WasmUtils.GetOwnerContext()` возвращает `Self` на клиенте игрока, разместившего предмет, и `Other` на всех остальных клиентах. Метод `SetActive` работает с собственными дочерними объектами предмета на каждом клиенте, а все копии одного размещённого предмета получают сообщения друг от друга.

Выбранный аксессуар виден только тем зрителям, у которых фильтр контента Scripts разрешает выполнение скрипта предмета. С настройками по умолчанию это сам игрок и его друзья. У остальных игроков нет копии скрипта, и они видят предмет в исходном виде, со всеми неактивными аксессуарами. Если аксессуар должен быть виден и другим игрокам, используйте описанный выше переключатель Advanced Settings.

### Настройка предмета в сцене [#scene-setup-prop]

1. Создайте пустой игровой объект в качестве корневого объекта предмета и добавьте компонент `CVR Spawnable`.
2. Разместите аксессуары в его дочерних объектах и оставьте их неактивными. Скрипт включает выбранный аксессуар.
3. Добавьте на корневой объект компонент `CVR Attachment`. В поле Attachment Type выберите Bone, в поле Bone Type выберите Head (или другую кость, к которой должны крепиться аксессуары) и задайте небольшое значение Max Attachment Distance, чтобы предмет прикреплялся только вблизи этой кости.
4. Добавьте на корневой объект коллайдер и компонент `CVR Pickup Object`, чтобы предмет можно было взять.
5. Добавьте компонент `CVR Interactable` с действием для триггера `OnPickupDrop`, в котором операция Method Call вызывает `CVRAttachment.Attach`, и действием для `OnPickupGrab`, вызывающим `CVRAttachment.DeAttach`. Поля описаны на странице [CVR Attachment](/cck/components/cvr-attachment).
6. Добавьте компонент `AccessoryToggle` на корневой объект и перетащите аксессуары в поле `Accessories`. Поле `Active Index` определяет, какой аксессуар виден при размещении предмета. При значении `-1` все аксессуары скрыты.

Разместите предмет, возьмите его, поднесите к голове и отпустите. После этого предмет следует за аватаром на всех клиентах.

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

### Отслеживание момента нажатия [#why-the-press-is-detected-by-hand]

Метод `CVRInput.GetButtonDown` возвращает true всё время, пока кнопка удерживается, в отличие от метода Unity `Input.GetButtonDown`, который возвращает true только в кадре нажатия. В текущем модуле CCK оба метода, `CVRInput.WasPressedThisFrame` и `WasReleasedThisFrame`, возвращают true при каждом изменении состояния кнопки, как при нажатии, так и при отпускании. За одно нажатие аксессуар сменился бы дважды. Скрипт хранит состояние кнопки в предыдущем кадре в поле `_wasDown` и реагирует только в кадре нажатия. Выражение `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` позволяет обойтись без дополнительного поля. Подробнее об этом в разделе [об особенностях CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Ввод игрока, разместившего предмет [#why-only-the-spawner-reads-input]

В `CVRInput` всегда содержатся данные ввода игрока на текущем клиенте. Поэтому на клиенте зрителя нажатие кнопки спринта означает, что кнопку нажал сам зритель. Метод `Update` сразу завершается, если скрипт выполняется не на клиенте игрока, разместившего предмет. Так только этот игрок управляет аксессуарами.

### Проверка отправителя [#why-verify-the-sender]

Отправить `MSG_SET_INDEX` может любой клиент. Каждая копия принимает это сообщение только от игрока, которого возвращает `Prop.GetCurrentProp().GetSpawner()`. Так другие игроки не смогут поменять аксессуар.

### Синхронизация состояния по запросу зрителя [#why-viewers-ask-for-the-state]

У зрителя, подключившегося позже, предмет загружается после последней рассылки и пропускает её. Чтобы не приходилось угадывать, когда его копия будет готова, она отправляет запрос `MSG_REQUEST` из `Start` игроку, разместившему предмет. Ответ получает только запросивший его игрок. Поскольку запрос отправляет собственная копия предмета у зрителя, он может дойти только после того, как эта копия запущена и готова принять ответ.

## Проверка в игре [#test-it]

В текущей сборке игры Build & Test не размещает предметы (ChilloutVR показывает "Loading local test prop", но предмет не появляется), поэтому загрузите предмет. Чтобы проверить переключение аксессуаров кнопкой спринта, достаточно разместить и прикрепить предмет на своём клиенте. Для проверки синхронизации подключите второй клиент к тому же экземпляру мира (другой игрок или вторая учётная запись), разместите и прикрепите предмет на первом клиенте. Чтобы скрипт предмета выполнялся на втором клиенте, второй игрок должен быть в списке друзей или выбрать для фильтра Scripts предметов значение Show.

1. Нажмите кнопку спринта на клиенте игрока, разместившего предмет. Аксессуар сменится на обоих клиентах.
2. Нажмите кнопку спринта на втором клиенте. Ничего не изменится, поскольку учитывается только ввод игрока, разместившего предмет.
3. Выйдите из экземпляра мира на втором клиенте и подключитесь снова. Копия предмета запросит текущий аксессуар и покажет его.

Если ничего не происходит, откройте журнал игры (см. [Журналы игры](/logs/)) и найдите исключения скрипта.

## Рекомендации и частые ошибки [#tips-and-common-mistakes]

Получите контекст владельца один раз в `Start` и проверяйте его перед обработкой ввода. Используйте режим доставки `Reliable`: пропущенное изменение внешнего вида легко заметить, а повторная отправка требует мало ресурсов. При каждом получении `MSG_SET_INDEX` проверяйте отправителя и ограничивайте индекс допустимым диапазоном перед использованием. Атрибут `[WasmSerialized]` у поля `activeIndex` передаёт в игру начальный выбор аксессуара из окна Inspector. Метод `Cycle` помечен атрибутом `[ExternallyVisible]`, поэтому его также можно вызвать из компонента `CVR Interactable` или с кнопки интерфейса предмета. При этом сработает только вызов на клиенте игрока, разместившего предмет.

В текущей сборке игры не переносите этот скрипт на корневой объект аватара: `SetActive` выбрасывает исключение, проверка владельца никогда не проходит, а сообщения самого игрока не доходят ни до кого. Переключение объектов за пределами предмета тоже завершается ошибкой, поскольку скрипт предмета может изменять только объекты внутри своего предмета. Отправляйте сообщения редко (в примере они отправляются только из `Cycle` и в ответ на запрос, без рассылки в каждом `Update`) и избегайте вызовов `Debug.Log` в коде, выполняемом каждый кадр.

## Валидатор [#validator]

Вставьте скрипт в [валидатор](../../validator.mdx) и выберите контекст Prop. В скрипте нет вызовов, доступных только в мирах. Если выбрать контекст Avatar, валидатор укажет, что `GameObject.SetActive` выбрасывает исключение. Именно поэтому скрипт размещён на предмете.

## Варианты расширения примера [#extending-it]

Для именованных комплектов одежды замените `int activeIndex` номером комплекта, которому соответствует группа дочерних объектов. Для переключения жестом считывайте `CVRInput.GripLeft` и `CVRInput.GripRight` и вызывайте `Cycle` при выбранном сочетании. Для звукового сопровождения каждого аксессуара однократно воспроизводите звук через дочерний объект с компонентом `AudioSource` из метода `Apply`.

## Полный исходный код [#full-source]

Скрипт предназначен для предмета. Его также можно скачать по ссылке [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

В [примерах для аватаров](/wasm/examples/avatar/) перечислены вызовы, доступные скриптам аватаров в текущей сборке, а в [руководстве по скриптам для предметов](/wasm/prop-scripting/) описаны ввод и владение предметами. В примере [«Бросок кубика»](/wasm/examples/prop/dice-roller/) тоже используется синхронизация по запросу. Правила чтения и записи ввода описаны на странице [CVR Input](../../api/cvr-input.md), а модель доступа на странице [«Разрешения»](../../permissions.md).
