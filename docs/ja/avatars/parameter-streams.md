---
title: "パラメーターストリーム"
description: "CVR Parameter Stream の全データソースと CCK が保存する番号、読み取る値とその範囲、適用モード、アバターでの動作を解説します。"
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "b1f0f46ba12b"
---

[CVR Parameter Stream](/cck/components/cvr-parameter-stream) を使うと、時刻やマイクのミュート状態、Ping、Rigidbody の速さなど、ゲーム内で変化する値をスクリプトなしで Animator パラメーターに反映できます。このページでは全データソースについて、CCK が保存する番号、読み取る値とその範囲、適用モードを紹介します。フィールドや更新条件、各分類で必要なコンポーネントについては、コンポーネントのページで確認できます。

## アバターでの動作 [#streams-on-an-avatar]

アバター上の Parameter Stream は、そのアバターを使用しているプレイヤーのクライアントでのみ動作します。ゲームはほかのプレイヤーのクライアントでアバターを読み込む際に、このコンポーネントを除去します。アバターの場合、Inspector では 2 種類の出力を設定できます。

| Output | 書き込み先 | ほかのプレイヤーへの反映 |
| --- | --- | --- |
| Avatar Animator | アバター本体の `Animator` のパラメーター。Advanced Settings メニューと共通の書き込み処理を経由します。 | あり（同期スロットのあるパラメーターの場合） |
| Sub Animator | アバター内の別の `Animator` のパラメーター。直接書き込みます。 | なし |

Avatar Animator 出力には[パラメーターの書き込み規則](/avatars/parameter-setters/)が適用されます。コアパラメーターへの書き込みは無視され、値はパラメーターの型に合わせて変換されます。ほかのプレイヤーにも値が届くのは同期スロットのあるパラメーターに限られます（[AAS の同期と保存](/avatars/aas-bookkeeping/)）。本人にだけ見えるミュートアイコンなど、アバターを使用しているプレイヤーの画面だけで値を変化させる場合は、パラメーター名の先頭に `#` を付けます。

アバターを使用しているプレイヤーのクライアントでのみストリームが動作するため、ローカルプレイヤーの情報を読み取るデータソースは、すべてそのプレイヤーの値を読み取ります。プロップやワールドの場合は、コンポーネントの更新条件によって処理が止まらない限り、各クライアントがそれぞれの値を使ってストリームを処理します。そのため、プロップで Local Ping を使うと、表示する側の各プレイヤー自身の Ping が表示されます。

ほとんどのデータソースは毎フレーム更新されます。CVR Variable Buffer に書き込むエントリーだけは低頻度の更新に合わせて、1 秒あたり約 2 回更新されます。

## 時刻 [#time]

| ID | Inspector の項目名 | 値 |
|----|----------------|-------|
| `0` | Time Seconds | ローカル時刻の午前 0 時からの経過秒数です。小数部分にはミリ秒が反映されます。 |
| `10` | Time Seconds Utc | 上記と同じ値を UTC で取得します。 |

## ヘッドセット、フォーカス、ズーム [#headset-focus-and-zoom]

| ID | Inspector の項目名 | 値 |
|----|----------------|-------|
| `20` | Device Mode | VR では `1`、デスクトップでは `0` です。 |
| `30` | Headset On Head | ヘッドセットの近接センサーが装着を検知している間は `1` です。 |
| `31` | Game Focused | ゲームウィンドウにフォーカスがある間は `1` です。 |
| `40` | Zoom Factor | 現在のデスクトップモードのズーム値です。ズームしていないときは `0` で、既定のズームでは徐々に `0.5` に変化します。ズーム中にスクロールすると `0` から `0.9` の範囲で調整できます。 |
| `50` | Zoom Factor Curve | Zoom Factor と同じ値です。 |
| `130` | Time Since Headset Removed | ヘッドセットを外してからの経過秒数です。装着中は `0` です。 |
| `131` | Time Since Game Unfocused | ゲームウィンドウがフォーカスを失ってからの経過秒数です。フォーカスがある間は `0` です。 |
| `132` | Time Since AFK | AFK になってからの経過秒数です。AFK 中でなければ `0` です。 |

