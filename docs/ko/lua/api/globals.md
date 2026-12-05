---
title: "전역 항목"
description: "ChilloutVR이 Lua 스크립트에 등록하는 전역 항목인 require, 헬퍼 함수, 컨텍스트 플래그, 스크립트 자체 오브젝트, 게임 API를 정리합니다."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "58d2b02271f1"
---

모든 스크립트는 `LuaScriptFactory.ForLuaBehaviour`가 등록한 읽기 전용 전역 항목을 동일하게 받습니다. 여기에는 `require`, `cast`, `typeof`, `IsValid`, 컨텍스트 플래그 `Running*`, `IsWornByMe`와 `IsSpawnedByMe`, 스크립트 자체의 `gameObject`, `transform`, `BoundObjects`, `Script`, 그리고 `Storage`와 API 오브젝트 여섯 개가 포함됩니다. 그 밖에 필요한 항목은 `require(...)`로 불러오세요.

## 모듈

`require(moduleName)`은 모듈 오브젝트를 반환하고 모듈이 감싼 타입을 인터프리터에 등록합니다. 같은 모듈을 다시 요청하면 같은 오브젝트가 반환됩니다.

| 모듈 이름 | 내용 | 레퍼런스 |
| --- | --- | --- |
| `System` | `System.ValueType` | [바인딩 목록](./bindings#system) |
| `UnityEngine` | Unity의 핵심 타입, 수학 구조체, 물리, 렌더링, 오디오, 파티클 | [UnityEngine 바인딩](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` 및 관련 타입 | [UnityEngine 바인딩](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI 컴포넌트 | [UnityEngine 바인딩](./bindings-unityengine#unityengineui) |
| `CVR` | `ControllerRay`, `CVRLayers`, `CVRContentType`, `CVRHand` | [바인딩 목록](./bindings#cvr) |
| `CVR.CCK` | CCK 컴포넌트와 관련 열거형 | [CCK 및 RCC 바인딩](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [바인딩 목록](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK 및 RCC 바인딩](./bindings-cck#rcc-realistic-car-controller) |

표에 없는 이름은 `nil`을 반환합니다. `CVR.Network`도 여기에 해당합니다. `BoundObjects` 항목에 모듈이 필요한 경우(예를 들어 `AudioSource`를 바인딩한 경우) 게임이 해당 모듈을 자동으로 불러옵니다. 그 모듈의 정적 멤버와 생성자에 접근하려면 `require`를 호출해야 합니다.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## 헬퍼 함수 [#helper-functions]

| 함수 | 설명 |
| --- | --- |
| `IsValid(object) : bool` | 반환값이 `false`인 경우는 `nil`, 파괴된 Unity 오브젝트, 더 이상 유효하지 않은 API 오브젝트입니다. 인스턴스를 나간 [플레이어](./player-api#player)가 그 예입니다. Unity 오브젝트에는 Unity의 널 검사를 사용합니다. |
| `typeof(object) : string` | 래퍼가 감싼 값의 전체 .NET 타입 이름을 반환합니다. 예를 들어 `"UnityEngine.Transform"`입니다. 파괴된 Unity 오브젝트나 유효하지 않은 API 오브젝트에는 `nil`을 반환합니다. |
| `cast(wrapper, typeName) : value` | `cast(component, "UnityEngine.Collider")`처럼 값을 다른 타입의 래퍼로 다시 감쌉니다. `typeName`에는 전체 타입 이름을 지정하세요. |
| `print(...)` | 게임 로그와 스크립트 콘솔에 `print: <text>`를 기록합니다. |

## 컨텍스트 플래그

| 전역 항목 | 설명 |
| --- | --- |
| `RunningOnClient` | 스크립트가 클라이언트에서 실행 중이면 `true`입니다. 현재는 항상 `true`입니다. |
| `RunningOnServer` | 스크립트가 서버에서 실행 중이면 `true`입니다. 현재는 항상 `false`입니다. |
| `RunningInAvatar` | 스크립트가 아바타에 붙어 있는지 나타냅니다. |
| `RunningInProp` | 스크립트가 프롭에 붙어 있는지 나타냅니다. |
| `RunningInWorld` | 스크립트가 월드에 있는지 나타냅니다. |
| `IsWornByMe` | 아바타를 착용한 플레이어에게는 `true`, 나머지에게는 `false`입니다. 아바타 밖에서는 `nil`입니다. |
| `IsSpawnedByMe` | 프롭을 소환한 플레이어에게는 `true`, 나머지에게는 `false`입니다. 프롭 밖에서는 `nil`입니다. |

## 스크립트 자체 오브젝트

| 전역 항목 | 설명 |
| --- | --- |
| `gameObject` | `CVRLuaClientBehaviour`가 붙어 있는 GameObject입니다. 범위는 `SELF`입니다. |
| `transform` | 해당 GameObject의 Transform입니다. |
| `name` | 컴포넌트의 이름입니다. |
| `Hash` | 스크립트 텍스트의 SHA-512 해시를 Base64로 인코딩한 값입니다. |
| `BoundObjects` | 에디터에서 컴포넌트의 Bound Objects에 지정한 항목을 담은 읽기 전용 테이블입니다. 지정한 이름을 키로 사용합니다. 아래 설명을 참고하세요. |
| [`Script`](./lua-behaviour) | 실행 중인 `CVRLuaClientBehaviour`입니다. 예를 들어 `Script.Destroy("done")`처럼 사용합니다. |
| [`Storage`](./storage) | 이 콘텐츠의 데이터를 로컬에 보존하는 저장소입니다. |

### Bound Objects

항목에는 GameObject, 컴포넌트, 머티리얼이나 텍스처 같은 다른 Unity 오브젝트를 지정할 수 있습니다. 이름이 비어 있으면 경고를 기록하고 항목을 건너뜁니다. 참조가 비어 있거나, 스크립트가 속한 콘텐츠 밖(예를 들어 내 아바타나 프롭 밖)을 가리키거나, 월드 밖에서 프리팹을 참조하거나, 해당 타입의 Lua 바인딩이 없으면 `nil`이 들어옵니다. 프리팹은 월드 스크립트에서만 바인딩할 수 있습니다. 어떤 경우에 해당하는지는 스크립트 로그에서 확인하세요.

## 게임 API

| 전역 항목 | 설명 | 예제 |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | 인스턴스에 있는 플레이어입니다. | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | 로컬 아바타와 스크립트가 속한 아바타입니다. | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | 현재 인스턴스입니다. | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | 인스턴스에 있는 프롭입니다. | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | 현재 월드입니다. | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | 런타임 기즈모입니다. | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## 표준 라이브러리 [#standard-library]

스크립트는 MoonSharp 핵심 모듈 중 기본 함수, 전역 상수, 테이블 반복자, 메타테이블, `string`, `table`, `math`, `coroutine`, `bit32`, 그리고 `os`의 시간 관련 함수를 사용할 수 있습니다. 로드 함수(`load`, `loadstring`, `dofile`), 오류 처리 함수(`pcall`, `xpcall`, `error`), `io`, 나머지 `os` 함수, `debug`, `json`은 로드되지 않습니다. 표준 `require` 대신 위에서 설명한 ChilloutVR 모듈 로더가 제공됩니다.
