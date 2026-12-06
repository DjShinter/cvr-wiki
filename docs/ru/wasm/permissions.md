---
title: Разрешения и контроль доступа
description: Как CVR ограничивает доступ скриптов WASM через компоновщики для миров и предметов и проверку контекста владельца и области доступа в каждой привязке.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Доступ скрипта WASM ограничен на двух уровнях. Тип контента определяет, с каким компоновщиком работает скрипт, поэтому API, предназначенные только для миров, отсутствуют у предметов и аватаров. На уровне отдельной привязки метод `WasmAccessManager.CheckAccess` проверяет, допускают ли заданные в её коде маски текущий контекст владельца скрипта и область доступа целевого объекта. При несовпадении метод выбрасывает `WasmAccessDeniedException`.

## Уровень 1. Компоновщик [#layer-1-the-linker]

Начиная с CCK 4.0.2 Preview.3 игра не проверяет контекст объекта во время выполнения. При создании виртуальной машины игра подключает компоновщик для миров, если скрипт относится к миру, и компоновщик для предметов, если скрипт относится к предмету или аватару (см. [Архитектура](architecture.md#two-linkers-world-and-prop)). В компоновщике для предметов не определены операции, доступные только мирам, в том числе `Object.Instantiate`, `FileStorage.WriteFile` и `RenderSettings.fog = ...`. При загрузке игра подставляет на место такого импорта пустую заглушку, поэтому в предмете или аватаре вызов возвращает значение по умолчанию без исключения и может выглядеть как успешный.

| Контент | Компоновщик | Доступ к API только для миров |
| --- | --- | --- |
| Мир | Для миров | Да |
| Предмет | Для предметов | Нет |
| Аватар | Для предметов | Нет |

Чтобы выбирать нужный код при компиляции, используйте символы условной компиляции `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` и `CVR_SCRIPTING_CONTEXT_AVATAR` (см. [Разработка скриптов](authoring.md#compile-defines)).

## Уровень 2. Контекст скрипта [#layer-2-the-script-context]

Класс `CVRScriptContext` определяет контекст виртуальной машины по тому, какой компонент `ICleanableContent` установлен на корневом объекте.

| Компонент корневого объекта | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable`, размещённый локальным игроком | `Prop` | `Self` |
| `CVRSpawnable`, размещённый другим игроком | `Prop` | `Other` |
| Все остальные, включая `CVRAvatar` | `None` | `None` |

Эти контексты описывают `CVRScriptObjectContext` и два связанных перечисления. В CCK есть копии этих перечислений в том же пространстве имён, что и `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Значение `Avatar` больше не входит в `CVRScriptObjectContext`, однако лимит вычислительного времени по-прежнему зависит от контекста объекта (см. [Ограничения](limits.md#compute-budget)).

:::caution[Скрипты аватаров в текущей сборке]
Для корневого объекта аватара игра выбирает контекст владельца `None`, а значение `None` не допускает ни одна маска владельца, включая `Any`. Поэтому в сборке 27001621 от 28 ноября 2026 года в ветке public-scripting у скриптов аватаров не работают привязки, которые вызывают `CheckAccess`. По-прежнему доступны привязки без проверки доступа, в том числе сетевые вызовы и большинство методов чтения CVR, например `Player.GetAllPlayers` и `Avatar.GetWearer`. В сгенерированных привязках Unity даже чтение обычного свойства вроде `Transform.position` приводит к исключению `WasmAccessDeniedException`. В режиме тестирования в редакторе CCK всегда действуют `Self` / `Any`, поэтому такое поведение проявляется только в игровом клиенте.
:::

## Область доступа целевого объекта [#scope-of-a-target-object]

Когда хост оборачивает объект в дескриптор, метод `WasmAccessManager.GetWrappedObjectScope` записывает для него область доступа по первому подходящему правилу.

1. Если объект входит в ресурс префаба, ему назначается область `None`, которая исключает доступ к объекту.
2. Если объект считается внутренним объектом CVR по результату `ContentTools.IsInternalObject`, ему назначается область `ExternalContent`.
3. Если виртуальная машина относится к предмету, а объект находится в иерархии под корневым объектом этого предмета, ему назначается область `Self`.
4. Если виртуальная машина относится к миру, а объект находится в сцене этого мира (за пределами `DontDestroyOnLoad`), ему назначается область `Self`.
5. Остальные объекты, в том числе другие игроки, аватары и предметы, получают область `ExternalContent`.

Компоненты WASM, которые скрипт получает в виде дескрипторов, всегда имеют область `Self`. Значение `GameInternal` присутствует в перечислении и встречается в сообщениях об ошибках, хотя в этой сборке игра его нигде не назначает.

Скрипт может узнать область доступа объекта через `WasmUtils.GetScopeContext(obj)`, а собственный контекст владельца через `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

Метод проверки доступа определён в `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Сначала метод проверяет область доступа и выбрасывает исключение, если `scopeContextMask & targetScopeContext` даёт ноль. Если область доступа подходит, метод переходит к контексту владельца и выбрасывает исключение, когда `ownerContextMask & OwnerContext` даёт ноль. При отказе по области доступа появляется сообщение вида `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Отказ по контексту владельца сопровождается сообщением вида `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Привязки проверяют доступ через `WasmBindingUtils.CheckAccess`, а возникшее исключение перехватывают и передают в модуль WASM через `WasmBindingUtils.RaiseException`, чтобы его можно было обработать с помощью `try`/`catch`. Каждое переданное исключение хост также записывает в журнал как ошибку.

## Примеры [#worked-examples]

### Transform.position [#transformposition]

В `TransformLinks` для чтения и записи свойства заданы разные маски области доступа.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

Скрипт может прочитать позицию любого Transform, для которого получил дескриптор, кроме Transform в ресурсах префабов. Менять позицию скрипт может только у объектов собственного контента.

### Prop.Destroy [#propdestroy]

В `PropBindings` для этого вызова требуется контекст владельца `Self`, а область доступа может быть любой. Проверку проходят скрипты мира с контекстом владельца `Any` и скрипты предмета на клиенте игрока, который его разместил. Копия того же предмета на любом другом клиенте получит отказ.

### LocalPlayer.Respawn [#localplayerrespawn]

В `LocalPlayerBindings` проверка использует `(Any, Any, Any)`, а сама функция есть в обоих компоновщиках, поэтому локального игрока может возродить как скрипт мира, так и скрипт предмета.

## Общие правила [#rules-of-thumb]

В таблице приведены правила, которые действуют для большинства сгенерированных привязок. У отдельных привязок проверки могут отличаться.

| Вид вызова | Владелец | Область доступа |
| --- | --- | --- |
| Чтение свойств экземпляра | `Any` | `Self` или `ExternalContent` |
| Запись свойств экземпляра и методы изменения | `Any` | `Self` |
| Параметры, принимающие объекты в виде дескрипторов | `Any` | Обычно действуют те же маски, что и для целевого объекта |
| Статические вспомогательные методы значимых типов (`Vector3`, `Mathf`, `Quaternion`) | Без проверки | Без проверки, поскольку методы выполняются внутри модуля WASM |
| Методы чтения CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Обычно без проверки | Обычно без проверки |
| Методы изменения CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` для `Prop.Destroy` | `Any` или область доступа целевого объекта |

Как правило, скрипту доступны для чтения и собственный, и внешний контент, но изменять он может только собственный. Если вызов не срабатывает, по симптому можно определить, на каком этапе возникло ограничение.

| Признак | Причина и решение |
| --- | --- |
| "requires Self scope" | Объект находится за пределами вашего контента. Передайте дочерний объект своего корня. |
| "requires Self owner context" | Вызов работает только на клиенте, который владеет контентом. Сначала проверьте `WasmUtils.GetOwnerContext()`. |
| Вызов не даёт результата и не выбрасывает исключение | Функция доступна только мирам, а скрипт выполняется в предмете или аватаре. |

## Исходный код [#source]

| Тип | Назначение |
| --- | --- |
| `CVRScriptContext` | Определяет контекст объекта и контекст владельца по корневому компоненту. |
| `WasmAccessManager` | Таблица дескрипторов, `GetWrappedObjectScope`, `CheckAccess`. |
| `WasmBindingUtils` | Обёртка для `CheckAccess`, `RaiseException`, имена областей доступа и контекстов владельца. |
| `WasmAccessDeniedException` | Тип исключения. |
| `WasmScripting.CVRScriptContext` | Копия в CCK со значениями по умолчанию `Self` / `Any` только для редактора. |

## Связанные страницы [#related]

Возможности, для которых помимо этих проверок требуется согласие пользователя, описаны на странице [Разрешения мира](world-permissions.md). Различия между двумя компоновщиками рассматриваются на странице [Архитектура](architecture.md), а маски для каждой функции указаны на странице [Функции хоста CVR](api/cvr-bindings.md).
