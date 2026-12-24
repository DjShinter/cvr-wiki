---
title: "テストとパフォーマンス計測ツール"
description: "Shader Performance Viewer、非 SPI コンテンツの警告、MockHMD、実行時のギズモ、ローカルテスト、オフラインのプロップ、起動オプションを解説します。"
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR には、Unity エディターに加えてゲーム内でもコンテンツを確認するためのツールがあります。各ツールの場所と表示内容、テスト中にほかのプレイヤーに何が見えるかを解説します。

描画用のツールは、主に Quick Menu の Toolbox タブにある Developer Tools にまとまっています。Toggle MockHMD、Force Multi-Pass、Shader Performance Viewer のページはここから利用できます。

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer は、Desktop と VR の両方で、シェーダーの負荷を視界にヒートマップとして重ねて表示します。Quick Menu から Toolbox、Developer Tools の順に進み、Shader Performance Viewer のページを開きます。ページ上部の大きなスイッチでオンとオフを切り替えます。

オンとオフを切り替えるたびに現在のワールドを読み込み直し、スイッチは押してから 5 秒間操作できなくなります。セッションで初めて有効にしたときには、ワールドを読み込む前に全シェーダーのウォームアップが行われるため、初回は再読み込みが長くなることがあります。所要時間は `Shader warmup completed in` から始まるログ行で確認できます。

表示モードは 4 種類で、一度に使えるのは一つです。選択中のボタンはグレー表示になります。既定では Instructions が選択されます。

| 表示 | ピクセルごとの表示内容 | ヒートマップ範囲の既定値 |
| --- | --- | --- |
| Instruction Visualizer | ピクセルに対して行われた全描画のシェーダー命令数の合計。 | 8192 |
| Texture Fetch Visualizer | シェーダーがピクセルに対してテクスチャをサンプリングした回数。 | 256 |
| Overdraw Visualizer | ピクセルへの書き込み回数。 | 128 |
| Surface Instruction Visualizer | 最後にピクセルを書き込んだ描画だけの命令数。背後に重なる描画の合計を除き、見えている表面のシェーダー負荷が分かります。 | 2048 |

Heatmap Range スライダーでは、ヒートマップの上限に対応する値を設定します。値は `2^(16 × slider)` で指数的に変化し、最小位置で 16、最大位置で 65536 です。現在の値はスライダーの上に表示されます。範囲を超える値はシアンで描画されます。表示モードを選び直すと、スライダーは表の既定値に戻ります。

次の手順で、負荷の高い箇所を確認できます。

1. アバターやワールドを読み込み、通常そのコンテンツを見る位置に立ちます。
2. ビューアーをオンにし、ワールドの再読み込みを待ちます。
3. まず Surface Instruction で最も負荷の高いマテリアルを探します。次に Instructions へ切り替えます。重なった透明エフェクトの負荷の合計を確認できます。
4. Overdraw でパーティクル、板ポリゴンの髪、シェル方式の毛並み、重なった透明な板を確認します。これらは、同じピクセルへの書き込みが増える主な原因です。
5. 確認が済んだらビューアーをオフにします。ワールドが再び読み込まれます。

## Single Pass Instanced に非対応のコンテンツ [#content-without-single-pass-instanced-support]

ゲームは VR のステレオ描画に Single Pass Instanced（SPI）を使います。切り替え前にビルドされた古いコンテンツは、VR で片目にしか映らないなど、正しく描画されない場合があります。API はアップロードごとに互換バージョン（`ABI_RC.Core.Networking.API.Responses.CompatibilityVersions` の `NotSpi`、`ShouldBeSpi`、`Unity2022`）を保存します。`NotSpi` のコンテンツには警告を表示し、互換性を補う処理を適用します。この判定は、個々のシェーダーの検査ではなく、アップロードのフラグに基づきます。

