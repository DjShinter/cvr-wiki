---
title: "제작자를 위한 보안 가이드"
description: "ChilloutVR Lua 스크립트의 위협 모델과 설계 원칙을 설명합니다. 클라이언트를 신뢰하지 말고, 범위를 최소화하고, 비밀 값을 넣지 마세요."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

모든 클라이언트는 스크립트를 평문으로 받아 플레이어가 제어하는 기기에서 실행합니다. 따라서 스크립트는 비밀을 지킬 수 없고 자신의 상태도 신뢰할 수 없습니다. 런타임은 스크립트가 샌드박스를 벗어나는 것은 막지만, 스크립트 설계로 인한 데이터 유출까지 막아 주지는 않습니다.

## 위협 모델

CVR은 클라이언트에서 [MoonSharp](https://moonsharp.org)로 Lua를 실행합니다. 접근 권한은 [실행 환경과 권한](/lua/api/context-and-permissions/)에 설명된 네 가지 기준에 따라 결정됩니다. 콘텐츠를 불러오는 모든 클라이언트에는 스크립트 전체가 전달됩니다. 모든 변수도 플레이어가 제어하는 메모리에 있으므로 플레이어가 값을 읽거나 바꿀 수 있고 스크립트 자체를 교체할 수도 있습니다. 현재 게임 빌드에는 Lua 네트워크 모듈도 없어 서로 다른 클라이언트의 스크립트끼리 통신할 수 없습니다.

스크립트를 설계할 때는 다음 원칙을 적용하세요.

1. 클라이언트를 신뢰하지 마세요. 입력, Animator 파라미터, 저장소 내용 등 클라이언트가 제공하는 값은 모두 조작할 수 있다고 가정하세요. [규칙 0](#rule-0-never-trust-the-client)에서 예를 살펴봅니다.
2. 유효 범위를 최소화하세요. 다른 스크립트에서 전역 변수를 읽을 수 있고, `CallGlobalFunction`으로 전역 함수를 호출할 수도 있으므로 `local`을 사용하세요. [규칙 1](#rule-1-scope)을 참고하세요.
3. 동작에 맞는 검사를 적용하세요. 외형 효과에는 검사가 필요 없지만, 가치 있는 것을 지급하는 동작에는 스크립트 외부의 신뢰할 수 있는 판정 기준이 필요합니다. 클라이언트에서 실행되는 Lua에는 그런 기준이 없습니다.

## 사용자 식별과 소유권

허용 목록을 만들거나 소유자에게만 동작을 허용할 때는 `Player.UserID`를 사용하세요. `Player.Username`의 사용자 이름은 바뀔 수 있고 서로 혼동하기도 쉽습니다.

아바타나 프롭에서 소유자 전용 로직을 실행하려면 전역 항목 `IsWornByMe`와 `IsSpawnedByMe`를 확인하세요. `SetFlight`, `Respawn`, `SwitchAvatar`, 저장소 쓰기 등 소유자 전용 API는 소유자가 아닌 플레이어가 호출하면 예외를 발생시킵니다. 각 클라이언트가 이 검사를 로컬에서 수행하므로 수정된 클라이언트는 검사를 건너뛸 수 있습니다.

## 데이터 저장

`Storage.Public`은 사용자가 편집할 수 있는 일반 JSON 파일입니다. `Storage.Private`는 암호화되지만 이 파일 역시 사용자의 기기에 저장됩니다. 쓰기는 로컬 플레이어가 콘텐츠를 소유할 때만 허용됩니다([저장소](/lua/api/storage/) 참고). 플레이어가 자기 파일을 삭제하거나 복사하거나 복원할 수 있으므로 어느 저장소의 데이터도 증거로 삼지 마세요.

## 스크립트에 넣으면 안 되는 내용

키, 토큰, 비밀번호 같은 비밀 값을 스크립트에 하드코딩하지 마세요. 콘텐츠 번들을 추출하면 누구나 읽을 수 있습니다. 난독화로도 막을 수 없습니다. 이유는 [규칙 0](#rule-0-never-trust-the-client)에서 확인하세요.

디버그 플래그, 숨겨 둔 테스트 모드, 다른 사람에 대한 주석처럼 공개되면 곤란한 내용도 빼세요.

## 적용할 수 있는 방법

플레이어가 올바른 코드를 입력했는지 확인하려면 해시를 사용하세요. 입력값의 해시를 저장해 둔 해시와 비교하면 코드 원문을 스크립트에 넣지 않아도 됩니다.

입력의 크기를 작게 유지하고 형식을 정해 두세요. 함수가 받는 데이터 형식이 적을수록 검사하기 쉽습니다.

호출 빈도도 제한하세요. 전역 함수는 다른 스크립트에서도 호출할 수 있으므로 비용이 큰 작업을 얼마나 자주 실행할 수 있는지 상한을 두세요.

## 규칙 0. 클라이언트를 신뢰하지 마세요

:::caution
작정한 공격자는 자신의 클라이언트를 수정할 수 있습니다. 누구나 클라이언트에서 실행되는 스크립트를 읽고 수정할 수 있다고 가정하세요.
:::

키패드로 문을 여는 방식이 대표적인 예입니다.

### 피해야 할 방법

가장 단순한 구현은 비밀번호를 스크립트에 상수로 넣는 것입니다.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key, for example through Script.CallGlobalFunction("Receive", "7")
function Receive(key)
    local t = BoundObjects.Text
    if key == "C" then
        t.text = ""
        BoundObjects.DoorHandle.enabled = false
        return
    end
    if key == "E" and t.text == KEYCODE then
        BoundObjects.DoorHandle.enabled = true
        t.text = ""
        return
    end
    t.text = t.text .. key
end
```

콘텐츠를 추출하는 사람은 누구나 `KEYCODE`를 읽을 수 있습니다.

### 상수를 난독화하는 방법

긴 산술식으로 `1234`를 만드는 식으로 상수를 난독화하면 더 안전해 보일 수 있습니다. 하지만 스크립트를 수정할 수 있는 플레이어는 그 식 뒤에 한 줄만 추가하면 됩니다.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

암호화에도 같은 문제가 있습니다. 암호화 키도 스크립트에 들어 있어야 하기 때문입니다.

### 해시 비교하기

비밀번호의 암호학적 해시를 저장한 뒤, 입력값도 해시로 변환해 비교하세요. `require`는 CVR 모듈만 불러올 수 있으므로 [plc](https://github.com/philanc/plc/tree/master)의 해시 모듈처럼 순수 Lua로 작성된 해시 라이브러리를 스크립트에 붙여 넣어야 합니다.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

이렇게 하면 스크립트를 읽는 사람에게 비밀번호 원문이 드러나지 않습니다. 수정된 클라이언트는 검사를 건너뛰고 로컬에서 문을 열 수 있으므로 가치 있는 대상을 클라이언트의 검사만으로 보호하지 마세요.

## 규칙 1. 유효 범위

[Lua Behaviour](/lua/api/lua-behaviour/)에 설명된 것처럼 다른 스크립트는 전역 함수를 호출하고 전역 변수를 읽을 수 있습니다. 스크립트 내부에서만 쓰는 함수와 변수는 `local`로 선언하세요.

```lua
-- Any script that has a reference to this behaviour can call this:
function IncrementMoney(amount)
    money = money + amount
end

-- Only code in this file can call this:
local function SaferIncrementMoney(amount)
    money = money + amount
end
```

함수와 변수의 유효 범위는 필요한 만큼만 넓게 잡으세요.
