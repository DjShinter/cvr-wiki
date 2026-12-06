---
title: "Lua 스크립트 제작자를 위한 보안 가이드"
description: "ChilloutVR Lua의 위협 모델과 스크립트 설계 원칙을 다룹니다. 클라이언트를 신뢰하지 않고, 유효 범위를 최소화하며, 비밀 정보는 배포하는 스크립트에 넣지 않습니다."
tags: [lua, security]
sourceHash: "597a856c13e2"
---

모든 클라이언트가 스크립트를 평문으로 받아 플레이어가 제어하는 기기에서 실행하므로, 스크립트 안에 비밀을 숨길 수 없으며 스크립트의 내부 상태도 신뢰할 수 없습니다. 런타임은 스크립트가 샌드박스를 벗어나지 못하게 하지만, 스크립트 설계에서 비롯되는 데이터 유출까지 막을 수는 없습니다.

## 위협 모델 [#threat-model]

CVR은 클라이언트에서 [MoonSharp](https://moonsharp.org)로 Lua를 실행하며, [컨텍스트와 권한](/lua/api/context-and-permissions/)에 설명된 네 가지 기준에 따라 접근을 제한합니다. 콘텐츠를 로드하는 모든 클라이언트는 스크립트 전체를 받으며, 모든 변수는 플레이어가 제어하는 메모리에 놓입니다. 따라서 플레이어는 변수 값을 읽거나 바꿀 수 있고 스크립트 자체를 통째로 교체할 수도 있습니다. 현재 게임 빌드에는 Lua 네트워크 모듈도 없으므로 서로 다른 클라이언트의 스크립트끼리 통신하는 경로를 대안으로 사용할 수 없습니다.

이러한 실행 환경에서는 다음 원칙에 따라 스크립트를 설계합니다.

1. 클라이언트가 보내는 입력, Animator 파라미터, 저장소 내용 등은 모두 위조할 수 있으므로 신뢰하지 않습니다. 구체적인 예는 [규칙 0](#rule-0-never-trust-the-client)에 나와 있습니다.
2. 다른 스크립트에서 전역 변수를 읽거나 `CallGlobalFunction`으로 전역 함수를 호출할 수 있으므로, `local`을 사용해 유효 범위를 필요한 만큼으로 제한합니다. 자세한 내용은 [규칙 1](#rule-1-scope)에 나와 있습니다.
3. 동작에 맞춰 검사 수준을 정합니다. 외형만 바꾸는 효과에는 검사가 필요 없지만, 가치 있는 것을 지급하려면 스크립트 외부에서 판정에 쓸 신뢰할 만한 정보를 얻어야 합니다. 클라이언트에서 실행되는 Lua에는 그런 정보를 얻을 곳이 없습니다.

## 사용자 식별 및 소유권 확인 [#identity-and-ownership]

사용자가 허용 목록에 있는지 확인하거나 특정 동작을 소유자에게만 허용할 때는 `Player.UserID`로 사용자를 식별합니다. `Player.Username`으로 얻는 사용자 이름은 바뀔 수 있고 다른 이름과 혼동하기도 쉽습니다.

아바타나 프롭에서 소유자에게만 허용할 로직이 있다면 전역 항목 `IsWornByMe`와 `IsSpawnedByMe`를 확인합니다. `SetFlight`, `Respawn`, `SwitchAvatar`, 저장소 쓰기 같은 소유자 전용 API에서는 소유자가 아닌 플레이어가 호출할 경우 이미 예외가 발생하도록 되어 있습니다. 다만 이 검사는 각 클라이언트에서 이루어지므로, 수정된 클라이언트는 검사를 건너뛸 수 있습니다.

## 데이터 저장 [#persistence]

`Storage.Public`은 사용자가 직접 편집할 수 있는 일반 JSON 파일이며, `Storage.Private`는 암호화되지만 마찬가지로 사용자 기기에 저장됩니다. 데이터를 쓰려면 로컬 플레이어가 해당 콘텐츠를 소유해야 합니다. 이 제한은 [저장소](/lua/api/storage/)에 설명되어 있습니다. 플레이어는 파일을 삭제하거나 복사하거나 복원할 수 있으므로 어느 쪽 저장소의 데이터도 증거로 삼지 않습니다.

## 스크립트에 넣지 않을 정보 [#what-never-goes-in-a-script]

콘텐츠 번들을 추출하면 누구나 읽을 수 있으므로 키, 토큰, 비밀번호 같은 비밀 정보는 스크립트에 하드코딩하지 않습니다. 난독화해도 비밀을 지킬 수 없는 이유는 [규칙 0](#rule-0-never-trust-the-client)에 나와 있습니다.

디버그 플래그나 숨겨 둔 테스트 모드, 다른 사람에 관한 주석처럼 유출되면 곤란할 내용도 스크립트에서 제외합니다.

## 클라이언트에서 적용할 수 있는 보호 조치 [#what-does-work]

입력값에서 계산한 해시를 저장해 둔 해시와 비교하면, 코드 원문을 스크립트에 넣지 않고도 플레이어가 올바른 코드를 입력했는지 확인할 수 있습니다.

입력값의 크기는 작게 유지하고 형식은 미리 정해 둡니다. 함수가 받을 수 있는 데이터 형식이 적을수록 입력값을 검사하기 쉽습니다.

다른 스크립트에서도 모든 전역 함수를 호출할 수 있으므로, 처리 비용이 큰 작업에는 실행 빈도 제한도 둡니다.

## 규칙 0. 신뢰할 수 없는 클라이언트 [#rule-0-never-trust-the-client]

:::caution
공격자가 마음먹으면 자신이 사용하는 클라이언트를 수정할 수 있습니다. 따라서 클라이언트에서 실행되는 스크립트는 누구나 읽고 수정할 수 있다고 가정합니다.
:::

키패드에 코드를 입력해 문을 여는 기능이 대표적인 예입니다.

### 평문 상수의 문제점 [#the-wrong-way]

이 기능을 가장 단순하게 구현하면 키패드 코드를 스크립트에 상수로 넣게 됩니다.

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

이 경우에는 콘텐츠를 추출하기만 하면 누구나 `KEYCODE`의 값을 읽을 수 있습니다.

### 상수 난독화의 한계 [#slightly-less-wrong]

여러 산술 연산을 이어 붙여 `1234`를 얻는 식으로 상수를 난독화하면 더 안전해 보이지만, 스크립트를 수정할 수 있는 플레이어는 난독화한 식 바로 뒤에 한 줄만 추가해도 값을 읽을 수 있습니다.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

암호화하더라도 키가 스크립트 안에 있어야 하므로 같은 문제가 생깁니다.

### 해시 비교를 통한 입력 확인 [#better-compare-hashes]

키패드 코드의 암호학적 해시를 저장해 두고, 입력값에서도 해시를 계산해 둘을 비교합니다. `require`로는 CVR 모듈만 불러올 수 있으므로 [plc](https://github.com/philanc/plc/tree/master)의 해시 모듈처럼 순수 Lua로 작성된 해시 라이브러리의 코드를 스크립트에 직접 붙여 넣어야 합니다.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

이 방식은 스크립트를 읽더라도 키패드 코드 자체가 드러나지 않게 합니다. 다만 수정된 클라이언트는 검사를 건너뛰고 로컬에서 문을 열 수 있으므로, 가치 있는 대상을 보호할 때는 클라이언트 측 검사에만 의존하지 않습니다.

## 규칙 1. 유효 범위 [#rule-1-scope]

[Lua 스크립트 컴포넌트](/lua/api/lua-behaviour/)에 설명되어 있듯이, 다른 스크립트에서 전역 함수를 호출하거나 전역 변수를 읽을 수 있으므로 스크립트 안에만 두어야 하는 함수와 변수는 `local`로 선언합니다.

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

함수와 변수를 선언할 때마다 실제로 쓰이는 곳까지만 유효 범위를 잡습니다.
