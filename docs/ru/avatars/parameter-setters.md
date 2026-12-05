---
title: "Запись параметров"
description: "Все способы записи параметров Animator аватара во время работы игры (OSC, меню AAS, профили, потоки параметров, драйверы Animator, контакты, сенсоры, Lua и WASM) и условия их синхронизации."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Параметры аватара можно менять разными способами. От способа записи зависит, попадёт ли значение к другим игрокам. Большинство механизмов вызывает `AvatarAnimatorManager.SetParameter`. Этот метод пропускает основные параметры и параметры под управлением кривых анимации, а на клиенте игрока, использующего аватар, добавляет изменения в блок данных AAS. Для локального аватара `PlayerSetup.ChangeAnimatorParam` вызывает этот метод и обновляет меню. Контакты, сенсоры и WASM обращаются напрямую к компоненту Unity `Animator` и меняют его только на том клиенте, где выполняется запись.

## Механизмы записи

| Механизм | Код игры | Как записывается значение | Синхронизируется? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Принимает целые, логические значения и числа с плавающей точкой. Сообщение без аргумента записывает `1.0`. Числа с плавающей точкой также поступают в модуль отслеживания мимики, см. [Отслеживание мимики через OSC](/avatars/osc-face-tracking/). | да |
| Меню AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` или `ChangeAnimatorParam(..., MainMenu)`. | да |
| Профили | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` вызывает `SetParameter` для каждого сохранённого значения. | да |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Цель `AvatarAnimator` вызывает `ChangeAnimatorParam` только на аватаре локального игрока. Другие цели записывают значения в компонент Unity `Animator`, в `CVRVariableBuffer` или в параметр размещаемого объекта. См. [Потоки параметров](/avatars/parameter-streams/). | только для цели `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | На Animator локального аватара вызывает `AvatarAnimatorManager.SetParameter`. На любом другом Animator напрямую вызывает `Animator.SetFloat`/`SetInteger`/`SetBool`. | на локальном аватаре |
| Контакты (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Записывает значение контакта через `Animator.SetFloat`, `SetInteger` или `SetBool`. | нет |
| Сенсоры (`Sensor`) | `Koneko.Sensors.Sensor` | Записывает `Distance`, `BoxDistance`, расстояние со знаком, компоненты поворота и значения для отдельных целей через `Animator.Set*`. | нет |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` вызывает `ChangeAnimatorParam` на локальном аватаре, а на удалённых копиях вызывает `AvatarAnimatorManager.SetParameter` (изменения остаются на этом клиенте). См. [AvatarAPI](/lua/api/avatar-api#animator-parameters). | на локальном аватаре |
| WASM | пространство имён `WasmScripting.Bindings.UnityEngine` | Скрипты вызывают методы Unity `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` на доступных им компонентах Animator. | нет |

«Нет» означает, что записанное значение не передаётся в блоке данных AAS. Для контактов и сенсоров это обычно не мешает: они, как правило, работают на всех клиентах, и каждый клиент вычисляет своё значение.

## Как запись проходит через общий метод

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

`ParameterChangeSource` принимает значения `Default`, `QuickMenu`, `MainMenu` или `OSC`. Источник записи определяет только то, какие меню получат уведомление. Так меню не получает обратно изменение, которое само внесло. Сама запись всегда идёт через `AvatarAnimatorManager.SetParameter`.

## Защита параметров от записи

В менеджере Animator метод `SetParameter(name, value)` записывает значение, только если параметр существует, допустим и доступен для записи:

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Параметр доступен только для чтения, если им управляет кривая анимации или он входит в число 25 [основных параметров](/avatars/animator-parameters/). Теперь в их число входят `Swimming`, `AFK` и `IsAnimatorEnabled`. В предыдущих сборках игры эти параметры можно было записывать. Игра пишет в основные параметры через типизированные свойства `AvatarAnimatorManager` (например, `MovementX = 1f`), для которых эта проверка не выполняется.

## Что происходит при синхронизации

`AvatarAnimatorManager` переопределяет методы записи чисел с плавающей точкой, целых чисел и логических значений. После записи в Animator он вызывает `OnParameterChangedFloat`/`Int`/`Bool`. OSC использует эти события для отправки значений. На клиенте игрока, использующего аватар, менеджер также обновляет позицию параметра в блоке данных AAS и помечает её как изменённую. Этот шаг пропускается для параметров без позиции в схеме синхронизации. К ним относятся локальные параметры с префиксом `#`, триггеры, параметры сверх лимита и все параметры аватара без Advanced Avatar Settings. Запись в триггеры никогда не меняет блок данных. Сама схема описана на странице [Синхронизация и профили AAS](/avatars/aas-bookkeeping/).

:::note[Coming in public-nightly]
Со сборки 27075534 (2026-12-02) игра запоминает последнее записанное ею число с плавающей точкой, целое число или логическое значение для каждого параметра и пропускает повторную запись того же значения. Текущее значение в Animator при этом не проверяется. Так продолжается, пока игра сама не сбросит Animator, например после переопределения клипа. Если за это время контакты, сенсоры или метод записи `Animator` в Lua изменят значение в Animator, повторная запись прежнего значения через `SetParameter`, `ChangeAnimatorParam` или драйвер Animator ничего не изменит. Триггеры срабатывают при каждой записи.
:::

## Обработка сообщений OSC

`OSCAvatarModule` регистрирует отдельную очередь для каждого типа значений. При обработке очереди модуль ищет параметр по хешу имени и вызывает `ChangeAnimatorParam` с источником `ParameterChangeSource.OSC`:

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Логические значения передаются как `1` или `0`. Чтобы отслеживать входящие записи OSC в моде, используйте статические обратные вызовы `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` и `OnIncomingAvatarNullOSCParameter`.