| 場所・条件 | 動作 |
| --- | --- |
| アバターとプロップの詳細ページ | アップロードが `NotSpi` であることが詳細ページに伝わり、アバターの装着やプロップのスポーン前に警告できるようになります。 |
| ワールドの詳細 | ワールドデータにも同じフラグが含まれます。 |
| `NotSpi` のワールドで VR に切り替えるとき | 「NonSpi World Detected」ダイアログが表示され、負荷の高いマルチパス描画を使うことと、そのワールドではアバターやプロップのシェーダーが差し替えられないことを通知します。 |
| VR で `NotSpi` のワールドを表示 | ゲームが互換用の手動マルチパスで描画します。 |
| VR で SPI ワールド内の `NotSpi` のアバターとプロップを表示 | ゲームが利用可能なシェーダーに差し替えます。この処理は[ゲームログ](/logs/)で解説するアセットフィルターの `AF0010` 行に記録されます。 |
| Desktop | 互換性を補う処理は実行されません。 |

アニメーションによる差し替え先のマテリアルも、オブジェクトに最初から付いているマテリアルと同じようにフィルタリングされるため、差し替え先のシェーダーも置き換えられます。

Developer Tools の Force Multi-Pass を有効にすると、すべてのワールドが `NotSpi` のワールドと同じように手動マルチパスで描画されます。VR でのみ有効で、描画処理は 2 倍になります。初めてオンにするときは確認が表示されます。互換用の描画方式がコンテンツの見た目に及ぼす影響を比較できます。

## MockHMD [#mockhmd]

MockHMD は、Desktop で左右の目を使う VR のステレオ描画を再現します。ヘッドセットを装着せずにステレオ描画でのシェーダーの挙動を確認できます。Developer Tools の Toggle MockHMD を押すと確認が表示されます。VR 中は切り替えによって VR を終了するため、もう一度確認されます。同じボタンを再度押すと通常の Desktop モードに戻ります。

MockHMD が有効な間も、ゲームはプレイヤーを Desktop モードとして扱い、操作やメニューも Desktop と同じです。前節の非 SPI コンテンツ向け処理は適用されないため、ステレオ描画でコンテンツ自体のシェーダーがどう表示されるかを確認できます。この間、ほかの制作者による古いコンテンツも正しく表示されないことがあります。

起動オプション `--xrloader=mockhmd` を指定すると、ゲームを最初から MockHMD で起動できます。WASM スクリプトは、カメラがこの方式で描画していることを `CVRCameraRenderingMode.MockHMD` で確認できます。[CVR Camera](/wasm/api/cvr-camera) を参照してください。

## 実行時のギズモ [#runtime-gizmos]

実行時のギズモは、トリガーの領域、ポインターの形状、つかめる範囲、インタラクトの範囲、移動親、物理作用、ダメージのレイなど、各 CCK コンポーネントの形状や状態をゲーム内に描画します。既定ではオフです。Experimental 設定で有効にでき、ギズモの種類ごとにも表示を切り替えられます。

| 設定 | 既定値 | 動作 |
| --- | --- | --- |
| Gizmos enabled（`ExperimentalGizmosEnabled`） | オフ | 全体を切り替えます。オフの場合はギズモを描画しません。 |
| Always on top（`ExperimentalGizmosAlwaysOnTop`） | オフ | ギズモがジオメトリに隠れないよう、前面に描画します。 |
| Show text（`ExperimentalGizmosShowText`） | オン | 一部のギズモに付くテキストラベルを描画します。 |
| Show Own Gizmos（`ExperimentalGizmosDrawLocalAvatar`） | オン | ローカルアバターのオブジェクトのギズモを描画します。ローカルのトリガーやポインターのギズモが確認対象を隠す場合はオフにします。 |

種類ごとの設定は、すべて既定でオンです。

