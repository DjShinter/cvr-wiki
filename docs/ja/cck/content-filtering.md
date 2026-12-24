---
title: "コンテンツフィルタリング"
description: "アバター、プロップ、ワールドの読み込み時に適用されるフィルター、ブロックと代替アバター、シェーダーの差し替え、非 SPI コンテンツへの対応、旧形式の補正、マテリアルの複製を解説します。"
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

アバター、プロップ、ワールドは、シーンに配置される前にコンテンツフィルターを通ります。ゲームは許可されていないコンポーネントや閲覧側で無効にされたコンポーネントを除去し、必要に応じてシェーダーを差し替え、読み込むコピーごとにマテリアルを複製します。エディターでは見えるものがゲーム内で消える理由や、ほかのプレイヤーにも意図したとおりに表示する方法を確認できます。

## 読み込みの流れ [#the-load-pipeline]

1. アバターをダウンロードする前に、ゲームが装着者に対するブロックの理由（個別モデレーション、コンテンツタグ、表示設定）と、閲覧側の最大ダウンロードサイズを確認します。インスタンス内で表示するプレイヤーが一人もいないアバターはダウンロードされず、装着者には代替アバターが適用されます。
2. バンドルをマウントします。ゲームはコンテンツの互換バージョンを API から取得し、Unity 2019 でビルドされたかをバンドルのヘッダーから確認します。この二つの情報で、後述の旧形式向け補正の適用範囲が決まります。
3. バンドルのプレハブに対して、**元データの処理**を 1 回実行します。そのコンテンツ種別で許可されるルールがない型（[使用可能なコンポーネント](/cck/allowed-components)を参照）をすべて除去し、許可されない UnityEvent の呼び出しを無効にします。全ゲームオブジェクトのタグを `Untagged` に戻し、レイヤーを補正して、読み取り可能なコライダー用メッシュを用意します。
4. コピーを非アクティブな状態で生成し、**コピーごとの処理**を実行します。閲覧側のフィルター設定を適用し、各コピーの個数制限を確認します。アバターのオブジェクトをプレイヤー用レイヤーに移し、マテリアルを複製します。処理は複数フレームに分け、進行中の全読み込みで 1 フレームあたり 3 ms の処理枠を共有します。
5. コピーごとの処理で例外が発生した場合は、アバターを `Error` と表示する代替アバターに置き換えます。個別のコンポーネントのフィルタリング中に例外が発生した場合は、そのコンポーネントを破棄し、残りの処理を続けます。

ワールドではシーンに対して両方の処理をまとめて実行し、後から生成する各プレハブにも適用します。ワールドには閲覧側のフィルター設定が適用されないため、以下の設定を変更してもワールドからコンポーネントは除去されません。

## フィルター設定 [#filter-settings]

フィルターはプレイヤーごとに、アバターとプロップを別々に設定できます。各フィルターの値は次の 3 種類で、整数で保存されます。

| 値 | 意味 |
|-------|---------|
| `0` | すべてのプレイヤーのコンテンツから除去されます。 |
| `1` | フレンドのコンテンツ以外から除去されます。アバターでは装着者、プロップではスポーンしたプレイヤーで判定し、ローカルプレイヤーのアバターとプロップはフレンドと同じ扱いです。 |
| `2` | 除去されません。 |

表には、フィルターが除去する対象、コンポーネントのルールに設定される `Removable` フラグ、既定値を示します。個別に記載したものを除き、アバターの設定キーは `ContentFilter<Name>`、プロップは `ContentFilterProps<Name>` です。

