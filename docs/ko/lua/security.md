---
title: "Lua 스크립트 제작자를 위한 보안 가이드"
description: "ChilloutVR Lua 스크립트의 위협 모델과 설계 규칙입니다. 클라이언트를 신뢰하지 않고 범위를 좁히며 비밀 정보를 배포하지 않습니다."
tags: [lua, security]
sourceHash: "12e5c9537102"
---

모든 클라이언트는 스크립트를 평문으로 받아 플레이어가 제어하는 기기에서 실행합니다. 따라서 스크립트 안에 비밀을 숨길 수 없으며 스크립트 자체의 상태도 신뢰할 수 없습니다. 게임은 스크립트의 파일 및 네트워크 접근을 막고 다른 사람의 콘텐츠에 대한 변경도 대부분 차단합니다. 스크립트는 자신이 속한 콘텐츠 밖의 오브젝트에 속성을 설정할 수 없으며, 상태를 변경하는 대부분의 메서드에도 같은 제한이 적용됩니다. 다만 `AudioSource` 재생, `Rigidbody`에 힘 가하기, `renderer.material`을 통한 머티리얼 변경, 다른 스크립트 호출이나 중지 등 일부 기능은 다른 콘텐츠에서도 작동합니다([규칙 1](#rule-1-scope) 참고). 설계상의 문제로 데이터가 유출되거나 신뢰할 수 없는 값을 신뢰하는 상황까지 게임이 막아 주지는 못합니다.

## 위협 모델 [#threat-model]

스크립트는 아바타, 프롭 또는 월드에 포함되어 배포되므로 콘텐츠를 로드하는 모든 클라이언트에 실행 여부와 상관없이 스크립트 전체가 전달됩니다. 모든 변수는 플레이어가 소유한 메모리에 있으므로 플레이어가 변수 값을 읽거나 바꿀 수 있고 스크립트 자체를 통째로 교체할 수도 있습니다. 현재 게임 빌드에는 Lua 네트워킹 기능이 없으므로 다른 클라이언트와 통신해 서로의 정보를 대조할 방법도 없습니다.

이 실행 환경에서는 세 가지 원칙을 따릅니다. 첫째, 클라이언트를 신뢰하지 않습니다. [규칙 0](#rule-0-never-trust-the-client)의 예처럼 클라이언트에서 전달하는 입력값, Animator 파라미터, 저장소 내용은 모두 위조할 수 있다고 가정합니다. 둘째, 유효 범위를 최소한으로 제한합니다. 다른 스크립트가 전역 변수에 접근하고 전역 함수를 호출할 수 있으므로 `local`을 사용합니다([규칙 1](#rule-1-scope) 참고). 셋째, 동작에 맞춰 검증 수준을 정합니다. 외형만 바꾸는 효과에는 검증이 필요 없지만 가치 있는 것을 지급하려면 스크립트 외부에 신뢰할 수 있는 판단 기준이 있어야 하며, 클라이언트에서 실행되는 Lua에는 그런 기준이 없습니다.

## 사용자 식별 및 소유권 확인 [#identity-and-ownership]

허용 목록을 만들거나 특정 동작을 소유자에게만 허용할 때는 `Player.UserID`를 사용하고 `Player.Username`은 사용하지 않습니다. 사용자 이름은 변경될 수 있고 다른 이름과 혼동하기도 쉽습니다.

아바타와 프롭에서 소유자 전용 로직을 실행하려면 컴포넌트의 실행 토글을 켜 두어 착용자나 소환한 플레이어만 스크립트를 실행하도록 합니다. 토글을 끈 경우에는 전역 항목인 `IsWornByMe`와 `IsSpawnedByMe`를 확인합니다. `SetFlight`, `Respawn`, `SwitchAvatar`, 저장소 쓰기 등 소유자 전용 호출은 다른 플레이어가 실행하면 이미 오류가 발생하도록 되어 있습니다([컨텍스트와 권한](/lua/api/context-and-permissions/) 참고). 각 클라이언트가 로컬에서 이 검사를 수행하므로 수정된 클라이언트는 검사를 건너뛸 수 있다는 점에 유의합니다.

## 데이터 저장 [#persistence]

`Storage.Public`은 사용자가 편집할 수 있는 일반 JSON 파일입니다. `Storage.Private`는 암호화되지만 마찬가지로 사용자의 컴퓨터에 저장됩니다. 로컬 플레이어가 콘텐츠를 소유한 경우에만 데이터를 쓸 수 있습니다([저장소](/lua/api/storage/) 참고). 플레이어는 자신의 파일을 삭제하거나 복사하거나 복원할 수 있으므로 어느 쪽 저장소의 데이터도 무엇인가를 입증하는 자료로 사용하지 않습니다.

## 스크립트에 넣지 않을 정보 [#what-never-goes-in-a-script]

콘텐츠 번들을 추출하면 누구나 읽을 수 있으므로 키, 토큰, 비밀번호와 같은 비밀 정보를 스크립트에 하드코딩해서는 안 됩니다. 난독화해도 소용없는 이유는 [규칙 0](#rule-0-never-trust-the-client)에 나와 있습니다.

디버그 플래그, 숨겨 둔 테스트 모드, 다른 사람에 관한 주석처럼 유출되면 곤란할 내용도 제외합니다.

## 클라이언트에서 적용할 수 있는 보호 조치 [#what-does-work]

플레이어가 올바른 코드를 입력했는지 확인할 때는 해시를 사용합니다. 입력값의 해시를 저장해 둔 해시와 비교하면 코드 자체는 스크립트에 나타나지 않습니다.

입력값의 크기를 작게 유지하고 형식을 미리 정해 둡니다. 함수에서 받는 데이터 형식이 적을수록 검증하기 쉽습니다.

호출 빈도에도 제한을 둡니다. 다른 스크립트에서 모든 전역 함수를 호출할 수 있으므로 처리 비용이 큰 작업의 실행 횟수를 제한합니다. 스크립트를 호출할 때마다 1초의 실행 시간 제한도 적용되며 이를 초과하면 스크립트가 중지됩니다. 따라서 호출자가 넘긴 입력을 순회하는 함수는 스크립트를 중지시키는 데 악용될 수 있습니다.

## 규칙 0. 신뢰할 수 없는 클라이언트 [#rule-0-never-trust-the-client]

:::caution
공격자가 마음먹으면 자신의 클라이언트를 수정할 수 있습니다. 항상 다른 사람이 클라이언트에서 실행되는 스크립트를 읽고 수정할 수 있다고 가정합니다.
:::

키패드에 코드를 입력해 문을 여는 기능이 대표적인 예입니다.

### 평문 상수의 문제점 [#the-wrong-way]

가장 단순한 구현에서는 키패드 코드를 스크립트에 상수로 넣습니다.

```lua
KEYCODE = "1234"

function Start()
    BoundObjects.Text.text = ""
end

-- Called by each key's script, for example BoundObjects.Keypad.CallGlobalFunction("Receive", "7")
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

콘텐츠를 추출하면 누구나 `KEYCODE`를 읽을 수 있습니다.

### 상수 난독화의 한계 [#slightly-less-wrong]

여러 산술 연산을 길게 이어 붙여 `1234`를 만드는 식으로 상수를 난독화하면 더 안전해 보이지만 실제로는 그렇지 않습니다. 스크립트를 수정할 수 있는 플레이어라면 난독화한 식 뒤에 다음 한 줄만 추가하면 됩니다.

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

암호화해도 키를 스크립트에 넣어야 하므로 같은 문제가 발생합니다.

### 해시 비교를 통한 입력 확인 [#better-compare-hashes]

키패드 코드의 암호학적 해시를 저장해 두고, 입력값의 해시를 계산한 뒤 비교합니다. `require`로는 게임의 모듈만 불러올 수 있으므로 순수 Lua로 작성된 해시 구현을 스크립트에 직접 붙여 넣어야 합니다. 인터프리터가 Lua 5.3의 비트 연산자를 지원하지 않으므로 Lua 5.2용으로 작성되어 `bit32` 라이브러리를 사용하는 구현을 선택합니다.

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

이 방식은 스크립트를 읽는 사람에게 키패드 코드가 드러나지 않도록 합니다. 다만 수정된 클라이언트에서 검사를 건너뛰고 로컬에서 문을 여는 것까지 막을 수는 없으므로 가치 있는 대상을 보호할 때는 클라이언트 측 검사에만 의존하지 않습니다.

## 규칙 1. 유효 범위 [#rule-1-scope]

`CVR Lua ClientBehaviour`의 참조를 얻은 스크립트라면 어느 것이든 해당 컴포넌트의 스크립트에 있는 전역 함수를 호출하거나 전역 변수를 읽을 수 있습니다. `Globals`로 전역 테이블 자체를 가져올 수 있으며 `Crash`나 `Destroy`로 스크립트를 완전히 중지시킬 수도 있습니다([Lua 스크립트 컴포넌트](/lua/api/lua-behaviour/) 참고). 이 기능들은 어느 콘텐츠에서 호출했는지 확인하지 않습니다. 컴포넌트 조회는 접근 가능한 모든 오브젝트에서 가능하므로 다른 사람의 아바타, 프롭, 월드의 스크립트도 호출할 수 있습니다. 스크립트 안에서만 사용해야 하는 항목에는 `local`을 사용합니다.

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

함수와 변수의 유효 범위는 필요한 만큼으로만 제한하는 습관을 들이고, 전역 함수에 전달되는 모든 인수의 타입과 범위를 확인합니다. 다른 스크립트가 실행을 중지시킬 수 있으므로 스크립트가 중지되어도 안전한 상태가 유지되도록 설계합니다. 예를 들어 문은 닫힌 상태를 유지하도록 합니다.
