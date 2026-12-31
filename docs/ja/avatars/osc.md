---
title: "OSC と OSCQuery"
description: "OSC 全送受信アドレス、アバターパラメーター、アバター変更、入力、ChatBox、フェイストラッキング、ポート、OSCQuery を解説します。"
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "6c745cd2124d"
---

ChilloutVR には小規模な OSC サーバーがあり、PC 上の外部プログラムからアバターのパラメーターや切り替え、プレイヤーの移動、ChatBox への入力を操作できます。ゲームからもアバターのパラメーター値が外部プログラムに送られます。フェイストラッキング、心拍数、音楽の視覚化、コントローラーアプリといった OSC ツールに対応するアバターや、ツール自体を制作するときに使います。フェイストラッキングのパラメーター名と blob の詳細は [OSC フェイストラッキング](/avatars/osc-face-tracking/) で解説しています。

## OSC の有効化 [#turning-osc-on]

Settings > Implementation > OSC > Enable OSC（設定名 `ImplementationOSCServerEnabled`）は既定でオンです。切り替えるとサーバーがすぐに起動または停止するため、ゲームを再起動する必要はありません。`--safe-mode` を指定して起動すると設定がオフになった状態で保存されます。セーフモードでの利用後は再びオンにします。この場合、ログに `OSC has been disabled in the settings, this happens when starting the game in safe mode.` と出力されます。