| フィルター（`Name`） | `Removable` フラグ | 除去・無効化の対象 | アバターの既定値 | プロップの既定値 |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio`（1）、`AudioFilters` も対象 | `AudioSource`、[CVR Particle Sound](/cck/components/cvr-particle-sound)、全オーディオフィルター | 2 | 2 |
| `AudioFilters` | `AudioFilters`（2） | Unity のオーディオフィルター（コーラス、ディストーション、エコー、ハイパス、ローパス、リバーブ）と `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio`（4） | Spatial Blend が `1` 未満の全 `AudioSource` | 2 | 2 |
| `ParticleSystems` | `Particles`（8） | `ParticleSystem` とそのレンダラーおよびフォースフィールド | 2 | 2 |
| `Cameras` | `Cameras`（16） | `Camera`、`Projector`、[CVR Blitter](/cck/components/cvr-blitter)、[CVR Blitter Controller](/cck/components/cvr-blitter-controller)、[CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater)、[CVR Material Data Provider](/cck/components/cvr-material-data-provider)、[CVR Render Controller](/cck/components/cvr-render-controller)、[CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights`（32） | `Light` を除去し、パーティクルシステムの Lights モジュールを無効にします。 | 2 | 2 |
| `Collider` | `Colliders`（64） | ボックス、カプセル、球、メッシュのコライダー。アバターではホイールコライダーも対象です。 | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`、`InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders`（128） | アバターではローカルアバターのトリガーを除く全コライダー。プロップではトリガー以外のコライダー。トリガーとホイールコライダーは残りますが、ローカルプレイヤーとは衝突しなくなります。 | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision`（256） | ローカルアバター上のトリガー以外のコライダー | ローカルアバターのみ | |
| `InteractionPhysicsCollisionEnabled`、`InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision`（512） | パーティクルとローカルプレイヤーのレイヤーとの衝突 | 2 | 2 |
| `DynamicBone` | `DynamicBones`（1024） | Dynamic Bone と Magica Cloth のボーンクロス、ボーンスプリング | 2 | 2 |
| `DynamicMesh` | `DynamicMesh`（2048） | Magica Cloth のメッシュクロス | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders`（4096） | Dynamic Bone と Magica Cloth のコライダー | 2 | 2 |
| `InteractionMovementParentEnabled`（共通） | `MovementParent`（8192） | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer`（16384） | [CVR Video Player](/cck/components/cvr-video-player) | プロップのみ | 1 |
| `WindZones` | `WindZone`（32768） | Unity と Magica の風の範囲 | プロップのみ | 2 |
| `FluidVolumes` | `FluidVolume`（65536） | [Fluid Volume](/cck/components/fluid-volume) | プロップのみ | 2 |
| `GravityZones` | `GravityZone`（131072） | [Gravity Zone](/cck/components/gravity-zone) | プロップのみ | 1 |
| `CustomShaders` | `CustomShaders`（262144） | コンポーネントは除去せず、シェーダーを差し替えます。詳細は後述します。 | 2 | 2 |
| `Scripts` | `Scripts`（524288） | Lua スクリプトの起動 | 1 | 1 |

個別モデレーションでアバターの **Show** を選ぶと、フィルターで無効にしていても、カメラ、ライト、ボーンやメッシュの揺れもの、揺れもの用コライダー、スクリプトは残ります。音声、パーティクル、コライダー、シェーダーのフィルターは引き続き適用されます。

スクリプトのフィルターが関係するのは、スクリプティング対応ブランチだけです。既定の `public` ブランチでは Lua と WASM のコンポーネントに許可ルールがなく、すべてのアバター、プロップ、ワールドから除去されます。

アバターに残ったコライダーには、既存の `Rigidbody` がなければ、重力を無効にしたキネマティックのものが追加されます。ローカルアバターでは腰ボーンの階層下にあるトリガー以外のコライダーを常に除去し、それらがプレイヤーを押し動かさないようにします。アバターやプロップのパーティクルはレイヤー 2（`Ignore Raycast`）に衝突せず、コライダーに加える力は `1000000` までに制限されます。

## フィルタリング時に適用される上限 [#limits-applied-while-filtering]

一部のコンポーネントはコピーごとに個数を数え、超過分を除去します。アバターとプロップのオーディオソースとオーディオフィルターはそれぞれ 100 個まで、プロップの動画プレイヤーは 1 個までです。ほかの上限や、プレイヤーが有効にできる実験的設定 Advanced Safety の上限は[コンテンツの上限](/cck/content-limits)を参照してください。

## ブロックと代替アバター [#blocked-content-and-the-fallback-avatar]

アバターを読み込めない場合や、読み込みが許可されない場合は、ゲームが装着者に代替アバターを適用し、そのアバター上に理由を表示します。理由はフラグ列挙型の `ABI_RC.Systems.ContentLoading.BlockReasons` で表されます。

