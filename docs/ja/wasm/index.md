---
title: WASM スクリプティング
description: "ChilloutVR WASM スクリプティングの概要、ワールド、プロップ、アバタースクリプトでできること、よくある誤解、ガイド、API、サンプルを紹介します。"
tags: [wasm, scripting]
source: "WasmScripting.WasmBehaviour (Assembly-CSharp.dll)"
sourceHash: "fee85c1e1a73"
---

WASM スクリプティングでは、ワールド、プロップ、アバターに C# スクリプトを追加できます。`WasmBehaviour` は Unity の `MonoBehaviour` と同じような感覚で記述できます。ビルド時に CCK がそのコンテンツの全スクリプトを 1 つの WebAssembly モジュールにコンパイルします。コンテンツを読み込んだ各クライアントで、ゲームがそのモジュールをサンドボックス内で実行します。

このセクション全体は CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）と、ゲームの public-scripting 2027-01-01 版（ビルド 27823568）を対象としています。

> 現在の状況：WASM コンテンツは、安定版に追従する public-scripting ブランチと public-nightly の両方ですでに動作しますが、コンテンツをビルドするための WASM 対応 CCK はまだクローズドテスト中です。将来的には CVR の Lua スクリプティングを置き換える予定で、API とツールチェーンは今も CCK のリリースごとに変わります。

## ワールド、プロップ、アバターのスクリプト [#world-prop-and-avatar-scripts]

