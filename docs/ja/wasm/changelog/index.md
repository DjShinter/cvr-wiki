---
title: WASM CCK の変更履歴
description: "CVR WASM CCK の初回テストプレビューから 4.0.3-Preview.2-WASM までの全変更履歴を配布パッケージと照合してまとめます。"
tags: [wasm, changelog, history]
sourceHash: "a7d52193b82d"
---

クローズドテスト用ブランチで公開された CVR WASM CCK の全ビルドを記録しています。初期の `Preview.N-WASM.M` および `Release-WASM.M` から、`4.0.2 Preview.N` と `4.0.3` 系（最新は `4.0.3-Preview.2-WASM`）までが対象です。4.0.2 Preview.3 ではバインダーが刷新され、従来のビルド済みコンテンツが動作しなくなるため、アップグレード前に該当する項目を確認します。

各項目には開発者が投稿した変更履歴と、記録がある場合は Steam のビルド ID を掲載しています。Steam のブランチキーは伏せ、ブランチ名とビルド ID は記載しています。**［確認済み］** または **［投稿なし］** の記載は、開発者のチャットへの投稿と配布パッケージの中身を照合して確認したものです。

## バージョン別の変更履歴 [#versions]

| ページ | 対象ビルド |
| --- | --- |
| [4.0.3 ビルド](./4-0-3.md) | 4.0.3-Preview.2-WASM（最新） |
| [4.0.2 ビルド](./4-0-2.md) | Preview.1 から Preview.3-Wasm.44 |
| [4.0.1 ビルド](./4-0-1.md) | Release-WASM.35 から Release-WASM.38 |
| [4.0.0 リリースビルド](./4-0-0-release.md) | Release-WASM.28 から Release-WASM.34 |
| [4.0.0 プレビュービルド](./4-0-0-preview.md) | Preview.11.WASM.1 から Preview.27-WASM.27 |

## 主な変更点 [#at-a-glance]

