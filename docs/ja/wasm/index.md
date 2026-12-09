---
title: WASM スクリプティング
description: ChilloutVR が Wasmtime を使って C# スクリプトをサンドボックス内で WebAssembly として実行する仕組みを紹介します。アーキテクチャ、スクリプトの作成方法、権限、API リファレンス、サンプルへの案内もあります。
tags: [wasm, scripting]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "8b7df6cdf4ed"
---

CVR は C# スクリプトを WebAssembly モジュールとして、組み込みの Wasmtime ランタイム上で実行します。CCK は .NET 10 プレビューの NativeAOT ツールチェーンと WASI SDK 25 でスクリプトをコンパイルします。クライアントが読み込むモジュールは、ワールド、プロップ、アバターのいずれも、コンテンツのルートにつき 1 つです。ワールドでは公開 API をすべて使えますが、プロップとアバター向けの API には、オブジェクトの作成、グローバル設定、ワールド用サービスが含まれません。

このセクション全体で対象とするのは、CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）と、public-scripting 2026-12-08 版（ゲームビルド 27217775、スクリプティング対応の安定版 2026.4.0）です。

> WASM コンテンツは、安定版に追従する public-scripting ブランチと public-nightly の両方ですでに動作します。一方、そのコンテンツのビルドに使う WASM 対応 CCK は、まだクローズドテストの段階です。CVR の Lua スクリプティングは今後 WASM に置き換わる予定で、公開 API とツールチェーンは現在も CCK のリリースごとに変わります。

## ワールド、プロップ、アバターのスクリプト [#world-prop-and-avatar-scripts]

| | ワールド | プロップ | アバター |
| --- | --- | --- | --- |
| ホスト側のリンカー | ワールド用リンカー | プロップ用リンカー | プロップ用リンカー |
| 呼び出し 1 回あたりの計算時間の上限 | 10～200 ms | 2～50 ms | 2～50 ms |
| オブジェクトの作成（`Instantiate`、`AddComponent`、`new GameObject`、`new Material`、`new Mesh`、`new RenderTexture`、および `new Texture2D` の大半のオーバーロード） | 可 | 不可 | 不可 |
| レンダリング、物理、時間、品質のグローバル設定 | 可 | 不可 | 不可 |
| `Input`、コンピュートシェーダー、`Graphics`（`DrawMeshInstanced` のオーバーロード 1 つを除く） | 可 | 不可 | 不可 |
| `World`、`WorldSettings`、`WorldPermissions`、`FileStorage` | 可 | 不可 | 不可 |
| Player、Prop、Portal、Networking、LocalPlayer の API | 可 | 可 | アクセスチェックのないメンバーのみ（ゲッターと `Networking`） |
| アクセスチェックのある Unity メンバー（`transform.position` を含む、ほぼすべて） | 可 | アクセスが許可された対象で可 | 不可。例外が発生します。 |
| オーナーコンテキスト | `Any` | スポーンしたプレイヤーでは `Self`、それ以外では `Other` | このビルドでは `None` |

プロップやアバターのスクリプトにワールド専用 API の呼び出しがあっても、コンパイルと読み込みは成功しますが、その呼び出しには何の効果もありません。現行のゲームビルドではアバターの制限がさらに厳しく、アクセスチェックを行うメンバーはどれも、アバターから呼び出すと例外が発生します。Unity のメンバーでアクセスチェックがないのは `Debug.Log*`、`Object.ToString`、`Object.GetHashCode` だけです。バインドされたメンバーのうち、アバターで動作するものは約 137 個あり、その大半は CVR のゲッターです。詳しい仕組みは[アーキテクチャ](architecture.md)と[権限](permissions.md)で確認できます。

プロップスクリプトを作成するときは、まず[プロップのスクリプティングガイド](/wasm/prop-scripting/)を参照します。プロップから使える API のほか、プレイヤーの視点を基準に狙いを定めてレイキャストする方法、クリック入力の取得方法、エラーを出さず何も処理しない呼び出しを説明しています。

## 実装前の確認事項 [#before-you-write-code]

Unity のすべてのメンバーにバインディングがあるわけではありません。バインディングがないメンバーや、ワールド以外でワールド専用のメンバーを使っても、ビルドは成功します。実行時に返るのは `0`、`false`、ゼロベクトル、または `null` ではないものの、最初に使った時点で失敗するハンドルのいずれかで、どの場合も呼び出し自体はエラーをログに記録しません。通常の Unity と同じように動くとは限らないため、実装前に[型リファレンス](/wasm/api/types/)や[バインディング一覧](/wasm/api/bindings-surface/)で使うメンバーの記載を確認し、対象のコンテンツ種別のページにも目を通します。次の表では、人や AI アシスタントが特に間違えやすい点を取り上げます。

