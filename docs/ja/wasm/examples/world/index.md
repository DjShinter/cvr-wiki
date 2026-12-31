---
title: ワールドコンテキストのサンプル
description: "ワールドの WASM スクリプトでプロップより広がる機能と、ワールドでの制約、ゲームのサンプル一覧です。"
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

ワールドスクリプトでは最も多くの機能を利用できます。プロップで使える機能に加えて、`FileStorage`（プレイヤーの許可が必要）、`WorldPermissions`、`WorldSettings`、実行時のオブジェクト作成とワールド専用の Unity の型が使え、ワールド自身のシーン内にあるすべてのオブジェクトを変更できます。進行状況の保存や全員での状態の共有が必要なゲームの多くは、ワールドでの実装に適しています。

## ワールドスクリプトで利用できる機能 [#what-world-scripts-can-do]

ワールドスクリプトは、プロップスクリプトの全機能を利用できます。これには `LocalPlayer.CharacterController` によるローカルプレイヤーの移動や動作の調整（`TeleportTo`、`SetPosition`、`SetVelocity`、`AddForce`、`LaunchCharacter`、`SetImmobilized`、`SetJumpImpulse`、`SetMaxWalkSpeed`、`SetOverrideGravity`、`IgnoreCollision` など）、`LocalPlayer.Respawn()` によるリスポーン、`Portal.SetPosition` と `SetRotation` によるポータルの移動が含まれます。ワールドに限って利用できる機能は以下のとおりです。

プレイヤーごと、ワールドごとのデータを保存するには `FileStorage` を使います。プレイヤーによる `FileStorageApiAllowed` の許可が必要で、現行のゲームビルドでは新規ファイルを作成する前に `FileStorageReadRawFiles` も許可されている必要があります。`WorldPermissions.Request(...)` でユーザーの識別情報、ファイルストレージ、HTTPS へのアクセス権限をリクエストでき、`OnWorldPermissionsChanged` でプレイヤーが選んだ許可の状態を確認できます。`WorldSettings.SetPropVisibility` と `WorldSettings.SetPlayerVisibility` は利用できます。CCK の `WorldSettings` では `SetPropUsability`、`SetPenVisibility`、`SetPenUsability` はコメント内にしかないため、Unity にもスクリプトモジュールにも存在せず、呼び出すとコンパイルできません。`World.GetCurrentWorld()` は存在しますが、現行のゲームビルドでは例外が発生します（ゲームログには `NotImplementedException` が表示されます）。`Name` と `ContentId` も同様です。

ワールドスクリプトはワールドシーン内のあらゆるオブジェクトを読み書きでき、`Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)` でオブジェクトを作成できます。`Graphics`、`GraphicsBuffer`、`ComputeBuffer`、`ComputeShader`、`RenderParams` も利用できます。

プレイヤーの入力も変更できます。`OnInputReady()` という名前のメソッド内で `CVRInput.Set*` を使って値を設定すると、そのフレームのプレイヤー入力が置き換わります。`OnInputReady` の外や、プロップとアバターでの書き込みは反映されません。

## ワールドスクリプトの制約 [#what-world-scripts-still-cannot-do]

