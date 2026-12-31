---
title: "Lua 스크립트 컴포넌트"
description: "전역 항목 Script(CVRLuaClientBehaviour)의 멤버로 스크립트를 식별하고 중단하거나 다른 스크립트의 전역 값을 읽고 전역 함수를 호출하는 방법입니다."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "2b20db67a9ba"
---

전역 항목 `Script`는 실행 중인 `CVR Lua ClientBehaviour` 컴포넌트 자체입니다. 이 항목을 통해 스크립트를 중단하거나(`Crash`, `Destroy`) 실행 위치를 확인할 수 있으며(`GetPath`, `GetOwnerID`, `GetObjectID`), 참조를 확보한 다른 스크립트의 전역 값을 읽거나 전역 함수를 호출할 수도 있습니다. Lua에는 자체 메시지 전달 기능이 없으므로 이 마지막 기능을 통해 스크립트끼리 통신합니다.

## 스크립트 컴포넌트 참조 [#getting-a-behaviour]

`Script`는 현재 스크립트의 컴포넌트를 가리킵니다. 다른 스크립트에 접근하려면 해당 `CVR Lua ClientBehaviour` 컴포넌트를 [Bound Objects](./globals#bound-objects)에 바인딩하거나(C 버튼으로 GameObject 자체 대신 컴포넌트를 선택합니다), GameObject에서 `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")`를 호출해 가져옵니다. 두 방식 모두 같은 멤버를 제공합니다.

아래에서 설명하는 멤버 외에도 컴포넌트 공통 멤버인 `gameObject`, `transform`, `name`, `tag`, `enabled`(같은 콘텐츠 안에 있는 스크립트 컴포넌트에서만 설정 가능), `isActiveAndEnabled`, `CompareTag`, `GetComponent` 계열을 사용할 수 있습니다.

## 속성 [#properties]

| 이름 | 설명 |
| --- | --- |
| `Hash : string` | 스크립트 텍스트의 SHA-512 해시를 Base64로 인코딩한 값 |
| `HashBytes : byte[]` | 동일한 해시를 바이트 배열로 표현한 값 |
| `TypeLabel : string` | `"Client Lua"` |
| `ScriptName : string` | Lua 콘솔에 표시되는 스크립트 에셋 이름 |
| `PathArray : string[]` | 씬의 최상위 오브젝트 바로 아래부터 스크립트 컴포넌트가 붙은 GameObject까지 경로상의 GameObject 이름을 담은 배열입니다. 최상위 오브젝트 자체는 포함하지 않습니다. 프롭의 경로는 프롭의 루트 오브젝트(`CVR Spawnable`이 붙은 오브젝트)부터 시작합니다. 아바타의 경로는 아바타 루트보다 상위에 있는 게임 자체의 오브젝트(원격 플레이어의 경우 `[PlayerAvatar]`)부터 시작하고 이어서 아바타 루트가 나옵니다. 컴포넌트가 최상위 오브젝트에 붙어 있으면 해당 GameObject의 이름만 들어 있습니다. |
| `IsScriptInitialized : bool` | 스크립트 로드 완료 여부 |
| `Globals : Table` | 스크립트의 전역 테이블 |

## 메서드 [#methods]

| 메서드 | 설명 |
| --- | --- |
| `Crash(string message) : void` | `message`를 오류로 기록하고 스크립트를 중단합니다. 컴포넌트가 비활성화되고 이후 이벤트가 호출되지 않습니다. 컴포넌트 자체는 GameObject에 남습니다. 플레이어에게 메시지가 표시되지 않으며 오류는 로그와 Lua 콘솔에서 확인할 수 있습니다. |
| `Destroy(string message) : void` | `Crash`와 동일하게 처리한 뒤 컴포넌트를 제거합니다. |
| `GetPath() : string` | `/` 뒤에 `PathArray`의 각 항목을 `/`로 연결한 경로 |
| `GetOwnerID() : string` | 아바타 착용자 또는 프롭을 소환한 플레이어의 사용자 ID입니다. 월드에서는 `"SYSTEM"`을 반환합니다. |
| `GetObjectID() : string` | 스크립트가 속한 아바타, 프롭 또는 월드의 에셋 ID |
| `CallGlobalFunction(string name, ...) : value` | 해당 스크립트에서 `name`으로 지정한 전역 함수에 인수를 원하는 만큼 전달해 호출하고 결과를 반환합니다. 아래에서 자세히 설명합니다. |
| `GetGlobalBoolean(string name) : bool?` | 전역 값을 불리언으로 반환합니다. 스크립트가 실행 중이 아니면 `nil`을 반환합니다. |
| `GetGlobalNumber(string name) : number?` | 전역 값을 숫자로 반환합니다. 스크립트가 실행 중이 아니면 `nil`을 반환합니다. |
| `GetGlobalString(string name) : string?` | 전역 값을 문자열로 반환합니다. 스크립트가 실행 중이 아니면 `nil`을 반환합니다. |
| `GetGlobalTable(string name) : table?` | 전역 항목의 테이블을 읽기 전용으로 반환합니다. 스크립트가 실행 중이 아니면 `nil`을 반환합니다. |

`Crash`와 `Destroy`는 Bound Objects에 필요한 항목이 빠졌거나 잘못된 콘텐츠 타입에서 실행되는 등 스크립트가 정상적으로 동작할 수 없는 상황에 유용합니다. 메시지를 지정하지 않으면 `Crash`는 `The Lua Script called the Crash(msg) function.`을, `Destroy`는 `The Lua Script called the $Destroy`를 로그에 기록합니다. 스크립트는 콘텐츠를 다시 로드할 때까지 중단 상태를 유지합니다.

## 다른 스크립트의 함수 호출 [#calling-another-script]

`CallGlobalFunction`은 다른 스크립트의 함수를 즉시 실행하고 해당 함수의 반환값을 반환합니다. 두 스크립트는 같은 클라이언트에서 실행되며 다른 플레이어에게는 아무것도 전송되지 않습니다. 다음 규칙이 적용됩니다.

| 상황 | 동작 |
| --- | --- |
| 대상 스크립트에 해당 이름의 전역 함수가 없는 경우 | 아무 코드도 실행하지 않고 `nil`을 반환합니다. |
| 대상 스크립트가 중단된 경우 | 아무 코드도 실행하지 않고 `nil`을 반환합니다. |
| 함수에서 오류가 발생하거나 실행 시간이 1초를 넘긴 경우 | 이벤트에서 오류가 발생한 것과 동일하게 대상 스크립트가 중단됩니다. 호출한 스크립트는 `nil`을 반환받고 계속 실행됩니다. |
| `name`이 대상 스크립트의 이벤트 함수 이름인 경우(`Start`, `Update`, `OnTriggerEnter` 등) | 호출이 거부되며 대상 스크립트가 `... is a Game Event function, and can't be manually called!` 오류와 함께 중단됩니다. |

이 방식으로는 전역 항목에만 접근할 수 있습니다. 다른 스크립트는 `local`로 선언한 함수를 호출하거나 변수를 읽을 수 없으므로 이 선언은 스크립트의 내부 상태와 구현을 보호하는 주된 수단입니다. 다른 아바타, 프롭, 월드에 있는 스크립트를 포함해 해당 컴포넌트의 참조를 얻은 스크립트라면 누구나 전역 함수를 호출하거나 `Globals`를 통해 전역 값을 읽을 수 있으며, `Crash`로 스크립트를 중단하거나 `Destroy`로 컴포넌트를 제거할 수도 있습니다. 이러한 호출은 호출자의 콘텐츠 내부로 제한되지 않으므로 전달받은 인수를 검사하고 외부에 공개하지 않을 상태는 `local` 변수에 저장합니다([보안](../security#rule-1-scope) 참조).

## 예제 [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    local other = BoundObjects.OtherScript
    if not IsValid(other) then return end
    other.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```

[스크립트에 커스텀 이벤트 보내기](../examples/sending-events-to-a-script) 예제에서 설정 과정을 단계별로 설명합니다.