| | ワールド | プロップ | アバター |
| --- | --- | --- | --- |
| 呼び出し 1 回あたりの計算時間の上限 | 200 ms | 50 ms | 50 ms |
| スクリプトが属するコンテンツ内のオブジェクトの変更 | 可 | 可 | 不可。現行のゲームビルドでは例外が発生します |
| ほかのオブジェクト、プレイヤー、プロップの情報の読み取り | 可 | 可 | アクセスチェックのない CVR のゲッターのみ |
| オブジェクトの作成（`Instantiate`、`new GameObject`、`new Material`、Unity の `AddComponent`） | 可 | 不可 | 不可 |
| `AddComponent<T>()` による独自のスクリプトクラスの追加 | 不可。現行のゲームビルドでは例外が発生します | 不可。例外が発生します | 不可 |
| グローバル設定（レンダリング、物理、時間、品質）、`Input`、コンピュートシェーダー | 可 | 不可 | 不可 |
| `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | 可 | 不可 | 不可 |
| `Player`、`Prop`、`Portal`、`Networking`、`LocalPlayer` | 可 | 可 | 大半のゲッターと `Networking` のみ |
| `WasmUtils.GetOwnerContext()` | すべてのクライアントで `Any` | スポーンしたプレイヤーのクライアントでは `Self`、それ以外では `Other` | `None` |

プロップやアバターからワールド専用のメンバーを呼び出すコードはコンパイルも読み込みもできますが、実行しても何も処理されず、既定値が返ります。アバタースクリプトにはさらに厳しい制限があり、現行のゲームビルドではアクセスチェックのあるすべてのメンバーで例外が発生します。`transform.position` や `Time.deltaTime` も含め、Unity のほぼすべてのメンバーが該当します。詳しい規則は [スクリプトの実行の仕組み](architecture.md) と [スクリプトからアクセスできるもの](permissions.md) で確認できます。

プロップスクリプトを作成する場合は、まず [プロップのスクリプティングガイド](/wasm/prop-scripting/) を参照します。プロップから呼び出せる API、プレイヤーの視点を基準に狙いを定めてレイキャストする方法、クリック入力の取得方法、エラーを出さず何も処理しない呼び出しを説明しています。

## 実装前の確認事項 [#before-you-write-code]

Unity のすべてのメンバーが使えるわけではなく、実装されていない機能は 2 通りの失敗の仕方があります。CCK のモジュールに存在しないメンバーを使うとビルドが失敗し、通常は `CS1061`、`CS0117`、`CS0103`、`CS0246` のいずれかのエラーが出ます。プロップでワールド専用のメンバーを呼び出した場合など、コンパイルは通っても対象のコンテンツ種別では動作しないメンバーは、エラーを出さずに失敗します。返り値は `0`、`false`、ゼロベクトル、`null`、または `null` ではないものの、最初に使った時点で失敗するオブジェクト参照のいずれかで、どの場合もエラーはログに記録されません。メンバーを使う前に [型リファレンス](/wasm/api/types/) や [バインディング一覧](/wasm/api/bindings-surface/) の該当ページで確認します。次の表では、人や AI アシスタントが特に間違えやすい点を取り上げます。

| 質問 | 現行のゲームビルドでの答え |
| --- | --- |
| プロップでマウスやキーボードの入力を取得できますか？ | `UnityEngine.Input` はワールド専用なので、`CVR.CVRInput` を読み取ります。デスクトップではマウスの左ボタンが `InteractRight`、右ボタンが `GripRight` です。[CVR の入力](/wasm/api/cvr-input/) を参照します。 |
| `OnMouseDown` などの `OnMouse*` イベントは発火しますか？ | どのコンテンツ種別でも発火しません。[イベント](/wasm/events/#mouse-events) を参照します。 |
| プロップからレイキャストできますか？ | できます。`Physics` の全クエリがプロップ用にバインドされており、`Ray` を取るオーバーロードや `QueryTriggerInteraction` も使えます。`Physics.gravity` の設定だけはワールド専用です。 |
| プロップはどの視点から狙いを定めますか？ | `Camera.main`（読み取り専用）を使い、取得できない場合は `LocalPlayer.PlayerObject.GetViewPoint()` を使います。 |
| 入力処理はどのクライアントで実行されますか？ | スクリプトを実行するすべてのクライアントです。ワールドでは全クライアント、プロップでは Scripts コンテンツフィルターで許可しているクライアントが該当します。プロップでは、スポーンしたプレイヤーだけで成立する `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` を条件に入力を処理します。ワールドではすべてのクライアントで `GetOwnerContext()` が `Any` になるため、各クライアントでローカルプレイヤーの入力を取得し、ほかのクライアントに必要な情報を送ります。 |
| プロップからオブジェクトを作成したり、コンポーネントを追加したりできますか？ | Unity オブジェクトは作成できません。`Instantiate`、Unity コンポーネントを追加する `AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()`、テクスチャのコンストラクターはプロップでは何も処理しません。必要なものはあらかじめプロップに組み込み、有効と無効を切り替えます。`new MaterialPropertyBlock()` や `new Keyframe(...)` などの小さな値オブジェクトは使えます。`new PhysicMaterial()` や引数が 8 個の `new Texture2D(...)` も使えます。`AddComponent<T>()` で独自のスクリプトクラスを追加する場合も、現行のゲームビルドでは例外が発生します（エディター内の CCK のテストモードでのみ動作します）。Unity でオブジェクトにスクリプトを追加しておき、必要なら無効にしておいて `enabled` で有効にします。 |
| アバタースクリプトから何を呼び出せますか？ | アクセスチェックのないメンバーだけです。CVR のゲッター（`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal`、`CharacterController` のゲッター）、`Networking`、`WasmUtils.GetOwnerContext`、`Debug.Log*` が使えます。`transform.position`、`SetActive`、`Time.deltaTime`、`Player.GetUsername()` を含め、それ以外のメンバーはすべて例外が発生します。ほかのプレイヤーに見える処理やネットワーク通信を行う処理は、アバターに取り付けたプロップに入れます。[アバタースクリプト](/wasm/permissions/#avatar-scripts) と [アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/) を参照します。 |
| `WasmAccessDeniedException` を捕捉できますか？ | できません。ゲーム側のエラーはすべて、ゲームのメッセージを含む `WasmScripting.WasmRemoteException` としてスクリプトに届きます。`Exception` を捕捉し、メッセージを読み取ります。[スクリプトで例外が発生した場合](/wasm/architecture/#when-your-script-throws) を参照します。 |
| `[WasmSerialized]` でセッションをまたいで値を保持できますか？ | できません。エディターの値をビルドに引き継ぐための属性です。実行時にスクリプトで変更した値は保存されません。ワールドは `FileStorage` でデータを保存できます。[シリアライズ](/wasm/serialization/) を参照します。 |
| `Rigidbody.velocity` は使えますか？ | ワールドとプロップで Unity 2022 の名前のまま使えます。`velocity`、`drag`、`angularDrag` を記述します。CCK のモジュールには Unity 6 の名前 `linearVelocity`、`linearDamping`、`angularDamping` が存在せず、使うと `CS1061` が発生します。ゲームは旧名のメンバーの呼び出しを対応する Unity 6 のメンバーに渡します。`Object.GetInstanceID`、`TMP_Text.enableWordWrapping`、`PhysicMaterial` など、ほかにも約 60 個のメンバーが同じ仕組みで動作します。ほかのセッターと同じく、書き込み先はスクリプトが属するコンテンツ内にある必要があります。[公開されていない API](/wasm/api/not-exposed/#unity-2022-names) を参照します。 |
| スクリプトから CVR Wheel Hub Controller を操作できますか？ | CCK の車両コンポーネントには WASM バインディングがないため、直接は操作できません。Animator を介して入力を制御する、CVR Parameter Stream から速度を読み取る、または直接 `WheelCollider` を制御する方法があります。[CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script) を参照します。 |
| プロップから `AudioSource` の `priority` や `spatialize` を設定できますか？ | できません。どちらのセッターもワールド専用で、プロップでは何も処理しません。ただし、読み取りはできます。`SetSpatializerFloat` はどのコンテンツ種別でも何も処理せず、`false` を返します。プロップの音の聞こえ方は `spatialBlend`、`spread`、`minDistance`、`maxDistance` で調整します。[公開されていない API](/wasm/api/not-exposed/#in-the-module-but-not-callable) を参照します。 |
| ワールドでファイルを保存できますか？ | `FileStorage` を使えます。プレイヤーによる `FileStorageApiAllowed` の許可が必要です。現行のゲームビルドではファイルを作成するために `FileStorageReadRawFiles` も必要です。エディター内のテストモードでは新しいストレージの実装が動くため、この問題は表面化しません。[ファイルストレージ](/wasm/file-storage/#differences-in-the-current-game-build) を参照します。 |
| 途中参加したプレイヤーにも、それ以前のネットワークメッセージが届きますか？ | 届きません。`Start` で更新権限を持つクライアントに現在の状態を問い合わせます。[ネットワーク通信](/wasm/networking/) を参照します。 |

## プレーンテキスト版 [#reading-these-pages-as-plain-text]

各ページの Markdown 版は、https://cvr.wiki/wasm/events.md や https://cvr.wiki/wasm/prop-scripting.md のように、アドレスの末尾に `.md` を付けると取得できます。通常のアドレスに `Accept: text/markdown` を指定してリクエストしても、同じ内容が返ります。全ページの一覧は https://cvr.wiki/llms.txt にあり、https://cvr.wiki/wasm/llms-full.txt と https://cvr.wiki/wasm/api/llms-full.txt では、それぞれのセクション全体を 1 つのファイルで取得できます。ツールがレンダリング後のページの要約しか返さなかったり、コードブロックを省いたりする場合に便利です。

## WASM セクションの構成 [#how-this-section-is-organized]

### 入門 [#start-here]

[クイックスタート](/wasm/quickstart/) の手順に沿って進めると、数分で「Hello, world!」のスクリプトを実行できます。AI ツールの支援を受けて作成する場合は、[AI を使ったスクリプトの作成](/wasm/ai-assisted-authoring/) を参照し、[プロンプトビルダー](/wasm/prompt-builder/) を使います。

### 基本概念 [#concepts]

| ページ | 内容 |
| --- | --- |
| [API の規約](/wasm/api-conventions/) | Get と Set メソッド、インポートする名前空間、コピーとして取得されるリスト、名前が変更されたメンバー。 |
| [スクリプトの実行の仕組み](/wasm/architecture/) | コンテンツごとに 1 つのモジュール、オブジェクト参照、計算時間の上限、例外。 |
| [スクリプトのライフサイクル](/wasm/runtime-lifecycle/) | 読み込み順序、フレームイベント、コードを実行するクライアント、削除と再読み込み。 |
| [WASM スクリプトの作成](/wasm/authoring/) | スクリプトクラスの規則、複数のスクリプトの連携、コンパイル時の定義シンボル。 |
| [イベント](/wasm/events/) | 全イベントのシグネチャ、発火のタイミング、発火するクライアント。 |
| [スクリプトからアクセスできるもの](/wasm/permissions/) | スクリプトが属するコンテンツ、オーナー専用の呼び出し、拒否される呼び出し、アバターの制限。 |
| [ワールド権限](/wasm/world-permissions/) | ユーザー ID、ファイルストレージ、Web リクエストの利用をプレイヤーが許可する確認ダイアログ。 |
| [シリアライズ](/wasm/serialization/) | Inspector からフィールドに引き継がれる値、対応する型、UnityEvent フィールド。 |
| [制限](/wasm/limits/) | 計算時間の上限、ガード、容量上限。 |
| [UnityEvent からのスクリプトの呼び出し](/wasm/unity-events-rewiring/) | ボタン、トグル、スライダー、CVR Interactable からスクリプトのメソッドを呼び出す方法。 |

問題が起きたときは [トラブルシューティング](/wasm/troubleshooting/)、[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)、[スクリプトバリデーター](/wasm/validator/) を参照します。VRChat での制作経験がある場合は [UdonSharp との対応表](/wasm/udonsharp-mapping/) を参照します。

### ビルド [#build]

[ビルド](/wasm/build-pipeline/) では、Build & Test や Build & Upload を押したときの処理、初回のビルドでインストールされるもの、ビルドエラーの読み方、プロジェクトディスクリプターの設定を説明しています。

### 入出力 [#io]

[ネットワーク通信](/wasm/networking/) では `SendType`、バッチ処理、通信上限、送信可否の事前確認を説明しています。[ファイルストレージ](/wasm/file-storage/) ではワールドごとのファイルと容量上限を説明しています。

### パフォーマンス [#performance]

[パフォーマンス](/wasm/performance/) では、ゲーム側の処理を呼び出すコスト、キャッシュ、バッチ処理、メモリ割り当てを抑える方法を扱います。

### API リファレンス [#api-reference]

API を調べるときは、まず [API リファレンスの概要](/wasm/api/) を確認します。

| ページ | 内容 |
| --- | --- |
| [バインディング一覧](/wasm/api/bindings-surface/) | バインド済みの全 Unity 型。ワールド専用の型には印が付いています。 |
| [CVR API](/wasm/api/cvr-bindings/) | 全 CVR API の呼び出しと、利用できるコンテンツ種別、アクセスの規則。 |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | ローカルプレイヤーの移動と物理演算。 |
| [UnityEngine の公開 API](/wasm/api/unity-surface/) | バインドされている Unity のメンバーと、ワールド専用のメンバー。 |
| [公開されていない API](/wasm/api/not-exposed/) | サンドボックスで使えない機能と、代わりに使える機能。 |

### サンプル [#examples]

[サンプル一覧](/wasm/examples/) には、[アバター](/wasm/examples/avatar/)、[プロップ](/wasm/examples/prop/)、[ワールド](/wasm/examples/world/) のコンテンツ種別ごとのサンプル集と、[UdonSharp からの移植例](/wasm/examples/ports/) が掲載されています。ほかのクリエイターが作成したスクリプトは [コミュニティの WASM サンプル](/wasm/community-examples/) にまとめられています。
