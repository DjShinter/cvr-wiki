---
title: "전역 항목"
description: "ChilloutVR이 Lua 스크립트에 등록하는 모든 전역 항목을 다룹니다. require와 헬퍼 함수부터 컨텍스트 플래그, 스크립트에 연결된 오브젝트, 게임 API까지 정리합니다."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

`LuaScriptFactory.ForLuaBehaviour`는 스크립트가 시작될 때마다 같은 읽기 전용 전역 항목을 등록합니다. 기본으로 제공되는 항목은 `require`, `cast`, `typeof`, `IsValid`와 컨텍스트를 나타내는 `Running*` 계열 플래그, `IsWornByMe`, `IsSpawnedByMe`입니다. 스크립트에 연결된 `gameObject`, `transform`, `BoundObjects`, `Script`와 저장소인 `Storage`, 게임 API 오브젝트 여섯 개도 이때 등록되며, 그 밖의 항목은 `require(...)`로 불러옵니다.

## 모듈 [#modules]

`require(moduleName)`을 호출하면 모듈이 래퍼로 제공하는 타입이 인터프리터에 등록되고 모듈 오브젝트가 반환됩니다. 같은 이름으로 다시 호출해도 처음과 같은 오브젝트를 받습니다.

| 모듈 이름 | 제공 항목 | 관련 문서 |
| --- | --- | --- |
| `System` | `System.ValueType` | [바인딩 목록](./bindings#system) |
| `UnityEngine` | Unity 핵심 타입과 수학 구조체, 물리, 렌더링, 오디오, 파티클 관련 타입 | [UnityEngine 바인딩](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` 및 관련 타입 | [UnityEngine 바인딩](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI 컴포넌트 | [UnityEngine 바인딩](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [바인딩 목록](./bindings#cvr) |
| `CVR.CCK` | CCK 컴포넌트와 관련 열거형 | [CCK 및 RCC 바인딩](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [바인딩 목록](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK 및 RCC 바인딩](./bindings-cck#rcc-realistic-car-controller) |

표에 없는 모듈 이름을 넘기면 반환값은 `nil`이며, `CVR.Network`도 예외는 아닙니다. `BoundObjects`에 등록한 항목에 모듈이 필요하면(예를 들어 `AudioSource`를 등록한 경우) 게임이 해당 모듈을 자동으로 불러오지만, 모듈의 정적 멤버나 생성자를 사용하려면 별도로 `require`를 호출해야 합니다.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## 헬퍼 함수 [#helper-functions]

| 함수 | 설명 |
| --- | --- |
| `IsValid(object) : bool` | `false`를 반환하는 대상은 `nil`, 파괴된 Unity 오브젝트, 인스턴스를 떠난 [플레이어](./player-api#player)처럼 더 이상 유효하지 않은 API 오브젝트입니다. Unity 오브젝트의 유효성은 Unity의 null 검사로 확인합니다. |
| `typeof(object) : string` | 래퍼가 가리키는 값의 전체 .NET 타입 이름을 반환합니다. 반환 예시는 `"UnityEngine.Transform"`이며, 파괴된 Unity 오브젝트나 유효하지 않은 API 오브젝트를 넘기면 `nil`을 반환합니다. |
| `cast(wrapper, typeName) : value` | `cast(component, "UnityEngine.Collider")`처럼 기존 값을 다른 타입의 래퍼로 다시 감쌉니다. `typeName`에는 대상 타입의 전체 이름을 지정합니다. |
| `print(...)` | 출력 내용을 `print: <text>` 형식으로 게임 로그와 스크립트 콘솔에 남깁니다. |

## 컨텍스트 플래그 [#context-flags]

| 전역 항목 | 설명 |
| --- | --- |
| `RunningOnClient` | 스크립트가 클라이언트에서 실행될 때 `true`인 플래그로, 현재는 값이 항상 `true`입니다. |
| `RunningOnServer` | 스크립트가 서버에서 실행될 때 `true`인 플래그지만, 현재 값은 항상 `false`입니다. |
| `RunningInAvatar` | 스크립트가 아바타에서 실행되는지 나타냅니다. |
| `RunningInProp` | 스크립트가 프롭에서 실행되는지 나타냅니다. |
| `RunningInWorld` | 스크립트가 월드에서 실행되는지 나타냅니다. |
| `IsWornByMe` | 아바타 스크립트에서는 착용자의 클라이언트에 한해 `true`이며, 다른 플레이어의 클라이언트에서는 `false`입니다. 아바타 스크립트가 아니면 `nil`입니다. |
| `IsSpawnedByMe` | 프롭 스크립트에서는 프롭을 소환한 플레이어의 클라이언트에 한해 `true`이며, 다른 플레이어의 클라이언트에서는 `false`입니다. 프롭 스크립트가 아니면 `nil`입니다. |

## 스크립트에 연결된 오브젝트 [#the-scripts-own-objects]

| 전역 항목 | 설명 |
| --- | --- |
| `gameObject` | `CVRLuaClientBehaviour`가 연결된 게임 오브젝트로, 접근 범위는 `SELF`입니다. |
| `transform` | 스크립트가 연결된 게임 오브젝트의 Transform |
| `name` | 스크립트 컴포넌트의 이름 |
| `Hash` | 스크립트 텍스트에서 구한 SHA-512 해시를 Base64로 인코딩한 값 |
| `BoundObjects` | 에디터에서 컴포넌트의 Bound Objects에 등록한 항목을 담는 읽기 전용 테이블로, 등록할 때 지정한 이름이 키가 됩니다. 항목에 지정할 수 있는 오브젝트는 아래에서 설명합니다. |
| [`Script`](./lua-behaviour) | 현재 스크립트를 실행하는 `CVRLuaClientBehaviour` 컴포넌트를 가리킵니다. 사용 예시는 `Script.Destroy("done")`입니다. |
| [`Storage`](./storage) | 스크립트가 속한 콘텐츠의 데이터를 보관하는 로컬 저장소 |

### Bound Objects [#bound-objects]

게임 오브젝트나 컴포넌트뿐 아니라 머티리얼, 텍스처 같은 Unity 오브젝트도 항목에 지정할 수 있으며, 이름을 비워 두면 게임이 경고를 남기고 해당 항목을 건너뜁니다. 항목 값이 `nil`이 되는 경우는 네 가지입니다. 참조가 비어 있거나, 스크립트가 속한 콘텐츠의 외부(예를 들어 스크립트가 들어 있는 아바타나 프롭 밖)를 가리키거나, 월드 스크립트가 아닌 곳에서 프리팹을 지정했거나, 대상 타입의 Lua 바인딩이 없는 경우입니다. 프리팹을 바인딩할 수 있는 곳은 월드 스크립트뿐이며, 어떤 이유로 값이 비었는지는 스크립트 로그에 기록됩니다.

## 게임 API [#game-apis]

| 전역 항목 | 설명 | 예제 |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | 인스턴스의 플레이어에 접근 | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | 로컬 아바타와 스크립트가 속한 아바타에 접근 | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | 현재 인스턴스의 정보 | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | 인스턴스에 있는 프롭에 접근 | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | 현재 월드에 접근 | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | 런타임 기즈모 그리기 | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## 표준 라이브러리 [#standard-library]

MoonSharp의 핵심 모듈 가운데 스크립트에서 사용할 수 있는 것은 기본 함수, 전역 상수, 테이블 반복자, 메타테이블, `string`, `table`, `math`, `coroutine`, `bit32`와 `os`의 시간 관련 함수입니다. 게임은 로드 함수(`load`, `loadstring`, `dofile`)와 오류 처리 함수(`pcall`, `xpcall`, `error`), `io`, 나머지 `os` 함수, `debug`, `json`을 불러오지 않으며, 표준 `require` 대신 위에서 설명한 ChilloutVR 모듈 로더를 제공합니다.
