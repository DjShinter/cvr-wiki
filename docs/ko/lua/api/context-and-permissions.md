---
title: "컨텍스트와 권한"
description: "BaseScriptedWrapper가 속성을 읽거나 쓸 때와 메서드를 호출할 때 실행 환경, 오브젝트, 소유자, 범위의 네 가지 기준으로 접근을 검사하는 방식입니다."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

자동 생성된 Lua 래퍼의 메서드는 대상 오브젝트에 접근하기 전에 `CheckIfCanAccess{Property,Method,Constructor}`를 호출합니다. 이 검사는 네 가지 기준마다 호출에 필요한 마스크와 현재 `CVRLuaContext` 값에 비트 AND 연산을 적용합니다. 실행 환경은 VM이 클라이언트와 서버 중 어디에서 실행되는지를 나타내고, 오브젝트는 스크립트가 속한 콘텐츠 유형(아바타, 프롭, 월드)이나 이벤트 허용 목록을 가리킵니다. 소유자 기준으로는 로컬 사용자가 아바타 착용자이거나 프롭을 소환한 플레이어인지, 범위 기준으로는 대상 오브젝트가 스크립트와 같은 콘텐츠, 외부 콘텐츠, 엔진 내부 중 어디에 속하는지 확인합니다. 어느 한 기준에서라도 연산 결과가 0이면 래퍼는 `ScriptRuntimeException`을 던지면서 메시지에 해당 기준을 표시합니다. 따라서 네 가지 접근 규칙 중 어느 기준에서 호출이 거부됐는지 알 수 있습니다.

## 네 가지 접근 검사 기준 [#the-four-axes]

네 가지 기준을 모두 `[Flags]` 열거형으로 정의하므로 한 번의 검사에서 여러 값을 허용할 수 있습니다.

### VM 실행 환경 [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

위 열거형이 VM의 실제 실행 위치를 나타낸다면, 아래 실행 환경 플래그는 스크립트가 어느 실행 환경의 이벤트를 구독할 수 있는지 정합니다.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

현재 게임 빌드에서는 모든 `CVRLuaContextPolicy`가 `allowOnClient: true, allowOnServer: false`로 설정되어 스크립트가 클라이언트에서만 실행됩니다. 실행 환경에 서버 값도 마련해 두었으므로 나중에 서버 전용 Lua 로직을 추가하더라도 래퍼를 다시 배포할 필요가 없습니다.

### 오브젝트 컨텍스트 [#object-what-kind-of-content-hosts-the-script]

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

`LuaScriptFactory.ForLuaBehaviour`는 `CVRLuaContext`를 생성할 때 루트 콘텐츠를 확인해 오브젝트 컨텍스트를 한 번만 설정합니다.

| 루트 콘텐츠 | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| 월드 씬 | `WORLD` |

엔진은 예약된 이벤트 호출 경로로 스크립트를 호출하는 동안에만 `EVENT_WHITELIST`를 설정하며, 일반 래퍼 메서드는 이 값을 제외한 `ALL_BUT_EVENTS`를 마스크로 사용합니다.

### 소유자 컨텍스트 [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| 콘텐츠 | 소유자 컨텍스트 값 |
| --- | --- |
| 아바타 | 전역 항목 `IsWornByMe`와 같은 기준을 따르므로 로컬 플레이어가 해당 아바타를 착용했을 때만 `LOCAL`입니다. |
| 프롭 | `IsSpawnedByMe`와 같은 기준을 따르므로 로컬 플레이어가 해당 프롭을 소환했을 때만 `LOCAL`입니다. |
| 월드 | 월드 스크립트의 소유 여부는 로컬 플레이어만을 기준으로 판단하므로 실제로는 항상 `LOCAL`입니다. |

### 호출 대상의 범위 [#scope-what-object-is-the-call-touching]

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

호스트가 오브젝트를 Lua에 넘길 때 래퍼의 범위가 정해지며, Lua 래퍼는 `IScriptedWrapper` 인터페이스를 구현해 `ScopeContext`에 범위를 보관합니다.

| 범위 | 의미 |
| --- | --- |
| `SELF` | 래퍼가 감싼 `GameObject` 또는 `Component`가 스크립트의 루트 트랜스폼 아래 계층에 속하는 경우로, 가장 일반적인 범위입니다. `gameObject`와 `transform`, `BoundObjects`를 통해 접근하는 오브젝트, 래퍼가 스크립트를 대신해 생성하는 오브젝트의 범위는 모두 처음에 `SELF`입니다. |
| `EXTERNAL_CONTENT` | 래퍼가 감싼 참조가 스크립트 루트 밖의 대상을 가리킵니다. 원격 플레이어의 `Avatar`, `SpawnableAPI.AllSpawnables`에서 찾은 다른 프롭, 월드 헬퍼 API가 반환한 외부 트랜스폼이 여기에 해당합니다. |
| `INTERNAL` | 스크립트가 접근해서는 안 되는 엔진 내부 래퍼에만 쓰는 값입니다. |
| `NONE` | 씬에 배치된 오브젝트 대신 프리팹 에셋에 속한 오브젝트를 참조하는 경우입니다. 프리팹은 월드 스크립트에서만 바인딩할 수 있습니다. |
| `NOT_AVAILABLE` | `PlayerAPI`나 `InstancesAPI`처럼 별도의 범위를 둘 필요가 없는 싱글턴 API 래퍼에 지정하는 값입니다. 래퍼의 범위가 `NOT_AVAILABLE`이 지정되면 아래 코드처럼 범위 검사를 건너뜁니다. |