| ギズモの設定キー | 対象 |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | ポインター（すべてのコンタクト送信側。[CVR Pointer](/cck/components/cvr-pointer) を参照） |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | アバター上のトリガー（[CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)） |
| `ExperimentalGizmosShowSpawnableTrigger` | プロップ上のトリガー（[CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)） |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) と [Object Health](/cck/components/object-health) 上のダメージ数値 |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) と [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | 独自のギズモを描画する Lua スクリプト。[DebugAPI](/lua/api/debug-api) を参照。 |

コンタクトシステムは、カメラから 15 m 以内にあるポインターとトリガーのギズモだけを描画します。トリガーのギズモはアバターとプロップが対象です。

Show Own Gizmos はレイヤーで判定します。オフの場合は、ローカルアバターのあるローカルプレイヤー用レイヤー（8）のギズモを描画しません。

### オブジェクト単位のギズモ非表示 [#hiding-one-objects-gizmo]

ゲームオブジェクト名の任意の位置に `[NoGizmo]` を入れると、そのオブジェクト上のコンポーネントの実行時ギズモを非表示にできます。大文字と小文字を区別し、コンポーネントを初めて有効にしたときに一度だけ確認するため、実行中に名前を変えても表示は変わりません。対象は、独自に実行時ギズモを登録するインタラクト、つかめるオブジェクト、移動親、物理作用、力を加えるコンポーネント、ダメージレイ、脚、車輪、Lua のビヘイビアです。ポインターとトリガーのギズモは、オブジェクト名を読まないコンタクトシステムが描画します。

## ローカルビルドのテスト [#testing-local-builds]

CCK の Build & Test ボタンはコンテンツをビルドし、`chilloutvr://test/...` リンクで起動中のゲームにバンドルを渡します。アバター、ワールド、プロップをアップロードせずに確認でき、HUD には「Loading local test avatar」、「Loading local test prop」、「Loading local test world」のいずれかが表示されます。

ローカルテスト用のワールドを読み込むと、先に参加中のインスタンスから切断されます。ローカルテスト用インスタンスに一人で入ることになり、インスタンスの詳細ページには、利用できる詳細がない旨だけが表示されます。

### ローカルテストアバターの他プレイヤーからの表示 [#local-test-avatars-and-other-players]

オンラインのインスタンスでローカルテスト用アバターを読み込むと、ゲームはバンドルを送信せず、ローカルテストへの切り替えとしてサーバーに通知します。ほかのプレイヤーがテストビルドをダウンロードすることはありません。そのクライアントには、読み込めないコンテンツの代わりに使われる「Content Incompatible」と表示された代替アバターが見えます。

ローカルテスト用アバターの装着中は Advanced Avatar Settings が送信されないため、ほかのプレイヤーにパラメーター値は届きません。アバターの切り替えには頻度制限があり、短時間でビルドとテストを繰り返すと、HUD に「Switching avatar too fast」と「Others still see your previous avatar」が表示されます。

ローカルテスト用アバターを装着して再読み込みすると、最後にアップロードしたアバターではなく、同じローカルファイルを読み込み直します。CCK は新しいテストバンドルを作る際に前のバンドルを削除するため、ファイルがなくなっていれば再読み込みは行われず、その旨がログに出ます。

## オフラインでのプロップのスポーン [#spawning-props-offline]

ローカルテストワールドなど、インスタンスに接続していないときも、アップロード済みのプロップをスポーンできます。ゲームは API からプロップの詳細を取得し、ローカルだけにスポーンします。同期は行われません。ローカルプレイヤーがスポーンした扱いになるため、オーナー専用の処理も実行されます。

通常の条件は引き続き適用されます。ワールドとローカルプレイヤーのコンテンツフィルターがプロップを許可し、ワールドがそのプレイヤーに対してプロップを非表示にしていない必要があります。オフラインのプロップも、プレイヤーごとの上限に含まれます。

オフラインでスポーンしたプロップは、インスタンスに接続するとすぐに破棄されます。インスタンス内でスポーンしたプロップも、インスタンスから切断されると破棄されます。

## テスト用の起動オプション [#launch-options-for-testing]

起動オプションは Steam にあるゲームの Properties で指定します。動画と VR のオプションは [Linux での ChilloutVR](/linux) を参照してください。

| 起動オプション | 動作 |
| --- | --- |
| `--xrloader=mockhmd` | ゲームを MockHMD モードで起動します。 |
| `--safe-mode` | プレイヤーが設定したアバターとホームワールドを、既定のものに置き換え、OSC サーバーの設定をオフにします。アバターやホームワールドが原因でゲームがクラッシュするときに使います。ログイン後にワールドへ入る間、左 Ctrl、左 Shift、S を押し続けると、起動オプションなしでアバターとワールドだけを既定にできます。 |
| `--profile=<name>` | プロファイル名ごとに別のファイルにログイン情報を保存し、メインアカウントとテストアカウントのログインを両方維持できます。ファイル名に使えない文字は除去されます。 |
| `--videoplayer-debug` | VLC の動画バックエンドで詳細ログを有効にします。ワールドの動画プレイヤーの問題を調べるときに使います。 |