| バージョン | ビルド ID | 主な変更 |
| --- | --- | --- |
| Preview.11.WASM.1 | なし | 初回配布です。Wasm モジュールが自動でダウンロードされ、`[ExternallyVisible]` を介した WASM メソッドの呼び出しが可能になりました。 |
| Preview.11-WASM.2 | なし | ローカルテストおよび Play Mode でのテストを修正しました。WasmBehaviour を作成するメニュー項目を追加しました。 |
| Preview.11-WASM.3 | なし | Interactable と WASM 間のメソッド呼び出しが双方向で動作するようになりました。 |
| Preview.11-WASM.4 | 20022802 | develop の変更を取り込み、`WasmScriptingBridge` の初期化の問題を解消しました。 |
| Preview.11-WASM.5 | 20023329 | `OnBecameVisible/Invisible` イベントが受け取れるようになり、LocalPlayer に `GetPosition/GetRotation` が追加されました。 |
| Preview.11-WASM.6 | なし | ワールドのビルドでライトマップデータが破損する不具合を修正しました。プロジェクトディスクリプターが追加され、Linux にも対応した可能性があります。 |
| Preview.12-WASM.8 | なし | `CCKWasmProjectDescriptor` コンポーネントが同梱されました。Wasm のビルド時に詳細な出力を有効にする設定も追加されました。 |
| Preview.12-WASM.9 | なし | バインダーのリンクを生成し直しました。 |
| Preview.12-WASM.10 | （NAK 20249206） | LocalPlayer の `Get/Set` プロパティを追加しました。ソースジェネレーターを修正しました。 |
| Preview.12-WASM.12 | なし | ポータルのイベントに対応し、`CustomRenderTexture`、`Texture2DArray`、`Texture3D` がバインドされました。WasmBehaviour をリフレクションなしで初期化できるようになりました。 |
| Preview.12-WASM.13 | 20599241 | `List<Object>` および `List<WasmBehaviour>` のシリアライズの不具合を修正しました。 |
| Preview.12-WASM.14 | 20599241 | **権限システムの導入。** バインディングで発生した例外を VM に転送するようになり、構造体のシリアライズにも対応しました。 |
| Preview.12-WASM.15 | なし | エディター用の属性は、プリプロセッサー定義 `UNITY_EDITOR_ATTRIBUTES` を設定したときに限り WASM モジュールに含まれるようになりました。 |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` が `Instantiate`、`AddComponent`、`GetComponent` に対応しました。CVR Input API と、FileStorage でのフォルダー作成処理が追加されました。 |
| Preview.13-WASM.17 | 20940079 | VR 入力の不具合と、FileStorage でファイルが nullptr になる問題を修正しました。 |
| Preview.13-WASM.18 | 21097861 | `GraphicsBuffer`、`GeometryUtility`、`CVRCamera` のバインディングが追加されました。コンテンツのコンテキストに応じたスクリプト用のプリプロセッサー定義が追加されました。 |
| Preview.13-WASM.18.1 | なし | Newtonsoft.Json のアセンブリが競合する問題を解消しました。 |
| Preview.16-WASM.18.1 | なし | Unity 2022 系でアップロードできるよう修正しました。 |
| Preview.16-WASM.19 | なし | `Unity.Mathematics` に対応しました。複数の部分宣言で構成される型をシリアライズできるようになり、ビヘイビアーがリフレクションなしで動作するようになりました。 |
| Preview.16-WASM.20 | なし | WasmBehaviour を基底とする継承チェーンに対応し、リフレクションを使わない `Object.Instantiate` の動作を修正しました。 |
| Preview.16-WASM.20.1 | なし | ゲームイベントの不具合を修正しました。 |
| Preview.16-WASM.20.2 | なし | WasmBehaviour の全イベントの動作を修正しました。 |
| Preview.16-WASM.21 | なし | シリアライズ処理を改修し、テストフレームワークを追加しました。WasmBehaviour の UnityEvent のシリアライズにも対応しました。 |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions` API の追加。** Username と UserId の取得がユーザー ID の取得権限で制限されるようになりました。ハンドルの管理を改修し、実行中断の方式が燃料方式からエポック方式に変わりました。 |
| Preview.27-WASM.23 | 22724834 | プロップの衝突時の除外レイヤーを扱う API が追加されました。 |
| Preview.27-WASM.24 | 22727107 | コンテキストを確認できる `WasmUtils` API が追加されました。Unity 側でバインディングの例外をログに出力するようになりました。 |
| Preview.27-WASM.25 | 22791065 | LocalPlayer に `IgnoreCollision`、`SetHeadHiddenCamera`、`Respawn` が追加されました。WorldSettings API が追加され、FileStorage で使用されていなかった権限のスタブが削除されました。 |
| Preview.27-WASM.26 | 22792582 | LocalPlayer に `SetPositionAndRotation` と `SignalDiscontinuity` が追加されました。Networking でサーバー時刻を扱うメソッドが追加されました。 |
| Preview.27-WASM.27 | 22810120 | **破壊的変更：CVR API のプロパティが `Get*()` メソッドに移行しました。** `CVR.Avatar` のバインディングを利用できるようになり、Username を取得する際のユーザー ID の取得権限が不要になりました。 |
| Release-WASM.28 | なし | **Release と名の付く最初の WASM CCK です。** すべての例外を `ScriptException` にラップし、ソースファイルと行番号、問題のある行のプレビュー、フレームごとのコールスタックを示すようになりました。ランタイムモジュールを 0.0.65 から 0.0.66 に更新しました。 |
| Release-WASM.29 | なし | コード量が多いプロジェクトで例外処理が壊れる不具合を解消しました。ランタイムモジュールを 0.0.66 から 0.0.67 に更新しました。 |
| Release-WASM.30 | なし | Unity の数学型が正しく機能しない問題を解消しました。ランタイムモジュールを 0.0.67 から 0.0.68 に更新しました。 |
| Release-WASM.31 | 23402374 | **.28 以来初めての公開 API の変更です。** `JointSpring`、`WheelCollider`、`WheelFrictionCurve`、`WheelHit`、`RequireComponent` 属性をバインドしました。対象の Behaviour が持つプロパティについて、UnityEvent の参照先の付け替えを改修しました。ランタイムモジュールを 0.0.68 から 0.0.71 に更新しました。 |
| Release-WASM.32 | なし | **CCK のベースバージョンが 4.0.0 から 4.0.1 に変わりました。** シリアライザーの大幅な改修により、Unity の見かけ上の null を正しく扱い、参照を `.Value` でラップするようになりました。プレビュービルドのファイル名を生成する新しい処理（`PreviewNumber`）が追加され、`CVRLineRendererHelper` の `[AddComponentMenu]` のラベルも修正されました。ランタイムモジュールを 0.0.71 から 0.0.72 に更新しました。 |
| Release-WASM.33 | なし | **緊急修正です。** シリアライザーが null に遭遇したときの処理を `return` から `continue` に変更しました。これまではリスト内の null 要素で処理が終了し、通知なしで保存データが欠落していました。ビルドプロセッサーは対象ごとのシリアライズをやめ、各 `WasmBehaviour` をあらかじめ一度ずつシリアライズしてディクショナリに格納するようになりました。CCK のエディター側限定の変更で、ランタイムモジュールは 0.0.72 のままです。 |
| Release-WASM.34 | なし | `WasmBehaviour` をシリアライズしても、`AnimationCurve` と `Gradient` の参照が保持されるようになりました。ランタイムモジュールを 0.0.72 から 0.0.73 に更新しました。 |
| Release-WASM.35 | なし | ファイル名のバージョンが `4.0.1` になりました。参照先の付け替えが完了するまで、ビルドプロセッサーが元のコンポーネントを保持するようになりました。UnityEvent のフィールドインデックスの不具合も解消しました。 |
| Release-WASM.36 | なし | **ソースコードに影響する破壊的変更です。** `LocalPlayer` の移動関連のメンバーが、新設された `LocalPlayer.CharacterController` API（約 140 メンバー）に移行しました。ランタイムモジュールは 0.0.75 です。 |
| Release-WASM.38 | なし | **ソースコードに影響する破壊的変更です。** `BufferReaderWriter` を `BufferReader` と `BufferWriter` に分割し、通信時のバイト列の形式を変更しました。通信上限は 4 倍になりました。カメラの描画コールバックが追加され、`GetComponent(string)` が削除されました。ランタイムモジュールは 0.0.81 です。 |
| 4.0.2 Preview.1 | 24425111 | CCK が 4.0.2 に更新され、ファイル名が `CCK_WASM_` で始まるようになりました。TMP のドロップダウンと入力欄、UGUI の `Selectable`、`Slider`、`Toggle` がバインドされました。旧 `LocalPlayer` のホスト関数が削除され、`CVRContentPlacard` が追加されました。FileStorage の安全性も強化されました。 |
| 4.0.2 Preview.2 | 25082814 | CCK のみの変更です。ワールドのビルドに Force Text でのシリアライズが不要になり、バイナリ形式のシーンでもライティングデータを複製できるようになりました。 |
| 4.0.2 Preview.3 | 25084587 | **破壊的変更：バインダーを刷新しました。** ワールド用とプロップ用でリンカーを分離し、すべてのホスト関数の名前を変更しました。文字列は UTF-8 になり、バージョン付きハンドル、計算時間の上限、ガード、CVR がビルドした Wasmtime のバインディングが導入されました。アップロード済みの旧コンテンツはビルドし直す必要があります。 |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **プロップに影響する破壊的変更：** `GameObject.AddComponent` がワールド専用になりました。`RenderParams` がワールド専用 API として復活し、オブジェクトを引数に渡す `TriggerScriptEvent` の不具合も修正されました。ランタイムモジュールは 0.0.86 です。 |
| 4.0.3-Preview.2-WASM | 記録なし | CCK が 4.0.3 になり、バインディングに変更はありません。フェイストラッキングの表情エントリーと検証、Animator の Update Mode のチェック、Parameter Stream の新しい種類が追加されました。WASM をビルドする際のエラー処理が厳格になり、FileStorage は CCK 側の実装だけが刷新されました。ランタイムモジュールは 0.0.86 のままです。 |