同じ設定画面に Enable Verbose Logging（`ImplementationOSCVerboseLoggingEnabled`、既定はオフ）があります。有効にすると、送受信したすべてのメッセージ、サーバーのどの機能でも受け付けられなかったメッセージ、値が拒否された理由がゲームログに出力されます。ツールが反応しない場合は、まずこの設定をオンにします。確認するログの文言は[セットアップの動作確認](#testing-your-setup)にまとめています。

## ポート、ホスト、起動引数 [#ports-host-and-launch-arguments]

ゲームはすべてのネットワークインターフェースで UDP の受信を待ち受け、送信にも同じソケットを使います。このため、返信の送信元は待ち受けポートになります。

| 項目 | 既定値 | 起動引数 | 指定できる値 |
| --- | --- | --- | --- |
| 待ち受けポート（ゲームが受信） | `9000` | `--osc-listener-port=<port>` | `1` から `65535` |
| 送信先アドレス（ゲームが送信） | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP アドレス、または起動時に 1 回だけ名前解決するホスト名（最初のアドレスを使用） |
| 送信先ポート | `9001` | `--osc-sender-port=<port>` | `1` から `65535` |
| OSCQuery サービス名の接頭辞 | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | 空でない任意の文字列 |

無効な値や範囲外の値を指定すると、ログに記録されて無視され、既定値が使われます。別のプログラムがポート 9000 をすでに使用している場合、サーバーの起動に失敗し、ログに `--osc-listener-port=` で別のポートを指定するよう表示されます。Steam のゲームのプロパティにある General（一般）から Launch Options（起動オプション）を開き、起動引数を追加します。例えば `--osc-listener-port=9010 --osc-sender-port=9011` と指定します。

## OSCQuery [#oscquery]

OSC サーバーの起動時には、OSCQuery サービスも起動します。サービス名は `ChilloutVR-GameClient-3FA91C` のように、接頭辞の後ろにハイフンとランダムな 6 桁の 16 進数を付けたもので、サーバーの起動ごとに変わります。`--osc-query-prefix=` で変更できるのは接頭辞のみで、ランダムな接尾辞は必ず付きます。特定のサービス名を探す OSC アプリが ChilloutVR を認識しない場合は、接頭辞を変更すると接続できることがあります。

ゲームは mDNS を使って `_oscjson._tcp`（HTTP サーバー）と `_osc._udp`（OSC の待ち受けポート）の 2 つのサービスを公開します。どちらも `127.0.0.1` で公開されるため、同じ PC 上のアプリからの検出を想定しています。HTTP ポートには起動時に空いている TCP ポートが選ばれ、ログの `Starting OSCQuery Server on` で始まる行に記録されます。

| HTTP リクエスト | 応答 |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`、`OSC_IP`（`127.0.0.1`）、`OSC_PORT`（待ち受けポート）、`OSC_TRANSPORT`（`UDP`）、対応する拡張機能（`ACCESS`、`RANGE`、`TYPE`、`VALUE`） |
| `GET /` | `avatar`、`input`、`chatbox` の各ノードを含むアドレスツリー全体 |
| `GET /avatar` とその配下の各ノード | 対象のノード（例として `/avatar/parameters/<name>` や `/avatar/eyeheight`） |
| `GET /input` と `/input/<name>` | 入力ノードまたは個別の入力 |

各ノードには `FULL_PATH`、`ACCESS`（`0` はアクセス不可、`1` は読み取り専用、`2` は書き込み専用、`3` は読み書き可能）、`TYPE`（`f`、`i`、`T`、`s` のいずれか）、`VALUE` があり、場合によっては `DESCRIPTION` と `RANGE` もあります。アバターを読み込むたびにアバターのノードが再構築されます。`VALUE` にはパラメーターの現在値が入り、ゲームが書き込みを許可しないパラメーターの `ACCESS` は `1` になります。`/avatar/profile/change` の `RANGE` には現在のアバターのプロファイル名が列挙されます。

ゲームは `_oscjson._tcp` を公開しているほかのアプリも探します。検出したアプリごとに `?HOST_INFO` とアドレスツリー全体を読み取り、通常の送信先に加えて各アプリの `OSC_IP` と `OSC_PORT` にもすべての送信メッセージを送ります。`/avatar` 配下のメッセージは、ツリーに `avatar` ノードがあるアプリに限り送信されます。アプリが mDNS から消えると、そのアプリへの送信は止まります。

名前が `ChilloutVR-GameClient` で始まるサービスは、大文字と小文字の違いにかかわらず除外されます。同じ PC の 2 つ目のクライアントなど、ほかの ChilloutVR クライアントのサービスに当たるためです。ゲームはそれらに何も送信せず、ログに `Ignoring the service <name> because it's another ChilloutVR client` と出力します。異なる `--osc-query-prefix=` を指定して起動したクライアントはこの条件に当てはまらず、通常のアプリと同じように扱われます。

## 値の型 [#value-types]

| OSC の型 | タグ | ゲーム内の用途 |
| --- | --- | --- |
| 32 ビット浮動小数点型 | `f` | Float パラメーター、軸入力、目の高さ |
| 32 ビット整数型 | `i` | Int パラメーター、エモートとトグルの値 |
| ブール値 | `T` または `F` | Bool パラメーター、ボタン、ChatBox のフラグ |
| 文字列 | `s` | アバター ID、プロファイル名、ChatBox のテキスト、アバター名 |
| blob | `b` | フェイストラッキング用 blob |
| 引数なし | | `/avatar/parameters/<name>` に引数なしで送ると `1` を書き込みます。 |

OSC バンドルも受け付け、個別のメッセージに展開します。`/avatar/parameters/` や `/input/` などのアドレスの接頭辞は大文字と小文字を区別しません。ゲームはフレームごとに 1 回、受信したメッセージを種類別に適用します。同じ種類のメッセージ（浮動小数点型のパラメーターへの書き込みなど）は受信順に処理しますが、種類ごとにまとめて処理するため、同じフレーム内で整数値と浮動小数点値を書き込む場合は両者の適用順序を前提にしてはいけません。1 フレーム内で同じ型のパラメーターメッセージが 8192 件（同じ種類の入力メッセージなら 1024 件）を超えると超過分は破棄されます。また、各フレームの先頭 128 件の浮動小数点値だけがフェイストラッキングにも渡されます。

## アバター用アドレス [#avatar-addresses]

操作対象はローカルプレイヤーのアバターに限られます。

### 受信 [#received]

| アドレス | 引数 | 動作 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`、`i`、`T`/`F` のいずれか 1 つ、または引数なし | パラメーター `<name>` に書き込みます。詳細は後述します。 |
| `/avatar/change` | `s` のアバター ID（GUID） | 指定したアバターに切り替え、ログに `Received OSC command to change avatar to <id>. Changing...` と出力します。前回の OSC によるアバター切り替えから 3 秒以内は無視され（ログにクールダウン中であることが警告されます）、文字列が GUID でない場合も無視されます。 |
| `/avatar/profile/change` | `s` のプロファイル名 | 指定した Advanced Avatar Settings のプロファイルを読み込みます。`default` では既定値を読み込みます。不明な名前は無視し、現在のアバターにあるプロファイル名をログに出力します。 |
| `/avatar/eyeheight` | `f` のメートル値 | 目の高さを設定します。詳細は[スケーリング](#scaling)で確認できます。 |

### 送信 [#sent]

| アドレス | 型 | 送信のタイミング |
| --- | --- | --- |
| `/avatar/parameters/<name>` | パラメーターに対応する `f`、`i`、`T`/`F` | パラメーターの値が変わるたびに送ります。詳細は後述します。 |
| `/avatar/change` | `s` | アバターの読み込み完了時と、有効な目や口のトラッキングモジュールの変更時に送ります。 |
| `/avatar/avatarfullfacetracking` | `T`/`F` | `/avatar/change` を送信するたびに、その直後に送ります。 |
| `/avatar/profile/change` | `s` | アバターの読み込み時とプロファイルの変更時に送ります。有効なプロファイルがなければ `default` になります。 |
| `/avatar/eyeheight` | `f` | アバターの読み込み時と目の高さの変更時に送ります。 |
| `/avatar/eyeheightmin`、`/avatar/eyeheightmax` | `f` | アバターの読み込み時とワールドから退出するときに送ります。現行のビルドではワールド独自の範囲を設定できないため、値は常にゲーム内のスライダーの範囲である `0.2` と `5` です。 |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | 送信のタイミングは上の行と同じです。現行のビルドでは常に `true` です。 |

### OSCQuery 専用の値 [#oscquery-only]

`/avatar/name` は現在のアバター名を表す読み取り専用の文字列です。ゲームはこの値を OSC メッセージとして送信しません。OSCQuery から読み取ります。アバターのノードが再構築されると更新されます。`/avatar/avatarfullfacetracking` も OSCQuery から読み取れます。

### パラメーター [#parameters]

`/avatar/parameters/` に続く部分は、大文字と小文字、途中のスラッシュも含めて Animator パラメーターの名前と完全に一致させます（`/avatar/parameters/v2/JawOpen` は `v2/JawOpen` という名前のパラメーターを対象にします）。ゲームはアバターの Animator からその名前を探します。アバターに宣言されていなければ、詳細ログが有効でもエラーを出さずにメッセージを破棄します。この場合でも浮動小数点値はフェイストラッキングモジュールに渡されるため、すべての表情のパラメーターを宣言していないアバターでも OSC フェイストラッキングが動作します（[OSC フェイストラッキング](/avatars/osc-face-tracking/) を参照）。引数が複数あるメッセージや、文字列の引数を渡したメッセージは拒否されます。

値はパラメーターの宣言型に変換されます。

| パラメーターの型 | OSC で書き込む値 |
| --- | --- |
| Float | 数値をそのまま使い、`T` は `1`、`F` は `0` にします。 |
| Int | 最も近い整数に丸めた値 |
| Bool | 値が `0.5` 以上なら `true` |
| Trigger | 値が `0.5` 以上なら発火し、それ以外ではリセットします。 |

OSC による書き込みは Advanced Avatar Settings のメニューと同じ書き込み処理を通るため、メニューの表示も更新されます（詳細は[パラメーターの書き込み](/avatars/parameter-setters/)を参照）。変更がほかのプレイヤーにも反映されるかどうかは、次のようにパラメーターの種類や設定によって決まります。

| パラメーター | OSC の書き込み | ほかのプレイヤーへの反映 |
| --- | --- | --- |
| Advanced Avatar Settings が有効なアバターで、通常の名前を持ち、同期上限に収まるもの | 適用 | あり |
| 名前が `#` で始まるもの | 適用 | なし。ローカルのみ。 |
| Trigger | 適用 | なし。トリガーは同期されません。 |
| 同期上限を超えるもの、または Advanced Avatar Settings が無効なアバターのパラメーター | 適用 | なし |
| コアパラメーター（`GestureLeft`、`Grounded` など）、またはアニメーションカーブで制御されているパラメーター | 無視 | |

この表は [Animator パラメーター](/avatars/animator-parameters/) と [AAS の同期と保存](/avatars/aas-bookkeeping/) の仕様に基づきます。OSC で書き込んだ値がプロファイルに自動で保存されることはありません。プロファイルには保存操作をした時点でのメニュー項目の値が保存されます。

宣言済みのパラメーターの値がゲームの書き込み処理を通じて実際に変化するたびに、ゲームはその値を送信します。`GestureLeft` や `MovementY` などのコアパラメーター、メニューでの変更、Animator ドライバー、パラメーターストリーム、トリガー、Lua に加え、OSC で書き込んだ値も送り返されます。直前と同じ値を書き込んだ場合や、Unity の `Animator` に直接値を設定した場合は送信されません。各パラメーターは前回送信した値と異なる場合に限り送信されます。アバターを切り替えると前回の値の記録が消えるため、切り替え後のアバターでは各パラメーターの値が初めて書き込まれたときに、改めて送信されます。

## スケーリング [#scaling]

`/avatar/eyeheight` には目の高さをメートル単位で指定します。有限でない数値は無視され、それ以外の数値は `0.01` から `10000` メートルの範囲に収められます。これは `/avatar/eyeheightmin` と `/avatar/eyeheightmax` が返すゲーム内スライダーの範囲（`0.2` から `5` メートル）より広い範囲です。現行のビルドではワールド側でどちらの範囲も狭めることはできません（[範囲](/avatars/scaling-and-culling/#range) を参照）。目の高さからアバターのスケールが決まる仕組みは[スケーリングとカリング](/avatars/scaling-and-culling/)で解説しています。

## フェイストラッキング [#face-tracking]

`/tracking/face/v1` は 102 バイトちょうどの blob を引数一つとして受け付け、Unified Expressions の各表情に 1 バイトを割り当てます。それ以外のメッセージは無視され、各フレームの最新の blob だけが使われます。目と口の OSC トラッキングモジュールがこのデータを読み取ります。浮動小数点値のフェイストラッキングデータは `/avatar/parameters/` でも送れます。

現在のアバターに [CVR Face Tracking](/cck/components/cvr-face-tracking) コンポーネントがあり、同期対象のパラメーター名が `v2/` で始まるものや `/v2/` を含むものが一つもなく、目または口の OSC トラッキングモジュールが稼働中なら、ゲームは `/avatar/avatarfullfacetracking` を `true` として送信します。送信側はこのフラグを読み取って、blob と個別のパラメーターのどちらを使うか判断できます。blob のバイト順、パラメーター名、OSCQuery に追加される `v2/` 付きの項目は [OSC フェイストラッキング](/avatars/osc-face-tracking/) で確認できます。

## 入力用アドレス [#input-addresses]

`/input/<name>` はキーボードやコントローラーと並行して使える入力元です。名前の大文字と小文字は区別しません。新しい値を送るまで各入力の値は保持されるため、ボタンは `F` または `0` を送るまで押された状態になります。

### 軸入力 [#axes]

軸入力は浮動小数点値、整数値、数値を表す文字列を受け付け、`-1` から `1` の範囲に収めます。

| 名前 | 動作 |
| --- | --- |
| `Horizontal` | 左（負）または右（正）に移動します。 |
| `Vertical` | 後方（負）または前方（正）に移動します。アクセルとブレーキの入力にも使われます。 |
| `LookHorizontal` | 左右を向きます。デスクトップモード専用です。 |
| `LookVertical` | 下または上を向きます。デスクトップモード専用で、マウス感度に応じて調整されます。 |
| `MoveHoldFB` | スクロール値です。つかんでいるオブジェクトを押し出したり引き寄せたりするのに使います。 |
| `GripLeftValue`、`GripRightValue` | アナログのグリップ入力です。さらに `0` から `1` の範囲に収められます。 |

### ボタン [#buttons]

ボタンは `T`/`F`、整数値の `0` または `1`、浮動小数点値の `0` または `1`、文字列の `0`、`1`、`true`、`false` を受け付けます。それ以外の値は拒否されます。ほとんどのボタンは押した瞬間（オフからオンになったとき）に動作します。

| 名前 | 動作 |
| --- | --- |
| `MoveForward`、`MoveBackward`、`MoveLeft`、`MoveRight` | 押している間移動し、軸入力に加算されます。 |
| `LookLeft`、`LookRight`、`ComfortLeft`、`ComfortRight` | 押している間、向きを変えます。デスクトップモード専用です。 |
| `Jump` | 押している間ジャンプします。飛行モードでは上昇します。 |
| `Run` | 押している間ダッシュします。 |
| `Crouch`、`Prone` | 押すとしゃがみや伏せを切り替えます。飛行中に `Crouch` を押している間は下降します。 |
| `UseLeft`、`UseRight` | 指定した手でインタラクトします（トリガー入力）。 |
| `GrabLeft`、`GrabRight` | 指定した手でつかみます。`GrabLeft` は VR でのみ動作します。 |
| `DropLeft`、`DropRight` | つかんでいるオブジェクトを強制的に離します。デスクトップモードではどちらも同じ保持中のオブジェクトを離します。 |
| `QuickMenuToggleLeft` | Quick Menu を開閉します。 |
| `QuickMenuToggleRight` | Main Menu を開閉します。 |
| `Voice` | 音声入力キーとして動作します。押した瞬間と押し続けている状態の両方が伝わるため、プッシュトゥトークとトグルのどちらにも対応します。 |
| `IndependentHeadTurn` | 押している間は頭だけを独立して動かします。素早く 2 回押すと切り替えられます。 |
| `Zoom` | 押している間ズームします。 |
| `Reload` | メニューと HUD を再読み込みします。 |
| `ToggleNameplates`、`ToggleHUD` | ネームプレートまたは HUD の表示を切り替えます。 |
| `SwitchMode` | 入力は受け付けますが、現行のゲームビルドでは動作しません。 |
| `ToggleFlightMode` | 飛行モードを切り替えます。 |
| `Respawn` | リスポーンします。 |
| `ToggleCamera` | 携帯カメラを切り替えます。 |
| `ToggleSeated` | 着席モードを切り替えます。 |
| `PanicButton` | ほかの全プレイヤーのアバターを非表示にし、すべてのプロップを除去します。元に戻すにはインスタンスに入り直す必要がある場合があります。 |
| `QuitGame` | ゲームを終了します。 |

### 値による入力 [#values]

浮動小数点値、整数値、数値を表す文字列を受け付けます。前回送信した値と異なる場合にのみ適用されます。

| 名前 | OSCQuery の型 | 動作 |
| --- | --- | --- |
| `Emote` | `i` | 指定番号のエモートを再生します。初期値は `-1` なので、最初の `0` も変更として扱います。 |
| `Toggle` | `i` | トグル状態を設定します。 |
| `GestureLeft`、`GestureRight` | `f` | 指定した手のジェスチャー値を設定します。値の範囲は[ハンドジェスチャー](/avatars/hand-gestures/)で確認できます。 |

OSCQuery では 44 種類すべての入力名が `/input` 配下に書き込み専用ノードとして列挙されます。

## ChatBox [#chatbox]

ChatBox には 2 つのアドレスがあります。どちらも ChatBox 本体と Settings > Audio & Comms > ChatBox > Enable OSC Msgs（`ChatBoxOSCMessagesEnabled`、既定はオン）を有効にする必要があります。この設定をオフにしたプレイヤーには、ユーザーごとのオーバーライドを設定していない限り、ほかのプレイヤーからの OSC メッセージも表示されません。

| アドレス | 引数 | 動作 |
| --- | --- | --- |
| `/chatbox/input` | `s` のメッセージ、即時送信の `T`/`F`。以降は省略可能で、通知音の `T`/`F`（既定はオフ）、ChatBox の吹き出しに表示する `T`/`F`（既定はオン）、履歴ウィンドウに表示する `T`/`F`（既定はオフ）。 | 即時送信が偽なら、テキストが入力された状態でキーボードが開きます。真ならすぐにメッセージを送信します。 |
| `/chatbox/typing` | 入力状態の `T`/`F`。続けて省略可能な通知音の `T`/`F`（既定はオフ）。 | 送信元プレイヤーの頭上の入力中インジケーターの表示を切り替えます。 |

フラグにはブール値を指定する必要があり、整数値は拒否されます。ChatBox メッセージの引数の個数や型が正しくない場合、詳細ログがオフでも `Attempted to send a ChatBox Msg`、`Attempted to set the ChatBox isTyping`、`Attempted to set ChatBox typing notify value` のいずれかで始まる警告がログに出力され、誤った引数が示されます。この方法で送信するメッセージにも ChatBox の通常の制限が適用されます。最大 256 文字、エンコード後は最大 1300 バイト（ASCII 以外の文字は 1 文字あたり最大 4 バイト）、任意の 10 秒間に最大 4 件です（超過分は通知なしで破棄されます）。改行とタブ以外の制御文字は除去され、ほかのプレイヤーには OSC メッセージが青緑色の吹き出しで表示されます。

## 最小限のツールの例 [#a-minimal-tool]

この Python のサンプルでは `python-osc` パッケージを使います。アバターの浮動小数点型とブール型のパラメーターを設定し、ChatBox メッセージを送信します。`HairColor-r` と `HatOn` はアバターに宣言したパラメーターの名前の例です。

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

ゲームから返される値を読み取るには、ゲームの送信先ポートで受信を待ち受けます。

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## セットアップの動作確認 [#testing-your-setup]

ゲームログを開き（保存先は[ゲームログ](/logs/)で確認できます）、次の行を探します。

| ログの文言 | 意味 |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...`（原文のまま） | 指定のポートとサービス名でサーバーが起動中です。 |
| `OSC Server started successfully` | サーバーが待ち受けを開始しました。 |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | 別のプログラムがポートを使用しています。そのプログラムを終了するか、`--osc-listener-port=` で別のポートを指定します。 |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery がアプリを検出し、そのアプリにも送信メッセージが届くようになりました。 |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery が別の ChilloutVR クライアントを検出しました。そのクライアントには送信しません。 |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | 詳細ログが有効な場合のみ出力されます。メッセージを受け付けました。 |
| `[Receiving] Failed to find a valid handler for <address> ...` | 詳細ログが有効な場合のみ出力されます。アドレス、引数の個数、型のいずれかが正しくありません。 |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | 詳細ログが有効な場合のみ出力されます。ゲームが値を送信しました。 |

ゲームが受け付けたパラメーター書き込みは、アバターにパラメーターが宣言されていなくても `[Receiving] Found handler` の行が出力されますが、その後は何も起きません。宣言済みのパラメーターへの書き込みが受け付けられたのに、同じパラメーターの `[Sending]` の行が続かなければ、読み取り専用のパラメーター（コアパラメーターやアニメーションカーブで制御されるもの）か、値が変わっていないかのどちらかです。ほかのプレイヤーにどう見えるかは、2 つ目のクライアントからアバターを観察して確認します。同じ PC 上で 2 つ目のクライアントを起動する場合、1 つ目が 9000 を使用しているため、別の `--osc-listener-port=` を指定する必要があります。既定のサービス名の接頭辞を使っていれば、2 つ目のクライアントが OSCQuery 経由で 1 つ目のクライアントの OSC メッセージを受け取ることはありません。