ワールド内に存在するプロップやアバターでも、ほかのプレイヤーのコンテンツなので変更できません。書き込もうとすると、対象がスクリプトの属するコンテンツではないことを示す例外が発生します。ただしプロップの削除は可能です。`prop.Destroy()` はローカルプレイヤーがスポーンしたプロップを削除します。ほかのプレイヤーのプロップには、メニューで Hide を選んだ場合と同じく、このクライアント上でのみ非表示にする効果があります。ワールドスクリプトは全クライアントで実行されるため、全クライアントで呼び出せば全員からプロップが見えなくなります（[CVR API](/wasm/api/cvr-bindings/#prop)）。ほかのプレイヤーを直接移動させることもできません。各クライアントが移動させられるのはローカルプレイヤーだけなので、対象のクライアントにメッセージを送り、受信側でローカルプレイヤーを移動させます。

ポータルの作成やプロップのスポーンはできず、`FileStorage` と `Networking` の範囲外でファイルシステムやネットワークにアクセスすることもできません。ワールド権限には HTTPS Requests がありますが、現行の CCK のモジュールにはスクリプトからリクエストを実行する API がありません。`[DefaultExecutionOrder]` を付けてもビルドはできますが、現行の CCK では効果がないため、スクリプト同士を含め、実行順序は指定できません。順序が重要な場合は、スクリプトから別のスクリプトを呼び出します。

## 実装パターン [#patterns-that-work]

`Start` で権限を一度リクエストし、`OnWorldPermissionsChanged` で許可の状態に応じた処理を行います。このイベントはワールドの読み込み時に保存済みの許可状態で実行され、プレイヤーが新たな選択を適用するたびに再び実行されます。

スコア、手番、ゲームの進行段階などの共有状態は、1 人のプレイヤーに更新権限を割り当てて管理します。現行のゲームビルドでは `Networking.GetInstanceOwner()` が実際のプレイヤーを返さないため、更新権限の割り当てには使えません。各クライアントが `Player.GetAllPlayers()` の結果からネットワーク ID が最も小さいプレイヤーを選べば、全クライアントで同じ結果になります（[ネットワーク通信](/wasm/networking#authority-patterns)にヘルパーがあります）。メッセージを受信するたびに、送信元が想定した更新権限を持つプレイヤーか確認します。メッセージは `BufferWriter` で組み立て、`BufferReader` で読み取ります。1 バイトのタグといくつかの値で構成すると JSON よりも小さく、データ量も予測しやすくなります。

`FileStorage.WriteFile` はファイル全体を書き直すため、保存が必要なイベントに合わせるかタイマーで保存し、毎フレームは書き込みません。HUD のテキストも状態が変わったときに更新します。ゲームプレイの終了時には `LocalPlayer.CharacterController.Reset()` または `ResetOverrideGravity()` でプレイヤーに加えた変更を元に戻します。

## 実装上の注意点 [#common-mistakes]

長いプレイヤー一覧の検索や大きな一時オブジェクトの生成を毎フレーム行うなど、1 回のイベントで処理量に上限のない実装は避けます。スクリプトの呼び出しごとに計算時間の上限があり、ワールドでは 10 から 200 ミリ秒です。上限を超えた呼び出しは停止し、ゲームログにエラーが記録されます。詳しい数値は[制限](/wasm/limits/)、上限内に収める方法は[パフォーマンス](/wasm/performance/)で確認できます。

`OnApplicationQuit`、`OnApplicationFocus`、`OnApplicationPause`、`OnGUI` は一度も呼び出されません。Unity の `[RuntimeInitializeOnLoadMethod]` と CCK の `[WasmRuntimeInitializeOnLoadMethod]` はスクリプトでは利用できず、ビルドもできないため、初期化処理は `Awake` または `Start` に記述します。

`Time.time` はゲーム起動からの秒数なので、セッションをまたぐ時間の計算やクライアント間の時刻の比較には不向きです。スクリプト内で実際の UTC 時刻を取得できる `DateTimeOffset.UtcNow` を使います。

## ワールドスクリプトの動作確認 [#testing-world-scripts]

CCK のビルダーで Build & Test を実行すると、ローカルクライアントにワールドが読み込まれます。1 人用のゲームロジック、保存、権限の確認ダイアログを検証できます。ネットワーク通信を伴う機能は、ワールドをアップロードし、別のクライアント（ほかのプレイヤーまたは別のアカウント）から同じインスタンスに参加して確認します。ワールドの保存ファイルと権限の選択をリセットするには、[05：ファイルストレージに保存するメモ帳](../05-file-storage-notepad.md)の説明に従い、`%LOCALAPPDATA%\ChilloutVR\WorldData\` 内の該当するフォルダーを削除します。Build & Test では独自のワールド ID を使うため、アップロードしたワールドとはフォルダーが異なります。

## 収録サンプル [#examples-in-this-section]

| サンプル | 内容 |
|---------|---------------|
| [クリッカーゲーム](/wasm/examples/world/clicker/) | ボタン 1 つでカウントを増やし、しきい値に達すると要素を解放します。 |
| [放置ゲーム](/wasm/examples/world/idle/) | 時間経過で資源が増え、不在中も進行します。 |
| [ビジュアルノベル](/wasm/examples/world/visual-novel/) | 会話文を徐々に表示する分岐型の会話ツリーです。 |
| [ターン制ゲーム](/wasm/examples/world/turn-based/) | 2 人で遊ぶマス目のゲームで、更新権限を持つプレイヤーがすべての手を検証します。 |
| [RPG](/wasm/examples/world/rpg/) | 1 人用の RPG で、能力値、レベルアップ、保存と読み込みを扱います。 |
| [ネットワーク同期 RPG](/wasm/examples/world/networked-rpg/) | 複数人用の RPG で、更新権限を持つプレイヤーがパーティーを管理します。 |

## 関連ページ [#related]

アクセス制御の仕組みは[権限](/wasm/permissions/)、プレイヤーが選べる権限は[ワールド権限](/wasm/world-permissions/)で確認できます。セーブデータについては[ファイルストレージ](/wasm/file-storage/)、クライアント間のメッセージについては[ネットワーク通信](/wasm/networking/)を参照します。
