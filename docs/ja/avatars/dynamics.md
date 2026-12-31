---
title: "揺れもののシミュレーション（Dynamic Bones、Magica Cloth、風）"
description: "現行のゲームビルドでのアバターやプロップの揺れものの動作、Dynamic Bones、Magica Cloth 1 と 2、相互衝突、風の範囲、重力の同期、テレポート時のリセット、コンテンツフィルターによる除去を解説します。"
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

髪や尻尾、耳、スカートや布など、本体の動きに伴って揺れたり、弾んだり、なびいたりする部分を揺れものと呼びます。ChilloutVR には Dynamic Bones、Magica Cloth 1、Magica Cloth 2 の 3 つのシステムがあります。ここではアバターやプロップの読み込み後にゲームが変更するカリング設定、ほかのプレイヤーの手による接触、風や重力の影響、表示する側のコンテンツフィルターによる除去について解説します。

## 対応システム [#supported-systems]

3 つとも CCK には同梱されていません。Unity Asset Store からプロジェクトにパッケージをインポートし、通常どおりコンポーネントを使います。CCK の追加モジュールはありません。ゲームは各システムを内蔵しており、保存されたコンポーネントを読み取って動かします。

| システム | 使用可能なコンテンツ | 補足 |
|--------|------------|-------|
| Dynamic Bones（`DynamicBone`、`DynamicBoneCollider`、`DynamicBonePlaneCollider`） | アバター、プロップ、ワールド | ゲーム独自の実装で動作するため、Asset Store 版とは一部の挙動が異なります。複数のルートを持つコンポーネントでは、すべてのルートに分布カーブが適用されます。 |
| Magica Cloth 2（`MagicaCloth`、`MagicaCapsuleCollider`、`MagicaSphereCollider`、`MagicaPlaneCollider`） | アバター、プロップ、ワールド | メッシュクロス、ボーンクロス、ボーンスプリングのすべてが動作します。 |
| Magica Cloth 1（`MagicaBoneCloth`、`MagicaBoneSpring`、`MagicaMeshCloth`、`MagicaMeshSpring`、`MagicaRenderDeformer`、`MagicaVirtualDeformer` とそのコライダー） | アバター、プロップ、ワールド | `MagicaAvatar`、`MagicaAvatarParts`、`MagicaPhysicsManager` と Magica Cloth 1 の風のコンポーネントはワールドでのみ使用できます。 |
| Unity の `Cloth` | ワールドのみ | アバターとプロップからは除去されます。 |

Magica Cloth 2 は別途購入する有料アセットです。ゲームは通常のアセンブリ名である `MagicaClothV2` で参照するので、配布されたパッケージをそのままインポートし、アセンブリ定義の名前は変更しないようにします。プロジェクト側の Magica Cloth 2 をアップグレードする前に、リリースノートでゲームに同梱されているバージョンを確認します。

## ゲームが適用するカリング設定 [#culling-settings-the-game-enforces]

アバターやプロップを読み込むときに、ゲームは Magica のコンポーネントのカメラカリング設定を上書きします。そのため、Inspector の設定どおりに動作するとは限りません。

| コンポーネント | ローカルアバター | その他のコピー（リモートアバターとすべてのプロップ） |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2 のメッシュクロス | カメラカリングは `Off` | カメラカリングは `Keep`（非表示中は一時停止）、方式は `ManualRenderer` となり、クロス自体のソースレンダラーでカリングを判定します。 |
| Magica Cloth 2 のボーンクロスとボーンスプリング | カメラカリングは `Off` | 設定値のままです。 |
| Magica Cloth 1 のすべてのクロス | カリングモードが上書きされます。 | メッシュクロスのカリングモードは上書きされ、それ以外は設定値のままです。 |

ローカルアバターのクロスは一時停止しないので、視線を外しても、ミラーを使っていてもシミュレーションが続きます。Magica Cloth 2 のボーンクロスを既定のカリングモード `AnimatorLinkage` にしている場合は、アバターの `Animator` の設定に従います。ゲームはリモートアバターのコピーも含め、すべてのアバターの `Animator` を Always Animate に設定します。Magica ではこれがカリングの `Off` に相当するため、ほかのプレイヤーのアバターのボーンクロスは、レンダラーが一つも見えていなくてもシミュレーションが続きます。ただし、距離、視界、ランクによるカリングではクロスを含むアバター全体が非アクティブになります（[スケーリングとカリング](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)を参照）。

