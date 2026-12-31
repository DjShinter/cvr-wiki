---
title: "AI を使った Lua スクリプトの作成"
description: "Claude、Gemini、ChatGPT、ローカルモデルで ChilloutVR に実在する Lua API に沿ったコードを書くためのシステムプロンプト、参照ページ、公開前の確認項目を紹介します。"
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

言語モデルは、特に指定がなければ標準 Lua を前提にコードを書きます。CVR の API を知らないと、存在しない API を作り出したり、`io.open`、`socket.http`、`os.execute` などを使おうとしたりします。以下の制約をシステムプロンプトに貼り付け、モデルにリファレンスを読ませる習慣をつけます。公開前にはすべての呼び出しを[バインディング一覧](/lua/api/bindings/)と照合します。

## システムプロンプト [#system-prompt]

次のブロックを、利用するツールのシステムプロンプトに相当する場所に設定します。Claude ならプロジェクト、Gemini なら Gem、ChatGPT ならカスタム指示、Ollama なら Modelfile の `SYSTEM` 行です。存在しない機能が生成されるケースの大半を防ぐための最低限の前提をまとめています。

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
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
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## モデルに渡す参照ページ [#pages-to-give-the-model]

次のページをモデルに取得させるか、その内容を会話に貼り付けます。

| ページ | モデルに伝わる内容 |
| --- | --- |
| `/lua/api/bindings/` と、そこからリンクされているモジュールのページ | Lua からアクセスできるすべての型と、その主なメンバーを `require()` で読み込むモジュールごとに確認できます。 |
| `/lua/api/context-and-permissions/` | スクリプトが変更できる対象と実行するプレイヤーの範囲が分かります。この情報がないと、実行時に失敗してスクリプトを停止させる呼び出しをモデルが書いてしまいます。 |
| `/lua/api/globals/` | 実際に使用できるグローバル名が分かります。 |
| `/lua/api/events/` | イベント関数の名前と引数が分かります。 |
| `/lua/api/storage/` | データの永続化の方法が分かるため、モデルが `io.open` に頼らずに済みます。 |
| `/lua/security/` | ハードコードされたパスワードを「暗号化」するコードをモデルが書こうとしたときに、読ませておくと役立ちます。 |
| `/lua/examples/` と `/lua/recipes/` | 実装済みのサンプルを参照できます。 |

Claude の Web ページ取得、Gemini のグラウンディング、ChatGPT のブラウジングなどを利用できる場合は、学習済みの知識に頼らず、表に示した URL を開くように指示します。

## ツール別の設定と使い方 [#tool-notes]

| ツール | 使い方 |
| --- | --- |
| Claude | ブロックをプロジェクトの指示に設定します。コードを書く前に参照先の URL を開き、理由がコードから分かりにくい箇所以外はコメントを省くよう指示します。 |
| Gemini | Gem にブロックを設定します。Gemini は標準 Lua に戻りやすいため、会話が長くなったら制約を改めて伝えます。 |
| ChatGPT | カスタム指示やプロジェクトを利用します。推論モデルでは、使用する予定のバインディングを最初に列挙するよう依頼すると、正しいコードを得やすくなります。 |
| ローカルモデル | Modelfile のブロックは短く、制約を明確に記述します。小規模なモデルは存在しない API を作り出しやすいため、最初に実装方針を出させ、次にコードを書かせるという 2 段階の指示が有効です。 |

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

使用するモジュールと定義するイベントを先に挙げ、確認を待つようモデルに指示すると、存在しない API の大半をコードの生成前に発見できます。

## よくある誤り [#common-mistakes]

| 誤り | 実際の動作と対処 |
| --- | --- |
| `require("socket")`、`require("http")`、`require("CVR.Network")` | Lua にはネットワーク機能がないため、どのモジュールも読み込めません。 |
| `io.open`、`os.execute` | 利用できません。データの永続化には `Storage`、時間の取得には `UnityEngine.Time` または `os.time()` を使います。 |
| `pcall` / `xpcall` | 利用できません。`error` と `assert` は使えますが、エラーを捕捉できないため、スクリプトが停止します。呼び出す前に `IsValid` などで値を確認します。 |
| `debug.*`、`load`、`loadstring` | いずれも利用できません。 |
| 小文字に書き換えたグローバル名や存在しないグローバル名（`players`、`boundObjects`、`PublicBin`） | 実際に使用できる名前は[グローバル名](/lua/api/globals/)に掲載されています。 |
| 時間調整のために長時間動作するループやコルーチンを使う | イベント 1 回の呼び出しには 1 秒の制限があり、超えるとスクリプトが停止します。代わりに `Update()` で `UnityEngine.Time.deltaTime` を使って経過時間を計測します。 |
| Unity やゲームのオブジェクトの動作を後から差し替える | これらはユーザーデータであり、`setmetatable` が使えるのはテーブルだけです。 |

## 公開前の確認項目 [#checklist-before-you-ship]

1. すべての `require(...)` で、読み込み可能な 8 種類のモジュールのいずれかを指定していることを確認します。
2. スクリプトで使用するすべての型がバインディングのページに載っていることを確認し、そこに見当たらないメンバーについては実際にゲーム内で試します。ページに載っているのは主なメンバーであり、すべてではありません。存在しないメンバーを使用するとエラーが発生し、Lua コンソールに表示されます。
3. トップレベルには宣言とイベント関数の定義だけを書き、イベント関数はすべてそこでグローバル関数として定義します。
4. 秘密情報がハードコードされていないことを確認します（[セキュリティ](/lua/security/)を参照）。
5. オーナー限定の呼び出しは `IsWornByMe` または `IsSpawnedByMe` で条件を確認してから実行するようにします。
6. 非公開ストレージのデータはセッションをまたいで残るため、スクリプトが意図したストレージキーにだけ書き込むことを確認します。

## モデルがスクリプトの作成に行き詰まった場合の対処 [#when-the-model-is-stuck]

バインディングのページから、正確な型名とメンバー名をモデルに伝えます。例えば `UnityEngine.Camera` の `fieldOfView` や、`Player.TeleportPlayerTo` とその引数の一覧です。機能の説明だけを伝えるより、実際の名前を示す方がモデルは該当する API を特定しやすくなります。

スクリプトの作成前に、意図どおり動くかどうかをゲーム内で確認する方法をモデルに尋ねます。それでも解決しなければ、モデルごとに苦手な点が異なるので、別のモデルを試します。

## 関連ページ [#see-also]

[Lua を始める](/lua/getting-started/)、[API リファレンス](/lua/api/)、[実行コンテキストと権限](/lua/api/context-and-permissions/)、[セキュリティガイド](/lua/security/)。
