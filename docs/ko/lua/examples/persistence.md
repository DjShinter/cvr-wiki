---
title: "데이터 저장"
description: "전역 항목 Storage로 설정과 플레이어의 진행 상황을 저장하고, 버전 번호로 예전 형식의 저장 데이터를 구분하는 예제입니다."
tags: [lua, example, persistence]
sourceHash: "7076a132992c"
---

가상의 RPG를 예로 들어 월드 스크립트에서 데이터를 저장하고 불러오는 방법을 보여 줍니다. 설정은 `Storage.Public`에, 플레이어의 진행 상황은 `Storage.Private`에 저장하며, 스크립트는 각 저장소의 버전 번호를 읽어 이전 버전에서 저장한 데이터인지 판단합니다. 예제에서는 RPG 자체의 코드를 생략했으며, `Storage`의 모든 멤버는 [저장소 API 레퍼런스](../api/storage)에 정리되어 있습니다.

데이터는 사용자의 컴퓨터에 저장되므로 사용자가 직접 삭제하거나 수정할 수 있습니다.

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

## 다른 에셋의 공개 저장소 조회 [#reading-another-assets-public-bin]

다른 콘텐츠의 공개 저장소에서도 값을 읽을 수 있지만, 값을 쓸 수는 없습니다. 다른 콘텐츠의 저장소에 접근하는 방법은 [읽기 전용 공개 저장소](../api/storage#read-only-public-bin)에 나와 있습니다.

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
