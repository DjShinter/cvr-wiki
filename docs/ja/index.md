---
title: cvr.wiki
description: ChilloutVR のコンテンツ制作に関する非公式リファレンスです。CCK コンポーネントの使い方から、アバター制作、WASM や Lua でのスクリプティングまでを扱います。
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki は、ChilloutVR で使うアバターやプロップ、ワールド、スクリプトを制作するための非公式リファレンスです。各ページの内容は現行の CCK（4.0.3）とゲームビルドに照らして確認しており、制作するものに応じて、以下のセクションから必要な情報を探せます。

## セクション [#sections]

| セクション | 内容 |
|---------|--------|
| [Linux での ChilloutVR](/linux/) | Proton 環境でプレイやコンテンツ制作をする際の対処法です。動画プレイヤー、yt-dlp の更新後に再生できなくなった動画、VR、CCK を扱います。 |
| [ゲームログ](/logs/) | ゲームが `Player.log` を保存する場所、開き方、確認する箇所を案内します。CCK でのビルド時に使う Unity のエディターログも扱います。 |
| [アバター](/avatars/) | Animator のパラメーター、ハンドジェスチャー、オーバーライドスロット、OSC フェイストラッキング、パラメーターストリーム、Advanced Avatar Settings の同期を扱います。 |
| [CCK コンポーネント](/cck/) | すべての CCK コンポーネントについて、プロパティ、実行時の動作、特殊な条件での挙動を解説します。 |
| [Lua スクリプティング](/lua/) | MoonSharp の Lua ランタイムを扱います。グローバル変数、イベント、バインディング、権限、サンプル、変更履歴を参照できます。 |
| [WASM スクリプティング](/wasm/) | サンドボックス内で動く WASM ランタイムを扱います。API リファレンス、サンプル、UdonSharp からの移植例、バリデーターを利用できます。 |

## 出典 [#sources]

記載内容の確認には、実際に配布されている CCK と WASM CCK のパッケージ、および現行のゲームビルドを使用しています。実装を参照しやすいよう、必要に応じてページの `source:` フィールドに、対象のクラス名と DLL を `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)` の形式で記載しています。

本サイトは、ChilloutVR を手がける Disconeering LLC および ChilloutVR Team のいずれとも組織上の関係はありません。