| 理由 | 値 | 代替アバターの表示 | 原因 |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | ログインルームにいるプレイヤーのアバターです。 |
| `AvatarRemoved` | 2 | Avatar Removed | アバターは利用できなくなっています。 |
| `LoadFailed` | 4 | Failed to load Avatar | バンドルからの生成に失敗しました。 |
| `BundleLoadFailed` | 8 | Bundle Load Failure | アセットバンドルを読み込めませんでした。 |
| `AsyncError` | 16 | Async Error | フィルタリング後のセットアップタスクが失敗しました。 |
| `FilterError` | 32 | Error | コンテンツフィルターで例外が発生しました。 |
| `Incompatible` | 64 | Content Incompatible | プラットフォームの相違、非対応バージョン、有効なキーがないなどの理由で、API が非互換と判定しました。 |
| `MaxSize` | 128 | Blocked by Max Size | ファイルのサイズがプレイヤーの `ContentFilterMaxDLSize`（単位は MB、`0` は上限なし）を超えています。 |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | 閲覧側が装着者またはこのアバターをブロックしています。 |
| `Hidden` | 1024 | Avatar Blocked by Visibility | 閲覧側がアバターを強制的に非表示にしています。 |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | `Explicit` または `Gore` のタグがあり、閲覧側で成人向けコンテンツを有効にしていません。 |
| `Visibility` | 4096 | Avatar Blocked by Visibility | 閲覧側の `ContentFilterVisibility` が、フレンド以外または全員のアバターを非表示にしています。 |
| `Explicit` から `Jumpscare` | 8192 から 1048576 | Avatar Blocked by（タグ名） | 閲覧側が除外するタグが付いています。詳細は後述します。 |

代替アバターは通常のアバターと同じプレイヤー用レイヤーに配置され、コピーごとの処理も同様に適用されます。プロップには代替モデルがなく、ブロックされたプロップはスポーンせず、「Prop Blocked by Self Moderation」、「Blocked by Max Size」、該当するタグ名などが HUD に表示されます。プロップのサイズ判定には `ContentFilterPropsMaxDLSize` を使います。ローカルプレイヤーがスポーンしたプロップは表示フィルターを通らず、システムがスポーンしたプロップはブロックされません。

## 成人向けコンテンツとコンテンツタグ [#mature-content-and-content-tags]

ゲームは、アップロード時に設定されたコンテンツのメタデータから `Gore`、`Horror`、`Jumpscare`、`Explicit`（裸体）、`Suggestive`、`Violence`、`FlashingEffects`、`LoudAudio`、`ScreenEffects`、`LongRangeAudio` を取得し、次の順に確認します。

1. 強制的に非表示にしたアバターやプロップを `Hidden` としてブロックします。
2. `Explicit` または `Gore` のタグがあれば成人向けコンテンツとして扱います。アカウントで成人向けコンテンツをアンロックし、設定を有効にしていなければ、`MatureContent` としてブロックされます。この場合は個別モデレーションで強制表示しても表示されません。
3. ここまででブロックされず、強制表示に設定されたコンテンツを表示します。
4. `Explicit`、`Suggestive`、`FlashingEffects`、`ScreenEffects`、`Violence`、`Gore`、`Horror`、`Jumpscare` を確認し、装着者やスポーンしたプレイヤーに対して該当するフィルターが除去する設定なら、そのコンテンツをブロックします。既定値は `Explicit` と `Gore` では `0`、ほかは `2` です。
5. 最後に表示フィルターを適用します。

`LoudAudio` と `LongRangeAudio` のタグでアバターやプロップ全体がブロックされることはありません。上の表の音声フィルターは、タグに関係なく各コンポーネントに適用されます。

アバターでは [Advanced Tagging](/cck/components/cvr-avatar) を使ってゲームオブジェクトごとにタグを付けられます。コピーごとの処理では、閲覧側が除外するタグを持つ全エントリーが破棄され、その `fallbackGameObject` が有効になります。`Explicit` や `Gore` のエントリーは成人向けコンテンツを無効にしている場合も除去され、アカウントでアンロックしていなければ、元データの処理の段階で除去されます。

## カスタムシェーダーのフィルタリング [#custom-shader-filtering]

アバターやプロップに `CustomShaders` フィルターが適用されると、そのコピー内の全マテリアルが複製され、`Shader.Find` でシェーダーを名前から探し直します。同名のシェーダーが見つかればそれを使い、見つからなければ Unity の `Standard` シェーダーを使います。アニメーションでの差し替えにだけ使うマテリアルも対象なので、アニメーションで元のシェーダーに戻ることはありません。メニューのアバタープレビューでは、パーティクルとカスタムシェーダーのフィルターだけが適用されます。

