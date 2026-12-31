---
title: "Lookalike"
description: "アバター非表示時に他のプレイヤーに見える、各アップロード済みアバターの Lookalike と代替モデル、Lookalike の設定とテスト方法を解説します。"
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

Lookalike は、アップロードされたアバターをもとに ChilloutVR のサーバーが生成する軽量コピーです。ダウンロード中や距離による非表示、フィルターによるブロック、対応するプラットフォーム向けのアバターがない場合など、アバターそのものが表示されないときに、他のプレイヤーのクライアントが代わりに描画します。Unity での設定は不要ですが、他のプレイヤーに Lookalike を提供するかどうかはアバターのオーナーが選べます。制作時には Lookalike で何が再現されるかを把握しておくと役立ちます。

## Lookalike の構成 [#what-a-lookalike-is]

CCK 4.0.3-Preview.2 には Lookalike 用のコンポーネントや設定はありません。アップロードしたアバターからサーバーが Lookalike を生成します。アバターを装着すると、Lookalike を表示する可能性がある各クライアントは、他のコンテンツと同様に Lookalike をダウンロードします。アバターそのものを表示できないときにすぐ使えるようにするためです。容量制限はアバターにのみ適用されるため、表示する側のプレイヤーが設定した上限をアバターが超えていても Lookalike はダウンロードされます。

Lookalike には最大 3 段階の詳細度があります。各段階は 1 つのメッシュと最大 8192 × 8192 ピクセルの圧縮テクスチャ 1 枚で構成されます。ヒューマノイドアバターの場合、メッシュは元のアーマチュアのコピーでスキニングされます。ジェネリックアバターの場合は静的モデルになります。ファイルには視点と音声位置も保存されます。

Lookalike の描画にはゲーム専用のシェーダーが使われ、元のアバターのマテリアルは使われません。ワールドのライトとライトプローブによる照明は反映されますが、リフレクションプローブは使われません。PC では最も詳細な段階で通常のシェーディングが適用され、リアルタイムシャドウを投影・受影します。残りの 2 段階と Android の全段階では頂点単位のライティングが使われ、影は表示されません。他のプレイヤーの Lookalike は通常のアバターと同じ `PlayerNetwork` レイヤー（10）に描画されるため、他のプレイヤーが映る鏡やカメラにも映ります。

## 他のプレイヤーに表示される条件 [#when-other-players-see-it]

各クライアントは、アバターを表示しない他のプレイヤーごとに、Lookalike、代替モデル、ジェネリック用の代替モデルの 3 種類から表示するものを選びます。代替モデルはゲーム標準のモデルで、プレイヤーのプライマリカラーとセカンダリカラーで着色され、Lookalike と同じように動きます。

| 表示する側のクライアントでの状況 | 表示内容 |
| --- | --- |
| アバターがダウンロード待ち、ダウンロード中、準備中、または表示側のコピーが装着者のクライアントを待っている | Lookalike |
| Avatar Distance Disabling（Disable Avatars at Distance または Max Shown Avatar Limit）でアバターが非表示になっている、または Unload Hidden Avatars After によりアンロードされた | 表示側の視界内にいるか、Cull Avatars by View がオフなら Lookalike |
| 視界外にいるため Cull Avatars by View で非表示になっている | 表示なし |
| Show Avatars for、ダウンロード容量または展開後の容量の上限、Flashing Effects、Screen Effects、Jumpscare のタグフィルターによってアバターがブロックされている | Lookalike |
| 利用可能なバージョンがない（Android で PC 専用アバターを見る場合など）、アップロードされたアバターが表示側のゲームに対応していない、またはサーバーで処理中 | Lookalike |
| プレイヤーまたはアバターに対して Force Lookalike が選択されている | Lookalike |
| Lookalike が利用できない。アバターの Lookalike が送られてこない（オーナーが無効にしている場合など）、またはファイルをダウンロード・読み込みできない | 代替モデル |
| Show Lookalikes for の表示対象に装着者が含まれない | 代替モデル |
| アバターが強制的に非表示にされている | 代替モデル |
| 成人向けコンテンツ、または Explicit、Suggestive、Violence、Gore、Horror のタグを理由にブロックされており、ベイクにアバターのタグが一切該当しないという設定がオフになっている | 代替モデル |
| アバターが削除された、またはサーバーでの処理が一時停止中 | 代替モデル |
| Build & Test のアバターを装着している、または装着者が自身の Lookalike をプレビューしている | 代替モデル（サーバーから Lookalike が送られてきた場合に限り Lookalike） |
| 表示側のコピーの読み込みやサーバーでの処理に失敗した、または装着者のクライアントがアバターの読み込み失敗を報告した | 赤いホログラムの代替モデル |

