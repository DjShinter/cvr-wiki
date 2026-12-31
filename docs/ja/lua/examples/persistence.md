---
title: "データの永続化"
description: "グローバル変数 Storage で設定とプレイヤーの進行状況を保存し、バージョン番号で古いセーブデータを判別します。"
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

架空の RPG を例に、ワールドスクリプトでセーブデータを保存し、読み込む仕組みを紹介します。設定は `Storage.Public` に、プレイヤーの進行状況は `Storage.Private` に格納します。どちらのストレージにもバージョン番号を記録し、古いセーブデータを識別できるようにします。RPG 本体のコードは省略しています。`Storage` の全メンバーについては [Storage API リファレンス](../api/storage) を参照します。

データはプレイヤーごと、ワールドごとに区別して各プレイヤーの PC に保存されます。セーブデータはプレイヤーごとに独立しており、本人が削除や編集を行えます。

## 設定手順 [#setup]

ワールド内の任意のゲームオブジェクトに `CVR Lua ClientBehaviour` を追加します。以下のコードで CVR Lua Script を作成し、Script Asset にドラッグ＆ドロップします。Bound Objects の設定は不要です。

## データの保存と読み込み [#saving-and-loading]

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

## 仕組み [#how-it-works]

専用の保存関数はありません。`Set*` でメモリ上のストレージを変更すると、ゲームが変更されたストレージを自動でディスクに書き込みます。書き込みは最大で 30 秒に 1 回と、ワールドのアンロード時に行われます。`SetTable` は `PLAYERS` のコピーを保存するので、テーブルを変更したあとにもう一度 `SaveGame()` を呼び出します。

保存ファイルが存在しない場合、ストレージは空です。そのため、`version` キーがなければ初回の保存と判断できます。保存内容の形式を変更するときは `LATEST_PRIVATE_VERSION` を増やし、古いセーブデータを新しい形式に変換する処理を追加します。

`SetTable` は関数やユーザーデータなど、保存できない値を取り除きます。`PLAYERS` に格納するのは数値、文字列、真偽値、テーブルだけにします。

## 動作確認 [#test-it]

ワールドに入り、メインメニューの Lua コンソールで両方のストレージのパスとサイズを確認します。初回の入室時にセーブデータが作成されます。ワールドから退出するとゲームがセーブデータを書き込みます。再入室すると、スクリプトがバージョン番号を検出し、`PLAYERS` を新しく作成せずに読み込みます。出力されたパスの `public.json` を開くと、設定の内容をプレーンテキストで確認できます。初回入室時の動作を再確認するには、ゲームを終了してその場所にあるワールド用のフォルダーを削除します。

## 別のアセットの公開ストレージの読み取り [#reading-another-assets-public-bin]

ほかのコンテンツの公開ストレージも読み取れますが、書き込みはできません。詳細は [読み取り専用の公開ストレージ](../api/storage#read-only-public-bin) を参照します。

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
