---
title: "テストとパフォーマンス計測ツール"
description: "Shader Performance Viewer、非 SPI コンテンツ向けの互換描画、MockHMD、実行時のギズモ、ログ、ローカルテスト、Lookalike のプレビュー、オフラインでのプロップ、便利な起動オプションを解説します。"
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR には、Unity エディターに加えてゲーム内でもコンテンツをテストできるツールが用意されています。各ツールの場所や表示内容、コンテンツに何が起きたかを調べるためのログ、テスト中にほかのプレイヤーからどう見えるかを解説します。

描画関連のツールの多くは、Quick Menu の Toolbox タブにある Developer Tools カテゴリーにまとまっています。Toggle MockHMD、Force Multi-Pass、Shader Performance Viewer のページはここから利用できます。

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer は、デスクトップでも VR でも、シェーダーの処理負荷を視界にヒートマップとして重ねて表示します。Quick Menu の Toolbox から Developer Tools に進み、Shader Performance Viewer のページを開きます。上部の大きなスイッチで有効と無効を切り替えます。

ビューアーをオンまたはオフにすると現在のワールドが再読み込みされ、操作から 5 秒間はスイッチを押せなくなります。セッション中に初めて有効にすると、ゲームはワールドの読み込み前にすべてのシェーダーをウォームアップするため、初回の再読み込みには通常より時間がかかることがあります。所要時間は `Shader warmup completed in` で始まるログ行に記録されます。

ビューアーには 4 種類の表示モードがあり、一度に一つだけ選択できます。選択中のモードのボタンはグレーになり、既定では Instructions が選択されます。

| 表示モード | ピクセルごとの表示内容 | ヒートマップ範囲の既定値 |
| --- | --- | --- |
| Instruction Visualizer | そのピクセルに対するすべての描画で実行されたシェーダー命令数の合計。 | 8192 |
| Texture Fetch Visualizer | そのピクセルに対してシェーダーが実行したテクスチャのサンプリング回数。 | 256 |
| Overdraw Visualizer | そのピクセルに値が書き込まれた回数。 | 128 |
| Surface Instruction Visualizer | ピクセルへの最後の描画で実行された命令数。奥に重なる描画を合計せず、見えている表面のシェーダー負荷を確認できます。 | 2048 |

Heatmap Range スライダーで、ヒートマップの上限に対応する数値を設定します。値は `2^(16 × slider)` に従って指数的に変化し、スライダーの最小位置で 16、最大位置で 65536 になります。現在の値はスライダーの上に表示され、範囲を超えた箇所はシアンで描画されます。表示モードを選ぶと、スライダーの値は表にあるそのモードの既定値に戻ります。

実際のコンテンツでは次のように使います。

1. アバターやワールドを読み込み、普段そのコンテンツを見る位置に立ちます。
2. ビューアーをオンにし、ワールドの再読み込みを待ちます。
3. まず Surface Instruction で最も負荷の高いマテリアルを特定し、Instructions に切り替えて透明なエフェクトが重なった場合の合計負荷を確認します。
4. Overdraw でパーティクル、板ポリゴンの髪、シェル方式の毛並み、重なった透明ポリゴンを確認します。これらは同じピクセルに何度も描画する主な原因です。
5. 確認が終わったらビューアーをオフにします。ワールドが再読み込みされます。

## Single Pass Instanced に非対応のコンテンツ [#content-without-single-pass-instanced-support]

