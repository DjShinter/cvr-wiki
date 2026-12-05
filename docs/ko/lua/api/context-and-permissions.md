---
title: "실행 환경과 권한"
description: "BaseScriptedWrapper가 속성 읽기와 쓰기, 메서드 호출마다 실행 환경, 오브젝트, 소유자, 범위를 기준으로 접근을 검사하는 방식입니다."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

자동으로 생성된 Lua 래퍼의 메서드는 감싼 오브젝트에 접근하기 전에 `CheckIfCanAccess{Property,Method,Constructor}`를 호출합니다. 이 검사는 호출에 필요한 마스크와 현재 `CVRLuaContext`의 값을 네 축에서 각각 비트 AND 연산으로 비교합니다. 실행 환경은 VM이 클라이언트와 서버 중 어디에서 실행되는지를 나타냅니다. 오브젝트는 스크립트가 아바타, 프롭, 월드, 이벤트 허용 목록 중 어디에 속하는지를 나타냅니다. 소유자는 로컬 사용자가 아바타를 착용했거나 프롭을 소환한 사람인지를 나타냅니다. 범위는 래퍼가 감싼 오브젝트가 스크립트 자체 콘텐츠, 외부 콘텐츠, 엔진 내부 중 어디에 속하는지를 나타냅니다. 한 축이라도 연산 결과가 0이면 래퍼가 `ScriptRuntimeException`을 던집니다. 오류 메시지에 검사에 실패한 축이 표시되므로 네 규칙 중 어느 규칙에 걸렸는지 알 수 있습니다.

## 네 가지 접근 검사 기준

네 기준 모두 `[Flags]` 열거형이므로 한 번의 검사에서 여러 값을 허용할 수 있습니다.

### 실행 환경은 VM이 어디에서 실행되는지를 나타냅니다

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

별도로 실행 환경 플래그를 나타내는 열거형도 있습니다. 이 열거형은 스크립트가 구독할 수 있는 실행 환경을 나타냅니다. 실제 실행 위치는 위의 열거형에 담깁니다.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

현재 게임 빌드에서는 모든 `CVRLuaContextPolicy`에 `allowOnClient: true, allowOnServer: false`가 적용되므로 스크립트는 클라이언트에서만 실행됩니다. 서버 값이 미리 정의되어 있어 나중에 서버 전용 Lua 로직을 추가할 때 래퍼를 다시 배포할 필요가 없습니다.

### 오브젝트는 스크립트가 속한 콘텐츠 유형을 나타냅니다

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

`LuaScriptFactory.ForLuaBehaviour`가 `CVRLuaContext`를 만들면서 루트 콘텐츠를 확인할 때 오브젝트 컨텍스트가 한 번 정해집니다.

| 루트 콘텐츠 | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| 월드 씬 | `WORLD` |

엔진은 예약된 이벤트 경로를 호출하는 동안에만 `EVENT_WHITELIST`를 설정합니다. 일반 래퍼 메서드는 이 값이 빠진 `ALL_BUT_EVENTS`를 마스크로 사용합니다.

### 소유자는 로컬 사용자가 콘텐츠를 제어하는지 나타냅니다

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| 콘텐츠 | 소유자 값 |
| --- | --- |
| 아바타 | 로컬 플레이어가 이 아바타를 착용한 경우에만 `LOCAL`입니다. 전역 항목 `IsWornByMe`와 같은 기준입니다. |
| 프롭 | 로컬 플레이어가 이 프롭을 소환한 경우에만 `LOCAL`입니다. `IsSpawnedByMe`와 같은 기준입니다. |
| 월드 | 월드 스크립트의 소유자 판단에는 로컬 플레이어만 관여하므로 실제 동작에서는 항상 `LOCAL`입니다. |

### 범위는 호출 대상이 어디에 속하는지 나타냅니다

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

호스트가 오브젝트를 Lua로 넘길 때 래퍼에 범위가 지정됩니다. Lua 래퍼는 `IScriptedWrapper`를 구현하며, 이 인터페이스의 `ScopeContext`에 범위가 들어 있습니다.

| 범위 | 의미 |
| --- | --- |
| `SELF` | 감싼 `GameObject` 또는 `Component`가 스크립트의 루트 Transform 아래에 있습니다. 가장 흔한 경우입니다. `gameObject`, `transform`, `BoundObjects`로 접근하는 오브젝트, 래퍼가 스크립트를 대신해 생성한 오브젝트는 모두 처음에 `SELF`입니다. |
| `EXTERNAL_CONTENT` | 감싼 참조가 스크립트 루트 밖에서 왔습니다. 원격 플레이어의 `Avatar`, `SpawnableAPI.AllSpawnables`로 찾은 다른 프롭, 월드 헬퍼 API가 돌려준 외부 Transform이 그 예입니다. |
| `INTERNAL` | 스크립트에서 접근하면 안 되는 엔진 내부 래퍼에 예약된 값입니다. |
| `NONE` | 오브젝트가 씬에 배치된 인스턴스가 아닌 프리팹 에셋에 속해 있습니다. 프리팹은 월드 스크립트에서만 바인딩할 수 있습니다. |
| `NOT_AVAILABLE` | `PlayerAPI`, `InstancesAPI`처럼 자체 범위가 없는 싱글턴 API 래퍼에 쓰는 특수 값입니다. 래퍼에 `NOT_AVAILABLE`이 지정되면 아래 코드처럼 범위 검사를 건너뜁니다. |

