---
title: WASM CCK の変更履歴
description: CVR WASM CCK の初回テストプレビューから 4.0.3-Preview.2-WASM までの変更を、配布パッケージと照合した記録です。
tags: [wasm, changelog, history]
sourceHash: "52a770a7f377"
---

CVR WASM CCK のクローズドテスト用ブランチで公開された全ビルドの記録です。初期の `Preview.N-WASM.M` と `Release-WASM.M` から、`4.0.2 Preview.N` と `4.0.3` までを扱います。最新ビルドは `4.0.3-Preview.2-WASM` です。4.0.2 Preview.3 でバインダーが刷新され、それ以前にビルドしたコンテンツは動作しなくなるため、CCK を更新する前に Preview.3 の項目を確認します。

各ビルドの項目には開発者が投稿した変更履歴を掲載し、Steam のビルド ID も記録があれば併記しています。Steam のブランチ名とビルド ID は掲載し、ブランチキーは伏せています。**［確認済み］** または **［投稿なし］** のラベルが付いた記述は、パッケージの内容と開発者のチャット投稿を照らし合わせて得たものです。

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
| Preview.11.WASM.1 | なし | 初回配布。Wasm モジュールを自動ダウンロードし、`[ExternallyVisible]` で WASM 内のメソッドを呼び出せるようになりました。 |
| Preview.11-WASM.2 | なし | ローカルテストと Play Mode でのテストを修正し、WasmBehaviour を作成するメニュー項目を追加しました。 |
| Preview.11-WASM.3 | なし | Interactable と WASM の間で双方向にメソッドを呼び出せるようになりました。 |
| Preview.11-WASM.4 | 20022802 | develop の変更を取り込み、`WasmScriptingBridge` の初期化を修正しました。 |
| Preview.11-WASM.5 | 20023329 | `OnBecameVisible/Invisible` イベントを接続し、LocalPlayer に `GetPosition/GetRotation` を追加しました。 |
| Preview.11-WASM.6 | なし | ワールドをビルドするとライトマップデータが壊れる問題を修正しました。プロジェクトディスクリプターが追加され、Linux でも動作する可能性があります。 |
| Preview.12-WASM.8 | なし | `CCKWasmProjectDescriptor` コンポーネントと、Wasm ビルドの詳細出力を切り替える設定が追加されました。 |
| Preview.12-WASM.9 | なし | バインダーのリンクを再生成しました。 |
| Preview.12-WASM.10 | （NAK 20249206） | LocalPlayer の `Get/Set` プロパティを追加し、ソースジェネレーターを修正しました。 |
| Preview.12-WASM.12 | なし | ポータルイベントを追加し、`CustomRenderTexture`、`Texture2DArray`、`Texture3D` をバインドしました。WasmBehaviour の初期化にリフレクションが不要になりました。 |
| Preview.12-WASM.13 | 20599241 | `List<Object>` と `List<WasmBehaviour>` のシリアライズを修正しました。 |
| Preview.12-WASM.14 | 20599241 | **権限システムが導入されました。** バインディングの例外を VM へ転送し、構造体をシリアライズできるようになりました。 |
| Preview.12-WASM.15 | なし | プリプロセッサー定義 `UNITY_EDITOR_ATTRIBUTES` を設定した場合に限り、エディター用の属性が WASM モジュールに含まれます。 |
| Preview.13-WASM.16 | 20913710 | `WasmBehaviour` に `Instantiate`、`AddComponent`、`GetComponent` を追加しました。CVR Input API と FileStorage のフォルダー作成処理も追加されました。 |
| Preview.13-WASM.17 | 20940079 | VR 入力と FileStorage のファイルが nullptr になる問題を修正しました。 |
| Preview.13-WASM.18 | 21097861 | `GraphicsBuffer`、`GeometryUtility`、`CVRCamera` のバインディングと、コンテンツのコンテキストに応じたスクリプト用のプリプロセッサー定義を追加しました。 |
| Preview.13-WASM.18.1 | なし | Newtonsoft.Json のアセンブリの競合を修正しました。 |
| Preview.16-WASM.18.1 | なし | Unity 2022 系でのアップロードを修正しました。 |
| Preview.16-WASM.19 | なし | `Unity.Mathematics` が追加されました。複数の部分宣言に分かれた型をシリアライズでき、ビヘイビアーにリフレクションが不要になりました。 |
| Preview.16-WASM.20 | なし | WasmBehaviour を間接的に継承する型に対応し、リフレクションを使わない場合の `Object.Instantiate` を修正しました。 |
| Preview.16-WASM.20.1 | なし | ゲームイベントを修正しました。 |
| Preview.16-WASM.20.2 | なし | WasmBehaviour の全イベントを修正しました。 |
| Preview.16-WASM.21 | なし | シリアライズ処理を見直し、テストフレームワークを追加しました。WasmBehaviour の UnityEvent をシリアライズできるようになりました。 |
| Preview.22-WASM.22 | 22346714 | **`WorldPermissions` API が追加されました。** Username と UserId にユーザー ID の取得権限が必要になりました。ハンドル管理を見直し、実行の中断は燃料方式からエポック方式に変わりました。 |
| Preview.27-WASM.23 | 22724834 | プロップの衝突除外レイヤー用 API を追加しました。 |
| Preview.27-WASM.24 | 22727107 | コンテキストを取得する `WasmUtils` API を追加し、バインディングの例外を Unity 側に記録するようにしました。 |
| Preview.27-WASM.25 | 22791065 | LocalPlayer に `IgnoreCollision`、`SetHeadHiddenCamera`、`Respawn` を追加しました。WorldSettings API が追加され、使われていない FileStorage の権限スタブが削除されました。 |
| Preview.27-WASM.26 | 22792582 | LocalPlayer に `SetPositionAndRotation` と `SignalDiscontinuity` を追加しました。Networking にサーバー時刻を取得するメソッドが追加されました。 |
| Preview.27-WASM.27 | 22810120 | **破壊的変更として、CVR API のプロパティが `Get*()` メソッドになりました。** `CVR.Avatar` のバインディングが使えるようになり、Username の取得にはユーザー ID の取得権限が不要になりました。 |
| Release-WASM.28 | なし | **最初の Release 版 WASM 対応 CCK です。** すべての例外が `ScriptException` にラップされ、ソースファイルと行番号、該当行のプレビュー、フレームごとのコールスタックが表示されます。ランタイムモジュールは 0.0.65 から 0.0.66 になりました。 |
| Release-WASM.29 | なし | コード量の多いプロジェクトで例外処理が動作しない問題を修正しました。ランタイムモジュールは 0.0.66 から 0.0.67 になりました。 |
| Release-WASM.30 | なし | Unity の数学型が動作しない問題を修正しました。ランタイムモジュールは 0.0.67 から 0.0.68 になりました。 |
| Release-WASM.31 | 23402374 | **WASM.28 以降で初めて公開 API が変わりました。** `JointSpring`、`WheelCollider`、`WheelFrictionCurve`、`WheelHit`、`RequireComponent` 属性がバインドされました。対象の Behaviour のプロパティについて、UnityEvent の参照先を付け替える処理を見直しました。ランタイムモジュールは 0.0.68 から 0.0.71 になりました。 |
| Release-WASM.32 | なし | **CCK のベースバージョンが 4.0.0 から 4.0.1 になりました。** シリアライザーが刷新され、Unity の見かけ上の null を正しく扱い、参照は `.Value` でラップするようになりました。プレビュービルドのファイル名を生成する新しい処理（`PreviewNumber`）が追加され、`CVRLineRendererHelper` の `[AddComponentMenu]` のラベルが修正されました。ランタイムモジュールは 0.0.71 から 0.0.72 になりました。 |
| Release-WASM.33 | なし | **緊急修正です。** シリアライザーで null を処理する際の `return` が `continue` に変わりました。以前はリストの null 要素で処理が打ち切られ、エラーが出ないまま保存データが壊れていました。ビルドプロセッサーは対象ごとに処理する代わりに、各 `WasmBehaviour` を事前に一度だけシリアライズして辞書に格納します。変更は CCK のエディター側だけで、ランタイムモジュールは 0.0.72 のままです。 |
| Release-WASM.34 | なし | `AnimationCurve` と `Gradient` への参照は、`WasmBehaviour` のシリアライズ後も保持されます。ランタイムモジュールは 0.0.72 から 0.0.73 になりました。 |
| Release-WASM.35 | なし | ファイル名が `4.0.1` になりました。ビルドプロセッサーは参照先の付け替えが終わるまで元のコンポーネントを残します。UnityEvent のフィールドインデックスも修正されました。 |
| Release-WASM.36 | なし | **ソースコードに影響する破壊的変更です。** `LocalPlayer` の移動関連メンバーは新しい `LocalPlayer.CharacterController` API（約 140 メンバー）に移りました。ランタイムモジュールは 0.0.75 です。 |
| Release-WASM.38 | なし | **ソースコードに影響する破壊的変更です。** `BufferReaderWriter` は `BufferReader` と `BufferWriter` に分かれ、通信時のバイト列の形式が変わりました。通信の上限は 4 倍になりました。カメラのレンダリングコールバックが追加され、`GetComponent(string)` は削除されました。ランタイムモジュールは 0.0.81 です。 |
| 4.0.2 Preview.1 | 24425111 | CCK が 4.0.2 になり、ファイル名に `CCK_WASM_` が付きました。TMP のドロップダウンと入力欄、UGUI の `Selectable`、`Slider`、`Toggle` のバインディングを追加しました。旧 `LocalPlayer` ホスト関数を削除し、`CVRContentPlacard` を追加しました。FileStorage の検証も強化されました。 |
| 4.0.2 Preview.2 | 25082814 | CCK 側のみの変更です。ワールドのビルド時に Force Text でのシリアライズが不要になり、バイナリ形式のシーンのライティングデータも複製できるようになりました。 |
| 4.0.2 Preview.3 | 25084587 | **破壊的変更として、バインダーが刷新されました。** ワールド用とプロップ用のリンカーが分かれ、すべてのホスト関数が改名されました。文字列は UTF-8 に切り替わり、バージョン付きハンドル、計算時間の上限、ガード、CVR がビルドした Wasmtime バインディングが導入されました。以前にアップロードしたコンテンツは再ビルドが必要です。 |
| 4.0.2 Preview.3-Wasm.44 | 25090977 | **プロップに影響する破壊的変更として、`GameObject.AddComponent` がワールド専用になりました。** `RenderParams` がワールド専用で復帰しました。オブジェクト引数付きの `TriggerScriptEvent` が修正されました。ランタイムモジュールは 0.0.86 です。 |
| 4.0.3-Preview.2-WASM | 記録なし | CCK が 4.0.3 になりました。バインディングに変更はありません。フェイストラッキングの表情エントリーと検証、Animator の Update Mode の確認、Parameter Stream の新しい種類が追加されました。WASM ビルドのエラー検出が強化され、CCK 側の FileStorage が書き換えられました。ランタイムモジュールは 0.0.86 のままです。 |

