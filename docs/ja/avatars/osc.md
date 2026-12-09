---
title: "OSC と OSCQuery"
description: "現行の ChilloutVR が送受信する OSC アドレスを、アバターのパラメーター、アバターとプロファイルの変更、目の高さ、入力、ChatBox、フェイストラッキングに分けて解説します。ポート、起動引数、OSCQuery も扱います。"
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

ChilloutVR の OSC サーバーを使うと、同じ PC 上のプログラムからアバターのパラメーターや切り替え、プレイヤーの移動、ChatBox への入力を操作でき、ゲームからはアバターのパラメーター値が返ります。フェイストラッキング、心拍数表示、音楽の視覚化、コントローラーアプリなどに対応したアバターやツールの制作に使います。フェイストラッキングのパラメーター名と blob の詳細は、[OSC フェイストラッキング](/avatars/osc-face-tracking/)を参照してください。

## OSC の有効化 [#turning-osc-on]

**Settings > Implementation > OSC > Enable OSC**（`ImplementationOSCServerEnabled`）は既定でオンです。切り替えると、ゲームを再起動せずにサーバーが起動または停止します。`--safe-mode` で起動すると設定がオフになり、その状態が保存されるため、セーフモードを使った後は設定をオンに戻します。

同じ場所に **Enable Verbose Logging**（`ImplementationOSCVerboseLoggingEnabled`、既定はオフ）があります。有効にすると、送受信したすべてのメッセージ、どのモジュールにも受け入れられなかったメッセージ、値が拒否された理由がログに表示されます。ツールに反応しないときは、まずこの設定を有効にします。

## ポート、ホスト、起動引数 [#ports-host-and-launch-arguments]

ゲームは全ネットワークインターフェースで UDP を待ち受け、同じソケットから送信します。このため、応答の送信元は待ち受けポートと同じです。

| 項目 | 既定値 | 起動引数 | 指定できる値 |
| --- | --- | --- | --- |
| 待ち受けポート（ゲームが受信） | `9000` | `--osc-listener-port=<port>` | `1` から `65535` |
| 送信先アドレス（ゲームが送信） | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP アドレス、または起動時に 1 回だけ名前解決するホスト名（最初のアドレスを採用） |
| 送信先ポート | `9001` | `--osc-sender-port=<port>` | `1` から `65535` |
| OSCQuery サービス名の接頭辞 | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | 空でない任意の文字列 |

無効な値や範囲外の値を指定すると、ログに記録して無視し、既定値を使います。ポート 9000 がほかのプログラムで使用中ならサーバーは起動せず、`--osc-listener-port=` で別のポートを指定するようログに表示されます。起動引数は Steam のゲームの **Properties > General > Launch Options** で設定します。たとえば `--osc-listener-port=9010 --osc-sender-port=9011` と入力します。

## OSCQuery [#oscquery]

OSC サーバーの起動時に、ゲームは OSCQuery サービス（`OSCQuery.dll` の `ABI_RC.Systems.OSC.OSCQuery.OscQueryServer`）も起動します。サービス名は接頭辞、ハイフン、ランダムな 16 進数 6 桁をつないだもので、たとえば `ChilloutVR-GameClient-3FA91C` のようになります。名前は起動するたびに変わります。`--osc-query-prefix=` で変更できるのは接頭辞だけで、末尾のランダムな文字列は常に追加されます。特定のサービス名を探す OSC アプリが ChilloutVR を認識しない場合に、接頭辞を変更できます。

ゲームは `_oscjson._tcp`（HTTP サーバー）と `_osc._udp`（OSC の待ち受けポート）の二つを、どちらも `127.0.0.1` 上で mDNS に公開します。サービスの検出は同じ PC 上のアプリを対象としています。HTTP ポートには起動時に空いている TCP ポートを選び、`Starting OSCQuery Server on` で始まる行に記録します。

