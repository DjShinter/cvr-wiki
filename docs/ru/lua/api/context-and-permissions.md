---
title: "Контекст и разрешения"
description: "Как BaseScriptedWrapper проверяет среду, тип контента, владельца и область доступа при чтении и записи свойств и вызове методов."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Каждый метод сгенерированной обёртки Lua перед обращением к объекту вызывает `CheckIfCanAccess{Property,Method,Constructor}`. Проверка выполняет побитовое И между маской вызова и текущими значениями `CVRLuaContext` по четырём параметрам. Среда определяет, где работает виртуальная машина, на клиенте или на сервере. Тип контента показывает, где находится скрипт: на аватаре, предмете, в мире или в специальном контексте разрешённых событий. Владелец определяет, использует ли локальный игрок этот аватар или разместил ли он этот предмет. Область доступа показывает, относится ли объект к собственному контенту скрипта, к внешнему контенту или к внутренним объектам движка. Если результат хотя бы одной проверки равен нулю, обёртка выбрасывает `ScriptRuntimeException` и указывает в сообщении, какое условие не выполнено.

## Четыре параметра проверки

Все четыре параметра представлены перечислениями с атрибутом `[Flags]`, поэтому в одной проверке можно разрешить сразу несколько значений.

### Среда выполнения виртуальной машины

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Отдельное перечисление флагов среды определяет, на какие события скрипт может подписаться в каждой среде.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

В текущей сборке игры у всех `CVRLuaContextPolicy` задано `allowOnClient: true, allowOnServer: false`, поэтому скрипты выполняются только на клиенте. Проверка среды позволит в будущем добавить серверные Lua-скрипты без повторного выпуска обёрток.

### Тип контента, на котором работает скрипт

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

Тип контента задаётся один раз. Метод `LuaScriptFactory.ForLuaBehaviour` определяет его по корневому объекту при создании `CVRLuaContext`.

| Корневой контент | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Сцена мира | `WORLD` |

Движок устанавливает `EVENT_WHITELIST` только при вызове по особому пути обработки событий. Обычные методы обёрток используют маску `ALL_BUT_EVENTS`, которая исключает этот контекст.

### Владелец контента

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Контент | Значение контекста владельца |
| --- | --- |
| Аватар | `LOCAL`, только если аватар использует локальный игрок. Соответствует глобальному имени `IsWornByMe`. |
| Предмет | `LOCAL`, только если предмет разместил локальный игрок. Соответствует `IsSpawnedByMe`. |
| Мир | На практике всегда `LOCAL`, поскольку выполнение скриптов мира определяется только локальным игроком. |

### Область доступа к объекту вызова

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

Область доступа присваивается обёртке в момент передачи объекта из игры в Lua. Обёртки Lua реализуют интерфейс `IScriptedWrapper`, в котором определено свойство `ScopeContext`.

| Область доступа | Значение |
| --- | --- |
| `SELF` | Обёрнутый `GameObject` или `Component` находится в иерархии под корневым Transform скрипта. Это самый частый случай. Объекты `gameObject` и `transform`, всё, что доступно через `BoundObjects`, и всё, что обёртка создаёт для скрипта, изначально получают `SELF`. |
| `EXTERNAL_CONTENT` | Ссылка ведёт за пределы корневого объекта скрипта. Это может быть `Avatar` удалённого игрока, другой предмет, найденный через `SpawnableAPI.AllSpawnables`, или Transform из внешнего контента, возвращённый вспомогательным API мира. |
| `INTERNAL` | Зарезервировано для внутренних обёрток движка, к которым скрипт обращаться не должен. |
| `NONE` | Объект входит в ресурс префаба и отсутствует на сцене. Привязывать префабы можно только в скриптах мира. |
| `NOT_AVAILABLE` | Специальное значение для обёрток API с единственным экземпляром (`PlayerAPI`, `InstancesAPI` и подобных), у которых нет собственной области доступа. Если у обёртки задано `NOT_AVAILABLE`, проверка области доступа пропускается. Это видно в коде ниже. |

## Проверка `CheckIfCanAccess`

Каждая сгенерированная обёртка вызывает один из трёх вспомогательных методов своего базового класса.

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

Методы `CheckIfCanAccessProperty` и `CheckIfCanAccessConstructor` работают так же. В проверку свойств дополнительно передаётся флаг `isSet`, чтобы в сообщении об ошибке можно было указать операцию `get` или `set`.

Если `ScopeContext` имеет значение `NOT_AVAILABLE`, проверка области доступа пропускается. Поэтому к обёрткам API с единственным экземпляром, таким как `PlayerAPI` и `InstancesAPI`, можно обращаться из любой области доступа.

## Контекст и политика доступа

Состояние каждой виртуальной машины хранится в `CVRLuaContext`.

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

Для свойства `Policy` выбирается одно из трёх значений (`CVRLuaContextPolicy.AVATAR`, `...PROP` или `...WORLD`).

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

