---
title: ワールドコンテキストのサンプル
description: "ワールドの WASM スクリプトでプロップに加えてできること、ワールドでもできないこと、収録しているゲームのサンプルを紹介します。"
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

ワールドスクリプトは、すべてのバインディングを利用できます。プロップで使えるものに加え、`FileStorage`（権限が必要）、`WorldPermissions`、`WorldSettings`、`World`、ワールド専用の Unity 型も使えます。対象が読み込み済みのワールドシーンに含まれていれば、シーン内のオブジェクトへの書き込みはスコープのチェックを通ります。ほとんどのゲームにはデータの永続化や、更新権限を管理した共有状態が必要なので、ワールドでの実装が適しています。

## ワールドスクリプトでできること

ワールドスクリプトはプロップスクリプトの機能をすべて使えます。さらに、`LocalPlayer.CharacterController` の `TeleportTo`、`SetPosition`、`SetVelocity`、`AddForce`、`LaunchCharacter`、`SetImmobilized`、`SetJumpImpulse`、`SetMaxWalkSpeed`、`SetOverrideGravity`、`IgnoreCollision` などを使って、ローカルプレイヤーを移動させたり、動作を調整したりできます。`LocalPlayer.Respawn()` を呼ぶと、プレイヤーがリスポーンします。

ワールドごとのセーブデータには `FileStorage` を使えます。`FileStorageApiAllowed` が必要で、現行のゲームビルドではファイルの作成に `FileStorageReadRawFiles` も必要です。`WorldPermissions.Request(...)` では、ユーザー識別情報、HTTP、ストレージへのアクセス権限をユーザーに求めます。`WorldSettings.SetPropVisibility` と `WorldSettings.SetPlayerVisibility` は利用できます。CCK のスタブに含まれるほかの `WorldSettings` メソッド（`SetPropUsability`、`SetPenVisibility`、`SetPenUsability`）にはまだホストバインディングがなく、呼び出しても何も起きません。ワールドスクリプトは `World.GetCurrentWorld().Name` と `ContentId` も読み取れます。

ワールドシーン内の Transform は読み書きできます（スコープは `Self`）。`Portal.SetPosition` と `SetRotation` でポータルの位置や向きを変えられます。`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` も使えます。

入力を書き換える `CVRInput.Set*` は、`OnInputReady()` メソッド内で使ってください。ワールドの VM はイベントの直後に値をゲーム側に書き戻します。このメソッドがなければ値は反映されません。

## ワールドスクリプトでもできないこと

リモートアバターは外部コンテンツにあたり、スコープのチェックを通らないため、ワールドスクリプトからその階層を変更することはできません。また、各クライアントが動かせるのは自分のローカルプレイヤーだけです。ほかのプレイヤーを動かすには、そのプレイヤーにメッセージを送り、相手のクライアントで自分を移動させてください。

ポータルを作成したり、プロップをスポーンしたりすることはできません。ファイルシステムやネットワークに直接アクセスすることもできず、`FileStorage`、`Networking`、HTTP 権限で許可された範囲に限られます。`[DefaultExecutionOrder]` は１つの VM 内のビヘイビアーだけを並べ替えるため、Unity や CVR のシステムに対するスクリプトの実行順序も変更できません。

## 実装パターン

`Start` で権限を一度リクエストし、`OnWorldPermissionsChanged` で再確認してください。

スコア、手番、ゲームの進行段階などを共有するときは、１人のプレイヤーに更新権限を持たせてください。現行のゲームビルドでは `Networking.GetInstanceOwner()` が実際のプレイヤーを返さないため、この用途には使えません。各クライアントが `Player.GetAllPlayers()` からネットワーク ID が最も小さいプレイヤーを選ぶと、全員が同じプレイヤーを選べます（ヘルパーは [ネットワーク通信](/wasm/networking#authority-patterns) を参照）。メッセージを受け取るたびに、送信元が想定するプレイヤー（その方法で選んだプレイヤーか、別途指定したプレイヤー）か確認してください。メッセージは `BufferWriter` で書き込み、`BufferReader` で読み取ります。１バイトのタグに基本型の値をいくつか組み合わせると、JSON より小さく、バイト列の形式も一定に保てます。

`FileStorage.WriteFile` はファイル全体を書き直します。毎フレーム保存せず、保存が必要なイベントが起きたときか、変更が落ち着くまでタイマーで待ってから保存してください。HUD も同様に、TMP のテキストは状態が変わったときだけ更新してください。ゲームプレイが終わったら、`LocalPlayer.CharacterController.Reset()` か `ResetOverrideGravity()` でプレイヤーに加えた変更を元に戻してください。

## よくあるミス

プレイヤー一覧の検索や一時オブジェクトの生成など、毎フレームの処理量に上限がない処理は避けてください。ホストからゲストへの呼び出しには毎回、エポックによる計算時間の上限があります（現行のゲームビルドのワールド VM では５０ミリ秒）。上限に達すると VM でトラップが発生します。上限内で処理を収める方法は [パフォーマンス](/wasm/performance/) を参照してください。

`OnApplicationQuit` などの許可されていないイベントは配信されません。Unity の `[RuntimeInitializeOnLoadMethod]` を使ってもコードは実行されません。`Start` か、CCK の `[WasmRuntimeInitializeOnLoadMethod]` を使ってください。

`Time.time` はシーンが変わるとリセットされるので、実際の時刻を扱う用途には向きません。セッションをまたいで時間を計るには `DateTimeOffset.UtcNow` を使ってください。

## 収録サンプル

| サンプル | 内容 |
|---------|---------------|
| [クリッカーゲーム](/wasm/examples/world/clicker/) | ボタン１つでカウントを増やし、しきい値に達するとオブジェクトを解放します。 |
| [放置ゲーム](/wasm/examples/world/idle/) | 時間経過で資源が増え、プレイヤーが離れている間も進行します。 |
| [ビジュアルノベル](/wasm/examples/world/visual-novel/) | 会話を１文字ずつ表示し、選択に応じて会話を分岐させます。 |
| [ターン制ゲーム](/wasm/examples/world/turn-based/) | ２人で遊ぶマス目のゲームです。更新権限を持つプレイヤーがすべての手を検証します。 |
| [RPG](/wasm/examples/world/rpg/) | １人用の RPG で、能力値、レベルアップ、保存と読み込みを扱います。 |
| [ネットワーク同期 RPG](/wasm/examples/world/networked-rpg/) | 複数人向けの RPG で、更新権限を持つプレイヤーがパーティーを管理します。 |

## 関連ページ

アクセスの仕組みは [権限](/wasm/permissions/)、ユーザーの許可が必要な機能は [ワールド権限](/wasm/world-permissions/) を参照してください。セーブデータは [ファイルストレージ](/wasm/file-storage/)、クライアント間のメッセージのやり取りは [ネットワーク通信](/wasm/networking/) で説明します。