`Preview.27-WASM.2x` の各ビルドは、いずれも Steam の `feature_wasm` ブランチで配布されました。それ以前の配布は、このブランチに集約される前のものです。API はまだ設計段階でしたが、`Release-WASM.28` で初めてファイル名から `Preview.N` の接頭辞が外れました（`CCK_4.0.0_Release-WASM.28.unitypackage`）。Release-WASM.35 以降はファイル名に `4.0.1` が入り、4.0.2 系ではプレビューの表記に戻って `CCK_WASM_4.0.2_Preview.N.unitypackage`、続いて `CCK_4.0.2_Preview.3-Wasm.44.unitypackage` という名前になりました。

Release-WASM.34 以降は開発者による変更履歴の投稿がないため、該当する項目は配布パッケージの内容だけをもとに記載しています。なお、アーカイブに `Release-WASM.37` のパッケージはありません。

## CCK の新規配布を伴わないクライアントビルド [#client-builds-without-a-cck]

新しい CCK パッケージの配布を伴わずに発表された `feature_wasm` のクライアントビルドをまとめています。CCK 欄は、各クライアントビルドと組み合わせて使う想定のパッケージです。

| 投稿日 | ビルド ID | CCK | 変更内容 |
| --- | --- | --- | --- |
| 2025-10-08 | 20308432 | Preview.12-WASM.12 | WasmVM の初期化ログを整理し、Wine と Proton でキャッシュからモジュールを読み込む試験的な処理を追加しました。WasmBehaviour をインスタンス化できない場合は、そのビヘイビアーだけが無効になります。 |
| 2025-10-30 | 20596438 | Preview.12-WASM.13 | Unity と同様に配列、リスト、列挙型、WasmBehaviour をシリアライズできるようになりました。WasmBehaviour を `partial` にして再コンパイルする必要があります。 |
| 2025-11-11 | 20735372 | Preview.12-WASM.13 | `GetAllPlayers` がローカルプレイヤーを誤って追加する問題を修正しました。 |
| 2025-11-16 | 20813500 | Preview.12-WASM.14 | `Object.Instantiate` を呼び出すたびに、コンポーネントと UnityEvent のフィルタリングが行われます。 |
| 2025-11-16 | 20814765 | Preview.12-WASM.15 | スクリプトのコンテキスト管理下で数千のコンポーネントをラップすると、処理が大幅に遅くなる問題を修正しました。 |
| 2025-11-18 | 20839005 | Preview.12-WASM.15 | メソッドの引数として渡されたオブジェクトが適切なスコープに属しているか確認するようになりました。 |
| 2025-11-19 | 20862983 | Preview.12-WASM.15 | 実行時にコンストラクターや `Object.Instantiate` で作った Unity オブジェクトは、コンテンツと一緒に破棄されます。同日の 2 番目のビルドで `.materials` と `.mesh` も対象になりました。 |
| 2026-04-10 | 22729983 | Preview.27-WASM.24 | メンバーごとにバインディングの権限を上書きできるようになりました。オーナーコンテキストが Any の場合の `GetComponent` バインディングを修正しました。読み取り専用の `Transform` と `Camera` のバインディングは、Any スコープでも使えます。 |
| 2026-05-15 | 23246067 | Release-WASM.30 | 最新のナイトリーと同期しました。 |
| 2026-05-25 | 23391138 | Release-WASM.30 | 最新のナイトリーと同期し、VM 内でオブジェクトをインデックスに対応付ける処理を高速化しました。 |
| 2026-06-19 | 23814647 | Release-WASM.34 | 最新の安定版と同期しました。 |
| 2026-06-30 | 23975742 | Release-WASM.34 | 最新の安定版と同期しました。 |
| 2026-08-07 | 24597916 | 4.0.2 Preview.1 | 公開スクリプティングブランチと同期しました。 |
| 2026-08-29 | 24982377 | 4.0.2 Preview.1 | GS2 でビルドされているため、他のブランチのプレイヤーには合流できません。 |
| 2026-11-02 | 26382578 | 4.0.2 Preview.3-Wasm.44 | develop の最新の変更（GS2）を取り込んで再ビルドしました。Unity のスプラッシュ画面が表示されます。 |
| 2026-11-24 | 投稿なし | 4.0.2 Preview.3-Wasm.44 | GS2 対応のため `public-scripting` と同期しました。4.0.2 でバインダーが変わる前に作成したコンテンツは、再ビルドが必要です。 |
| 2026-11-27 | 投稿なし | 4.0.2 Preview.3-Wasm.44 | 最新のナイトリーと同期しました。クライアントの Unity 6 への更新で削除された項目には、Unity 2022 の WASM バインディングが一時的に用意されています。 |

## 記録の出典とラベル [#notes]

**開発者の投稿**の箇所では、CVR のクローズドテスト用チャンネルで公開された告知を、各ビルドが配布された時点の内容で引用しています。WASM 対応 CCK の公式な変更履歴ファイルは存在せず、変更を時系列で追える記録は、これらの投稿に限られます。

**［確認済み］**、**［投稿なし］**、**［訂正］** は、開発者の投稿とは別に、配布されたビルドと現在のゲームビルドの調査で確認した内容を示します。投稿と実際の配布物に差がある場合は、配布物を基準に記述し、その違いを明記しています。Steam のブランチキーは掲載せず、ブランチ名（`WASM`、`NAK`、`feature_wasm`）とビルド ID は元の表記で記載しています。

## 関連ページ [#related]

一連の改修を経て現在の API がどのような規約に従っているかは [API の規約](../api-conventions.md) に、現行のランタイムの構成は[アーキテクチャ](../architecture.md)にまとめています。[スクリプトバリデーター](../validator.mdx)では、現時点で公開されている API に照らして、入力したスクリプトを確認できます。
