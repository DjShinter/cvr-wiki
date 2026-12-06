---
title: "Lua スクリプト作成時のセキュリティガイド"
description: "ChilloutVR の Lua スクリプトの脅威モデルと設計原則です。クライアントを信頼せず、スコープを必要最小限に保ち、配布するスクリプトに秘密情報を含めないことが基本です。"
tags: [lua, security]
sourceHash: "597a856c13e2"
---

クライアントはスクリプトをプレーンテキストで受け取り、プレイヤーが管理する機器上で実行します。そのため、スクリプトに含まれる情報を秘密にしておくことはできず、スクリプト内の状態も信頼できません。ランタイムによってスクリプトの動作はサンドボックス内に制限されますが、スクリプトの設計によって生じる情報漏えいは防げません。

## 脅威モデル [#threat-model]

CVR はクライアント側で [MoonSharp](https://moonsharp.org) を使って Lua を実行し、[実行コンテキストと権限](/lua/api/context-and-permissions/)で説明する 4 つの軸に基づいてアクセスを制限します。コンテンツを読み込むすべてのクライアントにスクリプトの内容がそのまま渡り、変数もすべてプレイヤーが管理するメモリに置かれるため、プレイヤーは変数を読み取ったり書き換えたりできるうえ、スクリプトそのものも差し替えられます。現在のゲームビルドには Lua 用のネットワークモジュールがないため、別々のクライアントで動くスクリプト同士の通信に頼ることもできません。

この前提を踏まえ、設計では次の原則を守ります。

1. 入力、Animator パラメーター、ストレージの内容など、クライアントが報告する値はすべて偽装できるものとして扱い、クライアントを信頼しません。具体例は[原則 0](#rule-0-never-trust-the-client)で確認できます。
2. スコープを必要最小限に抑えます。ほかのスクリプトはグローバル変数を読み取ったり、`CallGlobalFunction` を使ってグローバル関数を呼び出したりできるため、公開する必要のない変数や関数には `local` を使います。詳しくは[原則 1](#rule-1-scope)で説明します。
3. 処理の内容に応じて検証方法を決めます。見た目にしか影響しない処理には検証は不要ですが、価値のあるものを付与するには、スクリプト外の信頼できる情報に基づいて判定する必要があります。クライアント側の Lua には、そのような情報源がありません。

## ユーザーの識別とオーナーの判定 [#identity-and-ownership]

許可リストの照合やオーナーに限定した操作の判定には、`Player.UserID` を使います。`Player.Username` で取得するユーザー名は変更でき、ほかのユーザーと取り違えやすいためです。

処理をオーナーだけに限定するには、アバターではグローバル名 `IsWornByMe`、プロップでは `IsSpawnedByMe` を確認します。`SetFlight`、`Respawn`、`SwitchAvatar`、ストレージへの書き込みなど、オーナー専用の API にはすでにチェックがあり、オーナー以外が使うと例外が発生します。ただし、こうした判定はクライアントごとに行われるため、改変したクライアントではチェックを省略できます。

## データの永続化 [#persistence]

`Storage.Public` はユーザーが編集できる通常の JSON ファイルです。`Storage.Private` は暗号化されますが、ファイルの保存先は同じくユーザーの端末です。書き込みが許可されるのは、ローカルプレイヤーがコンテンツのオーナーである場合に限られます（[Storage](/lua/api/storage/)を参照）。プレイヤーは手元のファイルを削除、コピー、復元できるため、どちらのストレージの内容も信頼できる証拠として扱いません。

## スクリプトから除外する情報 [#what-never-goes-in-a-script]

鍵、トークン、パスワードなどの秘密情報をスクリプトに直接書き込んではいけません。コンテンツのバンドルを展開できれば誰でも読み取ることができ、難読化しても防げません。その理由は[原則 0](#rule-0-never-trust-the-client)で説明します。

デバッグ用のフラグや非公開のテストモード、ほかの人についてのコメントなど、漏れると困る内容もスクリプトには含めません。

## スクリプト内で可能な対策 [#what-does-work]

プレイヤーが入力した暗証番号の正誤は、ハッシュを使って確認します。入力値から計算したハッシュを保存済みのハッシュと比較すれば、暗証番号そのものをスクリプトに含めずに済みます。

入力データのサイズを抑え、受け付ける形式を固定します。関数が受け取るデータの形式が少ないほど、検証しやすくなります。

グローバル関数はほかのスクリプトからも呼び出せるので、負荷の高い処理を実行できる頻度に上限を設けます。

## 原則 0：クライアントを信頼しない設計 [#rule-0-never-trust-the-client]

:::caution
攻撃者は手元のクライアントに手を加えられます。クライアント側のスクリプトは、第三者に読み取られたり書き換えられたりすることを前提に設計します。
:::

典型的な例は、キーパッドで暗証番号を入力すると解錠できるドアです。

### 暗証番号を定数として保存する場合 [#the-wrong-way]

単純な実装では、暗証番号をスクリプト内の定数として保存します。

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

この実装では、コンテンツを展開した人なら誰でも `KEYCODE` の値を読み取れます。

### 暗証番号を難読化した場合 [#slightly-less-wrong]

たとえば、長い計算式で `1234` を求める形にすると安全性が上がるように見えますが、難読化では暗証番号を守れません。スクリプトを改変できるプレイヤーなら、難読化した式の直後に次の 1 行を追加するだけで、値を表示できます。

```lua
print("KEYCODE=" .. tostring(KEYCODE))
```

暗号化しても、復号に必要な鍵をスクリプトに入れる必要があるため、同じ問題が残ります。

### ハッシュによる比較 [#better-compare-hashes]

暗証番号から計算した暗号学的ハッシュを保存し、入力値をハッシュ化してから照合します。`require` で読み込めるのは CVR のモジュールだけなので、[plc](https://github.com/philanc/plc/tree/master) に含まれるハッシュモジュールなど、Lua だけで書かれたハッシュライブラリをスクリプトに直接貼り付ける必要があります。

```lua
-- Blake2b, 64 bytes, hex encoded
KEYCODE_BLAKE2B_HEX = "da77bd2a1d857d88b31de27536b81df7f005027d4f847667df13a0569b6048e0454ce9480827789547cc174060c4f388866ebb0209929b0de414cc9ac571c421"

local function checkCode(input)
    return blake2b_hex(input) == KEYCODE_BLAKE2B_HEX -- blake2b_hex comes from the pasted library
end
```

この方法なら、スクリプトを読んだだけでは暗証番号そのものは分かりません。ただし、改変したクライアントでは判定を飛ばして、その場でドアを開けられるため、価値のあるものをクライアント側のチェックだけで保護してはいけません。

## 原則 1：スコープの最小化 [#rule-1-scope]

[Lua Behaviour](/lua/api/lua-behaviour/)で説明しているとおり、ほかのスクリプトは、グローバル関数を呼び出すことも、グローバル変数を読み取ることもできます。そのスクリプト内だけで使う関数や変数は、`local` で宣言する必要があります。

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

関数や変数ごとに、利用する範囲を考えてスコープを必要最小限に保ちます。