アバターが読み込み中で、代わりの Lookalike も表示されていない間（表示対象外、該当する Lookalike がない、Lookalike 自体が読み込み中など）は、代替モデルがホログラムとして描画されます。

ジェネリックアバター、または装着者のクライアントで IK を設定できなかったアバターの場合、表示側はヒューマノイドの Lookalike や代替モデルを装着者の身長に合わせたゲーム標準のジェネリック用代替モデルに置き換えます（[スケーリングとカリング](/avatars/scaling-and-culling) を参照）。ジェネリックアバターから生成された Lookalike はそのまま使われます。読み込み失敗時の赤いホログラムも置き換えられません。

アバターの装着中に Lookalike が利用可能になった場合は、サーバーから送られてきた時点で表示側が切り替えます。表示側のカリング設定によって非表示になっている間は、クライアントがアバターのダウンロードも保留するため、再び表示範囲に入るまで Lookalike のままになります。

## 動きの再現 [#how-it-moves]

Lookalike のポーズは毎フレーム、ネットワーク IK によって更新されます。指を含め、ヒューマノイドのボーンは表示する側のクライアントが受信したポーズに追従します。腰もネットワーク経由のポーズに追従しますが、装着者のクライアントで体のモデルが切り替わった直後の短い間はレストポーズの位置を保ちます。ヒューマノイドリグに含まれない髪、尻尾、耳、スカート、アクセサリーなどのボーンはレストポーズのままです。

Lookalike にはブレンドシェイプがないため、表情、ビジーム、まばたき、視線移動は再現されません。元のアバターにあるトグル、マテリアルアニメーション、パーティクル、ライト、音声、Dynamic Bones、Magica Cloth、コンストレイント、スクリプトは一切動作しません。

指はネットワーク IK からアバターの指のポーズを再現します。ジェスチャーアニメーションやフィンガートラッキングによる指の動きは、表示する側のクライアントが指のデータを受信している間に限り反映されます。そのためには相手の視界内かつ十分近くにいる必要があります。距離やランクによって非表示になったプレイヤーを Lookalike で描画する場合、表示側のクライアントは体のデータだけを要求するため、指の動きは反映されなくなります。ジェスチャーの詳細は [ハンドジェスチャー](/avatars/hand-gestures) で確認できます。

Lookalike の大きさは装着者の現在の目の高さに合わせて変化するため、アバター共通のスケーリングも適用されます。ジェネリックアバターの Lookalike は身長に合わせた静的モデルです。Lookalike が表示されている間、ネームプレートはその頭上に表示され、音声位置と視点は頭の動きに追従します。

## 詳細度 [#detail-levels]

