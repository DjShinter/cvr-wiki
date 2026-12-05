---
title: WASM スクリプティング
description: ChilloutVR が C# スクリプトを Wasmtime のサンドボックス内で WebAssembly として実行する仕組みと、アーキテクチャ、作成手順、権限、API リファレンス、サンプルの参照先を紹介します。
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8315589578f0"
---

CVR は、組み込みの Wasmtime ランタイム内で C# スクリプトを WebAssembly モジュールとして実行します。CCK は .NET 10 プレビューの NativeAOT ツールチェーンと WASI SDK 25 でスクリプトをコンパイルし、クライアントはコンテンツのルートごと、つまりワールド、プロップ、アバターごとにモジュールを 1 つ読み込みます。ワールドでは公開 API をすべて使えます。プロップとアバターでは、オブジェクトの作成、グローバル設定、ワールド用サービスが使えません。

このセクションの内容は、CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）と、2026-11-28 の public-scripting ゲームビルド（ビルド 27001621）に基づいています。

> 現在の状況：WASM コンテンツは、安定版リリースに追随する public-scripting ブランチと public-nightly ブランチですでに動作しますが、ビルドに使う WASM 対応 CCK はまだクローズドテスト中です。将来的には CVR の Lua スクリプティングを置き換える予定で、利用できる API とツールチェーンは、CCK のリリースごとに現在も変化しています。

## ワールド、プロップ、アバターのスクリプト