`Standard` は同名のプロパティを引き継ぎます。メインテクスチャを `_MainTex`、色を `_Color` に保存しておけば、差し替え後もおおむね意図した見た目が保たれます。

## Single Pass Instanced に非対応のシェーダー [#shaders-without-single-pass-instanced-support]

ChilloutVR は VR のステレオ描画に Single Pass Instanced（SPI）を使います。旧形式の横幅が 2 倍のステレオ描画方式を前提としたシェーダーは、片目にしか表示されないことがあります。API は各アバター、プロップ、ワールドに互換バージョンを付与し、`NotSpi` のコンテンツには `ShaderReplacement` 補正を適用します。その後の処理は、現在のワールドに応じて `ABI_RC.Core.LegacyMitigation.NonSpiHelper` が決定します。

| 現在のワールド | 動作モード | 方式 | 効果 |
|---------------|-----------|----------|--------|
| 非 SPI | VR または Desktop | 手動のマルチパス | VR では目ごとに別のカメラで描画し、グローバルシェーダーキーワード `CVR_NON_SPI_HACK` をオンにします。非 SPI のアバターとプロップは元のシェーダーを維持します。ワールド自体のシェーダーは差し替えません。 |
| SPI | VR | シェーダーの差し替え | 非 SPI のアバターとプロップは、カスタムシェーダーフィルターと同様に名前でシェーダーを検索します。 |
| SPI | Desktop | なし | 変更はありません。 |

Desktop と VR を切り替えると方式が再選択され、差し替えを待っていたシェーダーが処理されます。サーバー側で処理済みの場合など、API が非 SPI のバンドルを旧形式向け補正の対象外にでき、その場合はゲームが現行形式として扱います。Desktop モードにはこの補正が不要なので、非 SPI コンテンツは現行形式のワールドで VR に切り替えてテストします。

## 旧形式コンテンツの補正 [#legacy-content-fixes]

すべてのバンドルには、マウント時に `ContentFixes` が設定されます。

| 補正 | 値 | 適用先 | 処理 |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | 全バンドル | `MeshCollider` のメッシュを読み取れない場合は、読み取り可能なコピーを作ります。均一スケールで既定の Cooking Options を使う場合は除きます。 |
| `ShaderReplacement` | 2 | 互換バージョンが `NotSpi` | 前節のシェーダー差し替えを可能にします。 |
| `TerrainFoliage` | 4 | Unity 2019 でビルドしたバンドル | Terrain を含むワールドで、草に `Legacy Shaders/Diffuse` が読み込まれていた場合に、バンドルの `Hidden/TerrainEngine/Details/WavingDoublePass` に戻します。 |

Unity 6 より前にビルドされたワールドでは、TextMeshPro のマテリアルもシェーダー名で検索し直します。

## マテリアルの複製 [#material-instancing]

アバターやプロップで、マテリアルが常にコピーごとに複製されるわけではありません。既定でオンの実験的設定 `ExperimentalContentFilterMinimalInstancing` を使う場合、通常はレンダーテクスチャを持つマテリアルだけを複製します。コンテンツに Lua や WASM スクリプトがある場合、カスタムシェーダーフィルターや非 SPI への対応でシェーダーを差し替える場合、またはプレイヤーがこの設定をオフにした場合は、すべてのマテリアルを複製します。それ以外では、同じアバターやプロップの全コピーが、バンドルのマテリアルを共有します。

複製したマテリアルが使うレンダーテクスチャ、カメラの描画先、動画プレイヤーの出力先も複製します。Realtime の Custom Render Texture は Unity に代わってゲームが更新します。マテリアルを一つでも複製すると Animator Controller も複製され、アニメーションによるマテリアル差し替えがコピーを参照するようになります。ワールドにはコピーごとのマテリアルを作りません。

共有マテリアルに書き込むと、インスタンス内の全コピーに変更が反映されます。[CVR Material Driver](/cck/components/cvr-material-driver) は共有マテリアルに書き込むため、アバターごとに見た目を変えるには、レンダラーのマテリアルプロパティをアニメーションで変更します。この変更は Unity がアセットではなくレンダラー単位で適用します。

## フィルターが常に行う処理 [#other-things-the-filter-always-does]