| HTTP リクエスト | 応答 |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`、`OSC_IP`（`127.0.0.1`）、`OSC_PORT`（待ち受けポート）、`OSC_TRANSPORT`（`UDP`）、対応する拡張（`ACCESS`、`RANGE`、`TYPE`、`VALUE`） |
| `GET /` | `avatar`、`input`、`chatbox` の各ノードを含むアドレスツリー全体 |
| `GET /avatar` とその配下の各ノード | 該当ノード。たとえば `/avatar/parameters/<name>` や `/avatar/eyeheight`。 |
| `GET /input` と `/input/<name>` | 入力ノード全体または個別の入力 |

各ノードには `FULL_PATH`、`ACCESS`（`0` はアクセス不可、`1` は読み取り専用、`2` は書き込み専用、`3` は読み書き可能）、`TYPE`（`f`、`i`、`T`、`s` のいずれか）、`VALUE` があり、場合によっては `DESCRIPTION` と `RANGE` もあります。アバターの読み込みごとにアバターのノードを構築し直します。`VALUE` には現在の値が入り、ゲームが書き込みを許可しないパラメーターの `ACCESS` は `1` になります。

ゲームは `_oscjson._tcp` を公開するほかのアプリも検索します。各アプリの `?HOST_INFO` とルートのツリーを読み取り、通常の送信先に加えて、そのアプリの `OSC_IP` と `OSC_PORT` にも送信します。`/avatar` 配下のメッセージは、ツリー内に `avatar` ノードがあるアプリだけに送ります。アプリが mDNS から消えると、そのアプリへの送信も止まります。

## 値の型 [#value-types]

| OSC の型 | タグ | ゲーム内の用途 |
| --- | --- | --- |
| 32 ビット浮動小数点 | `f` | Float パラメーター、軸入力、目の高さ |
| 32 ビット整数 | `i` | Int パラメーター、エモートとトグルの値 |
| ブール値 | `T` または `F` | Bool パラメーター、ボタン、ChatBox のフラグ |
| 文字列 | `s` | アバター ID、プロファイル名、ChatBox のテキスト、アバター名 |
| blob | `b` | フェイストラッキング用 blob |
| 引数なし | | `/avatar/parameters/<name>` は引数なしの場合に `1` を書き込みます。 |

バンドルも受け付け、個々のメッセージに展開します。`/avatar/parameters/` や `/input/` などのアドレスの接頭辞は、大文字と小文字を区別せずに照合します。メッセージはネットワークスレッドでキューに入れ、メインスレッドで 1 フレームに 1 回適用します。上限はパラメーターの型ごとに 8192 件、入力の種類ごとに 1024 件で、キューがいっぱいになると超過分を破棄します。

## アバター用アドレス [#avatar-addresses]

アバター用アドレスは `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` が処理し、ローカルアバターにのみ作用します。

### 受信 [#received]

| アドレス | 引数 | 動作 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`、`i`、`T`/`F` のいずれか一つ、または引数なし | パラメーター `<name>` に書き込みます。詳細は後述します。 |
| `/avatar/change` | `s` のアバター ID（GUID） | 指定したアバターに切り替えます。前回の OSC による切り替えから 3 秒間、または文字列が GUID でない場合は無視します。 |
| `/avatar/profile/change` | `s` のプロファイル名 | 指定した Advanced Avatar Settings のプロファイルを読み込みます。`default` では既定値を読み込み、不明な名前はログに記録して無視します。 |
| `/avatar/eyeheight` | `f` のメートル値 | 目の高さを設定します。[スケーリング](#scaling)を参照してください。 |

### 送信 [#sent]

| アドレス | 型 | 送信のタイミング |
| --- | --- | --- |
| `/avatar/parameters/<name>` | パラメーターに対応する `f`、`i`、`T`/`F` | パラメーターが新しい値を取るたびに送ります。詳細は後述します。 |
| `/avatar/change` | `s` | アバターの読み込みが完了したとき、または有効な目や口のトラッキングモジュールが変わったときに送ります。 |
| `/avatar/avatarfullfacetracking` | `T`/`F` | `/avatar/change` を送るたびにその直後に送ります。 |
| `/avatar/profile/change` | `s` | アバターの読み込み時とプロファイルの変更時に送ります。有効なプロファイルがなければ `default` になります。 |
| `/avatar/eyeheight` | `f` | アバターの読み込み時と目の高さの変更時に送ります。 |
| `/avatar/eyeheightmin`、`/avatar/eyeheightmax` | `f` | アバターの読み込み時とワールドのスケーリングルールの変更時に送ります。 |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | 上の行と同じです。 |

### OSCQuery 専用の値 [#oscquery-only]

`/avatar/name` は現在のアバターの名前を返す読み取り専用の文字列です。ゲームは OSC メッセージとして送らず、OSCQuery のアバターノードを作り直すときに更新します。`/avatar/avatarfullfacetracking` も OSCQuery で読み取れます。

### パラメーター [#parameters]

`/avatar/parameters/` の後には、スラッシュも大文字と小文字も含め、Animator パラメーター名を正確に記述します（`/avatar/parameters/v2/JawOpen` は `v2/JawOpen` を対象とします）。ゲームはローカルアバターの Animator から該当名を検索します。アバターに宣言されていなければ、詳細ログを有効にしていてもエラーを出さずに破棄します。ただし、浮動小数点値は引き続きフェイストラッキングモジュールに渡すため、すべてのシェイプを宣言していないアバターでも OSC フェイストラッキングが動作します（[OSC フェイストラッキング](/avatars/osc-face-tracking/)を参照）。引数が複数あるメッセージや、文字列を引数に持つメッセージは拒否されます。

値はパラメーターの宣言型に変換されます。

| パラメーターの型 | OSC で書き込む値 |
| --- | --- |
| Float | 数値をそのまま使い、`T` は `1`、`F` は `0` にします。 |
| Int | 最も近い整数に丸めます。 |
| Bool | 値が `0.5` 以上なら `true` になります。 |
| Trigger | 値が `0.5` 以上なら発火し、それ以外ではリセットします。 |

書き込みはすべて、書き込み元を `OSC` として `PlayerSetup.ChangeAnimatorParam` を通ります。Advanced Avatar Settings のメニューと同じ経路を使うため、メニューにも更新が反映されます（詳細は[パラメーターの書き込み](/avatars/parameter-setters/)を参照）。ほかのプレイヤーに反映されるかは、書き込み先のパラメーターによって決まります。

| パラメーター | OSC の書き込み | ほかのプレイヤーへの反映 |
| --- | --- | --- |
| Advanced Avatar Settings が有効なアバターで、通常の名前を持ち、同期上限に収まるもの | 適用 | あり |
| 名前が `#` で始まるもの | 適用 | なし。ローカルのみ。 |
| Trigger | 適用 | なし。トリガーは同期対象外。 |
| 同期上限を超えるか、Advanced Avatar Settings が無効なアバターのもの | 適用 | なし |
| コアパラメーター（`GestureLeft`、`Grounded` など）か、アニメーションカーブが制御するもの | 無視 | |

表は [Animator パラメーター](/avatars/animator-parameters/)と [AAS の同期と保存](/avatars/aas-bookkeeping/)のルールに従います。OSC 経由で書き込んだ値はプロファイルに保存されません。

送信するパラメーターメッセージは Animator マネージャーの変更イベントから生成されます。`GestureLeft` や `MovementY` などのコアパラメーターのほか、メニュー操作、Animator ドライバー、パラメーターストリーム、Lua による変更や OSC の書き込みの応答など、マネージャー経由で宣言済みパラメーターに新しい値が入ると送信します。コンタクト、センサー、WASM などが Unity の `Animator` に直接書き込んだ値は送信されません。各パラメーターは直前の送信値と異なる場合に限って送信され、その記録はアバターを切り替えると消去されます。切り替え後は、各パラメーターの最初の書き込みで値が改めて送信されます。

## スケーリング [#scaling]

`/avatar/eyeheight` は、`ABI_RC.Systems.AvatarScaling.UniversalScaling` に、目の高さをメートル単位で指定する `External` のリクエストを送ります。ワールドが手動スケーリングを禁止し、`/avatar/eyeheightscalingallowed` が偽の場合や、数値が有限でない場合は無視されます。それ以外では、ワールドに最小値と最大値の指定があればその範囲、なければ `0.01` から `10000` m に制限します。この範囲はゲーム内のスライダーで選べる `0.2` から `5` m より広く、ワールドが上限と下限を指定しない場合、`/avatar/eyeheightmin` と `/avatar/eyeheightmax` はスライダーの範囲を返します。

## フェイストラッキング [#face-tracking]

`/tracking/face/v1` は、Unified Expressions のシェイプ 1 個につき 1 バイトを使う、ちょうど 102 バイトの blob を引数一つとして受け取ります。条件に合わないメッセージは無視し、各フレームで最新の blob だけを使います。OSC の目と口のトラッキングモジュールがこの blob を読み取ります。フェイストラッキングの浮動小数点値は、`/avatar/parameters/` でも受信できます。

現在のアバターがフェイストラッキングに対応し、名前が `v2/` で始まるか `/v2/` を含む同期パラメーターがなく、OSC の目または口のトラッキングモジュールが動作している場合、ゲームは `/avatar/avatarfullfacetracking` を `true` として送信します。送信側はこのフラグを読み取って、blob と個別パラメーターのどちらを使うかを判断できます。シェイプの順序、パラメーター名、OSCQuery に追加される `v2/` の項目は、[OSC フェイストラッキング](/avatars/osc-face-tracking/)を参照してください。

## 入力用アドレス [#input-addresses]

`/input/<name>` は、キーボードやコントローラーと併用できる入力モジュール `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC` に値を渡します。名前に大文字と小文字の区別はありません。値は次の値を受信するまで保持されるため、ボタンの押下は `F` または `0` を送信するまで続きます。

### 軸入力 [#axes]

軸入力は浮動小数点値、整数値、数値を表す文字列を受け付け、`-1` から `1` に制限します。

| 名前 | 動作 |
| --- | --- |
| `Horizontal` | 左（負）または右（正）へ移動します。 |
| `Vertical` | 後方（負）または前方（正）へ移動します。アクセルとブレーキの入力にも使われます。 |
| `LookHorizontal` | 左右を向きます。Desktop モード専用です。 |
| `LookVertical` | 上下を向きます。Desktop モード専用で、マウス感度に応じて調整されます。 |
| `MoveHoldFB` | スクロール値です。保持中のオブジェクトの引き寄せや押し出しに使います。 |
| `GripLeftValue`、`GripRightValue` | アナログのグリップ入力です。さらに `0` から `1` に制限されます。 |

### ボタン [#buttons]

ボタンは `T`/`F`、整数の `0` または `1`、浮動小数点の `0` または `1`、文字列の `0`、`1`、`true`、`false` を受け付けます。それ以外は拒否されます。多くのボタンは、押したとき、つまりオフからオンに変わったときに動作します。

| 名前 | 動作 |
| --- | --- |
| `MoveForward`、`MoveBackward`、`MoveLeft`、`MoveRight` | 押している間移動し、軸入力に加算されます。 |
| `LookLeft`、`LookRight`、`ComfortLeft`、`ComfortRight` | 押している間、向きが変わります。Desktop モード専用です。 |
| `Jump` | 押している間ジャンプし、飛行モードでは上昇します。 |
| `Run` | 押している間ダッシュします。 |
| `Crouch`、`Prone` | 押すとしゃがみや伏せを切り替えます。飛行中に `Crouch` を押し続けると下降します。 |
| `UseLeft`、`UseRight` | 指定した手でインタラクトします（トリガー入力）。 |
| `GrabLeft`、`GrabRight` | 指定した手でつかみます。`GrabLeft` は VR でのみ動作します。 |
| `DropLeft`、`DropRight` | つかんでいるオブジェクトを強制的に離します。Desktop モードでは、どちらも保持中の同じオブジェクトを離します。 |
| `QuickMenuToggleLeft` | Quick Menu を開閉します。 |
| `QuickMenuToggleRight` | Main Menu を開閉します。 |
| `Voice` | 音声キーとして動作し、押した瞬間と押し続けている状態の両方を渡します。プッシュトゥトークとトグルのどちらにも対応します。 |
| `IndependentHeadTurn` | 押している間、頭だけを独立して動かします。素早く 2 回押すと切り替えられます。 |
| `Zoom` | 押している間ズームします。 |
| `Reload` | メニューと HUD を再読み込みします。 |
| `ToggleNameplates`、`ToggleHUD` | ネームプレートまたは HUD の表示を切り替えます。 |
| `SwitchMode` | 入力は受け付けますが、現行のゲームビルドでは何も実行しません。 |
| `ToggleFlightMode` | 飛行を切り替えます。 |
| `Respawn` | リスポーンします。 |
| `ToggleCamera` | 携帯カメラを切り替えます。 |
| `ToggleSeated` | 着席モードを切り替えます。 |
| `PanicButton` | ほかの全プレイヤーのアバターを非表示にし、全プロップを除去します。元に戻すには、インスタンスに入り直す必要がある場合があります。 |
| `QuitGame` | ゲームを終了します。 |

### 値による入力 [#values]

浮動小数点値、整数値、数値を表す文字列を受け付け、直前に受信した値と異なる場合にのみ適用します。

| 名前 | OSCQuery の型 | 動作 |
| --- | --- | --- |
| `Emote` | `i` | 指定番号のエモートを再生します。初期値は `-1` なので、最初の `0` も変更として扱います。 |
| `Toggle` | `i` | トグルの状態を設定します。 |
| `GestureLeft`、`GestureRight` | `f` | 指定した手のジェスチャー値を設定します。値の範囲は[ハンドジェスチャー](/avatars/hand-gestures/)を参照してください。 |

OSCQuery では、44 種類すべての入力名が `/input` 配下に書き込み専用ノードとして表示されます。

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule` は二つのアドレスを処理します。どちらも ChatBox 本体と **Settings > Audio & Comms > ChatBox > Enable OSC Msgs**（`ChatBoxOSCMessagesEnabled`、既定はオン）を有効にする必要があります。この設定をオフにしたプレイヤーには、ユーザーごとの上書き設定を指定しない限り、ほかのプレイヤーの OSC メッセージも表示されません。

| アドレス | 引数 | 動作 |
| --- | --- | --- |
| `/chatbox/input` | `s` のメッセージ、即時送信の `T`/`F`。以降は省略可能で、通知音の `T`/`F`（既定はオフ）、ChatBox の吹き出しに表示する `T`/`F`（既定はオン）、履歴ウィンドウに表示する `T`/`F`（既定はオフ）。 | 即時送信が偽なら、テキストを入力済みの状態でキーボードが開きます。真なら、すぐに送信します。 |
| `/chatbox/typing` | 入力中かどうかの `T`/`F`。省略可能な通知音の `T`/`F`（既定はオフ）が続きます。 | 送信元プレイヤーの頭上にある入力中インジケーターの表示を切り替えます。 |

フラグにはブール値が必要で、整数は拒否されます。この方法で送信するメッセージには `ABI_RC.Systems.ChatBox.ChatBoxNetwork` の通常の制限が適用されます。最大 256 文字、エンコード後は最大 1300 バイト、任意の 10 秒間に最大 4 件です。超過分は通知せず破棄します。改行とタブ以外の制御文字は除去され、ほかのプレイヤーには OSC メッセージが青緑色の吹き出しで表示されます。
