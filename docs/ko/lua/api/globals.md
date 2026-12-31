---
title: "전역 항목"
description: "ChilloutVR Lua 스크립트에 기본 제공되는 전역 항목인 require, 헬퍼 함수, 컨텍스트 플래그, 스크립트 자체의 오브젝트, Bound Objects, 게임 API 및 표준 라이브러리를 설명합니다."
tags: [lua, api, globals]
source: "ABI.Scripting.CVRSTL.Client.LuaScriptFactory (Assembly-CSharp.dll)"
sourceHash: "abab6e93d630"
---

모든 스크립트에는 같은 전역 항목이 기본으로 제공됩니다. `require`, 헬퍼 함수 `cast`, `typeof`, `IsValid`, 스크립트의 실행 위치를 나타내는 플래그, 스크립트 자체의 `gameObject`, `transform`, `BoundObjects`, `Script`, 로컬 데이터 저장을 위한 `Storage`, 게임 API 오브젝트 여섯 개가 제공됩니다. 별도로 변수를 선언할 때 이 이름들을 재사용하지 않습니다. 그 밖의 항목은 `require(...)`로 불러옵니다.

## 모듈 [#modules]

`require(moduleName)`은 모듈을 불러와 반환합니다. 같은 이름으로 다시 호출하면 동일한 모듈을 반환합니다.