Сейчас все три политики совпадают и разрешают выполнение только на клиенте. Связь между значениями перечисления и политиками задаёт `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Для `EVENT_WHITELIST` выражение switch выдаст ошибку, так как политики определены только для трёх типов контента.

## Примеры проверок

Все примеры взяты из игровой обёртки `Camera` (`_LUAINSTANCE_ScriptedCamera`).

### Чтение свойства `Camera.allowHDR` (get)

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

Чтение разрешено в любой среде, для любого владельца и любого типа контента, кроме особого контекста разрешённых событий. По умолчанию область доступа равна `ANY`, поэтому вы можете прочитать `allowHDR` даже у камеры из внешнего контента, найденной в иерархии сцены.

### Запись свойства `Camera.allowHDR` (set)

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

Первые три параметра те же, а для области доступа теперь требуется `SELF`. Настройку HDR можно прочитать у любой камеры. Менять её можно только у камер внутри собственного контента.

Чтение отовсюду и запись только в `SELF` характерны для всего модуля `UnityEngine`.

### Получение ссылки на RenderTexture через `Camera.activeTexture`

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

У некоторых свойств при чтении тоже проверяется область доступа. Свойство `activeTexture` возвращает ссылку на саму текстуру, поэтому обёртка разрешает чтение только в области `SELF`. Новая обёртка `_LUAINSTANCE_ScriptedRenderTexture` наследует область доступа из `Context`.

## Ограничения скрипта в разных контекстах

| Где находится скрипт | `objContext` | Типичный `ownerContext` | Примечания |
| --- | --- | --- | --- |
| Аватар, который вы используете | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` указывает на вас. Обёртки для визем и расширенных настроек аватара разрешают запись только в `SELF`. |
| Аватар удалённого игрока | `AVATAR` | `OTHER` | `IsWornByMe == false`. Вызовы API, которые меняют состояние вашего игрока (`SetFlight` и подобные), не проходят проверку владельца. |
| Предмет, который вы разместили | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Можно менять Transform и материалы этого предмета (область доступа `SELF`). Передвигать чужие предметы нельзя. |
| Предмет, который разместил другой игрок | `PROP` | `OTHER` | Чтение доступно. Попытка изменить состояние предмета через скрипт не проходит проверку владельца. |
| Корневой объект мира | `WORLD` | `LOCAL` | Для локального игрока значение всегда `LOCAL`. У скрипта мира больше всего возможностей из пяти вариантов. |

Игра заполняет этими значениями `CVRLuaContext` при создании виртуальной машины. Дальше они остаются постоянными. При смене аватара виртуальная машина запускается заново.

## Ошибки доступа

`ScriptRuntimeException` представляет собой обычное исключение MoonSharp. Его выбрасывает обёртка C#, а в Lua оно приходит как ошибка выполнения. В скриптах ChilloutVR нет функций обработки ошибок (`pcall`, `xpcall`, `error`), поэтому перехватить исключение нельзя. Перед вызовом проверяйте контекст с помощью `IsWornByMe`, `IsSpawnedByMe` или `RunningIn*`. Ошибка записывается в журнал вместе с трассировкой стека скрипта.

По сообщению можно определить, какая проверка не прошла.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Непосредственно перед исключением вызывается `Debug.Log(Context)`, поэтому в журнал игры попадают все значения контекста.

## Типичные правила доступа

Эти правила описывают примерно 95 % привязок. У отдельных обёрток могут быть более строгие ограничения.

| Вид вызова | Типичные значения по порядку (среда, тип контента, владелец, область доступа) |
| --- | --- |
| Чтение свойства Unity (например, `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` разрешает чтение из любого объекта сцены. |
| Запись свойства Unity (например, `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` разрешает менять только собственный контент. |
| Метод экземпляра, меняющий состояние (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Статические вспомогательные методы (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Здесь нет объекта `this`, у которого нужно проверять область доступа. |
| Конструкторы только для миров (например, `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` разрешает вызов только из скрипта мира. |
| API с единственным экземпляром (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Для значения `NOT_AVAILABLE` проверка области доступа полностью пропускается. Большинство членов этих API доступны только в `CLIENT`. |

Здесь действует тот же принцип, что и в песочнице WASM. Данные сцены доступны для чтения, а изменения ограничены. Из скрипта аватара можно проверить попадание лучом в геометрию мира, запросить положение удалённого игрока или перебрать размещаемые объекты. Менять внешний контент нельзя.

Если вызов обёртки завершился ошибкой `ScriptRuntimeException`, найдите название проверки в сообщении и сверьтесь с таблицей.

| Проверка в сообщении | Причина и способ исправления |
| --- | --- |
| `environment context` | Вызов запрещён в текущей среде (`CLIENT` или `SERVER`). Это ограничение станет актуальным, если появится серверная среда выполнения. |
| `object context` | API доступен только скриптам миров, аватаров или предметов. Перенесите вызов в скрипт нужного типа контента. |
| `owner context` | Вы не владелец этого контента. Перед вызовом проверяйте владельца, например через `if IsWornByMe then ...` или `if IsSpawnedByMe then ...`. |
| `scope context` | Вызов обращается к объекту за пределами собственного контента скрипта. Направьте ссылку на объект внутри своего корня через `BoundObjects`, дочерний Transform или редактор CCK. Если нужно только прочитать данные, воспользуйтесь API только для чтения. |

## Исходный код

Модель доступа задают игровые типы `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` и перечисления `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` и `CVRLuaScopeContext`. Сами проверки реализованы в `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## См. также

В [каталоге привязок](./bindings) перечислены типы с обёртками по модулям. На странице [«Безопасность»](../security) собраны общие рекомендации для авторов скриптов. В среде выполнения WASM действует та же модель с тремя параметрами, без проверки среды. Она описана на странице [«Разрешения»](/wasm/permissions) в разделе WASM.
