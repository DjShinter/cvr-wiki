---
title: Разрешения и контроль доступа
description: Как CVR ограничивает доступ скриптов WASM через компоновщики для миров и предметов, контекст владельца, область доступа и проверки в отдельных привязках.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Доступ скрипта WASM проверяется на двух уровнях. Сначала тип контента определяет компоновщик, поэтому API, предназначенные только для миров, недоступны предметам и аватарам. Затем в самой привязке `WasmAccessManager.CheckAccess` сверяет контекст владельца скрипта и область доступа целевого объекта с масками, заданными в коде привязки. Если проверка не проходит, метод выбрасывает `WasmAccessDeniedException`.

## Уровень 1. Компоновщик

Начиная с CCK 4.0.2 Preview.3 контекст объекта во время выполнения не проверяется. Виртуальная машина мира создаётся с компоновщиком для миров, а виртуальная машина предмета или аватара с компоновщиком для предметов (см. [Архитектура](architecture.md#two-linkers-world-and-prop)). В компоновщике для предметов отсутствуют вызовы, доступные только мирам, например `Object.Instantiate`, `FileStorage.WriteFile` и `RenderSettings.fog = ...`. При загрузке такой импорт заменяется пустой заглушкой. Поэтому в предмете или аватаре вызов возвращает значение по умолчанию без исключения. Это легко принять за обычный результат вызова.

| Контент | Компоновщик | Доступ к API только для миров |
| --- | --- | --- |
| Мир | Для миров | Да |
| Предмет | Для предметов | Нет |
| Аватар | Для предметов | Нет |

Используйте символы условной компиляции `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` и `CVR_SCRIPTING_CONTEXT_AVATAR` (см. [Разработка скриптов](authoring.md#compile-defines)).

## Уровень 2. Контекст скрипта

`CVRScriptContext` определяет контекст виртуальной машины по компоненту `ICleanableContent` корневого объекта.

| Компонент корневого объекта | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable`, размещённый локальным игроком | `Prop` | `Self` |
| `CVRSpawnable`, размещённый другим игроком | `Prop` | `Other` |
| Все остальные, включая `CVRAvatar` | `None` | `None` |

Значения задают `CVRScriptObjectContext` и два связанных перечисления. Их копии в CCK находятся в том же пространстве имён, что и `WasmScripting.CVRScriptObjectContext`:

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Значение `Avatar` убрали из `CVRScriptObjectContext`. Контекст объекта по-прежнему определяет лимит вычислительного времени (см. [Ограничения](limits.md#compute-budget)).

:::caution[Avatar scripts in this build]
У корневого объекта аватара контекст владельца равен `None`. Ни одна маска владельца не допускает `None`, даже `Any`. Поэтому в сборке игры public-scripting от 2026-11-28 (сборка 27001621) скриптам аватаров недоступны все привязки, вызывающие `CheckAccess`. Привязки, которые обходятся без проверки, по-прежнему работают. Среди них большинство методов чтения CVR, в том числе `Player.GetAllPlayers` и `Avatar.GetWearer`, а также сетевые вызовы. Сгенерированные привязки Unity даже при чтении обычных свойств вроде `Transform.position` выбрасывают `WasmAccessDeniedException`. В режиме тестирования в редакторе CCK всегда используются `Self` / `Any`, поэтому это поведение проявляется только при проверке в игровом клиенте.
:::

## Область доступа целевого объекта

Когда хост создаёт дескриптор объекта, `WasmAccessManager.GetWrappedObjectScope` записывает область доступа по первому подходящему правилу.

1. Объект входит в ресурс префаба. Область `None`, доступ запрещён.
2. Объект считается внутренним объектом CVR (`ContentTools.IsInternalObject`). Область `ExternalContent`.
3. Виртуальная машина принадлежит предмету, а объект находится под корнем этого предмета. Область `Self`.
4. Виртуальная машина принадлежит миру, а объект находится в сцене этого мира (за пределами `DontDestroyOnLoad`). Область `Self`.
5. Во всех остальных случаях, например для других игроков, аватаров и предметов, область `ExternalContent`.

Дескрипторы компонентов, переданные в ваш скрипт, всегда получают область `Self`. Значение `GameInternal` есть в перечислении и может появляться в сообщениях об ошибках, но в этой сборке код его нигде не присваивает.

Из скрипта можно узнать область доступа объекта через `WasmUtils.GetScopeContext(obj)`, а свой контекст владельца через `WasmUtils.GetOwnerContext()`.

## CheckAccess

Проверка находится в `WasmScripting.WasmAccessManager`:

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Сначала метод проверяет область доступа и выбрасывает исключение, если `scopeContextMask & targetScopeContext` равно нулю. Затем он проверяет владельца и выбрасывает исключение, если `ownerContextMask & OwnerContext` равно нулю. При отказе по области доступа сообщение выглядит так: `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` При отказе по владельцу появляется сообщение наподобие `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Привязки вызывают проверку через `WasmBindingUtils.CheckAccess`. Привязка перехватывает исключение и передаёт его в модуль WASM через `WasmBindingUtils.RaiseException`, так что вы можете обработать его через `try`/`catch`. Хост также записывает каждое переданное исключение в журнал как ошибку.

## Примеры

### Transform.position

В `TransformLinks` чтение и запись свойства проверяют разные маски области доступа:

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

Вы можете прочитать позицию любого Transform, дескриптор которого удалось получить, кроме Transform в ресурсах префабов. Перемещать можно только объекты внутри своего контента.

### Prop.Destroy

`PropBindings` требует контекст владельца `Self` и допускает любую область доступа. Вызов доступен скриптам мира (контекст владельца `Any`) и копии предмета на клиенте игрока, который его разместил. Для копий этого предмета на остальных клиентах проверка завершается отказом.

### LocalPlayer.Respawn

`LocalPlayerBindings` проверяет `(Any, Any, Any)`. Функция есть в обоих компоновщиках, поэтому возродить локального игрока может и скрипт мира, и скрипт предмета.

## Общие правила

Таблица описывает большинство сгенерированных привязок. У отдельных привязок могут быть свои правила.

| Вид вызова | Владелец | Область доступа |
| --- | --- | --- |
| Чтение свойств экземпляра | `Any` | `Self` или `ExternalContent` |
| Запись свойств экземпляра и методы изменения | `Any` | `Self` |
| Параметры, принимающие объекты в виде дескрипторов | `Any` | Обычно действуют те же маски, что и для целевого объекта |
| Статические вспомогательные методы значимых типов (`Vector3`, `Mathf`, `Quaternion`) | Без проверки | Без проверки, поскольку методы выполняются внутри модуля WASM |
| Методы чтения CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Обычно без проверки | Обычно без проверки |
| Методы изменения CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` для `Prop.Destroy` | `Any` или область доступа целевого объекта |

Как правило, читать можно и свой, и внешний контент, а изменять только свой. Если вызов не сработал, по его поведению можно определить причину.

| Признак | Причина и решение |
| --- | --- |
| "requires Self scope" | Объект находится за пределами вашего контента. Передайте дочерний объект своего корня. |
| "requires Self owner context" | Вызов работает только на клиенте, который владеет контентом. Сначала проверьте `WasmUtils.GetOwnerContext()`. |
| Вызов не даёт результата и не выбрасывает исключение | Функция доступна только мирам, а скрипт выполняется в предмете или аватаре. |

## Исходный код

| Тип | Назначение |
| --- | --- |
| `CVRScriptContext` | Определяет контекст объекта и контекст владельца по корневому компоненту. |
| `WasmAccessManager` | Таблица дескрипторов, `GetWrappedObjectScope`, `CheckAccess`. |
| `WasmBindingUtils` | Обёртка для `CheckAccess`, `RaiseException`, имена областей доступа и контекстов владельца. |
| `WasmAccessDeniedException` | Тип исключения. |
| `WasmScripting.CVRScriptContext` | Копия в CCK со значениями по умолчанию `Self` / `Any` только для редактора. |

## Связанные страницы

На странице [Разрешения мира](world-permissions.md) описаны возможности, которые требуют согласия пользователя в дополнение к этим проверкам. [Архитектура](architecture.md) объясняет, зачем нужны два компоновщика. На странице [Функции хоста CVR](api/cvr-bindings.md) перечислены маски для каждой функции.