表示する側のプレイヤーに見える詳細度は、カリングの判定対象となる最も近いカメラから見たときの、画面の高さに対する Lookalike 全体の高さの割合で決まります（[判定対象のカメラ](/avatars/scaling-and-culling#cameras-that-count) を参照）。

| | PC | Android |
| --- | --- | --- |
| 最も詳細な段階 | 画面の高さの約 6% 以上 | 約 18% 以上 |
| 中間の段階 | 約 2% 以上 | 約 6% 以上 |
| 最も簡略化された段階 | それ未満 | それ未満 |
| 最も詳細な段階で同時に表示できる Lookalike の数 | 無制限 | 20 |
| 通常のシェーディングとリアルタイムシャドウ | 最も詳細な段階 | なし |
| Lookalike の構築に使える 1 フレームあたりの時間 | 2 ms | 1 ms |

ゲームはまず簡略化された 2 段階を読み込みます。画面上で十分大きく見えるときに限り最も詳細な段階を読み込み、最後に必要となった時点から約 10 秒後に解放します。近づいてから Lookalike の描画が鮮明になるまで少し時間がかかる場合があり、混雑したインスタンスでは新しい Lookalike の表示に数フレームかかることもあります。

## コンテンツタグとフィルター [#content-tags-and-filters]

表示する側のクライアントが Lookalike を使うのは、アバターを表示しない理由がすべて次のいずれかに該当する場合です。アバターの読み込み中または Avatar Distance Disabling による非表示、Show Avatars for の設定、ダウンロード容量または展開後の容量の上限、Flashing Effects、Screen Effects、Jumpscare のタグフィルター、非対応または処理中のアップロード、Build & Test のアバターまたは Lookalike のプレビュー、Force Lookalike です。さらに、表示側が Force Lookalike を指定している場合を除き、Show Lookalikes for の表示対象に装着者が含まれている必要があります。

成人向けコンテンツ（表示側で成人向けコンテンツがオフになっているときに、アバターに `Explicit` または `Gore` のタグが付いている場合）や、`Explicit`、`Suggestive`、`Violence`、`Gore`、`Horror` のタグフィルターでブロックされた場合は、Lookalike も非表示になります。ただし、現在のベイクにはアバターのタグが一切該当しないとオーナーが指定している場合は、これらの理由でも Lookalike の表示が許可されます。強制的に非表示にしているプレイヤーや、アバターのコピーの読み込みに失敗したプレイヤーには常に代替モデルが表示されます。

公式の Lookalike のページには、どのコンテンツタグによるブロックでも Lookalike は非表示になると記載されています。現行のゲームビルドでは Explicit、Suggestive、Violence、Gore、Horror についてはそのとおりですが、Flashing Effects、Screen Effects、Jumpscare をブロックしているプレイヤーには Lookalike が表示されます。フィルターの判定順序は [コンテンツフィルター](/cck/content-filtering#mature-content-and-content-tags) で確認できます。

## プレイヤー側の設定 [#what-players-choose]

| 設定 | 設定箇所 | 動作 |
| --- | --- | --- |
| Show Lookalikes for | Settings の Content Filters（`ContentFilterLookalikes` として保存） | Nobody、Friends、Everyone（既定値）から選択します。Friends はアバターを装着しているプレイヤーがフレンドである場合を指します。対象外のプレイヤーは Lookalike が表示される場面でも代替モデルになります。設定やフレンドリストの変更は、インスタンス内の全員に対して即座に適用されます。 |
| Avatar Visibility | Quick Menu のプレイヤーページ | Force Hide、Force Lookalike、Use Content Filter（既定値）、Force Show から選択します。 |
| アバター単位のセルフモデレーション | アバターのセルフモデレーション設定 | 同じ Lookalike の選択肢があり、そのアバターを装着している全員に適用されます。プレイヤー単位の設定がアバター単位の設定より優先されます。 |
| Avatar Distance Disabling | Settings の Content Filters | この設定で非表示になったアバターは Lookalike で描画されます。新規設定では距離 25 m で有効になっており、フレンドも対象です（[スケーリングとカリング](/avatars/scaling-and-culling#why-an-avatar-gets-culled) を参照）。 |
| Highlight Players As Capsule | プレイヤー設定（`GeneralPlayerHighlightCapsule`、既定でオフ、Android では常にオン） | プレイヤーを指すとアバターの代わりにカプセルがハイライトされます。Lookalike や代替モデルで表示されているプレイヤーは常にカプセルがハイライトされます。 |

Force Lookalike を選ぶと Show Lookalikes for の表示対象に含まれていなくても、そのプレイヤーは常に Lookalike で描画され、ステータスも Lookalike になります。このとき、表示側のクライアントはアバターをダウンロードしません。唯一の例外は成人向けコンテンツです。アバターに `Explicit` または `Gore` のタグがあり、表示側で成人向けコンテンツをオフにしていると、ステータスは Mature になります。この場合、オーナーがベイクにアバターのタグが一切該当しないと指定し、かつ表示側の Show Lookalikes for の対象に装着者が含まれているときに限り Lookalike が表示されます。それ以外では代替モデルになります。Force Hide ではステータスが Self Moderation になり、代替モデルが表示されます。Force Show ではアバターの読み込み完了後に Shown が表示されます。

## ネームプレートのステータス [#the-nameplate-status]

アバターが表示されない理由や読み込みの進行状況は、ネームプレートの短いステータス行に表示されます。この行が見えるのは、プレイヤーが視界内かつ 25 m 以内にいて、ネームプレート自体が表示されている間に限られます。読み込み済みのアバターが距離によって非表示になっている場合は、Force Show を指定している（Shown）か、代わりの Lookalike が読み込み中（Loading）でない限りステータスは表示されません。ゲームに表示される文言は次のとおりです。

| ステータス | 表示される条件 |
| --- | --- |
| Queued | アバターのダウンロードが順番待ち、またはプレイヤーが再び表示範囲に入るまで待機しています。 |
| Downloading N% | アバターのダウンロード中です。 |
| Loading | ダウンロード済みのアバターを準備中、または代わりの Lookalike を読み込み中です。 |
| Waiting for wearer | コピーは準備済みで、装着者のクライアントがアバターを読み込み、ポーズとアバター設定を送信するのを待っています（[AAS の同期と保存](/avatars/aas-bookkeeping#how-values-reach-other-players) を参照）。 |
| Processing | ChilloutVR のサーバーでアバターを処理中です。 |
| Processing paused | メンテナンスのためサーバーでの処理が一時停止しています。 |
| Failed to load | バンドルの読み込みや準備（Lua または WASM スクリプトの初期化が 30 秒以内に完了しなかった場合など）、サーバーでの処理に失敗したか、装着者のクライアントがアバターの読み込み失敗を報告しました。 |
| Removed | アバターは利用できなくなりました。 |
| Incompatible | 表示側が利用できるバージョンがない（プラットフォームが異なる、非対応のバージョン、有効なキーがない）、またはプレイヤーが Build & Test のアバターを装着しているか、自身の Lookalike をプレビューしています。 |
| Download size, Decompressed size | 表示側のダウンロード容量または展開後の容量の上限をアバターが超えています。 |
| Mature | アバターに `Explicit` または `Gore` のタグが付いており、表示側で成人向けコンテンツがオフになっています。 |
| Lookalike | 表示側が Force Lookalike を選択しています。 |
| Self Moderation | 表示側がプレイヤーまたはアバターを強制的に非表示にしています。 |
| Visibility | 表示側の Show Avatars for の設定で非表示になっています。 |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | 表示側がフィルターで除外しているタグです。 |
| Shown | 表示側が Force Show を選択しており、アバターの読み込みが完了しています。 |
| Not logged in | ログインルームでの自分のネームプレートに表示されます。 |

複数の理由が該当する場合は、Self Moderation、Visibility、上表のタグの順に、最初に該当する理由を表示し、末尾に ` +` が付きます。例えば `Visibility +` となります。

## Lookalike のオーナー設定 [#your-lookalike-settings]

自分でアップロードしたアバターの詳細ページには Lookalike パネルがあります。他のプレイヤーのアバターには表示されません。パネルでは約 5 秒以内に読み込めた最も詳細な段階の Lookalike がレストポーズで表示され、ドラッグで回転できます。パネルには 2 つのスイッチがあり、設定はそのアバターに対して ChilloutVR のサーバーに保存されます。以下の項目名は公式ドキュメントで使われている表記です。

| スイッチ | 動作 |
| --- | --- |
| Show my Lookalike to others | 他のプレイヤーに Lookalike を提供するかどうかを設定します。オフにすると配信されなくなり、Lookalike の表示箇所には代替モデルが表示されます。 |
| My Lookalike has none of my avatar's tags | アバターの成人向けコンテンツや Explicit、Suggestive、Violence、Gore、Horror のタグが原因で代替モデルが表示されるプレイヤーにも Lookalike の表示を許可します。この設定は 1 回のベイクに対して適用されます。 |

保存時には次のいずれかのメッセージが表示されます。

| メッセージ | 意味 |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | 保存されました。同じインスタンスにすでにいるプレイヤーへの変更の反映は、アバターを切り替えるかインスタンスに入り直した後になります。 |
| This lookalike was replaced. Check the new preview before confirming. | 確認していたベイクが新しいベイクに置き換わりました。パネルには新しいベイクが表示されています。 |
| Could not save lookalike settings. | 保存に失敗しました。 |
| Unable to load your lookalike settings. Try again. | パネルで設定を取得できませんでした。 |

ゲーム内からベイクし直すように要求することはできません。サーバーが Lookalike をベイクする仕組み、Community Hub で再ベイクを要求する方法、ベイクで再現しにくいマテリアルについては、公式の [Lookalike](https://docs.chilloutvr.net/cck/avatar/lookalikes/) ページで解説されています。

## Lookalike の装着 [#wearing-your-lookalike]

パネルの Wear Lookalike を選ぶと、自分のクライアント上でのみ、そのアバターの Lookalike を装着し、鏡で見た目を確認したり動作を試したりできます。アップロード済みで読み込みが完了したアバターを装着している必要があります。ゲームは設定を取得し直し、最も詳細な段階の読み込みを最大 5 秒待ちます。その後、アバターを Lookalike に差し替え、プレイヤーの IK でヒューマノイドリグを動かします（ジェネリックアバターの Lookalike は静的モデルとして装着されます）。画面には「Wearing lookalike locally」と表示されます。

| メッセージ | 意味 |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | アップロード済みのアバターを装着していない、まだ読み込み中、Build & Test のアバターを装着している、またはすでにプレビュー中です。 |
| No owner preview is available for this avatar on this platform. | Lookalike の設定を取得できなかったか、プレイ中のプラットフォーム向けの Lookalike がありません。 |
| The lookalike changed. Review the new bake first. | パネルを開いてからベイクが変わりました。パネルには新しいベイクが表示されています。 |
| Could not load the owner preview. | プレビューの開始時にエラーが発生しました。 |
| Failed to wear the lookalike. | ファイルを読み込めなかったか、リグを構築できませんでした。リグを構築できなかった場合は元のアバターが再読み込みされます。 |

プレビュー中は他のプレイヤーにローカルテストと同じ状態で見えます。プレイヤーカラーで着色された代替モデルが Incompatible のステータスとともに表示され、アバター設定は一切送信されません。Reload Avatar でプレビュー前のアバターを読み込むとプレビューが終了します。アバターを切り替えた場合も終了します。

## 自分のアバターの読み込み中 [#your-own-avatar-while-it-loads]

自分のアバターのダウンロードや読み込みが終わるまでは、プレイヤーカラーで着色されたホログラムの代替モデルを装着します。このモデルのヒューマノイドリグはプレイヤーの IK で動き、設定した身長も切り替え時に引き継がれます。自分のネームプレートには Queued、Downloading N%、Loading のステータスが表示されます。ログインルーム以外で何らかの理由により自分のクライアントでアバターを読み込めない、またはブロックされた場合は、赤いホログラムの代替モデルを装着します。ログインルームでは通常の代替モデルが表示され、ステータスは Not logged in になります。自分のアバターに対して自分の容量上限は判定されません。

デスクトップモードでは、読み込み中のモデルを装着している間は元の視点からのオフセットが維持されます。新しいアバターの読み込みが完了すると、そのアバターの視点になめらかに移行します。

## ベイクで再現できるもの [#what-a-bake-can-show]

Lookalike の見た目はベイクの内容だけで決まります。詳細度ごとにテクスチャ 1 枚をゲームのシェーダーで描画します。実行時に元のアバターのシェーダー、ブレンドシェイプ、アニメーションを必要とする表現は再現できません。パーティクルやスクリプトが描画するものも同様です。ジェネリックアバターにも Lookalike が生成されますが、静的モデルになります。

タグに関するスイッチの設定はベイク単位で保存されるため、パネルで確認したベイクに適用されます。Lookalike が存在しない、利用できない、または破損している場合は、代わりに代替モデルが表示されます。表示側のプラットフォーム向けのアバターがなくても、Lookalike が利用可能なら表示されます。

## ポインター、ハイライト、スクリプト [#pointers-highlighting-and-scripts]

Lookalike や代替モデルで表示されているプレイヤーについては、表示側のクライアントに元のアバターのコライダー、ポインター、コンタクトが存在せず、ゲームも代替のモデルにそれらを追加しません。プレイヤーカプセルだけが残るため、アバターが表示されるまで、表示側のクライアントではそのプレイヤーの手や頭でトリガーやコンタクトを発火させることはできません。一方、自分のアバターの読み込み中に装着する代替モデルはヒューマノイドリグを持ち、ゲームが生成するコンタクトも追加されます。

スクリプトからは、そのクライアントでアバターが読み込まれていないプレイヤーのアバターは取得できません。WASM の `Player.GetWornAvatar()` は、アバターが読み込み中、装着者待ち、ブロックやフィルターの対象、強制的に Lookalike で表示されている場合、または長時間非表示だったためアンロードされた場合に `null` を返します。距離やランクによる非表示だけを理由に Lookalike で描画されているプレイヤーについては、アンロードされるまで、ルートが非アクティブになったアバターを返します（[Animator パラメーター](/avatars/animator-parameters#scripting-view) を参照）。Lua のアバター読み込みイベントとクリアイベントはアバターそのものに対してのみ発火し、Lookalike や代替モデルに対しては発火しません。リモートプレイヤーの視点と音声位置（WASM の `Player.GetViewPoint()` と `GetVoicePoint()`）は、Lookalike の表示中はその頭に追従します。

## ログのメッセージ [#log-lines]

Lookalike が表示されない、または装着できない場合は、`Player.log`（[ゲームログ](/logs/) を参照）の次のメッセージで原因を確認できます。

| ログのメッセージ | 意味 |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | ダウンロードしたファイルを復号または読み込みできませんでした（ダウンロード自体に失敗した場合は `Unable to finish download job for lookalike/<id>` が記録されます）。理由には `Not a lookalike file`、`Lookalike file is cut short`、`Lookalike file is damaged`、`Lookalike file has a broken header`、`Lookalike file has a broken level <n>`、`Lookalike file ended early` などがあります。最初の読み込み時に発生すると、ログを記録したクライアントでは代替モデルが表示されます。後から最も詳細な段階を読み込む際に発生すると、簡略化された段階の Lookalike のままになります。 |
| `Lookalike for avatar <id> could not be created: <reason>` | ファイルは読み込めましたが、いずれかの詳細度のモデルを構築できませんでした。表示に関しては上の行と同じ規則が適用されます。 |
| `Lookalike <key> cannot be worn: its file could not be loaded`（または `its rig could not be built`） | Wear Lookalike に失敗しました。 |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Wear Lookalike に使うリグを構築できませんでした。例えば `its file has no usable humanoid` と記録されます。 |
| `Could not display lookalike: <reason>` | Lookalike パネルでのプレビューに失敗しました。 |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | サーバーから処理に失敗したアバターが通知されました。問題を報告する際はジョブ ID を添えます。 |

## テスト [#testing]

1. アップロードしたアバターの詳細ページを開き、Lookalike パネルを開きます。プレビューを回転させてベイクを確認します。
2. Wear Lookalike を押して、鏡を見ながら体を動かし、Lookalike の各部がどう曲がるかを確認します。
3. アバターを再読み込みしてから、2 つ目のクライアントまたはフレンドと同じインスタンスに入ります。相手側の Quick Menu でテスト対象のプレイヤーの Avatar Visibility を Force Lookalike に設定し、Lookalike が表示されてステータスも Lookalike になることを確認します。相手の近くでジェスチャーを行います。Lookalike の指はアバターの指に追従しますが、顔は動きません。
4. アバターにコンテンツタグが付いている場合は、そのタグをブロックしているアカウントから、タグに関するスイッチの変更前後の表示を確認します。保存した変更が他のプレイヤーに反映されるのは、アバターを切り替えるかインスタンスに入り直した後です。
5. Avatar Visibility を Use Content Filter に戻します。

## 関連ページ [#related]

距離による非表示とジェネリックアバターについては [スケーリングとカリング](/avatars/scaling-and-culling)、フィルターとその判定順序については [コンテンツフィルター](/cck/content-filtering)、テスト中に他のプレイヤーに何が見えるかについては [テストとパフォーマンスツール](/cck/testing-and-performance#local-test-avatars-and-other-players) で確認できます。