## `CheckIfCanAccess` 접근 검사 [#the-checkifcanaccess-gate]

자동 생성된 래퍼는 모두 기본 클래스에 정의된 헬퍼 메서드 세 개 중 하나를 호출합니다.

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

`CheckIfCanAccessProperty`와 `CheckIfCanAccessConstructor`도 같은 방식으로 동작합니다. 다만 속성 검사에서는 `isSet` 플래그를 추가로 받아 오류 메시지에 `get`과 `set` 중 어느 조작이 거부됐는지 표시합니다.

`ScopeContext`가 `NOT_AVAILABLE`이면 범위 검사를 건너뛰므로 `PlayerAPI`나 `InstancesAPI` 같은 싱글턴 API 래퍼는 범위에 관계없이 호출할 수 있습니다.

## 컨텍스트와 정책 [#context--policy]

`CVRLuaContext`는 각 VM의 상태를 저장합니다.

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

`Policy`는 오브젝트 컨텍스트에 따라 `CVRLuaContextPolicy.AVATAR`, `...PROP`, `...WORLD` 중 하나를 가져옵니다.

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

세 정책은 현재 모두 동일하게 클라이언트에서만 실행을 허용하며, 열거형 값과 정책의 대응 관계는 `CVRLuaContextTypeExtensions`에 정의되어 있습니다.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

정책은 세 가지 콘텐츠 유형에만 정의되어 있어 `EVENT_WHITELIST` 컨텍스트가 들어오면 위 코드의 기본 분기에서 예외가 발생합니다.

## 접근 검사 예제 [#worked-examples]

다음은 게임의 `Camera` 래퍼(`_LUAINSTANCE_ScriptedCamera`)에 들어 있는 접근 검사 예제입니다.

### `Camera.allowHDR` 속성 읽기 (get) [#read-a-property-cameraallowhdr-get]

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

VM의 실행 위치나 소유자에 관계없이 모든 콘텐츠 유형에서 읽을 수 있으며, 이벤트 허용 목록 경로로 실행되는 콜백만 예외입니다. 범위의 기본값은 `ANY`이므로 씬 계층 구조에서 찾은 카메라가 외부 콘텐츠에 속해도 `allowHDR` 값을 읽을 수 있습니다.

### `Camera.allowHDR` 속성 쓰기 (set) [#write-a-property-cameraallowhdr-set]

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

쓰기에서도 실행 환경, 오브젝트, 소유자 기준은 그대로 적용되지만 범위는 `SELF`여야 합니다. 어느 카메라에서든 HDR 플래그를 읽을 수 있는 반면, 값을 변경할 수 있는 대상은 스크립트가 속한 콘텐츠 루트 안의 카메라로 제한됩니다.

읽기는 범위에 관계없이 허용하고 쓰기는 `SELF`로 제한하는 방식은 `UnityEngine` 모듈 전반에 쓰입니다.

### `Camera.activeTexture`의 RenderTexture 핸들 읽기 [#read-a-rendertexture-handle-cameraactivetexture]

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

속성을 읽을 때도 범위 검사가 필요한 경우가 있습니다. `activeTexture`를 읽으면 실제 텍스처를 가리키는 핸들이 반환되므로 래퍼가 접근 가능한 범위를 `SELF`로 제한하며, 새로 생성된 `_LUAINSTANCE_ScriptedRenderTexture`는 `Context`에서 범위를 가져옵니다.

## 컨텍스트별 스크립트 접근 제한 [#how-a-script-is-narrowed-in-each-context]

| 스크립트가 연결된 대상 | `objContext` | 일반적인 `ownerContext` | 참고 |
| --- | --- | --- | --- |
| 로컬 플레이어가 착용한 아바타 | `AVATAR` | `LOCAL` | `IsWornByMe == true`이고 `PlayerAPI.LocalPlayer`는 로컬 플레이어를 가리킵니다. 비짐과 AAS 래퍼는 쓰기 범위를 `SELF`로 제한합니다. |
| 원격 플레이어의 아바타 | `AVATAR` | `OTHER` | `IsWornByMe == false`이므로 로컬 플레이어의 상태를 변경하는 API(`SetFlight` 등)를 호출하면 소유자 검사에 실패합니다. |
| 로컬 플레이어가 소환한 프롭 | `PROP` | `LOCAL` | `IsSpawnedByMe == true`입니다. 해당 프롭의 트랜스폼과 머티리얼은 변경할 수 있지만(범위 `SELF`), 다른 플레이어의 프롭은 움직일 수 없습니다. |
| 다른 플레이어가 소환한 프롭 | `PROP` | `OTHER` | 값을 읽을 수는 있지만 스크립트로 프롭의 상태를 변경하려 하면 소유자 검사에 실패합니다. |
| 월드 루트 | `WORLD` | `LOCAL` | 로컬 플레이어 기준으로 항상 `LOCAL`이며, 다섯 가지 경우 가운데 사용할 수 있는 API가 가장 많습니다. |

