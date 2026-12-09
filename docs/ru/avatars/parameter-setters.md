---
title: "Запись параметров"
description: "Запись параметров Animator аватара во время игры через OSC, меню AAS, профили, потоки параметров, драйверы Animator, контакты, сенсоры, Lua и WASM. Условия синхронизации для каждого способа записи."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

От способа записи параметра аватара зависит, получат ли новое значение другие игроки. Большинство механизмов записи обращается к `AvatarAnimatorManager.SetParameter`. Этот метод пропускает основные параметры и параметры под управлением кривых анимации, а на клиенте игрока, использующего аватар, вносит изменения в блок данных AAS. Для локального аватара `PlayerSetup.ChangeAnimatorParam` вызывает этот метод и одновременно обновляет меню. Контакты, сенсоры и скрипты WASM обращаются прямо к компоненту Unity `Animator`, поэтому новое значение остаётся на клиенте, где выполнена запись.

## Механизмы записи [#mechanisms]

| Механизм | Код игры | Как записывается значение | Синхронизируется? |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. Принимает целые, логические значения и числа с плавающей точкой. Сообщение без аргумента записывает `1.0`. Числа с плавающей точкой также поступают в модуль отслеживания мимики, см. [Отслеживание мимики через OSC](/avatars/osc-face-tracking/). | да |
| Меню AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` или `ChangeAnimatorParam(..., MainMenu)`. | да |
| Профили | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` вызывает `SetParameter` для каждого сохранённого значения. | да |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | Цель `AvatarAnimator` вызывает `ChangeAnimatorParam` только на аватаре локального игрока. Другие цели записывают значения в компонент Unity `Animator`, в `CVRVariableBuffer` или в параметр размещаемого объекта. См. [Потоки параметров](/avatars/parameter-streams/). | только для цели `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | На Animator локального аватара вызывает `AvatarAnimatorManager.SetParameter`. На любом другом Animator напрямую вызывает `Animator.SetFloat`/`SetInteger`/`SetBool`. | на локальном аватаре |
| [Поведение состояния Animator Driver](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | Задачи входа и выхода для основного Animator локального аватара вызывают `PlayerSetup.ChangeAnimatorParam`, как и меню. Для удалённых копий аватаров и Animator предметов и миров задачи записывают значения напрямую. | Да для основного Animator локального аватара. В остальных случаях изменения действуют только на клиенте, который их внёс. |
| Контакты (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Записывает значение контакта через `Animator.SetFloat`, `SetInteger` или `SetBool`. | нет |
| Сенсоры (`Sensor`) | `Koneko.Sensors.Sensor` | Записывает `Distance`, `BoxDistance`, расстояние со знаком, компоненты поворота и значения для отдельных целей через `Animator.Set*`. | нет |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` вызывает `ChangeAnimatorParam` на локальном аватаре, а на удалённых копиях вызывает `AvatarAnimatorManager.SetParameter` (изменения остаются на этом клиенте). См. [AvatarAPI](/lua/api/avatar-api#animator-parameters). | на локальном аватаре |
| WASM | пространство имён `WasmScripting.Bindings.UnityEngine` | Скрипты вызывают методы Unity `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` на доступных им компонентах Animator. | нет |

Отметка «нет» в таблице означает, что записанное значение не передаётся через блок данных AAS. Обычно для контактов и сенсоров это не мешает, поскольку они работают на всех клиентах и каждый из них сам вычисляет значение.

## Общий метод записи параметров [#the-central-dispatcher]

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

Источником записи `ParameterChangeSource` может быть `Default`, `QuickMenu`, `MainMenu` или `OSC`. От источника зависит только рассылка уведомлений, чтобы меню не получало обратно изменения, сделанные в нём самом. Само значение всегда записывается через `AvatarAnimatorManager.SetParameter`.

## Защита параметров от записи [#read-only-protection]

В менеджере Animator метод `SetParameter(name, value)` записывает значение, только если такой параметр существует, считается допустимым и доступен для записи.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Защита от записи действует на параметры, которыми управляет кривая анимации, и на все 25 [основных параметров](/avatars/animator-parameters/). К основным теперь относятся `Swimming`, `AFK` и `IsAnimatorEnabled`, для которых в прежних сборках запись не блокировалась. Сама игра меняет основные параметры через типизированные свойства `AvatarAnimatorManager` (например, `MovementX = 1f`), минуя эту проверку.

## Обновление блока данных AAS [#sync-side-effects]

В `AvatarAnimatorManager` переопределены методы записи чисел с плавающей точкой, целых чисел и логических значений. После записи в Animator менеджер вызывает события `OnParameterChangedFloat`/`Int`/`Bool`, по которым OSC отправляет значения. На клиенте игрока, использующего аватар, менеджер также обновляет запись параметра в блоке данных AAS и помечает её как изменённую. Для параметров без позиции в схеме синхронизации менеджер пропускает этот шаг. К ним относятся локальные параметры с префиксом `#`, триггеры, параметры сверх лимита и все параметры аватара, у которого отключена настройка Advanced Avatar Settings. Запись в триггер никогда не меняет блок данных. Подробнее о схеме см. на странице [Синхронизация и профили AAS](/avatars/aas-bookkeeping/).

## Пропуск повторных значений [#repeated-values-are-skipped]

Игра запоминает свои записи в параметры с плавающей точкой, целочисленные и логические параметры, сохраняя последнее значение для каждого из них. Пока игра сама не сбросит Animator, например после переопределения клипа, она пропускает повторную запись сохранённого значения без сверки с тем, что сейчас хранится в Animator. При пропуске записи событие изменения не вызывается, а блок данных AAS остаётся прежним. Если тем временем значение изменят контакты, сенсоры или скрипт Lua через метод записи `Animator`, попытка вернуть прежнее значение через `SetParameter`, `ChangeAnimatorParam` или драйвер Animator ничего не изменит. При записи в триггер он срабатывает каждый раз. До версии 2026.4.0 игра передавала в Animator каждую запись.

## Обработка сообщений OSC [#osc-dispatch]

`OSCAvatarModule` регистрирует по одной очереди на каждый тип значения. При обработке очереди модуль находит параметр по хешу имени и вызывает `ChangeAnimatorParam`, указывая `ParameterChangeSource.OSC` в качестве источника.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Логические значения передаются в виде `1` или `0`. Для отслеживания входящих запросов на запись через OSC в моде можно использовать статические функции обратного вызова `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` и `OnIncomingAvatarNullOSCParameter`.
