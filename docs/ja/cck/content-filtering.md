---
title: "コンテンツフィルタリング"
description: "アバター、プロップ、ワールドの読み込み時の処理を解説します。プレイヤー側のフィルター設定と容量上限、アバターのブロック、Lookalike と代替モデル、サーバーでの処理、シェーダーフィルター、非 SPI コンテンツへの対応、マテリアルのインスタンス化を取り上げます。"
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "5a91f4b0a537"
---

アバター、プロップ、ワールドは、シーンに読み込まれる際にコンテンツフィルターを通ります。ゲームは許可されていないコンポーネントや表示する側のプレイヤーが無効にしたコンポーネントを除去し、必要に応じてシェーダーを差し替え、読み込むコピーごとにマテリアルを複製します。この動作を把握しておくと、エディターでは動作する機能がゲーム内で消える原因を特定し、他のプレイヤーにも制作時の意図どおりに表示されるよう調整できます。

## コンテンツの読み込みの流れ [#what-happens-when-content-loads]

1. ChilloutVR のサーバーでアップロードされたコンテンツを処理している場合は、まず処理の完了を待ちます（[サーバーでの処理](#server-processing)を参照）。
2. アバターをダウンロードする前に、表示する側のプレイヤーの個別モデレーション、コンテンツタグ、Show Avatars for の設定、ダウンロード容量と展開後の容量の上限を確認します。表示対象外であればダウンロードせず、装着者の Lookalike または代替モデルを表示し、その理由を装着者のネームプレートにステータスとして表示します（[コンテンツのブロック、Lookalike とネームプレートのステータス](#blocked-content-lookalikes-and-the-nameplate-status)を参照）。自分のアバターは常にダウンロードされ、自分の容量上限の判定対象にはなりません。ただし、読み込み時には成人向けコンテンツの設定が適用され、Filter Own Avatar がオンならタグフィルターも適用されます（[成人向けコンテンツとコンテンツタグ](#mature-content-and-content-tags)を参照）。これらの設定によってブロックされた場合は、赤いホログラムの代替モデルを装着します。
3. バンドルを読み込む際に、アップロードされたコンテンツが非 SPI としてマークされているかを確認します。このフラグによってアバターやプロップが変更されることはなくなりました。ワールドでは VR 時に手動のマルチパス描画に切り替えるかどうかの判定にのみ使います（[Single Pass Instanced に非対応のシェーダー](#shaders-without-single-pass-instanced-support)を参照）。古いバンドルへの[旧形式コンテンツの補正](#legacy-content-fixes)も廃止されました。
4. バンドルごとに 1 回、コンテンツの種類に応じて許可されていない型のコンポーネントをすべて除去し（[使用可能なコンポーネント](/cck/allowed-components)の一覧を参照）、許可されていない UnityEvent の呼び出しを無効にします。すべてのゲームオブジェクトのタグを `Untagged` に戻し、レイヤーも補正します。
5. スポーンするコピーごとに、表示する側のプレイヤーに合わせた準備を行います。フィルター設定を適用し、コンポーネントの個数を数えてコピーごとの上限を確認します。アバターをプレイヤー用のレイヤーに移し、必要に応じてマテリアルを複製します。一度に多くのコンテンツを読み込む際はこの処理を複数のフレームに分けるため、表示までに少し時間がかかることがあります。
6. コピーの準備に失敗するとアバターを除去し、表示側には赤いホログラムの代替モデルが表示されます。装着者のネームプレートのステータスは Failed to load になります。個別のコンポーネントだけで処理に失敗した場合は、そのコンポーネントを除去して残りの処理を続けます。

ワールドでは、シーンの読み込み時に手順 4 と 5 をまとめて実行し、その後に生成するプレハブにも毎回適用します。表示する側のプレイヤーのフィルター設定はワールドに適用されないため、以下の設定によってワールドからコンポーネントが除去されることはありません。

## フィルター設定 [#filter-settings]

プレイヤーごとに Settings の Content Filters タブでアバターとプロップのフィルターを個別に設定できます。アバターの衝突に関する一部の設定は Interactions タブにあります。各フィルターには 3 つの選択肢があります。

| 選択肢 | 意味 |
|--------|---------|
| Hide（衝突の設定では Disable） | 全員のコンテンツから除去します。 |
| Friends | フレンドのコンテンツ以外から除去します。アバターでは装着者、プロップではスポーンしたプレイヤーがフレンドかどうかで判定します。ローカルプレイヤーのアバターとプロップもフレンドのものとして扱います。 |
| Show（衝突の設定では Everyone） | 除去しません。 |

次の表に各設定による除去の対象と既定値を示します。プロップの既定値が空欄の場合、プロップ用の設定はありません。

| メニューの設定項目 | 除去・無効化の対象 | アバターの既定値 | プロップの既定値 |
|--------------|-----------|----------------|--------------|
| Loud Audio | 音量にかかわらず、すべての `AudioSource`、[CVR Particle Sound](/cck/components/cvr-particle-sound)、オーディオフィルター | Show | Show |
| Audio Filters | Unity のオーディオフィルター（コーラス、ディストーション、エコー、ハイパス、ローパス、リバーブ）と `SteamAudioSource` | Friends | Friends |
| Long Range Audio | 除去は行わず、アバターやプロップ上の `AudioSource` と [CVR Particle Sound](/cck/components/cvr-particle-sound) を短距離音声として扱います（[音声](#audio)を参照） | Show | Show |
| Particle Systems | `ParticleSystem` とそのレンダラー、フォースフィールド | Show | Show |
| Cameras | `Camera`、`Projector`、[CVR Blitter](/cck/components/cvr-blitter)、[CVR Blitter Controller](/cck/components/cvr-blitter-controller)、[CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater)、[CVR Material Data Provider](/cck/components/cvr-material-data-provider)、[CVR Render Controller](/cck/components/cvr-render-controller)、[CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light` を除去し、パーティクルシステムの Lights モジュールを無効にします | Show | Show |
| Collider/Trigger（プロップでは Prop Animator Triggers Interaction 内） | Box Collider、Capsule Collider、Sphere Collider、Mesh Collider（アバターでは Wheel Collider も対象） | Show | Show |
| Enable Colliders（アバターでは Interactions タブ、プロップでは Prop Physics Intercollision） | アバターではすべてのコライダー（ローカルアバター上のトリガーを除く）。プロップでは物理衝突用コライダーを除去し、トリガーと Wheel Collider は残したままローカルプレイヤーとの衝突を無効にします | Everyone | Everyone |
| Enable Selfcollision（Interactions タブのスイッチ） | オフにするとローカルアバター上の物理衝突用コライダーを除去します | On | |
| Enable Particle Collision（アバターでは Interactions タブ、プロップでは Prop Physics Intercollision） | パーティクルとローカルプレイヤーのレイヤーとの衝突 | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone と Magica Cloth のボーンクロス、ボーンスプリング | Show | Show |
| Cloth Dynamics | Magica Cloth のメッシュクロス | Show | Show |
| Dynamics Colliders | Dynamic Bone と Magica Cloth のコライダー | Show | Show |
| Enable Movement Parent（Interactions タブ、アバターとプロップで共通の設定） | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Unity と Magica の風の領域 | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | コンポーネントは除去せず、シェーダーを差し替えます（後述） | Show | Show |
| Scripts | Lua スクリプトの起動を無効にします。スクリプティング対応ブランチでは WASM スクリプトも除去します | Friends | Friends |

メニューのツールチップには、実際の動作を大まかに説明しているものがあります。Loud Audio は音量にかかわらずすべてのオーディオソースを除去します。Long Range Audio は音源を残したまま音の届く範囲を短くします。

スクリプティング対応ブランチ（public-scripting）では Scripts フィルターがアバターとプロップから WASM スクリプトを除去するため、非表示にする設定のプレイヤーのクライアントにはスクリプトのコピー自体が存在しません。既定の設定では、装着者またはスポーンしたプレイヤーと、そのフレンドのクライアントでスクリプトが動作します。ワールドはフィルターの対象外なので、ワールドのスクリプトは全員のクライアントで動作します。

Quick Menu のプレイヤー一覧では、Avatar Visibility で Force Hide、Force Lookalike、Use Content Filter（既定値）、Force Show を選択でき、Prop Visibility では Force Hide、Use Content Filter、Force Show を選択できます。個別モデレーションでプレイヤーまたはそのアバターに Force Show を指定すると、カメラ、ライト、ボーンやメッシュの揺れもの、揺れもの用コライダー、スクリプトは、フィルターで除去する設定になっていても残ります。音声、パーティクル、コライダー、シェーダーのフィルターは引き続き適用されます。プロップの Force Show にはこのようなフィルターの適用除外はありません。

Filter Own Avatar（既定でオン）を有効にすると、自分のアバターにもフレンドと同じ条件でフィルターが適用されます。オフにすると、自分のアバターに Force Show を指定した場合と同じ扱いになります。テスト時には、自分のアバターの見え方にも Friends の設定が関係することに注意します。

既定の `public` ブランチでは Lua と WASM のスクリプトは許可リストに含まれず、すべてのアバター、プロップ、ワールドから除去されます。動作するのはスクリプティング対応ブランチ（public-scripting）のみです。

アバターに残ったコライダーには、既存の `Rigidbody` がなければ、重力を無効にしたキネマティック状態のものが追加されます。ローカルアバターでは、腰のボーンの階層下にある物理衝突用コライダーが常に除去され、ローカルプレイヤーが押し動かされるのを防ぎます。アバターやプロップのパーティクルはレイヤー 2（`Ignore Raycast`）と衝突せず、コライダーに加える力は `1000000` までに制限されます。

Show Lookalikes for（Nobody、Friends、Everyone から選択、既定値は Everyone、`ContentFilterLookalikes` として保存）は、アバターが表示されないときに誰の Lookalike を表示するかを決める設定です。コンポーネントの除去は行いません。設定の対象外のプレイヤーには代替モデルが表示されます（[Lookalike](/avatars/lookalikes)を参照）。

### 容量上限 [#size-limits]

各プレイヤーはアバターとプロップに対して、ダウンロード容量の上限（既定値は `200` MB、アバターは `ContentFilterMaxDownloadSize`、プロップは `ContentFilterPropsMaxDownloadSize`）と、展開後の容量の上限（既定値は `500` MB、`ContentFilterMaxDecompressedSize` と `ContentFilterPropsMaxDecompressedSize`）を設定できます。ここでの 1 MB は 1,048,576 バイトです。ダウンロード容量はファイルサイズを指します。展開後の容量には ChilloutVR のサーバーがアップロードされたコンテンツについて報告する値を使い、2026.6.0 のリリースノートでは推定メモリ使用量と説明されています。ゲームはダウンロード容量から先に判定します。上限が `0` の場合は無制限で、展開後の容量が報告されていないコンテンツはその上限の判定を常に通過します。従来の単一の容量上限を設定していたプレイヤーには、その値がダウンロード容量の上限として引き継がれます。

自分のアバター、Build & Test のアバター、個別モデレーションで Force Show を指定したアバターやプロップ、ワールドは容量上限の判定対象外です。自分のプロップには、自分のプロップに対するフィルター（`PlayerLocalPropFiltering`、既定でオン）が有効な間は自分の容量上限が適用されます。上限を超えるプロップをスポーンしようとすると拒否され、Prop spawn refused とともに「Over your max download size」または「Over your max decompressed size」が表示されます。それでも上限を超えるプロップが読み込まれた場合は除去され、Your prop was removed と表示されます。

## フィルタリング時の個数制限 [#limits-applied-while-filtering]

一部のコンポーネントは読み込んだコピーごとに個数を数え、上限を超過した分を除去します。アバターとプロップではオーディオソースとオーディオフィルターがそれぞれ 100 個まで、プロップでは動画プレイヤーが 1 個までです。その他の上限や、プレイヤーが有効にできる実験的な Advanced Safety の上限については[コンテンツの上限](/cck/content-limits)を参照してください。

## 音声 [#audio]

コピーの準備時には、すべての `AudioSource` の出力先をアバター、プロップ、ワールドそれぞれのミキサーグループに設定し、初期優先度としてワールドには 64、アバターには 128、プロップには 192 を設定します。ゲームが優先度を設定するのは読み込み時の 1 回だけで、その後は値を戻しません。

アバターとプロップのオーディオソースは Spatial Blend の値にかかわらず、常に空間音響化が有効になり、ゲームの空間音響処理を通ります。ゲームは空間音響の到達距離をアバターの音源では 40 m、プロップの音源では 80 m、短距離音声では 15 m に制限します。表示する側のプレイヤーの Long Range Audio の設定でそのアバターやプロップの長距離音声が非表示になる場合は、音源自体を残して短距離音声として扱います。ワールドの音源には制作時の Spatialize の設定がそのまま適用されます。[CVR Particle Sound](/cck/components/cvr-particle-sound) の音声にも、所属するコンテンツ（アバター、プロップ、ワールド）に応じて同じルールが適用されます。

## コンテンツのブロック、Lookalike とネームプレートのステータス [#blocked-content-lookalikes-and-the-nameplate-status]

あるプレイヤーのクライアントでアバターを読み込めない、または読み込みが許可されない場合、従来のようにブロック理由が書かれた代替アバターへの切り替えは行われなくなりました。代わりに装着者の [Lookalike](/avatars/lookalikes) または装着者のプレイヤーカラーで着色されたゲーム標準の代替モデルが表示され、装着者のネームプレートに理由がステータスとして表示されます。装着者がジェネリックアバターを使用している場合は、ヒューマノイドの Lookalike や代替モデルがゲーム標準のジェネリック用代替モデルに置き換わります。

Lookalike が表示されるのは、アバターが表示されない理由がすべて次のいずれかに該当する場合に限ります。非対応のコンテンツ、Build & Test のアバターまたは Lookalike のプレビュー、ダウンロード容量または展開後の容量の上限、Show Avatars for の設定、Flashing Effects、Screen Effects、Jumpscare のタグ、サーバーでの処理中、Force Lookalike です。クリエイターが Lookalike にはアバターのタグが一切該当しないと指定した場合は、成人向けコンテンツや Explicit、Suggestive、Violence、Gore、Horror のタグによるブロックでも表示されます。Force Lookalike の場合を除き、表示側の Show Lookalikes for の対象に装着者が含まれている必要があります。Force Hide を指定したプレイヤーには常に代替モデルが表示され、コピーの読み込みに失敗した場合も赤いホログラムの代替モデルが表示されます。

従来の代替アバターの文言は、次のネームプレートのステータスに対応します。

| 従来の代替アバターの表示 | ネームプレートのステータス |
|---------------------------------|------------------|
| Not Logged In | Not logged in（ログインルームで自分のネームプレートに表示） |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load（サーバーでの処理に失敗した場合や、装着者自身のクライアントでアバターを読み込めなかった場合も含む） |
| Content Incompatible | Incompatible（Build & Test のアバターや、現在では Lookalike のプレビューも含む） |
| Blocked by Max Size | Download size または Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation（Force Hide の場合も同様） |
| Avatar Blocked by Visibility | Visibility（Show Avatars for の設定による非表示） |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tag names) | タグ名。理由が複数ある場合は末尾に ` +` が付きます |

読み込みの進捗や個別モデレーションを示すステータスも追加されました。Queued、Downloading N%、Loading、Waiting for wearer、Processing、Processing paused、Lookalike、Shown です。[Lookalike](/avatars/lookalikes#the-nameplate-status)に全ステータスとその意味をまとめています。

自分のアバターを読み込めない場合は、赤いホログラムの代替モデルを装着します。Lookalike と代替モデルには通常のアバターのようなフィルタリングや準備処理は行われません。描画にはアバターと同じプレイヤー用レイヤーを使い、ローカルプレイヤーは `PlayerLocal`（8）、他のプレイヤーは `PlayerNetwork`（10）になります。

プロップには代替モデルがなく、ブロックされるとスポーンしません。自分のプロップの場合は HUD に Your prop was removed と理由（「Prop Blocked by Self Moderation」、「Blocked by Download Size」、「Blocked by Decompressed Size」、またはタグ名）が表示されます。自分のプロップは表示フィルターの判定対象外で、システムがスポーンしたプロップはブロックされません。

## 成人向けコンテンツとコンテンツタグ [#mature-content-and-content-tags]

コンテンツのタグはアップロード時に設定したメタデータから取得します。`Gore`、`Horror`、`Jumpscare`、`Explicit`（裸体）、`Suggestive`、`Violence`、`FlashingEffects`、`LoudAudio`、`ScreenEffects`、`LongRangeAudio` です。ゲームは次の順に判定します。

1. 個別モデレーションでプレイヤーまたはそのアバターに Force Lookalike を指定している場合は、他の判定に先立って Lookalike（存在しない場合は代替モデル）を表示します。ステータスは Lookalike になります。ただし、`Explicit` または `Gore` のタグがあり、成人向けコンテンツを有効にしていない場合は、成人向けコンテンツとしてブロックされます（ステータスは Mature）。自分のアバターに対して表示の強制は行われません。
2. Force Hide を指定したアバターやプロップをブロックします。アバターには Self Moderation のステータス、プロップには Prop Blocked by Self Moderation が表示されます。
3. `Explicit` または `Gore` のタグが付いているコンテンツは成人向けコンテンツです。プレイヤーが成人向けコンテンツを有効にしていない場合（アカウントで成人向けコンテンツをアンロック済みで、設定をオンにする必要があります）はブロックされ、ステータスは Mature（プロップの場合は Prop Blocked for Mature Content）になります。この場合、個別モデレーションで強制表示を指定しても表示されません。
4. ここまでの判定を通過したコンテンツのうち、Force Show を指定したものは表示します。
5. `Explicit`、`Suggestive`、`FlashingEffects`、`ScreenEffects`、`Violence`、`Gore`、`Horror`、`Jumpscare` の各タグについて、Avatar Tag Blocking または Prop Tag Blocking の該当する設定で装着者またはスポーンしたプレイヤーのコンテンツを非表示にする場合は、そのコンテンツをブロックします。既定値は Explicit と Gore, Death, Cruelty が Hide、それ以外は Show です。
6. Show Avatars for または Show Props for の設定を適用します（ステータスは Visibility）。自分のアバターとプロップはこの判定の対象外です。
7. ここまでの判定を通過したアバターとプロップのうち、Force Show を指定したものと自分のアバターを除いて、ダウンロード容量の上限、次に展開後の容量の上限を判定します。

手順 5 と 6 の両方に該当する場合、ステータスには Visibility が優先して表示され、末尾に ` +` が付きます。アバターの場合、次の理由で表示されない場合も装着者の Lookalike が表示されます。Force Lookalike、Visibility、容量上限、Flashing Effects、Screen Effects、Jumpscare のタグです。Force Lookalike の場合を除き、表示側の Show Lookalikes for の対象に装着者が含まれている必要があります。成人向けコンテンツやその他のタグによる非表示では、クリエイターが Lookalike にはアバターのタグが一切該当しないと指定した場合にのみ Lookalike が表示され、Force Hide では常に代替モデルが表示されます。詳細は [Lookalike](/avatars/lookalikes#content-tags-and-filters) を参照してください。

`LoudAudio` と `LongRangeAudio` のタグによってアバターやプロップ全体がブロックされることはありません。上の表の音声フィルターは、タグに関係なくコンポーネントごとに適用されます。

アバターでは [Advanced Tagging](/cck/components/cvr-avatar) を使って個々のゲームオブジェクトにタグを付けられます。エントリーが有効になるのは Enable Advanced Tagging（`enableAdvancedTagging`）がオンの場合だけです。オフの場合はリストにエントリーがあっても、以降のどの判定でも無視されます。コピーの準備時に、表示側で除外するタグが付いた各エントリーのオブジェクトを破棄し、対応する `fallbackGameObject` を有効にします。`Explicit` または `Gore` のタグが付いたエントリーも、表示側で成人向けコンテンツを無効にしている場合は除去されます。アカウントでアンロックしていない場合は、バンドルの読み込み時点で除去されます。

## サーバーでの処理 [#server-processing]

ChilloutVR のサーバーは、アップロードされたアバター、プロップ、ワールドを処理します。API から処理中という情報を受け取ると、ゲームはファイルのダウンロードを開始する前に、時間制限なしでジョブの完了を待ちます。2026.6.0 のリリースノートによると、この処理では現在の Unity バージョンに合わせてコンテンツを補正し、非 SPI のシェーダーを VR で描画できるよう修正します。Build & Test のバンドルはローカルディスクから読み込むため、この処理の対象外です。

| コンテンツ | 処理中 | 処理失敗 | 処理の一時停止 |
|---------|-----------------------|-------------------|-------------------|
| ワールド | 読み込みインジケーターに Server Processing World と表示されます。 | HUD に World unavailable と「Processing it failed, job <id>」が通知されます。インジケーターには Processing Failed と表示されます。 | HUD に World unavailable と「Processing is paused for maintenance」が通知されます。インジケーターには Processing Paused と表示されます。 |
| 自分のアバター | 代替モデルを装着し、ネームプレートのステータスは Processing になります。 | HUD に Avatar unavailable と「Processing it failed, job <id>」が表示され、赤いホログラムの代替モデルを装着します。 | HUD に Avatar unavailable と「Processing is paused for maintenance」が表示され、赤いホログラムの代替モデルを装着します。 |
| 他のプレイヤーのアバター | 装着者のステータスは Processing になり、Lookalike または代替モデルが表示されます。 | Failed to load、赤いホログラムの代替モデル | Processing paused、代替モデル |
| インスタンス内のプロップ | 全員のクライアントで読み込み中の状態を維持し、処理が完了すると読み込みます。 | スポーンしたプレイヤーに Your prop was removed と「Processing it failed, job <id>」が表示され、プロップが削除されます。 | プロップは読み込まれません。 |
| オフラインでスポーンしたプロップ | HUD に Prop is being processed と「It spawns once it's ready」が表示されます。同じワールドにとどまっている場合に限りスポーンします。 | HUD に Cannot spawn prop と「Processing it failed, job <id>」が表示されます。 | HUD に Cannot spawn prop と「Processing is paused for maintenance」が表示されます。 |

プロップのスポーンが拒否された場合は、Prop spawn refused とともに「Prop is being processed」、「Processing it failed」または「Processing is paused for maintenance」が表示されることもあります。ワールドの処理に失敗するとログに `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`、処理が一時停止している場合は `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes` と記録されます。プロップの処理に失敗すると `Prop <prop id> (<instance id>) failed processing, job <id>` と記録されます。アップロードされたコンテンツの処理失敗を報告する際はジョブ ID を添えます。

## カスタムシェーダーのフィルタリング [#custom-shader-filtering]

Custom Shaders の設定によってアバターやプロップのシェーダーを非表示にする場合、そのコピー内の全マテリアルをインスタンス化し、インスタンスのシェーダーを `Shader.Find` で名前から検索し直します。同名のシェーダーが見つかればそのシェーダーを使い、見つからなければ Unity の `Standard` シェーダーに切り替えます。アニメーションによるマテリアルの差し替えにのみ使うマテリアルも対象なので、アニメーションで元のシェーダーに戻すことはできません。メニューのアバタープレビューにはパーティクルとカスタムシェーダーのフィルターだけが適用されます。

`Standard` は同名のプロパティを引き継ぐため、マテリアルのメインテクスチャを `_MainTex`、色を `_Color` に設定しておけば、シェーダーが切り替わってもおおむね意図した見た目を保てます。

## Single Pass Instanced に非対応のシェーダー [#shaders-without-single-pass-instanced-support]

ChilloutVR は VR のステレオ描画に Single Pass Instanced（SPI）を使います。旧形式の横幅が 2 倍のステレオ描画方式を前提としたシェーダーは、片目にしか表示されないことがあります。API は現在もアップロードされたコンテンツを非 SPI としてマークすることがありますが、詳細ページに警告は表示されなくなりました。また、どのワールドでも非 SPI のアバターやプロップのシェーダーが差し替えられることはなくなりました。2026.6.0 のリリースノートによると、現在は ChilloutVR のサーバーで非 SPI コンテンツを SPI でも描画できるように修正しています。

ゲームが引き続き非 SPI として扱うワールドでは、VR 時に代替の描画方式として手動のマルチパス描画が使われます。左右の目を別々のカメラで描画し、グローバルシェーダーキーワード `CVR_NON_SPI_HACK` をオンにします。ログには `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` と記録されます。このようなワールドで VR に切り替える際の確認画面は廃止されました。Desktop モードには影響しないため、古いコンテンツは VR でテストします。

## 旧形式コンテンツの補正 [#legacy-content-fixes]

現在のゲームビルドでは、読み込み時に古いバンドルを補正する処理が廃止されました。読み取りできないメッシュを使用する `MeshCollider` はそのまま残り、非 SPI としてマークされたコンテンツも元のシェーダーを維持します。Unity 2019 のワールドの Terrain 上の草に、バンドル内の草を揺らすシェーダーを適用し直すこともなくなりました。Unity 6 より前にビルドしたコンテンツの TextMeshPro のテキストにも `keepGammaVertexColors` は適用されなくなりました。2026.6.0 のリリースノートによると、現在は ChilloutVR のサーバーでアップロードされたコンテンツを現行の Unity バージョンに合わせて補正します（[サーバーでの処理](#server-processing)を参照）。Unity 6 より前にビルドしたワールドでは、引き続き TextMeshPro のマテリアルのシェーダーを名前で検索し直します。

Mesh Collider の Cooking Options が既定値と異なる場合やスケールが不均一な場合、Unity がコライダーを構築するにはメッシュを読み取る必要があります。そのようなメッシュは Read/Write をオンにします。ゲームが読み取り可能なコピーを作成する処理は廃止されました。

## マテリアルのインスタンス化 [#material-instancing]

アバターやプロップのすべてのマテリアルが、常にコピーごとにインスタンス化されるわけではありません。Minimal Instancing（Settings、Experimental、Content Filter、既定でオン）が有効な場合は、レンダーテクスチャを持つマテリアルのみが読み込まれたコピーごとにインスタンス化されます。コンテンツに Lua または WASM スクリプトが含まれる場合、カスタムシェーダーフィルターでシェーダーが差し替えられる場合、またはプレイヤーがこの設定をオフにした場合は、すべてのマテリアルを複製します。それ以外のマテリアルにはバンドル内の共有マテリアルが使われ、読み込まれた同じアバターやプロップの全コピーで共有されます。

複製したマテリアルが使用するレンダーテクスチャ、カメラの描画先、動画プレイヤーの出力先もそれぞれ複製されます。Realtime の Custom Render Texture は Unity に代わってゲームが更新します。マテリアルを一つでも複製するとアニメーターコントローラーも複製し、マテリアルを差し替えるアニメーションが複製先を参照するようにします。ワールドではコピーごとのマテリアルの複製は行いません。

共有マテリアルへの書き込みでインスタンス内のすべてのコピーの見た目が変わります。[CVR Material Driver](/cck/components/cvr-material-driver) は共有マテリアルに書き込むため、アバターごとに異なる見た目にするには、レンダラーのマテリアルのプロパティをアニメーションで変更します。Unity はこの変更をアセットではなくレンダラー単位で適用します。

## フィルターが常に行うその他の処理 [#other-things-the-filter-always-does]

| 対象 | 変更 |
|----|--------|
| 全コンテンツ | すべてのゲームオブジェクトのタグを `Untagged` に戻します。呼び出し先がない UnityEvent、その種類のコンテンツで許可されていない型やメソッドへの呼び出し、コンテンツの外にあるオブジェクトへの呼び出しを無効にします。 |
| アバターとプロップ | レンダラーのソートレイヤーを `0`、ソート順を最大 `1` に設定します。描画先のテクスチャがない `Camera` は除去し、カメラの Depth を `1` から `99` の範囲に制限します。すべてのオーディオソースで空間音響化を有効にします（[音声](#audio)を参照）。 |
| ワールド | 描画先のテクスチャがない `Camera` を無効にします。予約済みレイヤー上のオブジェクトを `Default` に移します（[レイヤー](/cck/layers)を参照）。 |
| プロップ | プロップで使用できないレイヤー上のオブジェクトを `Default` に移します（[レイヤー](/cck/layers)を参照）。 |
| アバター | すべてのオブジェクトをローカルまたはリモートのプレイヤー用レイヤーに移します。 |

## フィルターを考慮したコンテンツ制作 [#making-your-content-survive-the-filter]

| 使用する機能・確認事項 | 設定と対策 |
|------------|---------|
| 音声 | オーディオソースを 100 個未満に抑え、Spatial Blend でどこからでも聞こえるようにすることに頼らず、空間音響の到達距離の上限内で機能する音声を設計します（[音声](#audio)を参照）。多くのプレイヤーはフレンドに対してのみオーディオフィルターを許可するため、その効果に依存しないようにします。 |
| カメラと Projector | 各カメラに描画先のレンダーテクスチャを割り当て、カメラがフィルターで除去されてもコンテンツの見た目が崩れないことを確認します。 |
| カスタムシェーダー | `_MainTex` と `_Color` を設定しておき、`Standard` に切り替わっても違和感のない見た目になるようにします。SPI 対応のシェーダーを使います。 |
| 古いアップロード | 現行の CCK で再アップロードします。ゲーム自体が読み込み時に古いコンテンツを補正することはなくなりました。 |
| Mesh Collider | Cooking Options が既定値と異なる、またはスケールが不均一な Mesh Collider で使うメッシュは Read/Write をオンにします。 |
| タグ付きの部位 | アバターの内容に即したタグを付け、Advanced Tagging のエントリーに `fallbackGameObject` を設定します。フィルターで除去された部位は指定のオブジェクトに置き換わります。 |
| コライダー、クロス、ライト | 表示する側のプレイヤーがそれぞれ無効にできるため、これらが無効でも機能する構成にします。 |
| スクリプト | スクリプトが動作しなくてもコンテンツを使用できるようにします。既定では装着者またはスポーンしたプレイヤーとそのフレンドのクライアントでのみ Lua スクリプトが起動し、スクリプティング対応ブランチの WASM スクリプトもそれらのクライアントにのみ存在します。public ブランチでは Lua と WASM のスクリプトがすべて除去されます。 |
| ファイルサイズ | アバターとプロップの容量を、すべてのプレイヤーに初期設定される上限（ダウンロード容量 200 MB、展開後の容量 500 MB）未満に抑えます。上限を下げたプレイヤーにも表示できるよう、さらに容量を抑えます。 |
| アバターが表示されないときの見た目 | フィルターで非表示になったり、まだアバターが読み込まれていなかったりする場合に他のプレイヤーに表示される、アバターの [Lookalike](/avatars/lookalikes) を確認します。 |
| ゲームオブジェクトのタグ | すべて `Untagged` に戻るため、タグに依存しない構成にします。 |
| UnityEvent | 制作しているコンテンツ内の許可された対象だけを呼び出します。 |
| 共有マテリアル | マテリアルがインスタンス化されていない限り、変更はすべてのコピーに反映されることを考慮します（前述）。 |

## テクスチャに描画するカメラ [#cameras-that-render-to-a-texture]

カメラが一度でも `targetTexture` に描画すると、ゲームはそのカメラを所属するゲームオブジェクトに連動させます。ゲームオブジェクトが非アクティブになると、有効だったカメラは無効になります。ゲームオブジェクトが再びアクティブになると、その間にスクリプトやアニメーションがカメラを無効にしていても、カメラは有効になります。このようなカメラのゲームオブジェクトが非アクティブな間にコンポーネントを無効にしても、ゲームオブジェクトをアクティブにするとカメラは再び有効になります。

## 関連ページ [#related]

コンテンツの種類ごとに許可されるコンポーネントと除去されたコンポーネントの確認方法は[使用可能なコンポーネント](/cck/allowed-components)、コンテンツごとの上限は[コンテンツの上限](/cck/content-limits)、レイヤーのルールは[レイヤー](/cck/layers)、アバターを表示しないプレイヤーに代わりに見えるものは [Lookalike](/avatars/lookalikes) を参照してください。[CCK コンポーネント](/cck/components/)の各ページには、コンポーネントが属するフィルターのカテゴリが記載されています。