## 目とリップシンク [#eyes-and-lip-sync]

| ID | Inspector の項目名 | 値 |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | アバターの左目の向きを、内側と外側（X）、下と上（Y）について、目の可動角度の範囲を `-1` から `1` に正規化した値で表します。 |
| `80`, `90` | Eye Movement Right X, Right Y | 上記と同じ値を右目について取得します。 |
| `100`, `110` | Eye Blinking Left, Right | 左右それぞれの目の閉じ具合を `0` から `1` の値で表します。 |
| `120` | Viseme Level | リップシンクの音量です。コアパラメーター `VisemeLoudness` と同じ値です。 |

## アバターとローカルプレイヤー [#avatar-and-local-player]

| ID | Inspector の項目名 | 値 |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | ゲームが最後にプレイヤーの身体となるモデルを表示してからの経過秒数です。アバターの読み込み完了時だけでなく、アバターを切り替え始めた際の代替モデルや、プレビューとして装着した Lookalike でも計測を開始します。自身のアバター上ではそのアバターの読み込みが完了した時点から数えます。プロップやワールドでは切り替えを始めた時点で計測がリセットされるため、値が小さくても新しいアバターの読み込みが完了したとは限りません。 |
| `150` | Local World Download Percentage | 参加先のワールドをダウンロードしている間は進捗を `0` から `1` の値で表し、それ以外は `0` です。 |
| `160` | Local FPS | 直前のフレームの処理時間から求めたフレームレートです。 |
| `170` | Local Ping | インスタンスのゲームサーバーに対する現在の Ping です。未接続時は `0` です。 |
| `180` | Local Player Count | ローカルプレイヤーを含む、インスタンス内のプレイヤー数です。 |
| `190` | Local Time Since First World Join | 現在のセッションで最初にワールドに参加してからの経過秒数です。 |
| `200` | Local Time Since World Join | 現在のワールドに参加してからの経過秒数です。 |
| `210` | Local Player Muted | マイクをミュートしている間と、テキスト読み上げでメッセージを再生する準備中または再生中は `1` です。 |
| `220` | Local Player Hud Enabled | HUD が表示されている間は `1` です。 |
| `230` | Local Player Nameplates Enabled | ほかのプレイヤーのネームプレートが表示されている間は `1` です。 |
| `240` | Local Player Height | Player Height の設定値（メートル）を `1.084` で割った値です。 |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | それぞれの手のコントローラーの種類を数値で表します。番号の一覧はコンポーネントのページにあります。 |
| `260` | Local Player Full Body Enabled | フルボディトラッキングが有効な間は `1` です。 |
| `265` | Local Player Eye Tracking | ゲームがローカルプレイヤーのアイトラッキングデータを取得している間は `1` です。 |
| `266` | Local Player Mouth Tracking | ゲームがローカルプレイヤーの口のトラッキングデータを取得している間は `1` です。 |
| `400` | Avatar Height | アバターの視点（目）の高さです。スケールを反映したメートル単位の値です。 |
| `401` | Avatar Upright | 現在の視点の高さを直立時の高さで割った `0` から `1` の値です。しゃがんだり、うつ伏せになったり、身体を傾けたりすると小さくなります。 |

## 手と入力 [#hands-and-input]