| 質問 | 現行のゲームビルドでの答え |
| --- | --- |
| プロップでマウスやキーボードの入力を取得できますか？ | `UnityEngine.Input` はワールド専用です。`CVR.CVRInput` を読み取ってください。デスクトップではマウスの左ボタンが `InteractRight`、右ボタンが `GripRight` です。[CVR の入力](/wasm/api/cvr-input/)を参照してください。 |
| `OnMouseDown` などの `OnMouse*` イベントは発火しますか？ | どのコンテンツ種別でも発火しません。[イベント](/wasm/events/)を参照してください。 |
| プロップからレイキャストできますか？ | できます。`Physics` の全クエリがプロップにバインドされています。`Ray` を取るオーバーロードや `QueryTriggerInteraction` も使えます。`Physics.gravity` の設定だけはワールド専用です。 |
| プロップはどの視点から狙いを定めますか？ | `Camera.main`（読み取り専用）を使います。取得できない場合は `LocalPlayer.PlayerObject.GetViewPoint()` を使えます。 |
| 入力処理はどこで実行されますか？ | スクリプトはすべてのクライアントで実行されます。`WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` のときだけ入力を処理してください。この条件はスポーンしたプレイヤーのクライアントでだけ成立します。 |
| プロップからオブジェクトを作成したり、コンポーネントを追加したりできますか？ | できません。プロップでは `Instantiate`、`AddComponent`、`new GameObject()`、`new Material(...)`、`new Mesh()` やテクスチャのコンストラクターは、一部の例外を除いてスタブになります。必要なものは最初からプロップに組み込み、有効と無効を切り替えてください。`new MaterialPropertyBlock()` や `new Keyframe(...)` のような小さな値オブジェクトは使えます。`new PhysicMaterial()` と引数が 8 個の `new Texture2D(...)` オーバーロードも、ゲーム側の Unity 2022 の互換インポートによってプロップ用にバインドされています。 |
| アバタースクリプトから何を呼び出せますか？ | アクセスチェックのないメンバーだけです。CVR のゲッター（`Player`、`Avatar`、`AvatarPoint`、`Prop`、`Portal`、`CharacterController` のゲッター）、`Networking`、`WasmUtils.GetOwnerContext`、`Debug.Log*` が該当します。`transform.position` や `SetActive` など、それ以外は現行のゲームビルドで `WasmAccessDeniedException` をスローします。`GetOwnerContext()` は `None` で、装着者側で動くスクリプトのメッセージは他のクライアントに届きません。ほかのプレイヤーに見える処理やネットワーク通信を行う処理は、取り付けたプロップに入れてください。[アクセサリーの切り替え](/wasm/examples/avatar/accessory-toggle/)を参照してください。 |
| `Rigidbody.velocity` は使えますか？ | ワールドとプロップで使えます。ゲームは Unity 2022 の互換インポートを両方のリンカーに登録しており、CCK のモジュールが提供する Unity 2022 の名前から、対応する Unity 6 のメンバーを呼び出せます。`velocity` は `linearVelocity` を読み書きし、`drag` と `angularDrag` はそれぞれ `linearDamping` と `angularDamping` に対応します。`Object.GetInstanceID`、`TMP_Text.enableWordWrapping`、`PhysicMaterial` に加え、ほかにも約 60 個のメンバーが同じ仕組みで使えます。セッターで書き込む場合と `GetInstanceID` を呼び出す場合は、対象がスクリプトの属するコンテンツ内にある必要があります。アバターでは、アクセスチェックのある他の呼び出しと同様に例外が発生します。[公開されていない API](/wasm/api/not-exposed/#unity-2022-names)を参照してください。 |
| スクリプトから CVR Wheel Hub Controller を操作できますか？ | CCK の車両コンポーネントには WASM バインディングがないため、直接は操作できません。Animator を介して入力を制御する、CVR Parameter Stream から速度を読み取る、または自分で `WheelCollider` を制御する方法があります。[CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller/#from-a-wasm-script)を参照してください。 |
| ワールドでファイルを保存できますか？ | `FileStorage` を使えます。ユーザーによる `FileStorageApiAllowed` の許可が必要です。現行のゲームビルドでファイルを作成するには `FileStorageReadRawFiles` も必要です。エディター内テストモードでは新しいストレージの実装が動くため、この問題が表面化しません。[ファイルストレージ](/wasm/file-storage/#differences-in-the-current-game-build)を参照してください。 |
| 途中参加したプレイヤーにも、それ以前のネットワークメッセージが届きますか？ | 届きません。`Start` でオーナーに現在の状態を問い合わせてください。[ネットワーク通信](/wasm/networking/)を参照してください。 |

## プレーンテキスト版 [#reading-these-pages-as-plain-text]

各ページの Markdown 版は、https://cvr.wiki/wasm/events.md や https://cvr.wiki/wasm/prop-scripting.md のように、アドレスの末尾に `.md` を付けると取得できます。通常のアドレスに `Accept: text/markdown` を指定してリクエストしても、同じ内容が返ります。全ページの一覧は https://cvr.wiki/llms.txt にあり、https://cvr.wiki/wasm/llms-full.txt と https://cvr.wiki/wasm/api/llms-full.txt では、それぞれのセクション全体を 1 つのファイルで取得できます。ツールがレンダリング後のページの要約しか返さなかったり、コードブロックを省いたりする場合に利用できます。

## WASM セクションの構成 [#how-this-section-is-organized]

### 入門 [#start-here]

[クイックスタート](/wasm/quickstart/)の手順に沿って進めると、5 分で「Hello, world!」のスクリプトを実行できます。AI ツールの支援を受けて作成する場合は、[AI を使ったスクリプトの作成](/wasm/ai-assisted-authoring/)を参照し、[プロンプトビルダー](/wasm/prompt-builder/)を使います。

### 基本概念 [#concepts]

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

問題が起きたときは、[トラブルシューティング](/wasm/troubleshooting/)や[コンパイルエラーとデバッグ](/wasm/errors-and-debugging/)で原因と対処方法を確認でき、[スクリプトバリデーター](/wasm/validator/)でスクリプトを検証できます。VRChat での制作経験がある場合は、[UdonSharp との対応表](/wasm/udonsharp-mapping/)で WASM との対応を確認できます。

### ビルド [#build]

[ビルドパイプライン](/wasm/build-pipeline/)では、ビルド時に生成される `WasmModule.csproj` や `dotnet publish` の工程に加え、必要に応じてビルドツールをインストールする仕組みを説明しています。

### 入出力 [#io]

通信に使う `SendType` やバッチ処理、送信上限、送信可否の事前確認については[ネットワーク通信](/wasm/networking/)で、ワールドごとにファイルをキーバリューストアとして管理する仕組みと容量上限については[ファイルストレージ](/wasm/file-storage/)で説明しています。

### パフォーマンス [#performance]

[パフォーマンス](/wasm/performance/)では、ゲストとホストの間の呼び出しにかかるコストと、キャッシュやバッチ処理の使い方、メモリ割り当てを抑える方法を説明しています。

### API リファレンス [#api-reference]

API を調べるときは、まず[API リファレンス](/wasm/api/)の概要を確認します。

| ページ | 内容 |
| --- | --- |
| [バインディング一覧](/wasm/api/bindings-surface/) | バインド済みの全 Unity 型。ワールド専用の型には印が付いています。 |
| [CVR のホスト関数](/wasm/api/cvr-bindings/) | `CVR` インポートモジュール（`Player_fn_GetUserId_1` など）。 |
| [LocalPlayer.CharacterController](/wasm/api/character-controller/) | ローカルプレイヤーの移動と物理演算。 |
| [UnityEngine の公開 API](/wasm/api/unity-surface/) | Unity のバインディングを生成し、リンカーごとに分けてガードを適用する仕組み。 |
| [公開されていない API](/wasm/api/not-exposed/) | サンドボックスで使えない機能と、その代わりに使える機能。 |

### サンプル [#examples]

[サンプル一覧](/wasm/examples/)には、[アバター](/wasm/examples/avatar/)、[プロップ](/wasm/examples/prop/)、[ワールド](/wasm/examples/world/)のコンテキスト別サンプルに加え、[UdonSharp からの移植例](/wasm/examples/ports/)も掲載しています。ほかのクリエイターによるスクリプトは、[コミュニティサンプル](/wasm/community-examples/)で確認できます。

## 実装の参照先 [#reference-sources]

ゲーム側のホストランタイムでは、`WasmScripting` 名前空間（`Assembly-CSharp.dll`）に VM、バインディング、ガードがあり、`ABI_RC.Systems.WasmScripting` にコンテンツの読み込みとランタイムをつなぐ処理や権限ページの実装があります。生成された Unity バインディングは `WasmScripting.Bindings.*` 以下にまとまっています。

CCK のエディター機能とビルド処理は `Assembly-CSharp-Editor.dll` にコンパイルされます（`WasmBuildProcessor`、`WasmBuildUtility`、`CCKWasmProjectDescriptorEditor`）。一方、ランタイムのミラー実装や属性、列挙型、スタブ、バインディングは `Assembly-CSharp.dll` にコンパイルされ、主に `WasmScripting`、`WasmScripting.Bindings.*`、`WasmScripting.Enums`、`CVR` の各名前空間に属します。

CCK には Wasmtime が `Assets/CVR.CCK.Wasm/Wasmtime/` に同梱されており、`CVR.Wasmtime.dll` と、`win-x64` および `android-aarch64` 向けのネイティブランタイムが含まれます。