ゲームは VR のステレオ描画に Single Pass Instanced（SPI）を使用します。SPI に切り替わる前にビルドした古いコンテンツは、VR で片目にしか映らないなど、正しく描画されないことがあります。API では今もアップロードに非 SPI のフラグを付けられますが、ゲームはそのようなコンテンツに警告を出したり、シェーダーを差し替えたりしなくなりました。2026.6.0 のリリースノートによると、現在は ChilloutVR のサーバー側で修正が加えられ、SPI で描画できるようになっています（[コンテンツフィルタリング](/cck/content-filtering#shaders-without-single-pass-instanced-support)を参照）。フラグはアップロードされたデータに含まれるもので、ゲームは個々のシェーダーを検査しません。

| 場所・条件 | 動作 |
| --- | --- |
| VR で非 SPI ワールドを表示 | 互換用の手動マルチパスで描画します。そのワールドで VR に切り替えても、確認は表示されなくなりました。 |
| デスクトップ | 互換性を補う処理は行われません。 |

Developer Tools の Force Multi-Pass をオンにすると、すべてのワールドで非 SPI ワールドと同じ互換用の手動マルチパス描画が使われます。VR でのみ機能し、描画の処理量は 2 倍になります。初回はオンにする際にゲームから確認を求められます。互換描画の有無によってコンテンツの見た目がどう変わるかを比較するのに使います。

## MockHMD [#mockhmd]

MockHMD はデスクトップで左右の目の VR ステレオ描画を再現する機能です。ヘッドセットを装着せずにシェーダーがステレオ描画で正常に動作するかを確認できます。Developer Tools カテゴリーの Toggle MockHMD を押すと、確認が表示されます。その時点で VR モードの場合は、切り替えによって VR を終了するため、再度確認を求められます。もう一度同じボタンを押すと、通常のデスクトップモードに戻ります。

MockHMD が有効な間も、ゲームはデスクトップのプレイヤーとして扱うため、操作やメニューは通常のデスクトップモードと同じです。このモードでは前節の非 SPI コンテンツ向けの処理が行われないので、コンテンツのシェーダーがそのままステレオ描画される様子を確認できます。そのため、使用中はほかのクリエイターが作った古いコンテンツが正しく表示されないこともあります。

起動オプションに `--xrloader=mockhmd` を指定すれば、最初から MockHMD でゲームを起動できます。CCK の Unity 上では `CVRCameraRenderingMode` 型に `MockHMD` という値がありますが、この型は WASM スクリプトのビルド時に参照する API に含まれていないため、スクリプトで使用するとビルドに失敗します（[CVR Camera](/wasm/api/cvr-camera)を参照）。

## 実行時のギズモ [#runtime-gizmos]

実行時のギズモは、動作中のゲーム内で CCK コンポーネントの形状や状態を描画します。トリガー領域、ポインターの形状、つかめる範囲、インタラクトの範囲、移動親、物理作用領域、ダメージ判定用のレイなどを確認できます。既定では無効です。Settings の Experimental タブにある Runtime Gizmos で有効にできます。ギズモの種類ごとにも表示を切り替えられます。

| 設定 | 既定値 | 動作 |
| --- | --- | --- |
| Enable Gizmos | オフ | 全体のオンとオフを切り替えます。オフの場合は何も描画しません。 |
| Render on Top | オフ | ジオメトリに隠れないよう、ギズモを手前に描画します。 |
| Show Text | オン | ポインターやトリガーのタグなど、一部のギズモに付くテキストラベルを表示します。 |
| Show Own Gizmos | オン | ローカルプレイヤーのアバター上のオブジェクトのギズモを描画します。そのアバターのトリガーやポインターが確認の妨げになる場合はオフにします。 |

種類ごとのスイッチは、すべて既定でオンになっています。

| ギズモの設定項目 | 対象 |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | ゲームがプレイヤーに追加するものも含めたすべてのポインター（[CVR Pointer](/cck/components/cvr-pointer)を参照） |
| Advanced Avatar Trigger | アバターに属するトリガー（[CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)） |
| Spawnable Trigger | プロップに属するトリガー（[CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)） |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster) と [Object Health](/cck/components/object-health) のダメージ数値 |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) と [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | 独自のギズモを描画する Lua スクリプト（[DebugAPI](/lua/api/debug-api)を参照） |

ポインターとトリガーのギズモは、カメラから 15 m 以内にあるものだけが表示されます。トリガーのギズモはアバターとプロップにあるものが対象で、ワールドに含まれるトリガーには表示されません。

「Show Own Gizmos」の表示判定にはレイヤーが使われます。オフにすると、ローカルアバターが配置されるローカルプレイヤー用のレイヤー（8）にあるギズモの描画が省略されます。

### オブジェクト単位のギズモ非表示 [#hiding-one-objects-gizmo]

ゲームオブジェクトの名前のどこかに `[NoGizmo]` を入れると、そのオブジェクトにあるコンポーネントの実行時ギズモが表示されなくなります。大文字と小文字は区別されます。判定はコンポーネントが初めて有効になったときに一度だけ行われるため、実行中に名前を変更しても効果はありません。対象はインタラクト、つかめるオブジェクト、移動親、物理作用、力の適用、ダメージ判定用のレイ、脚、車輪、Lua のコンポーネントです。ポインターとトリガーのギズモは名前を参照しないため、`[NoGizmo]` では非表示にできません。

## 表示されないコンテンツの原因を示すログ [#logs-that-explain-missing-content]

Experimental タブには、`Player.log` に追加のログを書き込む 2 つの設定もあります。ファイルの場所は[ゲームログ](/logs/)で確認できます。プレイヤーやオブジェクトの多いインスタンスではどちらも大量のログを出力するため、調査が終わったらオフにします。

| 設定 | 記録される内容 |
| --- | --- |
| Content Filter, Enable Verbose Logging | アバター、プロップ、ワールドからゲームが除去したすべてのコンポーネントと無効にしたすべての Unity Event の呼び出し、その理由、読み込み時のチェックにかかった時間が記録されます。[除去された内容の確認](/cck/allowed-components#finding-out-what-was-removed)にログ行の一覧があります。 |
| Synced Objects, Enable Verbose Logging | 同期対象のプロップやワールドオブジェクトに関する `[sync]` で始まるログです。誰がオーナーか、誰が所有権を取得したか、更新の取りこぼし（`missed 1 relay(s), asking for a resync`）、同期値と Animator パラメーターに食い違いがある場合のログ（末尾が「so something is writing the parameter without going through the spawnable」）が記録されます。 |

設定に関係なく常に記録されるログもあります。アバターや Lookalike が表示されない場合は、次の行を探します。

| ログ行 | 意味 |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | コンテンツフィルターによってアバターのダウンロードが阻止されました。理由には `Visibility`、`Explicit`、`MaxDownloadSize`、`MaxDecompressedSize` などの名前が使われます。 |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | サーバーがプレイヤーのアバターを通知しました。サーバーでの処理に失敗した場合、末尾に `, failed job <id>` が付きます。 |
| `Lookalike for avatar <id> could not be read: <reason>` | ダウンロードした Lookalike ファイルを読み込めませんでした（ダウンロードに失敗した場合は `Unable to finish download job for lookalike/<id>` が記録されます）。初回の読み込み時に発生すると、ローカルクライアントはそのプレイヤーに代替モデルを表示します。 |
| `Lookalike for avatar <id> could not be created: <reason>` | Lookalike ファイルは読み込めましたが、詳細度のいずれかの段階を設定できませんでした。上の行と同じ条件で代替モデルが表示されます。 |
| `Lookalike <key> cannot be worn: its file could not be loaded`（または `its rig could not be built`） | Wear Lookalike に失敗しました。 |

[Lookalike](/avatars/lookalikes#log-lines)では失敗の理由、[サーバーでの処理](/cck/content-filtering#server-processing)ではアップロードの処理に失敗した場合のログ行を確認できます。

## ローカルビルドのテスト [#testing-local-builds]

CCK の Build & Test ボタンを押すとコンテンツがビルドされ、`chilloutvr://test/...` リンクを通じて起動中のゲームにバンドルが渡ります。アップロードせずにアバターやワールドを試すことができ、HUD に「Loading local test avatar」または「Loading local test world」と表示されます。現行のゲームビルドではプロップのテストは動作しません。HUD に「Loading local test prop」と表示されてもプロップはスポーンせず、ほかのプレイヤーにも何も届きません。プロップの確認には、アップロードしてからスポーンする方法を使います（オフラインでも可能です。[オフラインでのプロップのスポーン](#spawning-props-offline)を参照）。

ローカルテスト用のワールドを読み込むと、まず参加中のインスタンスから切断されます。一人だけのローカルテスト用インスタンスに入り、インスタンスの詳細ページには詳細情報がないことだけが表示されます。

### ローカルテストアバターの他プレイヤーからの表示 [#local-test-avatars-and-other-players]

オンラインのインスタンスでローカルテスト用アバターを読み込むと、ゲームはサーバーにローカルテストへの切り替えを通知します。バンドルは送信されず、ほかのプレイヤーがテストビルドをダウンロードすることはありません。それらのクライアントでは、ローカルテスト中のプレイヤーは設定したプレイヤーカラーの代替モデル（サーバーから Lookalike が送られた場合に限り Lookalike）として表示され、ネームプレートの下には Incompatible と表示されます。

ローカルテスト用アバターの装着中は、ゲームは Advanced Avatar Settings を送信しないため、ほかのプレイヤーにパラメーター値は届きません。アバターの切り替えには頻度制限があり、短時間にビルドとテストを繰り返すと、HUD に「Switching avatar too fast」と「Others still see your previous avatar」が表示されます。

ローカルテスト用アバターの装着中にアバターを再読み込みすると、最後にアップロードしたアバターを取得する代わりに、ディスク上の同じファイルを読み込みます。ファイルがなくなっていれば再読み込みは行われず、その旨がログに記録されます（CCK は新しいテストバンドルを作成する際に前のバンドルを削除します）。ゲームはファイル名、容量、最終書き込み日時でローカルテストバンドルを識別するため、再ビルドしたバンドルの容量が変わらなくても新しいものとして読み込まれます。

### Lookalike のプレビュー [#previewing-your-lookalike]

アップロード済みのアバターの詳細ページにある Lookalike パネルで Wear Lookalike を選択すると、ローカルクライアントでそのアバターの Lookalike を装着できます（[Lookalike](/avatars/lookalikes#wearing-your-lookalike)を参照）。ほかのプレイヤーからはローカルテストとして扱われ、代替モデルと Incompatible のステータスが表示されます。ゲームはアバターの設定値を送信しません。Reload Avatar を選ぶと、プレビュー前に装着していたアバターが読み込まれ、プレビューが終了します。アバターを切り替えた場合も終了します。

## オフラインでのプロップのスポーン [#spawning-props-offline]

ローカルテスト用のワールドなど、インスタンスに接続していないときも、アップロード済みのプロップをスポーンできます。接続していない状態でプロップをスポーンすると、ゲームは API からプロップの詳細を取得し、ローカルクライアントだけにスポーンします。同期は一切行われず、ローカルプレイヤーがスポーンした扱いになるため、オーナー専用の処理も動作します。

プロップが ChilloutVR のサーバーで処理中の場合は、HUD に Prop is being processed と表示され、処理が終わった時点でまだ同じワールドにいればスポーンします。処理が失敗している場合や一時停止中の場合は、HUD に Cannot spawn prop と理由が表示されます（[サーバーでの処理](/cck/content-filtering#server-processing)を参照）。

通常のチェックも適用されます。ワールドがプロップを許可していること、コンテンツフィルターでプロップが有効になっていること、ワールドがローカルプレイヤーに対してプロップを非表示にしていないことが必要です。プレイヤーごとのプロップ数の上限にはオフラインのプロップも含まれます。

オフラインでスポーンしたプロップは、インスタンスに接続した時点ですべて破棄されます。インスタンスでスポーンしたプロップは、そのインスタンスから切断されると破棄されるため、両方が混在することはありません。

## テスト用の起動オプション [#launch-options-for-testing]

起動オプションは Steam でゲームのプロパティを開いて設定します。動画と VR に関するオプションは [Linux での ChilloutVR](/linux) で確認できます。

| 起動オプション | 動作 |
| --- | --- |
| `--xrloader=mockhmd` | ゲームを MockHMD モードで起動します。 |
| `--safe-mode` | プレイヤーが設定したアバターとホームワールドの代わりに既定のものを読み込み、OSC サーバーの設定をオフにします。アバターやホームワールドが原因でゲームがクラッシュするときに使います。ログイン後にワールドに入る間、左 Ctrl、左 Shift、S を押し続けると、起動オプションなしでアバターとワールドだけを既定のものにできます。 |
| `--profile=<name>` | ログイン情報をプロファイル名ごとに別のファイルに保存します。メインアカウントとテストアカウントの両方でログイン状態を維持できます。ファイル名に使用できない文字は除去されます。 |
| `--videoplayer-debug` | VLC の動画再生用バックエンドで詳細ログを有効にします。ワールドの動画プレイヤーが正常に動作しないときの調査に使います。 |
