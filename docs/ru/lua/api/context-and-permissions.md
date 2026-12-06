---
title: "Контекст и разрешения"
description: "Проверка доступа в BaseScriptedWrapper при чтении и записи свойств и вызове методов с учётом среды выполнения, типа контента, владельца и области доступа."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Прежде чем обратиться к объекту, каждый метод сгенерированной обёртки Lua вызывает `CheckIfCanAccess{Property,Method,Constructor}`. Для каждого из четырёх параметров проверка выполняет побитовое И между маской вызова и текущим значением из `CVRLuaContext`. Среда указывает, где работает виртуальная машина (на клиенте или на сервере), а тип контента показывает, выполняется ли скрипт на аватаре, на предмете, в мире или в специальном контексте разрешённых событий. Контекст владельца показывает, использует ли локальный игрок этот аватар или разместил ли он этот предмет, а область доступа определяет, относится ли объект в обёртке к собственному контенту скрипта, внешнему контенту или внутренним объектам движка. Если побитовое И хотя бы по одному параметру даёт ноль, обёртка выбрасывает `ScriptRuntimeException` и указывает в сообщении, по какому параметру отказано в доступе.

## Четыре параметра проверки [#the-four-axes]

Для каждого параметра используется перечисление с атрибутом `[Flags]`, поэтому одна маска может разрешать сразу несколько значений.

### Среда выполнения виртуальной машины [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

У среды есть отдельное перечисление флагов, которое задаёт допустимые подписки на события независимо от того, где скрипт выполняется в данный момент.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

В текущей сборке скрипты выполняются только на клиенте, поскольку для всех политик `CVRLuaContextPolicy` задано `allowOnClient: true, allowOnServer: false`. Значение для сервера предусмотрено на будущее, чтобы серверную логику Lua можно было добавить без повторного выпуска обёрток.

### Тип контента скрипта [#object-what-kind-of-content-hosts-the-script]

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

Метод `LuaScriptFactory.ForLuaBehaviour` определяет тип контента по корневому объекту один раз, при создании `CVRLuaContext`.

| Корневой контент | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Сцена мира | `WORLD` |

Движок выставляет флаг `EVENT_WHITELIST`, только когда вызов идёт по специальному пути обработки событий. В обычных методах обёрток действует маска `ALL_BUT_EVENTS`, в которую этот флаг не входит.

### Владелец контента [#owner-does-the-local-user-control-the-content]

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

### Область доступа к объекту [#scope-what-object-is-the-call-touching]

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

При передаче объекта в Lua игра задаёт область доступа для его обёртки. Обёртки реализуют интерфейс `IScriptedWrapper` со свойством `ScopeContext` для хранения этого значения.

| Область доступа | Значение |
| --- | --- |
| `SELF` | Обёрнутый `GameObject` или `Component` находится в иерархии под корневым Transform скрипта. Это самый частый случай. Объекты `gameObject` и `transform`, всё, что доступно через `BoundObjects`, и всё, что обёртка создаёт для скрипта, изначально получают `SELF`. |
| `EXTERNAL_CONTENT` | Ссылка ведёт за пределы корневого объекта скрипта. Это может быть `Avatar` удалённого игрока, другой предмет, найденный через `SpawnableAPI.AllSpawnables`, или Transform из внешнего контента, возвращённый вспомогательным API мира. |
| `INTERNAL` | Зарезервировано для внутренних обёрток движка, к которым скрипт обращаться не должен. |
| `NONE` | Объект входит в ресурс префаба и отсутствует на сцене. Привязывать префабы можно только в скриптах мира. |
| `NOT_AVAILABLE` | Специальное значение для обёрток API с единственным экземпляром (`PlayerAPI`, `InstancesAPI` и подобных), у которых нет собственной области доступа. Если у обёртки задано `NOT_AVAILABLE`, проверка области доступа пропускается. Это видно в коде ниже. |

## Проверка `CheckIfCanAccess` [#the-checkifcanaccess-gate]

Для проверки сгенерированная обёртка обращается к одному из трёх вспомогательных методов базового класса.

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

Методы `CheckIfCanAccessProperty` и `CheckIfCanAccessConstructor` проверяют доступ по той же схеме. При проверке свойства метод дополнительно получает флаг `isSet`, по которому можно различить операции `get` и `set` в сообщении об ошибке.

При значении `ScopeContext`, равном `NOT_AVAILABLE`, метод пропускает проверку области доступа, поэтому к обёрткам API с единственным экземпляром, например `PlayerAPI` и `InstancesAPI`, можно обращаться независимо от области доступа.

## Контекст и политика доступа [#context--policy]

У каждой виртуальной машины свой экземпляр `CVRLuaContext`, в котором хранится её состояние.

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

Значением свойства `Policy` служит одна из трёх политик (`CVRLuaContextPolicy.AVATAR`, `...PROP` или `...WORLD`), которую игра выбирает по типу контента.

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

Все три политики сейчас настроены одинаково и разрешают выполнять скрипты только на клиенте. Соответствие между значениями перечисления и политиками задаёт `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Выражение switch выбросит исключение при обработке `EVENT_WHITELIST`, поскольку политики определены только для трёх типов контента.

## Примеры проверок [#worked-examples]

Все примеры показывают, как игра проверяет доступ в обёртке типа `Camera` (`_LUAINSTANCE_ScriptedCamera`).

### Чтение свойства `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

