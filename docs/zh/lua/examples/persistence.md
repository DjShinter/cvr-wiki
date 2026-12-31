---
title: "持久化存储"
description: "使用全局对象 Storage 保存设置和玩家进度，并通过版本号识别旧存档。"
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

本示例是一款假想角色扮演游戏的世界脚本中负责存档读写的部分。设置保存在 `Storage.Public`，玩家进度保存在 `Storage.Private`，两个存储区各自记录版本号，供脚本识别旧存档。示例省略了角色扮演游戏本身的代码，`Storage` 的全部成员见 [Storage API 参考](../api/storage)。

数据保存在各玩家自己的电脑上，按玩家和世界分别存储，因此每位玩家都有自己的存档，也可以自行删除或修改存档。

## 配置 [#setup]

在世界中的任意 GameObject 上添加 `CVR Lua ClientBehaviour`，使用下方代码创建 CVR Lua Script，并将脚本拖入 Script Asset 字段。脚本无需设置 Bound Objects。

## 存档读写 [#saving-and-loading]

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

## 实现原理 [#how-it-works]

脚本无需调用保存函数，API 并未提供此类函数。`Set*` 会修改内存中的存储区，游戏会自动将发生变化的存储区写入磁盘，两次定期写入至少相隔 30 秒，卸载世界时也会写入。`SetTable` 保存的是 `PLAYERS` 的副本，因此修改表后，需要再次调用 `SaveGame()`。

如果没有 `version` 键，就说明尚无存档，因为没有对应文件的存储区为空。更改存储的数据结构时，应提高 `LATEST_PRIVATE_VERSION` 的值，并为旧存档添加升级步骤，避免按新的数据结构读取旧存档。

`SetTable` 会丢弃无法存储的值，例如函数和 userdata，因此 `PLAYERS` 中只应存放数值、字符串、布尔值和表。

## 测试 [#test-it]

加入世界后，查看主菜单中的 Lua 控制台，其中会输出两个存储区的路径和大小。首次访问时会创建存档。离开世界后，游戏会写入存档。再次加入时，脚本会找到版本号并加载 `PLAYERS`，无需重新创建。打开输出路径下的 `public.json` 即可查看以明文保存的设置。要重新测试首次访问的情况，可在关闭游戏后删除该路径下对应世界的文件夹。

## 读取其他资源的公共存储区 [#reading-another-assets-public-bin]

其他内容的公共存储区也可以访问，但仅限读取。具体用法见[只读公共存储区](../api/storage#read-only-public-bin)。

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