| | ワールド | プロップ | アバター |
| --- | --- | --- | --- |
| ホスト側のリンカー | ワールド用リンカー | プロップ用リンカー | プロップ用リンカー |
| 呼び出し 1 回あたりの計算時間の上限 | 10～200 ms | 2～50 ms | 2～50 ms |
| オブジェクトの作成（`Instantiate`、`AddComponent`、`new GameObject`、`new Material`、`new Mesh`、`new Texture2D`、`new RenderTexture`） | 可 | 不可 | 不可 |
| レンダリング、物理、時間、品質のグローバル設定 | 可 | 不可 | 不可 |
| `Input`、コンピュートシェーダー、`Graphics` | 可 | 不可 | 不可 |
| `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | 可 | 不可 | 不可 |
| Player、Prop、Portal、Networking、LocalPlayer の API | 可 | 可 | アクセスチェックのないメンバーのみ（ゲッターと `Networking`） |
| アクセスチェックのある Unity メンバー（`transform.position` を含む、ほぼすべて） | 可 | アクセスが許可された対象で可 | 不可。例外が発生します。 |
| オーナーコンテキスト | `Any` | スポーンしたプレイヤーでは `Self`、それ以外では `Other` | このビルドでは `None` |

プロップやアバターからワールド専用の API を呼んでも、コンパイルと読み込みは通りますが、呼び出し自体は何もしません。アバターにはさらに制限があります。現行のゲームビルドでは、アクセスチェックのあるメンバーを呼ぶとすべて例外になり、Unity メンバーは `Debug.Log*`、`Object.ToString`、`Object.GetHashCode` を除いてこれに該当します。アバターで実行できるバインド済みのメンバーは約 137 個で、その大半が CVR のゲッターです。詳しくは[アーキテクチャ](architecture.md)と[権限](permissions.md)を参照してください。

プロップのスクリプトを書くなら、まず[プロップのスクリプティングガイド](/wasm/prop-scripting/)を読んでください。プロップから呼び出せる API、プレイヤーの視点から狙いを定めてレイを飛ばす方法、クリック入力の取得方法、エラーを出さずに何もしない呼び出しを解説しています。

## コードを書く前に

Unity のメンバーには、バインドされていないものがあります。使えないメンバーやワールド専用のメンバーを呼んでもビルドは通り、`0`、`false`、ゼロベクトル、または `null` ではないものの最初に使った時点で失敗するハンドルが返ります。いずれの場合も、その呼び出し自体はエラーをログに残しません。使う前に、[型リファレンス](/wasm/api/types/)や[バインディング一覧](/wasm/api/bindings-surface/)でメンバーごとの記載を確認してください。通常の Unity と同じように動くと考えず、対象のコンテンツ種別のページも読んでください。次の表は、人や AI アシスタントがよく間違える点をまとめたものです。

| 質問 | 現行のゲームビルドでの答え |
| --- | --- |
| プロップでマウスやキーボードの入力を取得できますか？ | `UnityEngine.Input` はワールド専用です。`CVR.CVRInput` を読み取ってください。デスクトップではマウスの左ボタンが `InteractRight`、右ボタンが `GripRight` です。[CVR の入力](/wasm/api/cvr-input/)を参照してください。 |
| `OnMouseDown` などの `OnMouse*` イベントは発火しますか？ | どのコンテンツ種別でも発火しません。[イベント](/wasm/events/)を参照してください。 |
| プロップからレイキャストできますか？ | できます。`Physics` の全クエリがプロップにバインドされています。`Ray` を取るオーバーロードや `QueryTriggerInteraction` も使えます。`Physics.gravity` の設定だけはワールド専用です。 |
| プロップはどの視点から狙いを定めますか？ | `Camera.main`（読み取り専用）を使います。取得できない場合は `LocalPlayer.PlayerObject.GetViewPoint()` を使えます。 |
| 入力処理はどこで実行されますか？ | スクリプトはすべてのクライアントで実行されます。`WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` のときだけ入力を処理してください。この条件はスポーンしたプレイヤーのクライアントでだけ成立します。 |
| プロップからオブジェクトを作成したり、コンポーネントを追加したりできますか？ | できません。プロップでは `Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()` や、すべてのテクスチャコンストラクターがスタブです。必要なものは最初からプロップに組み込み、有効と無効を切り替えてください。`new MaterialPropertyBlock()` や `new Keyframe(...)` のような小さな値オブジェクトは使えます。 |
| アバタースクリプトから何を呼び出せますか？ | アクセスチェックのないメンバーだけです。CVR のゲッター（`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal`、`CharacterController` のゲッター）、`Networking`、`WasmUtils.GetOwnerContext`、`Debug.Log*` が該当します。`transform.position` や `SetActive` など、それ以外は現行のゲームビルドで `WasmAccessDeniedException` をスローします。`GetOwnerContext()` は `None` で、装着者側で動くスクリプトのメッセージは他のクライアントに届きません。ほかのプレイヤーに見える処理やネットワーク通信を行う処理は、取り付けたプロップに入れてください。[アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)を参照してください。 |
| `Rigidbody.velocity` は使えますか？ | 使えません。現行のゲームビルドでは、CCK のモジュールがまだ提供している Unity 2022 の名前（`velocity`、`drag`、`angularDrag`、`Object.GetInstanceID`、`TMP_Text.enableWordWrapping` など、ほかに約 110 個）のバインディングが削除され、`linearVelocity` など Unity 6 の名前もバインドされていません。ワールドでもコンパイルは通りますが、呼び出しても何もせず、既定値を返します。速度は `rb.GetPointVelocity(rb.worldCenterOfMass)` で読み取り、`AddForce(..., ForceMode.VelocityChange)` で変更してください。[公開されていない API](/wasm/api/not-exposed/#unity-2022-names-the-game-no-longer-binds)を参照してください。 |
| スクリプトから CVR Wheel Hub Controller を操作できますか？ | CCK の車両コンポーネントには WASM バインディングがないため、直接は操作できません。Animator を介して入力を制御する、CVR Parameter Stream から速度を読み取る、または自分で `WheelCollider` を制御する方法があります。[CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script)を参照してください。 |
| ワールドでファイルを保存できますか？ | `FileStorage` を使えます。ユーザーによる `FileStorageApiAllowed` の許可が必要です。現行のゲームビルドでファイルを作成するには `FileStorageReadRawFiles` も必要です。エディター内テストモードでは新しいストレージの実装が動くため、この問題が表面化しません。[ファイルストレージ](/wasm/file-storage/#differences-in-the-current-game-build)を参照してください。 |
| 途中参加したプレイヤーにも、それ以前のネットワークメッセージが届きますか？ | 届きません。`Start` でオーナーに現在の状態を問い合わせてください。[ネットワーク通信](/wasm/networking/)を参照してください。 |

## プレーンテキストでページを読む

各ページのアドレスに `.md` を付けると、Markdown 版を取得できます。たとえば https://cvr.wiki/wasm/events.md や https://cvr.wiki/wasm/prop-scripting.md です。通常のアドレスへのリクエストに `Accept: text/markdown` を指定しても、同じ内容が返ります。https://cvr.wiki/llms.txt には全ページの一覧があり、https://cvr.wiki/wasm/llms-full.txt と https://cvr.wiki/wasm/api/llms-full.txt には、それぞれセクション全体が 1 つのファイルにまとまっています。ツールが表示済みのページの要約しか返さない場合や、コードブロックを省く場合に使えます。

## このセクションの構成

### はじめに

[クイックスタート](/wasm/quickstart/)では、5 分で「Hello, world!」のスクリプトを動かせます。AI ツールを使う場合は、[AI を使ったスクリプトの作成](/wasm/ai-assisted-authoring/)を読み、[プロンプトビルダー](/wasm/prompt-builder/)を使ってください。

### 基本概念

| ページ | 内容 |
| --- | --- |
| [API の規約](/wasm/api-conventions/) | メソッド形式の API、名前空間、命名規則。 |
| [アーキテクチャ](/wasm/architecture/) | Wasmtime の接続、ワールド用とプロップ用のリンカー、コンテンツのルートごとに 1 つの Store。 |
| [ランタイムのライフサイクル](/wasm/runtime-lifecycle/) | 読み込み、インスタンス化、イベント配信、後片付け。 |
| [WASM スクリプトの作成](/wasm/authoring/) | `WasmBehaviour` の継承、イベントの検出、`CCKWasmProjectDescriptor`。 |
| [イベント](/wasm/events/) | Unity、物理、ゲームのイベント。 |
| [権限](/wasm/permissions/) | リンカーの分離、オーナーとスコープのチェック。 |
| [ワールド権限](/wasm/world-permissions/) | ユーザーの許可が必要な機能（ユーザー識別情報、ストレージ、HTTP ドメイン）。 |
| [シリアライズ](/wasm/serialization/) | `[WasmSerialized]`、`[NonWasmSerialized]`、既定値。 |
| [制限](/wasm/limits/) | 計算時間の上限、ガード、容量上限。 |
| [Unity イベントの参照先の付け替え](/wasm/unity-events-rewiring/) | `Button.onClick` がスクリプトに届く仕組み。 |

問題が起きたら、[トラブルシューティング](/wasm/troubleshooting/)、[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)、[スクリプトバリデーター](/wasm/validator/)を参照してください。VRChat での制作経験がある場合は、[UdonSharp との対応表](/wasm/udonsharp-mapping/)を参照してください。

### ビルド

[ビルドパイプライン](/wasm/build-pipeline/)では、生成される `WasmModule.csproj`、`dotnet publish` の工程、ビルドツールが必要になったときにインストールされる仕組みを説明しています。

### 入出力

[ネットワーク通信](/wasm/networking/)では `SendType`、バッチ処理、送信上限、送信可否の事前確認を説明しています。[ファイルストレージ](/wasm/file-storage/)では、ワールドごとにキーと値の形でファイルを保存する仕組みと容量上限を説明しています。

### パフォーマンス

[パフォーマンス](/wasm/performance/)では、ゲストとホスト間の呼び出しコスト、キャッシュ、バッチ処理、メモリ割り当てを抑える方法を説明しています。

### API リファレンス

まず[API リファレンス](/wasm/api/)を参照してください。

| ページ | 内容 |
| --- | --- |
| [バインディング一覧](/wasm/api/bindings-surface/) | バインド済みの全 Unity 型。ワールド専用の型には印が付いています。 |
| [CVR のホスト関数](/wasm/api/cvr-bindings/) | `CVR` インポートモジュール（`Player_fn_GetUserId_1` など）。 |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | ローカルプレイヤーの移動と物理演算。 |
| [UnityEngine の公開 API](/wasm/api/unity-surface/) | Unity のバインディングを生成し、リンカーごとに分けてガードを適用する仕組み。 |
| [公開されていない API](/wasm/api/not-exposed/) | サンドボックスで使えない機能と、その代わりに使える機能。 |

### サンプル

[サンプル一覧](/wasm/examples/)には、[アバター](/wasm/examples/avatar/)、[プロップ](/wasm/examples/prop/)、[ワールド](/wasm/examples/world/)のコンテキスト別サンプルと、[UdonSharp からの移植例](/wasm/examples/ports/)があります。他のクリエイターが書いたスクリプトは[コミュニティサンプル](/wasm/community-examples/)にまとめています。

## 実装の参照先

ゲーム側では、ホストランタイムの VM、バインディング、ガードは `WasmScripting` 名前空間の `Assembly-CSharp.dll` 内にあります。コンテンツの読み込みをつなぐ処理と権限ページは `ABI_RC.Systems.WasmScripting` にあります。生成された Unity バインディングは `WasmScripting.Bindings.*` 以下にあります。

CCK 側では、エディターとビルドのコードが `Assembly-CSharp-Editor.dll` にコンパイルされます（`WasmBuildProcessor`、`WasmBuildUtility`、`CCKWasmProjectDescriptorEditor`）。ランタイムのミラー実装、属性、列挙型、スタブ、バインディングは `Assembly-CSharp.dll` にコンパイルされ、主に `WasmScripting`、`WasmScripting.Bindings.*`、`WasmScripting.Enums`、`CVR` 名前空間に入ります。

Wasmtime は CCK の `Assets/CVR.CCK.Wasm/Wasmtime/` に含まれます。`CVR.Wasmtime.dll` と、`win-x64` および `android-aarch64` 向けのネイティブランタイムが同梱されています。
