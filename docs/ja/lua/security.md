---
title: "スクリプト作者向けのセキュリティガイド"
description: "ChilloutVR の Lua スクリプトの脅威モデルと設計上の原則を説明します。クライアントを信頼せず、スコープを絞り、秘密情報を配布しないでください。"
tags: [lua, security]
sourceHash: "597a856c13e2"
---

各クライアントはスクリプトをプレーンテキストで受け取り、プレイヤー自身が管理する機器で実行します。そのため、スクリプトで秘密情報を守ることも、スクリプト内の状態を信頼することもできません。ランタイムはスクリプトがサンドボックスの外に出るのを防ぎますが、スクリプトの設計に起因する情報漏えいまでは防げません。

## 脅威モデル

CVR はクライアント側の [MoonSharp](https://moonsharp.org) で Lua を実行し、[実行コンテキストと権限](/lua/api/context-and-permissions/)で説明する 4 つの軸でアクセスを制限します。コンテンツを読み込んだクライアントにはスクリプトの全バイトが届きます。変数はすべてプレイヤーの管理下にあるメモリに置かれるため、プレイヤーは変数を読み取ったり書き換えたり、スクリプト自体を差し替えたりできます。現在のゲームビルドには Lua 用のネットワークモジュールがなく、別々のクライアントで動くスクリプト同士が通信する手段もありません。

こうした前提で、次の原則を守ってください。

1. クライアントを信頼しないでください。入力、Animator パラメーター、ストレージの内容など、クライアントが報告する情報はすべて偽装できるものとして扱います。具体例は[原則 0](#rule-0-never-trust-the-client)を参照してください。
2. スコープは必要最小限にしてください。ほかのスクリプトはグローバル変数を読み取ったり、`CallGlobalFunction` でグローバル関数を呼び出したりできるため、`local` を使います。詳しくは[原則 1](#rule-1-scope)を参照してください。
3. 処理に応じて検証の要否を判断してください。見た目だけの効果なら検証は不要です。価値のあるものを付与する処理にはスクリプトの外に信頼できる判定元が必要ですが、クライアント側の Lua にはそのような判定元がありません。

## ユーザーの識別とオーナー判定

許可リストを作ったり、操作をオーナーに限定したりする場合は、`Player.UserID` を使ってください。`Player.Username` に使われるユーザー名は変更でき、ほかの名前と取り違えやすいためです。

アバターやプロップで、オーナー本人にだけ処理を実行させたい場合は、グローバル名 `IsWornByMe` や `IsSpawnedByMe` を確認してください。`SetFlight`、`Respawn`、`SwitchAvatar` やストレージへの書き込みなど、オーナー専用の API をオーナー以外が使うと、例外が発生します。こうしたチェックは各クライアントで行われるため、改変されたクライアントでは省略できます。

## データの永続化

`Storage.Public` はユーザーが編集できるプレーンな JSON ファイルです。`Storage.Private` は暗号化されていますが、同じくユーザーの端末に保存されます。書き込めるのは、ローカルプレイヤーがコンテンツのオーナーである場合だけです（[Storage](/lua/api/storage/)を参照してください）。プレイヤーは自分のファイルを削除したり、コピーや復元をしたりできるため、どちらのストレージの内容も証明には使わないでください。

## スクリプトに含めてはいけないもの

鍵、トークン、パスワードなどの秘密情報をスクリプトにハードコードしないでください。コンテンツのバンドルを展開できる人なら、誰でも読み取れます。難読化で防げない理由は、[原則 0](#rule-0-never-trust-the-client)を参照してください。

デバッグ用のフラグ、非公開のテストモード、ほかの人について書いたコメントなど、外部に漏れると困る内容も入れないでください。

## スクリプトでできる対策

プレイヤーが正しい暗証番号を入力したか確認する場合は、ハッシュを使ってください。入力値のハッシュを保存済みのハッシュと比較すれば、暗証番号そのものをスクリプトに書かずに済みます。

入力の大きさを抑え、受け付ける形式を絞ってください。関数が受け付けるデータの形式が少ないほど、検証が簡単になります。

呼び出し頻度も制限してください。グローバル関数はほかのスクリプトからも呼び出せるため、負荷の高い処理を実行できる頻度に上限を設けます。

## 原則 0．クライアントを信頼しない

:::caution
その気になれば、攻撃者は自分のクライアントを改変できます。クライアント側のスクリプトは、第三者が読み取ったり書き換えたりできることを前提にしてください。
:::

典型的な例は、暗証番号を入力すると開くドアです。

### 暗証番号をそのまま書く

もっとも単純な実装では、暗証番号を定数としてスクリプトに書き込みます。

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

コンテンツを展開すれば、誰でも `KEYCODE` を読み取れます。

### 暗証番号を難読化する

たとえば、長い計算式で `1234` を組み立てて定数を難読化すると、安全になったように見えます。ですが、スクリプトを改変できるプレイヤーは、その式のあとに次の 1 行を足すだけで暗証番号を表示できます。

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

暗号化した場合も、復号に使う鍵をスクリプトに入れる必要があるので、同じ問題が残ります。

### ハッシュを比較する

暗証番号の暗号学的ハッシュを保存し、入力値をハッシュ化してから比較してください。`require` で読み込めるのは CVR のモジュールだけなので、[plc](https://github.com/philanc/plc/tree/master) のハッシュモジュールなど、Lua だけで書かれたハッシュライブラリをスクリプトに貼り付ける必要があります。

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

これで、スクリプトを読んでも暗証番号がそのまま見えることはありません。ただし、改変したクライアントでチェックを飛ばし、そのクライアント上でドアを開くことはできます。価値のあるものを、クライアント側のチェックだけで保護しないでください。

## 原則 1．スコープを絞る

[Lua Behaviour](/lua/api/lua-behaviour/)で説明したように、ほかのスクリプトはグローバル関数を呼び出し、グローバル変数を読み取れます。自分のスクリプトの中だけで使うものは `local` で宣言してください。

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

普段から、変数と関数のスコープをそれぞれ必要最小限にしてください。