| 対象 | 変更 |
|----|--------|
| 全コンテンツ | 全ゲームオブジェクトを `Untagged` にします。呼び出し先がない UnityEvent、そのコンテンツで許可されていない型やメソッドへの呼び出し、コンテンツ外のオブジェクトへの呼び出しを無効にします。 |
| アバターとプロップ | レンダラーのソートレイヤーを `0`、ソート順を最大 `1` にします。描画先テクスチャのない `Camera` を除去し、カメラの Depth を `1` から `99` に制限します。Spatial Blend が `1` のオーディオソースは空間音響化します。 |
| ワールド | 描画先テクスチャのない `Camera` を無効にします。予約済みレイヤーのオブジェクトを `Default` に移します（[レイヤー](/cck/layers)を参照）。`CVRWorld` がないシーンでは UnityEvent の呼び出しをすべて無効にします。 |
| プロップ | プロップで使用できないレイヤーのオブジェクトは `Default` に移します（[レイヤー](/cck/layers)を参照）。 |
| アバター | 全オブジェクトをローカルまたはリモートのプレイヤー用レイヤーに移します。 |

## フィルターを考慮したコンテンツ制作 [#making-your-content-survive-the-filter]

| 使用する機能 | 設定と確認 |
|------------|---------|
| 音声 | どうしても全域で聞かせる必要がある場合を除き、Spatial Blend を `1` にして、オーディオソースの数は 100 個未満に抑えます。多くのプレイヤーはフレンドに対してのみオーディオフィルターを許可するため、フィルターの効果に依存しないようにします。 |
| カメラと Projector | 各カメラにレンダーテクスチャを割り当て、カメラがフィルタリングされても意図した見た目を保てることを確認します。 |
| カスタムシェーダー | `Standard` に差し替わっても見た目が崩れないよう `_MainTex` と `_Color` を設定し、SPI 対応のシェーダーを使います。 |
| 古いアップロード | 現行の CCK で再アップロードします。非 SPI と判定されたコンテンツや Unity 2019 でビルドされたコンテンツには、上記の旧形式向け処理が適用されます。 |
| タグ付きの部位 | アバターの内容に合ったタグを付け、Advanced Tagging のエントリーに `fallbackGameObject` を設定します。フィルターで除去された部位は指定のオブジェクトに置き換わります。 |
| コライダー、クロス、ライト | 閲覧者がそれぞれ無効にできるので、これらを無効にしても成り立つ構成にします。 |
| スクリプト | 既定ではフレンドに限って許可され、安定版ブランチでは除去されるため、スクリプトが動作しなくても使用できるようにします。 |
| ファイルサイズ | プレイヤーは最大ダウンロードサイズを設定できるため、バンドルのサイズを抑えます。 |
| ゲームオブジェクトのタグ | すべて `Untagged` に戻るため、タグに依存した構成を避けます。 |
| UnityEvent | 同じコンテンツ内にある許可済みの対象だけを呼び出します。 |
| 共有マテリアル | マテリアルが複製されない限り、変更はすべてのコピーに反映されます。 |

## テクスチャに描画するカメラ [#cameras-that-render-to-a-texture]

カメラが初めて `targetTexture` に描画すると、ゲームはそのカメラのゲームオブジェクトに `Assembly-CSharp.dll` の `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` を追加します。ゲームオブジェクトが非アクティブになると、ガードは有効だったカメラを無効にします。ゲームオブジェクトが再びアクティブになると、その間にスクリプトやアニメーションからカメラを無効にしていても、カメラを有効に戻します。ゲームオブジェクトが非アクティブな間にカメラコンポーネントを無効にした場合も、ゲームオブジェクトを有効にするとカメラは再度有効になります。

## 関連ページ [#related]

コンテンツ種別ごとに許可されるコンポーネントは[使用可能なコンポーネント](/cck/allowed-components)、個別の上限は[コンテンツの上限](/cck/content-limits)、レイヤーのルールは[レイヤー](/cck/layers)を参照してください。[CCK コンポーネント](/cck/components/)の各ページには、該当するフィルターのカテゴリが記載されています。

## 実装の参照先 [#source]

実装は `Assembly-CSharp.dll` の `ABI_RC.Core.Util.ContentFiltering.ContentFilter`、`ContentPermissions`、`ContentProfiles`、`Removable`、`ContentFixes`、`ABI_RC.Systems.ContentLoading.BlockReasons`、`ABI_RC.Systems.ContentLoading.AvatarLoader`、`ABI_RC.Core.LegacyMitigation.NonSpiHelper` にあります。