Чтение свойства разрешено в любой среде, независимо от владельца и типа контента. Исключение составляют вызовы из обработчика в специальном контексте разрешённых событий. По умолчанию маска области доступа равна `ANY`, поэтому значение `allowHDR` можно прочитать даже у камеры из внешнего контента, найденной в иерархии сцены.

### Запись свойства `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

Маски первых трёх параметров остаются прежними, а для записи область доступа должна быть `SELF`. Поэтому прочитать настройку HDR можно у любой камеры, а изменить её можно только у камер в пределах корневого объекта собственного контента скрипта.

Чтение из любой области и запись только в `SELF` характерны для всего модуля `UnityEngine`.

### Ссылка на RenderTexture из свойства `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

Чтение некоторых свойств тоже зависит от области доступа. Так, `activeTexture` возвращает ссылку на саму текстуру, поэтому обёртка разрешает прочитать это свойство только в области `SELF`. Созданная при этом обёртка `_LUAINSTANCE_ScriptedRenderTexture` наследует область доступа из `Context`.

## Ограничения доступа по контекстам [#how-a-script-is-narrowed-in-each-context]

| Где находится скрипт | `objContext` | Типичный `ownerContext` | Примечания |
| --- | --- | --- | --- |
| Аватар, который вы используете | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` указывает на вас. Обёртки для визем и расширенных настроек аватара разрешают запись только в `SELF`. |
| Аватар удалённого игрока | `AVATAR` | `OTHER` | `IsWornByMe == false`. Вызовы API, которые меняют состояние вашего игрока (`SetFlight` и подобные), не проходят проверку владельца. |
| Предмет, который вы разместили | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Можно менять Transform и материалы этого предмета (область доступа `SELF`). Передвигать чужие предметы нельзя. |
| Предмет, который разместил другой игрок | `PROP` | `OTHER` | Чтение доступно. Попытка изменить состояние предмета через скрипт не проходит проверку владельца. |
| Корневой объект мира | `WORLD` | `LOCAL` | Для локального игрока значение всегда `LOCAL`. У скрипта мира больше всего возможностей из пяти вариантов. |

Игра записывает эти значения в `CVRLuaContext` при создании виртуальной машины, и они сохраняются на всё время её работы. Смена аватара приводит к полному перезапуску виртуальной машины.

## Ошибки доступа [#failure-mode]

Обёртка на C# выбрасывает обычное исключение MoonSharp `ScriptRuntimeException`, которое в Lua становится ошибкой выполнения. Поскольку скриптам ChilloutVR недоступны функции обработки ошибок (`pcall`, `xpcall`, `error`), перехватить исключение нельзя. Чтобы избежать ошибки, перед вызовом проверяйте контекст с помощью `IsWornByMe`, `IsSpawnedByMe` или `RunningIn*`. В журнал попадает и сама ошибка, и трассировка стека скрипта.

В сообщении об ошибке указан параметр, по которому вызов не прошёл проверку.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Перед тем как выбросить исключение, обёртка вызывает `Debug.Log(Context)`, чтобы записать в журнал игры все значения контекста.

## Типичные правила доступа [#rules-of-thumb]

Такие проверки характерны примерно для 95 % привязок, хотя у отдельных обёрток ограничения могут быть строже.

| Вид вызова | Типичные значения по порядку (среда, тип контента, владелец, область доступа) |
| --- | --- |
| Чтение свойства Unity (например, `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` разрешает чтение из любого объекта сцены. |
| Запись свойства Unity (например, `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` разрешает менять только собственный контент. |
| Метод экземпляра, меняющий состояние (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Статические вспомогательные методы (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Здесь нет объекта `this`, у которого нужно проверять область доступа. |
| Конструкторы только для миров (например, `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` разрешает вызов только из скрипта мира. |
| API с единственным экземпляром (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Для значения `NOT_AVAILABLE` проверка области доступа полностью пропускается. Большинство членов этих API доступны только в `CLIENT`. |

Как и в песочнице WASM, скрипт может читать любые данные сцены, а запись во внешний контент запрещена. Например, из скрипта аватара можно проверить, попадает ли луч в геометрию мира. Также можно запросить положение удалённого игрока или перебрать предметы в сцене.

Если при вызове обёртка выбросила `ScriptRuntimeException`, найдите в сообщении название параметра и воспользуйтесь соответствующей строкой таблицы.

| Проверка в сообщении | Причина и способ исправления |
| --- | --- |
| `environment context` | Вызов запрещён в текущей среде (`CLIENT` или `SERVER`). Это ограничение станет актуальным, если появится серверная среда выполнения. |
| `object context` | API доступен только скриптам миров, аватаров или предметов. Перенесите вызов в скрипт нужного типа контента. |
| `owner context` | Вы не владелец этого контента. Перед вызовом проверяйте владельца, например через `if IsWornByMe then ...` или `if IsSpawnedByMe then ...`. |
| `scope context` | Вызов обращается к объекту за пределами собственного контента скрипта. Направьте ссылку на объект внутри своего корня через `BoundObjects`, дочерний Transform или редактор CCK. Если нужно только прочитать данные, воспользуйтесь API только для чтения. |

## Исходный код [#source]

В коде игры модель доступа описана типами `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` и перечислениями `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` и `CVRLuaScopeContext`. Проверки выполняют методы класса `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## См. также [#related]

[Каталог привязок](./bindings) перечисляет все типы с обёртками по модулям, а на странице [«Безопасность»](../security) приведены общие рекомендации для авторов скриптов. В WASM та же модель доступа учитывает три параметра, поскольку проверки среды там нет. Эта модель описана в разделе WASM на странице [«Разрешения»](/wasm/permissions).
