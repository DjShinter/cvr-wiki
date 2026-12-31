---
title: "데이터 저장"
description: "전역 항목 Storage로 설정과 플레이어의 진행 상황을 저장하고, 버전 번호로 이전 저장 데이터를 식별합니다."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

가상의 RPG 월드 스크립트에서 저장과 불러오기를 담당하는 부분입니다. 설정은 `Storage.Public`에, 플레이어의 진행 상황은 `Storage.Private`에 저장하고 각 저장소에 버전 번호를 기록해 스크립트에서 이전 형식의 저장 데이터를 식별할 수 있도록 합니다. RPG 자체의 코드는 생략했으며, `Storage`의 모든 멤버는 [저장소 API 레퍼런스](../api/storage)에 나와 있습니다.

데이터는 각 플레이어의 컴퓨터에 플레이어별, 월드별로 저장됩니다. 따라서 플레이어마다 별도의 저장 데이터가 있으며 직접 삭제하거나 수정할 수 있습니다.

## 설정 [#setup]

월드의 게임 오브젝트에 `CVR Lua ClientBehaviour`를 추가하고, 아래 코드로 CVR Lua Script를 만든 뒤 Script Asset에 끌어다 놓습니다. Bound Objects는 설정할 필요가 없습니다.

## 데이터 저장과 불러오기 [#saving-and-loading]

```lua
-- A world script. Persistence also works on avatars and props, but only the
-- owner (wearer or spawner) can write, and avatar and prop bins are limited to 100 KiB.

-- Player data, keyed by user ID.
PLAYERS = {}

-- Version numbers for our save layout, so old saves can be detected and upgraded.
LATEST_PUBLIC_VERSION = 5
LATEST_PRIVATE_VERSION = 13

-- Settings with defaults.
DIFFICULTY = 2
KRAMPUS_ENABLED = false

local function SaveGame()
    local private = Storage.Private
    private.SetNumber("version", LATEST_PRIVATE_VERSION)
    -- Functions, coroutines and userdata inside the table are silently dropped.
    private.SetTable("players", PLAYERS)
    -- No Save() call: the game writes the file by itself.
end

function Start()
    print("HYPOTHETICAL-RPG V1.0")

    print("[Public Storage]")
    print("Path..........: " .. Storage.Public.Path)
    print("Bytes Allowed.: " .. tostring(Storage.Public.SizeAllowed))
    print("Bytes In Use..: " .. tostring(Storage.Public.CurrentSize))
    print("[Private Storage]")
    print("Path..........: " .. Storage.Private.Path)
    print("Bytes Allowed.: " .. tostring(Storage.Private.SizeAllowed))
    print("Bytes In Use..: " .. tostring(Storage.Private.CurrentSize))

    -- Public settings. If no file exists yet the bin is simply empty,
    -- so a missing "version" key means a new save.
    local public = Storage.Public
    local publicVersion = public.GetNumber("version")
    if publicVersion == nil then
        public.SetNumber("version", LATEST_PUBLIC_VERSION)
        public.SetBoolean("krampus_enabled", KRAMPUS_ENABLED)
        public.SetNumber("difficulty", DIFFICULTY)
    elseif publicVersion < LATEST_PUBLIC_VERSION then
        -- Reset or upgrade older layouts here.
        print("ERROR: Public data is out of date! FIXME!")
    end

    DIFFICULTY = public.GetNumber("difficulty")
    KRAMPUS_ENABLED = public.GetBoolean("krampus_enabled")

    -- Private game state: stats, progress, inventory.
    local private = Storage.Private
    local privateVersion = private.GetNumber("version")
    if privateVersion == nil then
        local me = PlayerAPI.LocalPlayer
        PLAYERS[me.UserID] = {
            level = 0,
            hp = 0,
            mana = 0,
            inventory = { "sword", "rat flail" },
            gold = 10,
        }
        SaveGame()
    elseif privateVersion < LATEST_PRIVATE_VERSION then
        -- Upgrade older saves here.
        print("ERROR: Private data is out of date! FIXME!")
    end

    PLAYERS = private.GetTable("players") or {}
end
```

## 동작 원리 [#how-it-works]

별도의 저장 함수가 없으므로 스크립트에서 호출할 필요가 없습니다. `Set*`은 메모리의 저장소 값을 변경하고, 게임은 변경된 저장소를 평소에는 최대 30초에 한 번, 그리고 월드를 나갈 때 디스크에 기록합니다. `SetTable`은 `PLAYERS`의 복사본을 저장하므로 테이블을 변경한 뒤에는 `SaveGame()`을 다시 호출합니다.

저장소에 해당하는 파일이 없으면 저장소가 비어 있으므로 `version` 키가 없다는 것은 아직 저장 데이터가 없다는 뜻입니다. 저장하는 데이터의 구성을 바꿀 때는 `LATEST_PRIVATE_VERSION`을 높이고, 이전 데이터를 새 형식으로 읽는 대신 변환하는 단계를 추가합니다.

`SetTable`은 함수나 userdata처럼 저장할 수 없는 값을 제외하므로 `PLAYERS`에는 숫자, 문자열, 불리언, 테이블만 넣습니다.

## 테스트 [#test-it]

월드에 들어가 메인 메뉴의 Lua 콘솔을 확인하면 두 저장소의 경로와 크기가 출력됩니다. 처음 접속하면 저장 데이터가 생성됩니다. 월드에서 나가면 게임이 데이터를 기록합니다. 다시 들어가면 스크립트는 버전 번호를 찾고 `PLAYERS`를 새로 생성하는 대신 불러옵니다. 출력된 경로의 `public.json`을 열면 설정을 일반 텍스트로 확인할 수 있습니다. 게임을 종료한 상태에서 해당 경로의 월드 폴더를 삭제하면 첫 접속 상황을 다시 테스트할 수 있습니다.

## 다른 에셋의 공개 저장소 조회 [#reading-another-assets-public-bin]

다른 콘텐츠의 공개 저장소에서도 데이터를 읽을 수 있습니다. 이 저장소에는 데이터를 쓸 수 없으며, 자세한 내용은 [읽기 전용 공개 저장소](../api/storage#read-only-public-bin)에 나와 있습니다.

```lua
CVR = require("CVR")

NUMBER_FIELD = "num"
ASSET_TYPE = CVR.CVRContentType.Spawnable
ASSET_GUID = "f566d0c9-155a-4280-9eb6-7792f66b5597"

function Start()
    local publicBin = Storage.GetPublicStorage(ASSET_TYPE, ASSET_GUID)
    -- Checks if that content has a bin file and it contains data
    if not publicBin.HasData then
        print("Failed to find a public bin for the asset ", ASSET_TYPE, " and guid ", ASSET_GUID)
        return
    end
    if not publicBin.HasValue(NUMBER_FIELD) then
        print("The public bin has no value for the key: ", NUMBER_FIELD, " on asset ", ASSET_TYPE, " and guid ", ASSET_GUID)
    else
        local value = publicBin.GetNumber(NUMBER_FIELD)
        print("Current Number: ", value)
    end
end
```
