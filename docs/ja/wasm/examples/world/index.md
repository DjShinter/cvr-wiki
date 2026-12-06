---
title: ワールドコンテキストのサンプル
description: "ワールドの WASM スクリプトでプロップより広がる機能と、ワールドにも適用される制約を説明し、収録したゲームのサンプルをすべて紹介します。"
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

ワールドスクリプトでは、プロップ向けの機能に加え、`FileStorage`（利用には権限が必要です）、`WorldPermissions`、`WorldSettings`、`World`、ワールド専用の Unity の型まで、すべてのバインディングを利用できます。オブジェクトが読み込み済みのワールドシーンに含まれていれば、スコープのチェックで書き込みが許可されます。大半のゲームではデータを永続化し、更新権限を定めて状態を共有する必要があるため、ワールドでの実装が適しています。

## ワールドスクリプトで利用できる機能 [#what-world-scripts-can-do]

ワールドスクリプトでは、プロップスクリプトのすべての機能に加え、`LocalPlayer.CharacterController` の `TeleportTo`、`SetPosition`、`SetVelocity`、`AddForce`、`LaunchCharacter`、`SetImmobilized`、`SetJumpImpulse`、`SetMaxWalkSpeed`、`SetOverrideGravity`、`IgnoreCollision` などを使って、ローカルプレイヤーを移動させたり、動作を調整したりできます。ローカルプレイヤーをリスポーンさせるには、`LocalPlayer.Respawn()` を呼び出します。

ワールドごとのセーブデータは `FileStorage` で扱えます。利用には `FileStorageApiAllowed` が必要で、現行のゲームビルドでファイルを作成する場合は `FileStorageReadRawFiles` も必要です。ユーザーの識別情報へのアクセス、HTTP 通信、ストレージの利用について、ユーザーの許可を求めるには `WorldPermissions.Request(...)` を使います。表示の切り替えには `WorldSettings.SetPropVisibility` と `WorldSettings.SetPlayerVisibility` が使えます。CCK のスタブにあるほかの `WorldSettings` メソッド（`SetPropUsability`、`SetPenVisibility`、`SetPenUsability`）にはまだホストバインディングがないため、呼び出しても何も起きません。現在のワールド名は `World.GetCurrentWorld().Name` で、コンテンツ ID は `ContentId` で読み取れます。

ワールドシーン内の Transform はスコープ `Self` で読み書きでき、ポータルの位置と向きは `Portal.SetPosition` と `SetRotation` で変更できます。`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` も利用できます。

入力を書き換えるには、`CVRInput.Set*` を `OnInputReady()` メソッド内から呼び出します。ワールドの VM はイベントの直後に値をゲーム側へ書き戻すため、このメソッドがなければ値は反映されません。

## ワールドスクリプトの制約 [#what-world-scripts-still-cannot-do]

リモートアバターは外部コンテンツにあたり、スコープのチェックで書き込みが許可されないため、ワールドスクリプトからその階層を変更できません。また、各クライアントが移動させられるのはローカルプレイヤーに限られます。ほかのプレイヤーを動かす場合は、対象のクライアントにメッセージを送り、受信側でローカルプレイヤーを移動させます。

ポータルの作成やプロップのスポーンはできません。ファイルシステムやネットワークへの直接アクセスもできず、利用できる範囲は `FileStorage`、`Networking`、HTTP 権限で許可されたものに限られます。`[DefaultExecutionOrder]` で指定できる実行順序は 1 つの VM 内のビヘイビアーに限られるため、Unity や CVR のシステムに対するスクリプトの実行順序は変更できません。

## 実装パターン [#patterns-that-work]

起動時に `Start` で権限を一度リクエストし、`OnWorldPermissionsChanged` で許可の状態を確認し直します。

スコア、手番、ゲームの進行段階といった共有状態は、1 人のプレイヤーに更新権限を持たせて管理します。現行のゲームビルドでは `Networking.GetInstanceOwner()` が実際のプレイヤーを返さないため、各クライアントが `Player.GetAllPlayers()` で取得した一覧からネットワーク ID が最も小さいプレイヤーを選びます。この方法なら、どのクライアントでも同じプレイヤーが選ばれます。選出に使うヘルパーは[ネットワーク通信](/wasm/networking#authority-patterns)にあります。メッセージを受信するたびに送信元を確認し、この方法で選んだプレイヤーか、別途指定したプレイヤーからのメッセージだけを受け付けます。メッセージは `BufferWriter` で組み立て、`BufferReader` で読み取ります。1 バイトのタグといくつかの基本型の値を組み合わせると、JSON よりデータが小さくなり、同じ値を常に同じバイト列にできます。

`FileStorage.WriteFile` はファイル全体を書き直すため、毎フレームの保存は行いません。保存が必要なイベントに合わせて書き込むか、変更のたびにタイマーを起動し直し、最後の変更から一定時間が経過したときに書き込みます。HUD の TMP テキストも、状態が変わったときだけ更新します。ゲームプレイの終了時には、`LocalPlayer.CharacterController.Reset()` または `ResetOverrideGravity()` でプレイヤーに加えた変更を元に戻します。

## 実装上の注意点 [#common-mistakes]

プレイヤー一覧の検索や一時オブジェクトの生成など、処理量に上限を設けていない処理を毎フレーム実行するのは避けます。ホストからゲストへの呼び出しには毎回、エポックで管理する計算時間の上限があり、現行のゲームビルドではワールドの VM の上限は 50 ミリ秒です。この上限に達すると VM でトラップが発生します。処理を上限内に収める方法は[パフォーマンス](/wasm/performance/)で確認できます。

`OnApplicationQuit` など、許可されていないイベントは配信されず、Unity の `[RuntimeInitializeOnLoadMethod]` を付けたコードも実行されません。初期化処理には `Start` または CCK の `[WasmRuntimeInitializeOnLoadMethod]` を使います。

`Time.time` はシーンを読み込むとリセットされるため、実際の時刻を扱う用途には適しません。セッションをまたいで経過時間を求める場合は、`DateTimeOffset.UtcNow` を使います。

## 収録サンプル [#included-in-this-book]

| サンプル | 内容 |
|---------|---------------|
| [クリッカーゲーム](/wasm/examples/world/clicker/) | ボタン１つでカウントを増やし、しきい値に達するとオブジェクトを解放します。 |
| [放置ゲーム](/wasm/examples/world/idle/) | 時間経過で資源が増え、プレイヤーが離れている間も進行します。 |
| [ビジュアルノベル](/wasm/examples/world/visual-novel/) | 会話を１文字ずつ表示し、選択に応じて会話を分岐させます。 |
| [ターン制ゲーム](/wasm/examples/world/turn-based/) | ２人で遊ぶマス目のゲームです。更新権限を持つプレイヤーがすべての手を検証します。 |
| [RPG](/wasm/examples/world/rpg/) | １人用の RPG で、能力値、レベルアップ、保存と読み込みを扱います。 |
| [ネットワーク同期 RPG](/wasm/examples/world/networked-rpg/) | 複数人向けの RPG で、更新権限を持つプレイヤーがパーティーを管理します。 |

## 関連ページ [#related]

アクセス制御の仕組みは[権限](/wasm/permissions/)、ユーザーの許可が必要な機能は[ワールド権限](/wasm/world-permissions/)で確認できます。セーブデータの扱いは[ファイルストレージ](/wasm/file-storage/)、クライアント間のメッセージのやり取りは[ネットワーク通信](/wasm/networking/)に説明があります。