## `CheckIfCanAccess` 접근 검사

자동으로 생성된 래퍼는 기반 클래스의 헬퍼 세 개 중 하나를 호출합니다.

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

나머지 두 메서드인 `CheckIfCanAccessProperty`와 `CheckIfCanAccessConstructor`도 같은 방식으로 동작합니다. 속성 검사에는 `isSet` 플래그가 추가로 있어 오류 메시지에서 `get`과 `set`을 구분할 수 있습니다.

`ScopeContext`가 `NOT_AVAILABLE`이면 범위 검사 조건을 더 평가하지 않습니다. 따라서 `PlayerAPI`나 `InstancesAPI` 같은 싱글턴 API 래퍼는 범위와 관계없이 호출할 수 있습니다.

## 컨텍스트와 정책

VM별 상태는 `CVRLuaContext`에 들어 있습니다.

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

`Policy`는 `CVRLuaContextPolicy.AVATAR`, `...PROP`, `...WORLD` 중 해당하는 정책을 가져옵니다.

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

현재는 세 정책이 모두 같고 클라이언트에서만 실행을 허용합니다. 열거형을 정책으로 변환하는 코드는 `CVRLuaContextTypeExtensions`에 있습니다.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

정책은 세 가지 콘텐츠 유형에만 정의되어 있으므로 `EVENT_WHITELIST` 컨텍스트를 넘기면 이 분기에서 예외가 발생합니다.

## 접근 검사 예제

아래 예제는 모두 게임의 `Camera` 래퍼(`_LUAINSTANCE_ScriptedCamera`)에서 가져왔습니다.

### 속성 읽기 `Camera.allowHDR` (get)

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

이 검사는 VM의 실행 환경과 소유자에 관계없이 모든 콘텐츠 유형을 허용합니다. 단, 이벤트 허용 목록 콜백이 실행 중일 때는 접근할 수 없습니다. 기본 범위는 `ANY`이므로 씬 계층에서 찾은 외부 콘텐츠의 카메라에서도 `allowHDR`을 읽을 수 있습니다.

### 속성 쓰기 `Camera.allowHDR` (set)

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

앞의 세 기준은 같지만 범위는 `SELF`여야 합니다. HDR 플래그는 어느 카메라에서든 읽을 수 있고, 값을 바꿀 수 있는 카메라는 스크립트가 속한 콘텐츠 루트 안에 있는 것으로 제한됩니다.

어느 범위에서나 읽을 수 있고 쓰기는 `SELF`로 제한하는 패턴은 `UnityEngine` 모듈 전반에서 볼 수 있습니다.

### RenderTexture 핸들 읽기 `Camera.activeTexture`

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

일부 속성은 읽을 때도 범위를 확인합니다. `activeTexture`를 읽으면 실제 텍스처의 핸들을 받으므로 래퍼는 접근을 `SELF`로 제한합니다. 새로 만든 `_LUAINSTANCE_ScriptedRenderTexture`는 `Context`에서 범위를 물려받습니다.

## 컨텍스트별 스크립트 접근 제한

| 스크립트가 붙어 있는 곳 | `objContext` | 일반적인 `ownerContext` | 참고 |
| --- | --- | --- | --- |
| 내가 착용한 아바타 | `AVATAR` | `LOCAL` | `IsWornByMe == true`입니다. `PlayerAPI.LocalPlayer`는 나를 가리킵니다. 비짐과 AAS 래퍼는 쓰기 범위를 `SELF`로 제한합니다. |
| 원격 플레이어의 아바타 | `AVATAR` | `OTHER` | `IsWornByMe == false`입니다. 내 플레이어 상태를 바꾸는 API(`SetFlight` 등)를 호출하면 소유자 검사에 실패합니다. |
| 내가 소환한 프롭 | `PROP` | `LOCAL` | `IsSpawnedByMe == true`입니다. 이 프롭의 Transform과 머티리얼은 변경할 수 있습니다(범위 `SELF`). 다른 플레이어의 프롭은 움직일 수 없습니다. |
| 다른 플레이어가 소환한 프롭 | `PROP` | `OTHER` | 값을 읽을 수 있지만, 스크립트에서 프롭의 상태를 바꾸려 하면 소유자 검사에 실패합니다. |
| 월드 루트 | `WORLD` | `LOCAL` | 로컬 플레이어에게는 항상 `LOCAL`이며, 다섯 경우 중 사용할 수 있는 API의 범위가 가장 넓습니다. |