アバターではゲームがクロスをリセットするので、Magica 独自のテレポート処理も無効にします（Magica Cloth 2 の `teleportMode` は処理なしに設定され、Magica Cloth 1 の `ResetAfterTeleport` はオフになります）。詳しくは後述の[テレポート](#teleports)を参照します。

## 相互衝突 [#intercollision]

相互衝突を有効にすると、あるプレイヤーのコライダーで別のプレイヤーの Dynamic Bones や Magica Cloth 2 を押せます。動作は表示する側の各プレイヤーの Settings > Interactions > Dynamic Bone Interaction の設定だけで決まり、アバターから強制的にオンやオフにすることはできません。Magica Cloth 1 は相互衝突に対応していません。

| 設定（キー） | 値 | 既定値 | 設定内容 |
|---------------|--------|---------|------------------|
| Enable Interaction（`InteractionDynamicBoneInterCollisionEnabled`） | オン、オフ | オン | 相互衝突全体の有効化。 |
| I can interact with（`InteractionDynamicBoneInterCollisionRelationFromMe`） | None、Friends、Everyone | Friends | ローカルプレイヤーのコライダーが誰の揺れものに触れられるか。 |
| Can interact with me（`InteractionDynamicBoneInterCollisionRelationForMe`） | None、Friends、Everyone | Friends | 誰のコライダーがローカルプレイヤーの揺れものに触れられるか。 |
| Global Interaction（`InteractionDynamicBoneInterCollisionRelationGlobal`） | None、Friends、Everyone | None | ローカルプレイヤー以外の二者間の衝突。Friends の場合は両者ともローカルプレイヤーのフレンドである必要があります。 |
| Collision Placement（`InteractionDynamicBoneInterCollisionPlacement`） | Hands、HandAndFingers、Everything | Hands | どのヒューマノイドボーンの配下にあるコライダーを共有するか。 |

コライダーの配置部位は親を最大 20 階層さかのぼり、最も近いヒューマノイドボーンによって判定されます。Hands は左右の手のボーンの配下にあるコライダーを共有し、HandAndFingers では指のボーンも加わります。Everything では、ヒューマノイドボーンの配下にないものも含めてすべてのコライダーを共有します。

ゲームがローカルプレイヤー本人やフレンドとして扱うのは、プレイヤーのアバターに限られます。プロップの場合はスポーンしたプレイヤーがフレンドかどうかで判定し、ローカルプレイヤーがスポーンしたプロップは本人にもフレンドにも該当しません。このため、既定の Friends ではローカルアバターの手で同じプレイヤーが出したプロップのクロスに触れることができず、触れるには Everyone にする必要があります。

### 手の既定コライダー [#default-hand-colliders]

どのアバターでも手で触れられるように、ゲームはヒューマノイドアバターの左右の手のボーンの階層下を調べ、Dynamic Bone のコライダーと Magica Cloth 2 のカプセルコライダーのうち不足している種類を手のボーンに追加します。コライダーの大きさは手のボーンの長さを計測して決めます。同じ種類のコライダーが手の配下に一つでもあれば、ゲームはそれを手のコライダーとして扱い、新たに追加しません。ほかのプレイヤーの揺れものに対して手がどのくらいの範囲で接触するかを調整するには、手のコライダーをアバター側で用意します。

### 共有されるコライダー [#which-colliders-are-shared]

すべてのコライダーが相互衝突に使われるわけではありません。Dynamic Bones では `Bound` が `Inside` のもの、平面コライダー、サイズが `0.5` を超えるものは対象外です。サイズはワールドスケールの最大成分に、半径、第 2 半径、高さのうち最大の値を掛けて求めます。Magica Cloth 2 の平面コライダーは共有されません。

Dynamic Bone のコライダーを同じアバター内だけで使うには、ゲームオブジェクト名の角括弧内に `NIC` を入れます（例：`HandCollider [NIC]`）。コライダーの動作開始時に、ゲームが大文字と小文字を区別して `\[.*NIC.*\]` というパターンと照合し、一致したものの相互衝突を無効にします。このコライダーはアバター自身のボーンに作用しますが、ほかのプレイヤーのボーンには作用しません。Magica Cloth 2 のコライダーにはこれに相当する名前のタグはありません。

### Magica Cloth 2 の全体向け相互衝突 [#global-collisions-for-magica-cloth-2]

2026.4.0 以降、Magica Cloth 2 の相互衝突は、許可されたコライダーをすべてのクロスに追加する方式から、共通のコライダープールを利用する方式に変わりました。個々のクロスには、その基準点から 3 m 以内に基準点があるアバターやプロップのコライダーだけが渡され、プールは約 1 秒ごとに更新されます。これにより、Global Interaction が有効な状態でインスタンスに多くのプレイヤーがいても、処理が引っかかりにくくなっています。Dynamic Bone の相互衝突にはこの距離制限はありません。

## 風 [#wind]

プロップやワールドに Unity の `WindZone` または Magica Cloth 2 の `MagicaWindZone` を一つ配置するだけで（Magica Cloth 1 の風のコンポーネントはワールド専用）、Unity 標準の風（地形の樹木など Unity Wind Zone を参照するもの）、Magica Cloth 1、Magica Cloth 2、Dynamic Bones のすべてに風を当てられます。コンテンツの読み込み時に、ゲームが下の表の設定を使って、他のシステムに対応する風を同じオブジェクトに追加するので、システムごとに配置する必要はありません。Magica の風を発生源にした場合は、オブジェクトの回転に合わせて Unity 側の風向きも変わります。

風の発生源を配置できるのはプロップとワールドだけです。Unity Wind Zone と `MagicaWindZone` はアバターに使用できないので、アバターそのものから髪に風を当てることはできません。従来の Dynamic Bone の風に関する設定は廃止され、Dynamic Bones には常に風が作用します。風を受けたくないプレイヤーは、Wind Zones コンテンツフィルターでプロップから風の範囲を除去できます。

| 配置するコンポーネント | 変換先 | 引き継ぐ設定 | 引き継がない設定 |
|-----------|---------|----------------------------|------------|
| Unity の `WindZone`、Directional | 全域の指向性の風 | Main、Turbulence、Pulse Magnitude、Pulse Frequency。風向きはオブジェクトの正面方向です。 | |
| Unity の `WindZone`、Spherical | 球形の放射状の風 | Main、Turbulence、Pulse Magnitude、Pulse Frequency | Radius。半径は常に `10` になり、ゲームは Unity 側の Radius にも `10` を設定します。 |
| `MagicaWindZone` | 同じモード（global、sphere、box、sphere radial） | Main、乱流、方向の角度、減衰、加算フラグ、半径またはボックスのサイズ | パルスの強さと頻度 |
| Magica Cloth 1 の指向性の風 | 全域の指向性の風 | Main、乱流、頻度、方向 | パルスの強さ |
| Magica Cloth 1 の範囲を持つ風 | ボックス形状または球形の指向性の風 | Main、乱流、頻度、方向、範囲の半径とサイズ | 減衰 |

引き継がれない値にはゲームの既定値が使われます。強さは `5`（範囲は `0` から `30`）、乱流は `1`、半径は `10`、ボックスのサイズは各軸 `10`、方向の角度は `0`、パルスの強さは `0.5`、頻度も `0.5` です。減衰には中心の `1` から端の `0` まで滑らかに変化するカーブが使われ、加算は無効です。Dynamic Bones では球形の範囲の半径にオブジェクトの X 軸のスケールを掛け、ボックス形状の範囲はオブジェクトのローカル空間で計算するので、オブジェクトを拡大縮小すると風の範囲も変わります。

| モード | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| 全域の指向性の風 | Directional | Global | Directional wind |
| 球形の指向性の風 | Directional | Sphere | Area wind（半径を使用） |
| ボックス形状の指向性の風 | Directional | Box | Area wind（ボックスのサイズを使用） |
| 球形の放射状の風 | Spherical | Sphere radial | Area wind（半径を使用） |

### Dynamic Bones での風の合成 [#how-dynamic-bones-combine-zones]

Dynamic Bones では Magica Cloth 2 と同様の方法で複数の風を合成します。ゲームは毎フレーム、ボーンごとではなく Dynamic Bones の一組につき一点（対象のアバターやプロップのボーンの中心）で風をサンプリングします。

1. その地点で無視できない強さの力が発生する風の範囲をすべて抽出します。全域に作用する風は体積が無限として扱います。
2. 加算が無効な範囲のうち、体積が最も小さいものの力を基準にします。このため、ワールド全体に吹く風の中に狭い突風の範囲を置くと、その範囲内では突風に置き換わります。
3. 加算が有効な範囲の力を、有効になった順に最大 3 つまで上乗せします。4 つ目以降の加算範囲は無視されます。

## 重力 [#gravity]

重力ゾーンやワールドの重力の変更によって、揺れものが垂れる方向も変わります。重力の向きはネットワークで同期されます。ローカルクライアントはプレイヤーに適用している重力の向きを移動データに含め、ほかのクライアントはそのアバターのコピーにある Dynamic Bones、Magica Cloth 1、Magica Cloth 2 に同じ向きを適用します。これにより、どのプレイヤーから見ても髪が同じ方向に垂れます。重力ゾーン自体については [Gravity Zone](/cck/components/gravity-zone) で確認できます。

## テレポート [#teleports]

補間を伴わずにテレポートすると（リスポーン時など）、ローカルクライアントとすべてのリモートクライアントは、現在のポーズを保ったままアバターの Dynamic Bones、Magica Cloth 1、Magica Cloth 2 をリセットします。これにより、髪やクロスはマップを横切るように伸びたり、震えたりすることなく新しい位置に瞬時に移動します。この処理があるため、ゲームはアバター上の Magica 独自のテレポート検出を無効にしています。

## Dynamic Bones の無効化 [#disabling-dynamic-bones]

ゲームがシミュレーション中の `DynamicBone` が無効になると（アニメーションでコンポーネントやゲームオブジェクトを切り替えた場合など）、ゲームは各ボーンをコンポーネントのセットアップ時のローカル位置と回転に戻します。ルートボーンは位置を維持し、複数の子に枝分かれしていない場合のみ回転が元に戻ります。ビルド 27541677（2026-12-20）より前は、無効になっても最後にシミュレーションされたポーズのままでした。

## コンテンツフィルター [#content-filters]

表示する側のプレイヤーのコンテンツフィルターによって、アバターやプロップの表示前に揺れものが除去されることがあります。Settings > Content Filters の Removables の各項目は Hide、Friends、Show のいずれかに設定できます。既定値は[コンテンツフィルタリング](/cck/content-filtering)で確認できます。各フィルターによって除去される揺れもののコンポーネントは次のとおりです。

| フィルター | 除去対象 |
|--------|---------|
| Bone Dynamics | `DynamicBone`、Magica Cloth 2 のボーンクロスとボーンスプリング、Magica Cloth 1 の `MagicaBoneCloth` と `MagicaBoneSpring` |
| Cloth Dynamics | Magica Cloth 2 のメッシュクロス、Magica Cloth 1 の `MagicaMeshCloth` |
| Bone Dynamics と Cloth Dynamics の両方 | Magica Cloth 1 の `MagicaMeshSpring`、`MagicaRenderDeformer`、`MagicaVirtualDeformer` |
| Dynamics Colliders | `DynamicBoneCollider`、`DynamicBonePlaneCollider`、Magica Cloth 1 と 2 のすべてのコライダー |
| Wind Zones（プロップのみ） | Unity の `WindZone` と `MagicaWindZone`、およびゲームがそれらに対応して追加した風 |

2026.4.0 より前は、Cloth Dynamics フィルターで Magica Cloth 2 のメッシュクロスを除去するには、Bone Dynamics でもフィルタリングしている必要がありました。現在は個々のフィルターで、それぞれに対応する種類のクロスを独立して除去できます。

揺れものが除去された状態でも自然な見た目になるようにアバターを作ります。シミュレーション中にしかスカートの形にならない構成では、クロスをフィルタリングしているプレイヤーには形が崩れて見えます。確認するには、Filter Own Avatar（ローカルアバターにもフィルターを適用する設定で、既定でオン）をオンにしたまま、Bone Dynamics と Cloth Dynamics を Hide に設定します。アバターを読み込み直し、ミラーで見た目を確認します。

## 関連ページ [#related]

リモートアバターがカリングされたときの揺れものの動作は[スケーリングとカリング](/avatars/scaling-and-culling)で解説しています。[CVR Avatar](/cck/components/cvr-avatar) はアバターのルートコンポーネントです。Magica Cloth の配下にポインターを置かないほうがよい理由については [CVR Pointer](/cck/components/cvr-pointer) で確認できます。