`Preview.27-WASM.2x` 系の全ビルドは Steam の `feature_wasm` ブランチで公開されました。それより古いビルドは、このブランチに集約される前に配布されたものです。`Release-WASM.28` では初めてファイル名から `Preview.N` という接頭辞がなくなり（`CCK_4.0.0_Release-WASM.28.unitypackage`）、API がまだ設計中だった段階でプレビューの表記が外れました。Release-WASM.35 からはファイル名が `4.0.1` になり、4.0.2 系で再びプレビューの表記に戻って `CCK_WASM_4.0.2_Preview.N.unitypackage`、その後 `CCK_4.0.2_Preview.3-Wasm.44.unitypackage` になりました。Release-WASM.34 以降は開発者から変更履歴が投稿されていないため、各項目は配布パッケージの内容のみを根拠にしています。アーカイブに `Release-WASM.37` のパッケージはありません。

## CCK の新規配布を伴わないクライアントビルド [#client-builds-without-a-cck]

以下は、新しい CCK のパッケージを伴わずに告知された `feature_wasm` のクライアントビルドです。CCK 欄には、それぞれのクライアントと組み合わせて使用する想定のパッケージを記載しています。

| 投稿日 | ビルド ID | CCK | 変更内容 |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | WasmVM のセットアップ時のログが整理されました。Wine と Proton でキャッシュからモジュールを読み込む試験的な機能を追加しました。WasmBehaviour のインスタンス化に失敗しても、VM 全体が停止することはなく、該当のビヘイビアーだけが無効になります。 |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | 配列、リスト、列挙型、WasmBehaviour を Unity と同様にシリアライズできるようになりました。WasmBehaviour は `partial` に変更して再コンパイルする必要があります。 |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers` が誤ってローカルプレイヤーを末尾に追加する不具合を解消しました。 |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | `Object.Instantiate` の呼び出しごとに、コンポーネントと UnityEvent のフィルタリングを実行するようになりました。 |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | スクリプトのコンテキストシステムで数千個のコンポーネントをラップする際に、著しく処理が遅くなる問題を修正しました。 |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | メソッドに引数として渡されるオブジェクトが、適切なスコープにあるか検証するようになりました。 |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | コンストラクターまたは `Object.Instantiate` で実行時に生成した Unity オブジェクトが、コンテンツの破棄時にまとめて破棄されるようになりました。同日に公開された 2 番目のビルドで `.materials` と `.mesh` もこの処理の対象になりました。 |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | メンバー単位でバインディングの権限を上書きできるようになりました。オーナーコンテキストが Any の場合の `GetComponent` のバインディングを修正しました。読み取り専用の `Transform` と `Camera` のバインディングが Any スコープにも開放されました。 |
| 2026-05-15 | 23246067 | Release-WASM.30 | 最新のナイトリーの内容を反映しました。 |
| 2026-05-25 | 23391138 | Release-WASM.30 | 最新のナイトリーに合わせて更新し、VM 内でオブジェクトからインデックスを引く処理も高速化しました。 |
| 2026-06-19 | 23814647 | Release-WASM.34 | 最新の安定版の内容を反映しました。 |
| 2026-06-30 | 23975742 | Release-WASM.34 | 最新の安定版の内容を反映しました。 |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | 公開スクリプティングブランチの内容と同期しました。 |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | GS2 を使用したビルドであるため、ほかのブランチのプレイヤーには合流できません。 |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | develop の最新の変更（GS2）を反映して再ビルドしました。Unity のスプラッシュ画面が表示されます。 |
| 2026-11-24 | 投稿なし | 4.0.2 Preview.3-Wasm.44 | GS2 に対応するため `public-scripting` と同期しました。4.0.2 でのバインダーの変更より前にビルドされたコンテンツは、再ビルドが必要です。 |
| 2026-11-27 | 投稿なし | 4.0.2 Preview.3-Wasm.44 | 最新のナイトリーと同期しました。クライアントの Unity 6 への移行でなくなった機能には、一時的に Unity 2022 の WASM バインディングが用意されています。 |

## public-scripting のクライアントビルド [#public-scripting-client-builds]

以下の `public-scripting` のクライアントビルドでは CCK の新規配布も開発者からの投稿もなかったため、実際のゲームビルドで変わった動作を記載しています。

### 2027-01-01 [#2027-01-01]

ビルド 27823568 でも WASM API に変更はなく、引き続き CCK 4.0.3-Preview.2-WASM を使用します。[2026.6.1 の音声関連の修正](/releases/2026-6-0#hotfix-202661)を参照してください。

### 2026-12-31 [#2026-12-31]

ビルド 27800895。CCK 4.0.3-Preview.2-WASM と組み合わせて使用します。バインディングは変更されていません。Scripts コンテンツフィルターで制限しているクライアントでは、アバターとプロップの WASM スクリプトが除去されるようになりました。またアバターポイントの取得メソッドが、リモートプレイヤーの Lookalike に追従するようになりました。[4.0.3 ビルド](./4-0-3.md#game-build-27800895)を参照します。

### 2026-12-20 [#2026-12-20]

ビルド 27542724。CCK 4.0.3-Preview.2-WASM と組み合わせて使用します。`AudioSource.SetSpatializerFloat` のバインディングがなくなり、`priority` と `spatialize` のセッターがワールド専用になりました。[4.0.3 ビルド](./4-0-3.md#game-build-27542724)を参照します。

## 記録の出典とラベル [#notes]

**開発者の投稿**の節は、CVR のクローズドテスト用チャンネルで告知された内容を、各ビルドの公開当時のまま引用しています。WASM CCK の開発元には公式の変更履歴ファイルがなく、時系列で変更をたどれるのはこれらの投稿だけです。

**［確認済み］**、**［投稿なし］**、**［訂正］** のラベルは、開発者による投稿以外に、配布済みのビルドや現行のゲームビルドを調査して分かったことを示しています。開発者の投稿と配布された実装が一致しない場合は実装を優先し、相違点も明記します。Steam のブランチキーは掲載していません。ブランチ名（`WASM`、`NAK`、`feature_wasm`）とビルド ID は原文どおりです。

## 関連ページ [#related]

[API の規約](../api-conventions.md)には一連の改修を経た現在の API の仕様を、[スクリプトの実行の仕組み](../architecture.md)には現行のランタイムの構成をまとめています。[スクリプトバリデーター](../validator.mdx)では、現時点の公開 API を基準に、入力したコードをその場で検証できます。
