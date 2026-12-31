---
title: Вызов скриптов из событий Unity
description: Вызов методов скриптов WASM в ChilloutVR из компонентов интерфейса Button, Toggle, Slider или поля ввода, CVR Interactable и других источников UnityEvent, поддерживаемые типы аргументов и отладка несрабатывающих вызовов.
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "48e545845276"
---

В мирах и предметах можно привязать событие компонента интерфейса `Button`, `Toggle`, `Slider`, `Dropdown` или поля ввода, компонента CVR Interactable или любого другого компонента с UnityEvent к методу скрипта в окне Inspector, как при работе с обычным скриптом Unity. Метод должен быть объявлен как `public`, иметь атрибут `[ExternallyVisible]` и не принимать аргументов или принимать один аргумент типа `int`, `float`, `string`, `bool` или `UnityEngine.Object`. События анимации не могут вызывать его напрямую (см. [Источники вызова](#where-the-call-can-come-from)).

## Настройка вызова [#setting-it-up]

1. Напишите метод `public` без параметров или с одним параметром поддерживаемого типа и добавьте к нему атрибут `[ExternallyVisible]`.
2. Выберите компонент с событием, например `Button`, и нажмите + под соответствующим событием (On Click).
3. Перетащите игровой объект со скриптом в поле объекта, затем выберите скрипт и метод из списка функций. Если метод принимает параметр, выберите пункт в разделе Dynamic для получения значения компонента (значения ползунка, состояния переключателя, текста) или пункт в разделе Static, чтобы ввести фиксированное значение.
4. Выполните сборку. Во время сборки CCK перенаправляет каждый вызов в скрипт и выводит по одной строке `[RewireUnityEvents]` на вызов в окне Console редактора Unity.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## Обязательный атрибут `[ExternallyVisible]` [#externallyvisible-is-required]

Игра вызывает метод по имени и таким способом находит только методы, помеченные `[ExternallyVisible]`. При отсутствии атрибута ошибок не возникает: метод виден в окне Inspector, сборка проходит успешно, но во время выполнения вызов ничего не делает и сообщения об ошибке нет. Атрибут работает и с закрытыми методами, однако в списке функций Unity доступны только публичные, поэтому объявите метод как `public`.

Присвойте каждому методу, который вызывается таким способом, уникальное имя. Модулю известен только один метод с данным именем, первый объявленный в классе. Другие перегрузки никогда не вызываются, а привязка перегруженного метода к событию с динамическим значением может привести к ошибке сборки.

Методам, которые игра вызывает автоматически, атрибут не нужен. К ним относятся обработчики событий Unity и игры, такие как `Update` или `OnPlayerJoined`. Атрибут также не нужен методам, подписанным на `Networking.OnReceiveMessage`, и при вызовах между собственными скриптами.

## Типы аргументов [#argument-types]

| Тип параметра | Статическое значение из окна Inspector | Динамическое значение из события |
| --- | --- | --- |
| Нет | Да | Неприменимо |
| `int` | Да | Да, например из `Dropdown.onValueChanged` |
| `float` | Да | Да, например из `Slider.onValueChanged` |
| `string` | Да, кроме пустой строки | Да, кроме пустой строки |
| `bool` | Да | Да, например из `Toggle.onValueChanged` |
| `UnityEngine.Object` или любой производный класс, например `GameObject`, `Transform` или `Material` | Да, кроме None | Да, кроме None |
| Любой другой тип, например `Vector2` из `ScrollRect.onValueChanged` | Unity не предлагает такой вариант | Нет |

В трёх случаях возникает ошибка во время выполнения, о которой сообщается в журнале игры, а метод не вызывается. Пустая строка, заданная статически или переданная из очищенного поля ввода, приводит к `ArgumentNullException`. Аргумент со ссылкой на объект со значением None приводит к `NullReferenceException`. Динамическое значение неподдерживаемого типа отбрасывается при сборке. В результате игра пытается вызвать метод без аргумента и получает `IndexOutOfRangeException` ещё до начала выполнения метода. Для таких событий используйте метод без параметров и считывайте значение непосредственно из компонента.

Помимо вызова методов скрипта, UnityEvent позволяет включать и отключать скрипт через его флажок `enabled`. Унаследованные методы, вызовы которых не имеют смысла в игре (`SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` и `StopAllCoroutines`), отключаются при сборке.

## Источники вызова [#where-the-call-can-come-from]

| Источник | Настройка привязки |
| --- | --- |
| Компоненты интерфейса (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, поля ввода) в мирах и предметах | Через соответствующее событие в окне Inspector, как описано выше. В аватарах использовать их нельзя: при загрузке аватара игра удаляет все объекты интерфейса. |
| CVR Interactable в мирах и предметах | Добавьте действие с операцией Method Call и привяжите метод к его событию. |
| События анимации в мирах и предметах | Прямой вызов невозможен. При загрузке контента игра удаляет все события анимации, функции которых не входят в короткий список функций компонентов CVR, поэтому событие с именем метода скрипта не поступит. Единственный способ вызова предусматривает пользовательский триггер CVR Interactable: укажите для функции события анимации имя `CustomTrigger`, добавьте CVR Interactable на тот же игровой объект, что и `Animator`, и настройте действие On Custom Trigger с операцией Method Call, вызывающей нужный метод. |
| Другие компоненты контента | Любое событие UnityEvent компонента, который игра сохраняет для данного типа контента. В разделе [Разрешённые компоненты](/cck/allowed-components) перечислены компоненты, которые сохраняются для каждого типа контента, и вызовы событий, которые остаются доступными. |

## Клиент, на котором выполняется метод [#which-client-runs-the-method]

Событие UnityEvent обрабатывается на том клиенте, на котором оно срабатывает, и другим клиентам ничего не передаётся. При нажатии кнопки интерфейса метод выполняется только у нажавшего её игрока. Если результат должны увидеть все, отправьте сетевое сообщение и обработайте его на каждом клиенте:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

Параметр `loopback: true` обеспечивает доставку сообщения и в собственный экземпляр скрипта отправителя, поэтому нажавший кнопку игрок слышит звонок благодаря тому же обработчику. Размеры сообщений и ограничения частоты вызовов описаны на странице [Сетевой обмен](networking.md).

Обратное направление, при котором скрипт содержит поле `UnityEvent` и вызывает событие из кода, описано в разделе [Поля UnityEvent](serialization.md#unityevent-fields). В текущем CCK обработчики таких событий никогда не вызываются.

## Почему вызов не срабатывает? [#when-the-call-does-nothing]

Проверьте окно Console редактора Unity после сборки и журнал игры после нажатия кнопки. При сборке для каждого перенаправленного вызова выводится одна строка, например `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` или `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Симптом | Причина и решение |
| --- | --- |
| Для вызова нет строки `[RewireUnityEvents]` | Событие привязано не к скрипту данного контента или не имеет цели. Проверьте поле объекта у события. |
| Строка есть, в журнале игры нет сообщений | У метода отсутствует атрибут `[ExternallyVisible]` или метод был переименован после привязки (в таком случае Unity показывает, что цель отсутствует). Добавьте атрибут или выберите метод заново. |
| `-> no-op (disabled)` | Событие вызывает один из отключённых унаследованных методов, например `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` для метода с параметром | Тип значения события не поддерживается. В журнале игры появится `IndexOutOfRangeException`. |
| Предупреждение `Unhandled argument mode` | Вызов использует режим передачи аргумента, который CCK не перенаправляет. Привяжите вызов заново с поддерживаемым типом. |
| `ArgumentNullException` или `NullReferenceException` в журнале игры | Передана пустая строка или ссылка на объект со значением None. |
| `... threw ..., dispatching to the wasm module to handle.` | Метод был запущен, но один из вызовов внутри него отклонён (см. [Доступ скриптов к объектам](permissions.md)). |
| Результат виден только на локальном клиенте | Ожидаемое поведение для событий интерфейса. Отправьте сетевое сообщение, как показано выше. |

В первой строке метода добавьте вызов `Debug.Log` с тегом, чтобы по журналу игры можно было определить, выполнялся ли метод вообще.

## См. также [#related]

На странице [События](events.md) перечислены события, обработчики которых игра вызывает по имени. Правила написания классов скриптов описаны на странице [Создание скрипта WASM](authoring.md), а расположение журнала игры указано в разделе [Ошибки компиляции и отладка](errors-and-debugging.md).