| ID | Inspector の項目名 | 値 |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | トリガーを引いている量を `0` から `1` の値で表します。デスクトップでは左側の値は常に `0` です。 |
| `290`, `300` | Grip Left Value, Grip Right Value | グリップを握っている量を `0` から `1` の値で表します。デスクトップでは左側の値は常に `0` です。 |
| `310`, `320` | Gripped Object Left, Gripped Object Right | 該当する手にオブジェクトを持っている間は `1` です。デスクトップでは 1 つだけ持てるオブジェクトの有無が右側の値に反映され、左側の値は `0` のままです。 |
| `1000` から `1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | 乗り物の操作入力です。 |
| `1100`, `1101` | Input Movement X, Y | 左右（X）と前後（Y）の移動入力です。 |
| `1110`, `1111` | Input Look X, Y | 視点操作の生の入力値です。 |
| `1120` | Input Jump | ジャンプ入力を押している間は `1` です。 |
| `1150`, `1151` | Input Gesture Left, Right | 該当する手のジェスチャーです。`GestureLeft` と `GestureRight` と同じ値です（[ハンドジェスチャー](/avatars/hand-gestures/)を参照）。 |

## Transform [#transform]

この分類では Parameter Stream コンポーネントを追加したゲームオブジェクトの Transform を読み取ります。

| ID | Inspector の項目名 | 値 |
|----|----------------|-------|
| `500` から `502` | Transform Global Position X, Y, Z | ワールド座標での位置です。 |
| `510` から `512` | Transform Global Rotation X, Y, Z | ワールド座標でのオイラー角です。`0` から `360` の範囲です。 |
| `513` から `515` | Transform Global Scale X, Y, Z | ワールド座標での概算スケール（lossy scale）です。 |
| `520` から `522` | Transform Local Position X, Y, Z | ローカル座標での位置です。 |
| `530` から `532` | Transform Local Rotation X, Y, Z | ローカル座標でのオイラー角です。`0` から `360` の範囲です。 |
| `533` から `535` | Transform Local Scale X, Y, Z | ローカルスケールです。 |

## 流体領域 [#fluid-volumes]

アバターではローカルプレイヤー自身の状態を読み取ります。プロップでは Parameter Stream のあるゲームオブジェクトまたはその親にある [Physics Influencer](/cck/components/physics-influencer) を参照します。

| ID | Inspector の項目名 | 値 |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | プレイヤーが肩まで流体に浸かっている間（アバター）、またはプロップが流体内にある間は `1` です。 |
| `601` | Fluid Volume Depth | プレイヤーまたはプロップが流体に浸かっている深さです。 |
| `602` | Fluid Volume Time Since Entered | 流体に入ってからの経過秒数です。 |
| `603` | Fluid Volume Time Since Exit | 流体から出てからの経過秒数です。 |

## インスタンスとメニュー [#instance-and-menus]

| ID | Inspector の項目名 | 値 |
|----|----------------|-------|
| `1400` | Current Instance Type | インスタンスの公開範囲の種類を数値で表します。番号の一覧はコンポーネントのページにあります。 |
| `1401` | Is Private Instance | 非公開インスタンスでは `1` です。 |
| `1402` | Is Public Instance | 非公開以外のインスタンスでは `1` です。 |
| `1403` | Is Group Instance | グループインスタンスでは `1` です。 |
| `3000` | Is Any Menu Open | ゲーム内のいずれかのメニューが開いている間は `1` です。 |
| `3001` | Is Main Menu Open | Main Menu が開いている間は `1` です。 |
| `3002` | Is Quick Menu Open | Quick Menu が開いている間は `1` です。 |
| `10000` | ChatBox Is Typing | ローカルプレイヤーの入力中インジケーターが表示されている間は `1` です。 |

## 物理演算、乗り物、戦闘、ナビゲーション [#physics-vehicles-combat-and-navigation]

この分類では Parameter Stream のあるゲームオブジェクトまたはその親にあるコンポーネントを参照します。該当するコンポーネントがなければ `0` のままです。

| ID | Inspector の項目名 | 参照先 | 値 |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | 速さ（メートル毎秒）。 |
| `1601` から `1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | ワールド座標での速度。 |
| `1604` から `1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | Rigidbody のローカル座標での速度。 |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | 1 秒あたりの速度変化の大きさ。 |
| `1611` から `1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | ワールド座標での加速度。 |
| `1614` から `1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | ローカル座標での加速度。 |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | 前進速度。 |
| `1701` | WheelHubController/Speed Factor | CVR Wheel Hub Controller | 速度係数。 |
| `1710` | WheelHubController/Is Grounded | CVR Wheel Hub Controller | いずれかの車輪が地面に接している間は `1`。 |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | 該当する車輪が地面に接している間は `1`。 |
| `1721` | WheelController/RPM | CVR Wheel Controller | 該当する車輪の毎分回転数。 |
| `1800` から `1802` | Current Health, Current Armor, Current Shield | アバターではワールドの [Combat System](/cck/components/combat-system)、プロップでは [Object Health](/cck/components/object-health) | 現在の各値。 |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | 速さ。 |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | 経路上の残りの距離。 |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | エージェントに経路が設定されている間は `1`。 |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | Off-Mesh Link 上にいる間は `1`。 |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | 使用中のリンクがある場合は、その種類。 |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | 該当する足が地面に接している間は `1`。 |

## オーナー、シード値、プレイヤーカラー [#owner-seeds-and-player-colours]

この分類はアバターとプロップで利用でき、ワールドでは `0` のままです。ここでいうオーナーは、アバターを使用しているプレイヤーまたはプロップをスポーンしたプレイヤーです。

| ID | Inspector の項目名 | 値 |
|----|----------------|-------|
| `90000` | Seed Owner | オーナーのユーザー ID の CRC32 値です。すべてのクライアントで同じ数値になります。 |
| `90001` | Seed Instance | プロップのインスタンス ID の CRC32 値です。プロップ専用です。 |
| `90010` | Is Owner | ローカルプレイヤーがスポーンしたプロップでは `1`、ほかのプレイヤーのプロップでは `0` です。アバターのストリームは使用者のクライアントでのみ動作するため、常に `1` になります。 |
| `90100` から `90102` | Owner Primary Color R, G, B | オーナーのプライマリカラーです。各チャンネルは `0` から `1` の範囲です。 |
| `90103` から `90105` | Owner Secondary Color R, G, B | オーナーのセカンダリカラーです。 |
| `90106` から `90108` | Owner Emission Color R, G, B | オーナーのエミッションカラーです。プライマリカラーを発光色として使う設定の場合はプライマリカラー、それ以外はセカンダリカラーです。 |

CRC32 は最大約 43 億の整数です。Float で整数を正確に表せるのは約 1670 万までで、CRC32 の値の半分は Int パラメーターの表現範囲にも収まりません。そのため、シード値には整数のまま計算する下記の `Mod` モードを使います。Seed Owner に `Mod` を適用し、Static Value を `4` にすると、プレイヤーごとに `0` から `3` の固定値を取得できます。オーナーがインスタンス内にいない場合、ChilloutVR の既定色を読み取ります。

## 適用モード [#application-modes]

各エントリーは読み取った値と固定値（Static Value）または書き込み先の現在値を組み合わせ、計算結果を書き込みます。

| ID | モード | 結果 |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1`（`value` が `static` より小さい、以下、等しい、以上、大きいという各条件を満たす場合）。それ以外は `0`。 |
| `141` | Mod | `value % static`。計算には `static` の絶対値を使い、最小値を `0.0001` とします。Seed Owner と Seed Instance では、`static` の絶対値の小数部分を切り捨て、最小値を `1` とした整数で剰余を求めます。 |
| `151` | Pow | `value` の `static` 乗。 |

CCK で Static Value フィールドが表示されるのは、ID の末尾が `1` のモードだけです。4 つの `Current` モードは、更新ごとに書き込み先の現在値を読み取ります。Avatar Animator ではアバターのパラメーター（Bool は `1` または `0`）、`Animator` では指定した名前のパラメーターの Float 値、Variable Buffer ではバッファーの値、カスタム浮動小数点値では同期値を読み取ります。ビルド 27541677（2026年12月20日）より前は、`Animator` を対象とする場合は常に `0` を読み取り、SubtractWithCurrent ではすべての書き込み先で `0` を読み取っていました。