| 모듈 이름 | 제공 항목 | 관련 문서 |
| --- | --- | --- |
| `System` | `System.ValueType` | [바인딩 목록](./bindings#system) |
| `UnityEngine` | Unity 핵심 타입, 수학 구조체, 물리, 렌더링, 오디오, 파티클 | [UnityEngine 바인딩](./bindings-unityengine) |
| `UnityEngine.AI` | `NavMesh`, `NavMeshAgent` 및 관련 타입 | [UnityEngine 바인딩](./bindings-unityengine#unityengineai) |
| `UnityEngine.UI` | uGUI 컴포넌트 | [UnityEngine 바인딩](./bindings-unityengine#unityengineui) |
| `CVR` | `CVRLayers`, `CVRContentType`, `CVRHand`, `ControllerRay` | [바인딩 목록](./bindings#cvr) |
| `CVR.CCK` | CCK 컴포넌트 및 관련 열거형 | [CCK 및 RCC 바인딩](./bindings-cck) |
| `TextMeshPro` | `TMP_Text`, `TextMeshPro`, `TextMeshProUGUI` | [바인딩 목록](./bindings#textmeshpro) |
| `RCC` | Realistic Car Controller | [CCK 및 RCC 바인딩](./bindings-cck#rcc-realistic-car-controller) |

표에 없는 이름은 모두 `nil`을 반환하며, `CVR.Network`와 로드되지 않은 모든 Lua 표준 라이브러리도 이에 해당합니다. `BoundObjects`에 등록한 항목에 모듈이 필요하면(예를 들어 `AudioSource`를 바인딩한 경우) 게임이 모듈을 자동으로 불러옵니다. 다만 모듈의 정적 멤버, 열거형, 생성자에 접근하려면 `require`를 호출해야 합니다.

```lua
UnityEngine = require("UnityEngine")
CCK = require("CVR.CCK")

local coolVector = UnityEngine.NewVector3(1, 2, 3)
```

## 헬퍼 함수 [#helper-functions]

| 함수 | 설명 |
| --- | --- |
| `IsValid(object) : bool` | `nil`, 파괴된 Unity 오브젝트, 인스턴스를 떠난 [플레이어](./player-api#player)처럼 더 이상 유효하지 않은 API 오브젝트에 대해 `false`를 반환합니다. 이전에 저장해 둔 오브젝트를 사용하기 전에 이 함수로 유효성을 검사합니다. |
| `typeof(object) : string` | 값의 전체 타입 이름을 반환합니다. 예를 들어 `"UnityEngine.Transform"`을 반환합니다. 파괴된 Unity 오브젝트나 유효하지 않은 API 오브젝트에는 `nil`을 반환합니다. |
| `cast(object, typeName) : value` | `cast(component, "UnityEngine.Collider")`처럼 같은 오브젝트를 다른 타입으로 변환하여 반환합니다. `typeName`은 전체 타입 이름입니다. |
| `print(...)` | 스크립트 로그에 `print: <text>`를 기록합니다(아래 설명 참조). 줄바꿈과 그 밖의 제어 문자가 제거되므로 `print` 호출마다 한 줄씩 기록됩니다. |
| `error(message)`, `assert(value, message)` | Lua 오류를 발생시킵니다. 스크립트에서 오류를 잡을 수 없으므로 이벤트 안에서 오류가 발생하면 스크립트가 중단됩니다. 자세한 동작은 [이벤트](./events#when-something-goes-wrong)에 나와 있습니다. |

`print` 출력, 게임에서 발생한 경고, 스크립트 오류는 두 곳에 기록됩니다. 게임의 `Player.log`에서는 각 줄이 `[Lua]`, 스크립트가 붙은 오브젝트의 경로와 이름으로 시작합니다. 게임의 메인 메뉴에 있는 Lua 콘솔에는 실행 중인 모든 스크립트가 스크립트 에셋 이름으로 표시됩니다. `Player.log`의 위치는 [게임 로그](/logs/)에 나와 있습니다.

## 컨텍스트 플래그 [#context-flags]

| 전역 항목 | 설명 |
| --- | --- |
| `RunningOnClient` | 클라이언트에서 실행되는 스크립트에서는 `true`입니다. 현재는 항상 `true`입니다. |
| `RunningOnServer` | 서버에서 실행되는 스크립트에서는 `true`입니다. 현재는 항상 `false`입니다. |
| `RunningInAvatar` | 스크립트가 아바타에 있는지 나타냅니다. |
| `RunningInProp` | 스크립트가 프롭에 있는지 나타냅니다. |
| `RunningInWorld` | 스크립트가 월드에 있는지 나타냅니다. |
| `IsWornByMe` | 아바타에서는 착용자에게 `true`, 다른 모든 플레이어에게 `false`입니다. 아바타 외부에서는 `nil`입니다. |
| `IsSpawnedByMe` | 프롭에서는 소환한 플레이어에게 `true`, 다른 모든 플레이어에게 `false`입니다. 프롭 외부에서는 `nil`입니다. |

컴포넌트의 실행 옵션이 켜져 있으면(기본값) 아바타 착용자나 프롭을 소환한 플레이어만 스크립트를 실행하므로 각각 `IsWornByMe`와 `IsSpawnedByMe`는 항상 `true`입니다. 실행 옵션을 끄면 이 플래그로 실행 주체를 구분할 수 있습니다. 옵션의 동작은 [컨텍스트와 권한](./context-and-permissions#which-players-run-your-script)에 나와 있습니다.

## 스크립트 자체의 오브젝트 [#the-scripts-own-objects]

| 전역 항목 | 설명 |
| --- | --- |
| `gameObject` | `CVR Lua ClientBehaviour`가 붙은 GameObject입니다. 스크립트가 속한 콘텐츠의 일부이므로 변경할 수 있습니다. |
| `transform` | 해당 GameObject의 트랜스폼 |
| `name` | GameObject의 이름 |
| `Hash` | 스크립트 텍스트의 SHA-512 해시를 Base64로 인코딩한 값 |
| `BoundObjects` | 컴포넌트의 Bound Objects 설정을 담은 읽기 전용 테이블로, 지정한 이름을 키로 사용합니다. 아래에서 자세히 설명합니다. |
| [`Script`](./lua-behaviour) | 실행 중인 `CVRLuaClientBehaviour`입니다. 예를 들어 `Script.Destroy("done")`을 사용할 수 있습니다. |
| [`Storage`](./storage) | 스크립트가 속한 콘텐츠의 로컬 데이터 저장 기능 |

### Bound Objects [#bound-objects]

Bound Objects를 통해 스크립트가 같은 콘텐츠에 속한 다른 오브젝트에 접근할 수 있습니다. 컴포넌트에서 Add Bound Object를 누르고 왼쪽 열에 이름을 입력한 뒤 오른쪽 열에 오브젝트를 드래그합니다. GameObject 옆의 C 버튼을 누르면 GameObject 자체 대신 그 안의 컴포넌트를 선택할 수 있습니다. 스크립트에서는 `BoundObjects.<name>`으로 해당 항목에 접근합니다.

GameObject, 컴포넌트 또는 머티리얼, 텍스처, 오디오 클립 등 다른 Unity 오브젝트를 등록할 수 있습니다. 바인딩한 컴포넌트는 해당 컴포넌트 타입으로 전달되므로 렌더러의 멤버를 호출하려면 `MeshRenderer` 자체를 바인딩합니다. 같은 이름의 항목이 두 개면 마지막 항목이 사용됩니다.

일부 항목은 `nil`로 전달되며, 어떤 경우에 해당하는지 스크립트 로그에 기록됩니다.

| 경우 | 로그 내용 |
| --- | --- |
| 이름이 비어 있거나 공백으로만 이루어진 경우 | 경고를 남기고 해당 항목을 무시합니다. |
| 참조가 비어 있는 경우 | `Found a null reference assigned to BoundObjects.<name>` |
| GameObject 또는 컴포넌트가 스크립트가 속한 아바타나 프롭 밖에 있는 경우 | `You're probably trying to access something you shouldn't, like a prefab, or something outside of your avatar or prop.` |
| 프리팹을 지정했는데 월드 스크립트가 아닌 경우 | 월드 스크립트에서만 프리팹을 바인딩할 수 있습니다. 게임 로그에 건너뛴 프리팹이 기록됩니다. |
| Lua에서 지원하지 않는 오브젝트 타입인 경우 | `There are currently no bindings for <type>.` |

바인딩 누락으로 오류가 발생해 스크립트가 중단되지 않도록 항목을 사용하기 전에 검사합니다. 예를 들어 `if not BoundObjects.Door then return end`를 사용합니다.

## 게임 API [#game-apis]

| 전역 항목 | 설명 | 예제 |
| --- | --- | --- |
| [`PlayerAPI`](./player-api) | 인스턴스의 플레이어 | `PlayerAPI.LocalPlayer.Respawn()` |
| [`AvatarAPI`](./avatar-api) | 로컬 아바타와 스크립트가 속한 아바타 | `print(AvatarAPI.LocalAvatar.AvatarID)` |
| [`InstancesAPI`](./instances-api) | 현재 인스턴스 | `print(InstancesAPI.Ping)` |
| [`SpawnableAPI`](./spawnable-api) | 인스턴스의 프롭 | `print(#SpawnableAPI.AllSpawnables)` |
| [`WorldAPI`](./world-api) | 현재 월드 | `print(WorldAPI.CurrentWorld.WorldID)` |
| [`DebugAPI`](./debug-api) | 런타임 기즈모 | `DebugAPI.RuntimeGizmos.DrawSphere(pos, 0.1)` |

## 표준 라이브러리 [#standard-library]

스크립트는 Lua 5.2 인터프리터인 MoonSharp에서 실행되며 표준 라이브러리의 일부를 사용할 수 있습니다.

| 사용 가능한 항목 | 함수 |
| --- | --- |
| 기본 함수 | `print`, `type`, `tostring`, `tonumber`, `select`, `assert`, `error`, `collectgarbage`, `ipairs`, `pairs`, `next`, `unpack`, `pack` |
| 메타테이블 | `setmetatable`, `getmetatable`, `rawget`, `rawset`, `rawequal`, `rawlen` |
| 라이브러리 | `string`, `table`, `math`, `coroutine`, `bit32` |
| 시간 | `os.time`, `os.clock`, `os.date`, `os.difftime` |
| 상수 | `_G`, `_VERSION` |

`pcall`과 `xpcall`, 로드 함수(`load`, `loadstring`, `loadfile`, `dofile`), `io`, 나머지 `os` 함수, `debug`, `json`은 사용할 수 없습니다. 표준 `require` 대신 위에서 설명한 모듈 로더가 제공됩니다. `pcall`이 없어 오류를 잡을 수 없으므로 값을 사용하기 전에 `IsValid` 또는 `nil` 검사로 유효성을 확인합니다.
