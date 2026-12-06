---
title: "Lua 스크립트 컴포넌트"
description: "전역 항목 Script(CVRLuaClientBehaviour)의 멤버를 사용해 스크립트를 식별하거나 중단하고, 다른 스크립트의 전역 값을 읽거나 전역 함수를 호출하는 방법입니다."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

전역 항목 `Script`는 현재 스크립트를 실행하는 `CVRLuaClientBehaviour` 컴포넌트 자체를 가리킵니다. 이 컴포넌트의 메서드로 스크립트를 중단하거나(`Crash`, `Destroy`) 실행 위치를 확인할 수 있으며(`GetPath`, `GetOwnerID`, `GetObjectID`), 다른 스크립트의 참조가 있으면 그 스크립트의 전역 값을 읽거나 전역 함수를 호출할 수도 있습니다.

## 스크립트 컴포넌트 참조 [#getting-a-behaviour]

`Script`로는 현재 스크립트의 컴포넌트에 접근합니다. 다른 스크립트에 접근하려면 해당 `CVRLuaClientBehaviour` 컴포넌트를 `BoundObjects`에 바인딩하거나 접근 권한이 있는 GameObject에서 `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")`를 호출합니다. 어느 방식으로 가져오든 제공되는 멤버는 같습니다.

컴포넌트 공통 멤버인 `gameObject`, `transform`, `name`, `tag`, `enabled`(스크립트와 같은 콘텐츠에 속한 컴포넌트에서만 변경 가능), `isActiveAndEnabled`, `CompareTag`와 `GetComponent*` 계열도 사용할 수 있습니다.

## 속성 [#properties]

| 이름 | 설명 |
| --- | --- |
| `Hash : string` | 스크립트 텍스트에서 계산한 SHA-512 해시를 Base64로 인코딩한 값 |
| `HashBytes : byte[]` | 동일한 해시의 바이트 배열 |
| `TypeLabel : string` | `"Client Lua"` |
| `ScriptName : string` | 스크립트 에셋 이름 |
| `PathArray : string[]` | 계층 구조에서 이 컴포넌트까지의 경로를 구간별로 담은 배열 |
| `IsScriptInitialized : bool` | 스크립트 초기화 완료 여부 |
| `Globals : Table` | 해당 스크립트의 전역 테이블 |

## 메서드 [#methods]

| 메서드 | 설명 |
| --- | --- |
| `Crash(string message) : void` | `message`를 오류 로그에 기록하고 오류 팝업을 띄운 뒤, 컴포넌트를 비활성화하고 인터프리터를 해제합니다. 컴포넌트 자체는 GameObject에 남습니다. |
| `Destroy(string message) : void` | `Crash`와 같은 처리를 한 뒤 GameObject에서 컴포넌트까지 제거합니다. |
| `GetPath() : string` | `/`로 시작하며 `PathArray`의 각 구간을 `/`로 이어 붙인 경로 |
| `GetOwnerID() : string` | 아바타 착용자 또는 프롭을 소환한 플레이어의 사용자 ID를 반환하며, 월드에서는 `"SYSTEM"`을 반환합니다. |
| `GetObjectID() : string` | 스크립트가 속한 콘텐츠(아바타, 프롭, 월드)의 에셋 ID |
| `CallGlobalFunction(string name, ...) : value` | `name`으로 지정한 전역 함수에 인수를 원하는 만큼 넘겨 호출하고 그 결과를 반환합니다. `Start`, `Update`, `OnTriggerEnter` 같은 이벤트 함수 이름을 넘기면 호출이 거부되고 오류가 발생합니다. |
| `GetGlobalBoolean(string name) : bool?` | 지정한 전역 값을 불리언으로 반환하며, 스크립트가 실행 중이 아니면 `nil`을 반환합니다. |
| `GetGlobalNumber(string name) : number?` | 지정한 전역 값을 숫자로 반환합니다. |
| `GetGlobalString(string name) : string?` | 지정한 전역 값을 문자열로 반환합니다. |
| `GetGlobalTable(string name) : table?` | 지정한 전역 항목의 테이블을 읽기 전용으로 반환합니다. |

이 방식으로 접근할 수 있는 대상은 전역 항목뿐입니다. `local`로 선언한 함수는 다른 스크립트에서 호출할 수 없고 변수도 읽을 수 없으므로, 스크립트의 내부 구현을 외부에 노출하지 않는 데 주로 이 선언을 사용합니다. 관련 원칙은 [보안](../security#rule-1-scope)에 나와 있습니다.

## 예제 [#example]

```lua
-- Caller: OtherScript is a CVRLuaClientBehaviour bound in BoundObjects
function OnMouseDown()
    BoundObjects.OtherScript.CallGlobalFunction("OnClicked", Script.Hash)
end
```

```lua
-- Receiver
function OnClicked(senderHash)
    print("Clicked by script " .. senderHash)
end
```
