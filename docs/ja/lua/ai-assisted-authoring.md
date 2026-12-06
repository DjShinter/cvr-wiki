---
title: "AI を使った Lua スクリプトの作成"
description: "Claude、Gemini、ChatGPT、ローカルモデルを使って ChilloutVR の Lua API に沿ったスクリプトを書くためのシステムプロンプト、参照ページ、公開前の確認項目を紹介します。"
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

言語モデルは、実行環境の指定がなければ標準 Lua を前提にコードを書きます。CVR の API を知らないモデルは `io.open`、`socket.http`、`os.execute` などに頼り、存在しない API を作り出すこともあります。CVR で使える API の範囲に収めるには、以下の制約をシステムプロンプトに貼り付けてモデルにリファレンスを読ませ、公開前にすべての呼び出しを[バインディング一覧](/lua/api/bindings/)と照合します。

## システムプロンプト [#system-prompt]

以下のブロックを、ツールのシステムプロンプトに当たる場所に貼り付けます。Claude ならプロジェクトの指示、Gemini なら Gem、ChatGPT ならカスタム指示、Ollama なら Modelfile の `SYSTEM` 行です。このブロックには、モデルが存在しない機能を持ち出すケースの大半を防ぐために必要な、最小限の前提をまとめています。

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

## モデルに渡す参照ページ [#pages-to-give-the-model]

次のページは、モデルに直接取得させるか、内容を会話に貼り付けて渡します。

| ページ | モデルに伝わること |
| --- | --- |
| `/lua/api/bindings/` と、そこからリンクされている各モジュールのページ | Lua から使えるすべての型を、`require()` で読み込むモジュールごとに確認できます。 |
| `/lua/api/context-and-permissions/` | アクセスの仕組みがわかります。この情報がないと、モデルは実行時に例外が発生する呼び出しを書いてしまいます。 |
| `/lua/api/globals/` | 実際に使えるグローバル名がわかります。 |
| `/lua/api/events/` | イベント関数の名前と引数がわかります。 |
| `/lua/api/storage/` | データの永続化の方法がわかり、`io.open` に頼らずに済みます。 |
| `/lua/security/` | モデルがハードコードされたパスワードを「暗号化」しようとしたときに読ませてください。 |
| `/lua/examples/` と `/lua/recipes/` | そのまま応用できる実装例を確認できます。 |

Claude の Web ページ取得、Gemini のグラウンディング、ChatGPT のブラウジングなどを利用できる場合は、学習済みの知識だけで答えず、表に示した URL を実際に開くようモデルに指示します。

## ツール別の設定と使い方 [#tool-notes]

| ツール | 使い方 |
| --- | --- |
| Claude | ブロックをプロジェクトの指示に入れてください。コードを書く前に参照先を開き、理由がコードから読み取りにくい箇所にだけコメントを付けるよう指示します。 |
| Gemini | ブロックを Gem に入れてください。Gemini は標準 Lua に戻りやすいため、会話が長くなったら制約をもう一度伝えます。 |
| ChatGPT | カスタム指示かプロジェクトを使ってください。推論モデルには、使う予定のバインディングを先に挙げてもらうと、期待に沿ったコードになりやすくなります。 |
| ローカルモデル | Modelfile に入れるブロックは短くし、制約を端的に書いてください。小規模なモデルは存在しない API を作り出しやすいので、実装方針を出す段階とコードを書く段階に分けて依頼すると効果的です。 |

## 依頼文のひな形 [#request-template]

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

使用するモジュールと定義するイベントを先に挙げ、確認が済むまでコードの作成を待つようモデルに指示します。この段階で確認しておくと、存在しない API を使おうとしている箇所の大半を、コードの生成前に見つけられます。

## よくある誤り [#common-mistakes]

| 間違い | 実際の動作と対処 |
| --- | --- |
| `require("socket")`、`require("http")`、`require("CVR.Network")` | Lua にはネットワーク機能がないため、どれも読み込めません。 |
| `io.open`、`os.execute` | どちらも使えません。データの永続化には `Storage` を、時刻や経過時間の取得には `UnityEngine.Time` または `os.time()` を使ってください。 |
| `pcall`／`error` | エラー処理ライブラリは読み込まれません。呼び出し前に、`IsValid` などで値を確認してください。 |
| `debug.*`、`load`、`loadstring` | いずれも使えません。 |
| 小文字に書き換えた名前や実在しないグローバル名（`players`、`boundObjects`、`PublicBin`） | 実際の名前は[グローバル名](/lua/api/globals/)に載っています。 |
| 時間の調整に長時間動作するコルーチンを使う | スクリプトはイベント駆動なので、`Update()` 内でタイマーを管理する方が適しています。 |
| バインドされた型の動作を後から差し替える | ラッパー経由で扱う Unity や CVR のオブジェクトはユーザーデータなので、これらに対して `setmetatable` を呼び出すと失敗します。 |

## 公開前の確認項目 [#checklist-before-you-ship]

1. `require(...)` の引数を確認し、読み込み可能な 8 つのモジュールのいずれかが指定されていることを確かめます。
2. メソッド呼び出しをバインディングのリファレンスと照合します。生成したスクリプトをバインディング一覧と一緒にモデルに渡し、参照先を特定できない呼び出しがあれば指摘するよう依頼します。
3. トップレベルで行う処理が、宣言とイベント関数の定義に限られていることを確認します。
4. [セキュリティ](/lua/security/)を参照し、スクリプトに秘密情報がハードコードされていないことを確認します。
5. オーナーに限られる呼び出しは、`IsWornByMe` または `IsSpawnedByMe` の条件を満たす場合にだけ実行するようにします。
6. 非公開ストレージのデータはセッションをまたいで残るため、スクリプトの書き込み先が意図したキーに限られていることを確認します。

## モデルがスクリプトの作成に行き詰まった場合はどう対処しますか？ [#when-the-model-is-stuck]

バインディングのページに載っている `_LUAINSTANCE_ScriptedCamera` など、対象のラッパークラス名をモデルに伝えます。機能の説明だけでは該当する API を特定しにくい場合も、実際のクラス名が手がかりになります。

コードの作成前に、スクリプトが意図どおり動くかをゲーム内でどう確認するか、モデルに尋ねます。それでも解決しない場合は、モデルによって見落としやすい点が異なるため、別のモデルを試します。

## 関連ページ [#see-also]

[Lua を始める](/lua/getting-started/)では環境の準備、[API リファレンス](/lua/api/)では利用できる API を確認できます。アクセス条件とスクリプトの安全性については、[実行コンテキストと権限](/lua/api/context-and-permissions/)と[セキュリティガイド](/lua/security/)で説明しています。
