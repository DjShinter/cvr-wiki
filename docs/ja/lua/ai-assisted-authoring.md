---
title: "AI を使ったスクリプト作成"
description: "Claude、Gemini、ChatGPT、ローカルモデルで ChilloutVR の Lua API に沿ったスクリプトを書くためのシステムプロンプト、参照ページ、公開前のチェック項目です。"
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

言語モデルは、何も指定しなければ標準 Lua でコードを書きます。CVR の API を知らないと、`io.open`、`socket.http`、`os.execute` などを使ったり、実在しない API を作り出したりします。下の制約をシステムプロンプトに貼り付け、モデルにリファレンスを読ませてください。公開前には、すべての呼び出しを[バインディング一覧](/lua/api/bindings/)で確認します。

## システムプロンプト

下のブロックを、使っているツールのシステムプロンプトに相当する欄に入れてください。Claude のプロジェクト、Gemini の Gem、ChatGPT のカスタム指示、Ollama の Modelfile の `SYSTEM` 行などが該当します。これだけ伝えておけば、モデルが存在しない機能を持ち出すケースの大半を防げます。

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## モデルに読ませるページ

次のページをモデルに取得させるか、内容を会話に貼り付けてください。

| ページ | モデルに伝わること |
| --- | --- |
| `/lua/api/bindings/` と、そこからリンクされている各モジュールのページ | Lua から使えるすべての型を、`require()` で読み込むモジュールごとに確認できます。 |
| `/lua/api/context-and-permissions/` | アクセスの仕組みがわかります。この情報がないと、モデルは実行時に例外が発生する呼び出しを書いてしまいます。 |
| `/lua/api/globals/` | 実際に使えるグローバル名がわかります。 |
| `/lua/api/events/` | イベント関数の名前と引数がわかります。 |
| `/lua/api/storage/` | データの永続化の方法がわかり、`io.open` に頼らずに済みます。 |
| `/lua/security/` | モデルがハードコードされたパスワードを「暗号化」しようとしたときに読ませてください。 |
| `/lua/examples/` と `/lua/recipes/` | そのまま応用できる実装例を確認できます。 |

Web ページを取得できる Claude、グラウンディングを使える Gemini、ブラウジングが可能な ChatGPT などでは、学習時の知識に頼らず、これらの URL を開くよう指示してください。

## ツールごとの使い方

| ツール | 使い方 |
| --- | --- |
| Claude | ブロックをプロジェクトの指示に入れてください。コードを書く前に参照先を開き、理由がコードから読み取りにくい箇所にだけコメントを付けるよう指示します。 |
| Gemini | ブロックを Gem に入れてください。Gemini は標準 Lua に戻りやすいため、会話が長くなったら制約をもう一度伝えます。 |
| ChatGPT | カスタム指示かプロジェクトを使ってください。推論モデルには、使う予定のバインディングを先に挙げてもらうと、期待に沿ったコードになりやすくなります。 |
| ローカルモデル | Modelfile に入れるブロックは短くし、制約を端的に書いてください。小規模なモデルは存在しない API を作り出しやすいので、実装方針を出す段階とコードを書く段階に分けて依頼すると効果的です。 |

## 依頼のひな形

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

使用するモジュールとイベントを先に挙げ、確認が済むまで待つように頼むと、実在しない API の大半をコードを書く前に見つけられます。

## よくある間違い

| 間違い | 実際の動作と対処 |
| --- | --- |
| `require("socket")`、`require("http")`、`require("CVR.Network")` | Lua にはネットワーク機能がないため、どれも読み込めません。 |
| `io.open`、`os.execute` | どちらも使えません。データの永続化には `Storage` を、時刻や経過時間の取得には `UnityEngine.Time` または `os.time()` を使ってください。 |
| `pcall`／`error` | エラー処理ライブラリは読み込まれません。呼び出し前に、`IsValid` などで値を確認してください。 |
| `debug.*`、`load`、`loadstring` | いずれも使えません。 |
| 小文字に書き換えた名前や実在しないグローバル名（`players`、`boundObjects`、`PublicBin`） | 実際の名前は[グローバル名](/lua/api/globals/)に載っています。 |
| 時間の調整に長時間動作するコルーチンを使う | スクリプトはイベント駆動なので、`Update()` 内でタイマーを管理する方が適しています。 |
| バインドされた型の動作を後から差し替える | ラッパー経由で扱う Unity や CVR のオブジェクトはユーザーデータなので、これらに対して `setmetatable` を呼び出すと失敗します。 |

## 公開前のチェック

1. すべての `require(...)` が、読み込める 8 つのモジュールのいずれかを指定していることを確認してください。
2. 呼び出しているメソッドがすべてバインディングのリファレンスに載っていることを確認してください。スクリプトとバインディング一覧をモデルに渡し、リファレンスに見当たらない呼び出しを指摘するよう頼みます。
3. トップレベルに宣言とイベント関数の定義だけがあることを確認してください。
4. 秘密情報がハードコードされていないことを確認してください（[セキュリティ](/lua/security/)を参照）。
5. オーナー専用の呼び出しは、`IsWornByMe` または `IsSpawnedByMe` で条件を確認してから実行してください。
6. ストレージで書き換えるキーが意図したものだけか確認してください。非公開ストレージのデータはセッションをまたいで残ります。

## モデルが行き詰まったとき

ラッパークラスの名前をモデルに伝えてください。バインディングのページには `_LUAINSTANCE_ScriptedCamera` などのクラス名が載っています。説明だけを渡すよりも、実在する名前を示した方が正しい API にたどり着きやすくなります。

コードを書かせる前に、ゲーム内でどう動作確認するかをモデルに尋ねてください。それでも解決しなければ、別のモデルも試してください。見落としやすい点はモデルによって異なります。

## 関連ページ

[はじめに](/lua/getting-started/)、[API リファレンス](/lua/api/)、[実行コンテキストと権限](/lua/api/context-and-permissions/)、[セキュリティガイド](/lua/security/)。