호스트는 VM을 만들 때 이 값들을 모두 `CVRLuaContext`에 넣고 이후에는 변경하지 않습니다. 아바타를 바꾸면 VM 전체가 다시 시작됩니다.

## 접근 검사 실패 시 동작

`ScriptRuntimeException`은 일반적인 MoonSharp 예외입니다. C# 래퍼가 예외를 던지면 Lua에는 런타임 오류로 전달됩니다. ChilloutVR 스크립트에는 오류 처리 함수(`pcall`, `xpcall`, `error`)가 제공되지 않아 이 예외를 잡을 수 없습니다. 호출 전에 `IsWornByMe`, `IsSpawnedByMe` 또는 `RunningIn*`로 컨텍스트를 확인하세요. 오류는 스크립트의 스택과 함께 로그에 기록됩니다.

오류 메시지에는 다음과 같이 검사에 실패한 축이 표시됩니다.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

예외를 던지기 직전에 `Debug.Log(Context)`가 실행되므로 전체 컨텍스트 값도 플레이어 로그에 남습니다.

## 일반적인 접근 규칙

아래 패턴은 바인딩의 약 95%에 적용됩니다. 개별 래퍼에는 더 엄격한 규칙이 적용될 수 있습니다.

| 호출 유형 | 일반적인 실행 환경 × 오브젝트 × 소유자 × 범위 |
| --- | --- |
| Unity 값의 속성 읽기(예: `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`로 씬의 어느 오브젝트에서든 읽을 수 있습니다. |
| Unity 값의 속성 쓰기(예: `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`로 스크립트가 속한 콘텐츠만 변경할 수 있습니다. |
| 상태를 바꾸는 인스턴스 메서드(`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`를 사용합니다. |
| 정적 헬퍼(`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`를 사용합니다. 범위를 검사할 `this`가 없습니다. |
| 월드 전용 생성자(예: `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`로 월드 스크립트에서만 호출할 수 있습니다. |
| 싱글턴 API(`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | 범위가 `NOT_AVAILABLE`이므로 범위 검사를 건너뜁니다. 대부분의 멤버는 `CLIENT`에서만 사용할 수 있습니다. |

WASM 샌드박스와 같은 원칙이 적용됩니다. 씬의 오브젝트는 자유롭게 조회할 수 있지만 변경은 제한됩니다. 아바타에서 월드에 레이캐스트를 하거나 원격 플레이어의 위치를 조회하거나 소환 가능 오브젝트를 열거할 수 있습니다. 외부 콘텐츠에는 값을 쓸 수 없습니다.

래퍼를 호출했을 때 `ScriptRuntimeException`이 발생하면 오류 메시지에 표시된 축을 아래 표에서 찾아보세요.

| 메시지에 나오는 축 | 의미와 해결 방법 |
| --- | --- |
| `environment context` | 현재 실행 환경인 `CLIENT` 또는 `SERVER`에서 이 호출이 허용되지 않습니다. 서버 런타임이 출시되는 경우에만 고려하면 됩니다. |
| `object context` | 월드, 아바타, 프롭 중 특정 콘텐츠 유형에서만 쓸 수 있는 API입니다. 해당 콘텐츠 유형에 붙은 스크립트로 로직을 옮기세요. |
| `owner context` | 현재 플레이어가 소유하지 않은 콘텐츠입니다. `if IsWornByMe then ...` 또는 `if IsSpawnedByMe then ...`처럼 소유권을 확인한 뒤 호출하세요. |
| `scope context` | 스크립트 자체 콘텐츠 루트 밖에 있는 오브젝트에 접근했습니다. `BoundObjects`, 자식 Transform 또는 CCK 에디터를 이용해 루트 안에 있는 오브젝트를 참조하거나 읽기 전용 API를 사용하세요. |

## 소스

이 모델은 게임의 `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions`와 `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext`, `CVRLuaScopeContext` 열거형에 정의되어 있습니다. 실제 검사는 `BaseScriptedWrapper`의 `CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`에서 수행합니다.

## 관련 문서

[바인딩 목록](./bindings)에서는 래퍼가 제공하는 모든 타입을 모듈별로 확인할 수 있습니다. 스크립트를 작성할 때 지켜야 할 원칙은 [보안](../security)을 참고하세요. WASM 런타임은 같은 모델에서 실행 환경을 뺀 세 가지 기준을 사용합니다. 자세한 내용은 WASM [권한](/wasm/permissions)에서 확인할 수 있습니다.