호스트는 VM을 생성할 때 이 값들을 모두 `CVRLuaContext`에 설정하며, VM이 실행되는 동안에는 그대로 유지합니다. 아바타를 바꾸면 VM 전체가 다시 시작됩니다.

## 접근 검사 실패 시 동작 [#failure-mode]

`ScriptRuntimeException`은 C# 래퍼가 던지는 일반 MoonSharp 예외로, Lua에는 런타임 오류로 전달됩니다. ChilloutVR 스크립트는 오류 처리 함수(`pcall`, `xpcall`, `error`)를 사용할 수 없어 이 예외를 잡을 수 없으므로, API를 호출하기 전에 `IsWornByMe`, `IsSpawnedByMe` 또는 `RunningIn*`로 컨텍스트를 확인합니다. 오류가 발생하면 스크립트의 호출 스택과 함께 로그에 남습니다.

다음과 같이 오류 메시지에는 어느 기준에서 접근이 거부됐는지 표시됩니다.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

래퍼가 예외를 던지기 직전에 `Debug.Log(Context)`를 호출하므로 플레이어 로그에는 컨텍스트 값 전체도 기록됩니다.

## 일반적인 접근 규칙 [#rules-of-thumb]

바인딩 목록의 약 95%가 아래 규칙을 따르지만, 개별 래퍼의 접근 조건은 더 엄격할 수 있습니다.

| 호출 유형 | 일반적인 실행 환경 × 오브젝트 × 소유자 × 범위 |
| --- | --- |
| Unity 값의 속성 읽기(예를 들어 `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. 씬의 어느 오브젝트에서든 값을 읽을 수 있습니다. |
| Unity 값의 속성 쓰기(예를 들어 `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. 스크립트가 속한 콘텐츠에서만 값을 바꿀 수 있습니다. |
| 상태를 변경하는 인스턴스 메서드(`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` |
| 정적 헬퍼(`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. 범위를 검사할 호출 대상(`this`)이 없습니다. |
| 월드 전용 생성자(예를 들어 `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. 월드 스크립트에서만 호출할 수 있습니다. |
| 싱글턴 API(`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | 범위가 `NOT_AVAILABLE`이므로 범위 검사 자체를 건너뛰며, 멤버 대부분은 `CLIENT`에서만 사용할 수 있습니다. |

WASM 샌드박스와 마찬가지로 씬은 자유롭게 조회할 수 있지만 변경은 제한됩니다. 아바타에서 월드에 레이캐스트를 하거나 원격 플레이어의 위치를 조회하고 프롭 목록을 순회할 수는 있어도, 외부 콘텐츠에 값을 쓸 수는 없습니다.

래퍼를 호출하다 `ScriptRuntimeException`이 발생하면 아래 표에서 오류 메시지의 검사 기준에 맞는 해결 방법을 확인합니다.

| 오류 메시지의 검사 기준 | 의미와 해결 방법 |
| --- | --- |
| `environment context` | 현재 실행 환경(`CLIENT` 또는 `SERVER`)에서는 이 호출이 허용되지 않습니다. 서버 런타임이 출시될 경우에만 고려할 문제입니다. |
| `object context` | 월드, 아바타, 프롭 중 한 유형에서만 사용할 수 있는 API이므로, 허용된 유형의 콘텐츠에 연결된 스크립트로 로직을 옮깁니다. |
| `owner context` | 로컬 플레이어가 소유한 콘텐츠에 해당하지 않습니다. `if IsWornByMe then ...` 또는 `if IsSpawnedByMe then ...` 같은 조건을 두어 소유권을 확인한 경우에만 호출합니다. |
| `scope context` | 호출 대상이 스크립트가 속한 콘텐츠의 루트 밖에 있습니다. `BoundObjects`, 자식 트랜스폼 또는 CCK 에디터를 통해 루트 안의 오브젝트를 참조하도록 바꾸거나 읽기 전용 API를 사용합니다. |

## 소스 [#source]

게임에서는 `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions`와 열거형 `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext`, `CVRLuaScopeContext`가 이 접근 모델을 정의합니다. 실제 검사를 담당하는 메서드는 `BaseScriptedWrapper`의 `CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`입니다.

## 관련 문서 [#related]

[바인딩 목록](./bindings)에는 래퍼가 제공하는 모든 타입이 모듈별로 정리되어 있으며, 스크립트 작성에 적용할 전반적인 지침은 [보안](../security)에 나와 있습니다. WASM 런타임은 같은 모델에서 실행 환경을 제외한 세 가지 기준을 사용하며, 자세한 동작은 WASM [권한](/wasm/permissions) 문서에서 확인할 수 있습니다.
