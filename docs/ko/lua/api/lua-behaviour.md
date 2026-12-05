---
title: "Lua Behaviour"
description: "전역 항목 Script(CVRLuaClientBehaviour)의 멤버로 스크립트를 식별하거나 중단하고 다른 스크립트의 전역 값을 읽거나 전역 함수를 호출하는 방법을 설명합니다."
tags: [lua, api]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "a2888ed76398"
---

전역 항목 `Script`는 스크립트를 실행 중인 `CVRLuaClientBehaviour`입니다. 이 오브젝트로 스크립트를 중단하거나(`Crash`, `Destroy`), 실행 위치를 확인할 수 있습니다(`GetPath`, `GetOwnerID`, `GetObjectID`). 다른 스크립트의 참조를 가지고 있다면 그 스크립트의 전역 값을 읽거나 전역 함수를 호출할 수도 있습니다.

## 컴포넌트 가져오기

`Script`는 현재 스크립트의 컴포넌트입니다. 다른 스크립트에 접근하려면 해당 `CVRLuaClientBehaviour` 컴포넌트를 `BoundObjects`에 바인딩하거나, 접근할 수 있는 GameObject에서 `GetComponent("ABI.CCK.Components.CVRLuaClientBehaviour")`를 호출하세요. 어느 쪽이든 같은 멤버를 사용할 수 있습니다.

이 컴포넌트에는 공통 컴포넌트 멤버인 `gameObject`, `transform`, `name`, `tag`, `enabled`(자기 콘텐츠에 속한 컴포넌트에서만 변경 가능), `isActiveAndEnabled`, `CompareTag`, `GetComponent*` 계열도 있습니다.

## 속성

| 이름 | 설명 |
| --- | --- |
| `Hash : string` | 스크립트 텍스트의 SHA-512 해시를 Base64로 인코딩한 값입니다. |
| `HashBytes : byte[]` | 같은 해시를 바이트 배열로 반환합니다. |
| `TypeLabel : string` | `"Client Lua"`입니다. |
| `ScriptName : string` | 스크립트 에셋의 이름입니다. |
| `PathArray : string[]` | 계층 구조에서 이 컴포넌트까지의 경로를 구간별로 나눈 배열입니다. |
| `IsScriptInitialized : bool` | 스크립트 초기화가 끝났는지 나타냅니다. |
| `Globals : Table` | 스크립트의 전역 테이블입니다. |

## 메서드

| 메서드 | 설명 |
| --- | --- |
| `Crash(string message) : void` | `message`를 오류로 기록하고 오류 팝업을 표시한 뒤 컴포넌트를 비활성화하고 인터프리터를 해제합니다. 컴포넌트는 GameObject에 그대로 남습니다. |
| `Destroy(string message) : void` | `Crash`와 같은 처리를 한 뒤 컴포넌트를 제거합니다. |
| `GetPath() : string` | 맨 앞에 `/`를 붙이고 `PathArray`의 요소를 `/`로 연결한 경로입니다. |
| `GetOwnerID() : string` | 아바타를 착용했거나 프롭을 소환한 플레이어의 사용자 ID입니다. 월드에서는 `"SYSTEM"`입니다. |
| `GetObjectID() : string` | 스크립트가 속한 아바타, 프롭 또는 월드의 에셋 ID입니다. |
| `CallGlobalFunction(string name, ...) : value` | 전역 함수 `name`을 원하는 개수의 인수로 호출하고 결과를 반환합니다. 이벤트 함수 이름(`Start`, `Update`, `OnTriggerEnter` 등)을 넘기면 오류가 발생합니다. |
| `GetGlobalBoolean(string name) : bool?` | 전역 값을 불리언으로 반환합니다. 스크립트가 실행 중이 아니면 `nil`을 반환합니다. |
| `GetGlobalNumber(string name) : number?` | 전역 값을 숫자로 반환합니다. |
| `GetGlobalString(string name) : string?` | 전역 값을 문자열로 반환합니다. |
| `GetGlobalTable(string name) : table?` | 전역 테이블을 읽기 전용으로 반환합니다. |

이 방식으로는 전역 항목에만 접근할 수 있습니다. `local`로 선언한 함수와 변수에는 다른 스크립트가 접근할 수 없으므로 스크립트의 내부 구현을 숨길 때 사용하세요. 자세한 내용은 [보안](../security#rule-1-scope)을 참고하세요.

## 예제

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
