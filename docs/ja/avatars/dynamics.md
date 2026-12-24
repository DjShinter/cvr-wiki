---
title: "揺れもののシミュレーション（Dynamic Bones、Magica Cloth、風）"
description: "現行のゲームビルドでのアバターとプロップの Dynamic Bones、Magica Cloth 1 と 2、相互衝突、CVRWindZone の風、重力の同期、テレポート時のリセット、コンテンツフィルターによる除去を解説します。"
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

髪、尻尾、耳、スカートなど、アバターやプロップ本体の動きに伴って揺れたり、たわんだりする部分を揺れものと呼びます。ChilloutVR はこれらに Dynamic Bones、Magica Cloth 1、Magica Cloth 2 を使えます。このページでは、読み込み後にゲームが上書きするカリング設定、ほかのプレイヤーの手との接触、風と重力の適用、閲覧側のコンテンツフィルターによる除去を解説します。

## 対応システム [#supported-systems]

いずれのシステムも CCK には付属しません。Unity Asset Store からパッケージをプロジェクトにインポートし、通常どおりコンポーネントを使います。CCK の追加モジュールはありません。ゲームは各システムの実装を内蔵し、シリアライズされたコンポーネントをその実装で動かします。

| システム | 使用可能なコンテンツ | 動作 |
|--------|------------|-------|
| Dynamic Bones（`DynamicBone`、`DynamicBoneCollider`、`DynamicBonePlaneCollider`） | アバター、プロップ、ワールド | ゲーム独自のジョブベースの実装（`Zettai.DbJobsAvatarManager`）で動きます。複数のルートを持つコンポーネントでは、すべてのルートに分布カーブを適用します。 |
| Magica Cloth 2（`MagicaCloth`、`MagicaCapsuleCollider`、`MagicaSphereCollider`、`MagicaPlaneCollider`） | アバター、プロップ、ワールド | CCK モジュールは不要です。メッシュクロス、ボーンクロス、ボーンスプリングに対応します。 |
| Magica Cloth 1（`MagicaBoneCloth`、`MagicaBoneSpring`、`MagicaMeshCloth`、`MagicaMeshSpring`、`MagicaRenderDeformer`、`MagicaVirtualDeformer` とそのコライダー） | アバター、プロップ、ワールド | `MagicaAvatar`、`MagicaAvatarParts`、`MagicaPhysicsManager`、Magica Cloth 1 の風のコンポーネントはワールドに限って使えます。 |
| Unity の `Cloth` | ワールドのみ | アバターとプロップからは除去されます。 |

Magica Cloth 2 は別売の有料アセットです。ゲームは標準のアセンブリ名 `MagicaClothV2` で参照するため、パッケージは配布された状態でインポートし、アセンブリ定義の名前は変更しません。現行のゲームビルドには同梱の Magica Cloth 2 のバージョンが記録されていないため、プロジェクト側のバージョンを上げる前にはリリースノートを確認します。

## ゲームが適用するカリング設定 [#culling-settings-the-game-enforces]

アバターやプロップの読み込み時に、ゲームは Magica のコンポーネントのカメラカリング設定を書き換えます。実行時の設定が Inspector で指定した設定と異なる場合があります。

| コンポーネント | ローカルアバター | ほかのすべてのコピー（リモートアバターと全プロップ） |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2 のメッシュクロス | カメラカリングは `Off` | カメラカリングは `Keep`（非表示中は一時停止）。方式は `ManualRenderer`、カリング判定にはクロスのソースレンダラーを使用。 |
| Magica Cloth 2 のボーンクロスとボーンスプリング | カメラカリングは `Off` | 設定値を維持。 |
| Magica Cloth 1 の全クロス | カリングモードを上書き。 | メッシュクロスはカリングモードを上書きし、それ以外は設定値を維持。 |

ローカルアバターのクロスは一時停止しないため、視線を外したりミラーを使ったりしてもシミュレーションが続きます。Magica Cloth 2 のボーンクロスを既定の `AnimatorLinkage` カリングモードにしている場合、カリングはアバターの `Animator` に従います。ゲームはリモートアバターの Animator を Cull Update Transforms に設定し、これは `Reset` に対応するため、レンダラーが一つも見えない状態になると、リモートアバターのボーンクロスがリセットされます。

アバターではゲームがクロスをリセットするため、Magica 独自のテレポート処理も無効になります。Magica Cloth 2 の `teleportMode` は処理なしに設定され、Magica Cloth 1 の `ResetAfterTeleport` はオフになります。[テレポート](#teleports)を参照してください。

## 相互衝突 [#intercollision]

相互衝突を使うと、あるプレイヤーのコライダーで、別のプレイヤーの Dynamic Bones や Magica Cloth 2 を押せます。`CVRDynamicsManager` が処理し、有効かどうかは閲覧側の各プレイヤーの設定だけで決まります。アバター側から強制的に切り替えることはできません。Magica Cloth 1 は相互衝突の対象外です。

| 設定キー | 値 | 設定の移行後の値 | 対象 |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | オン、オフ | オン | 相互衝突全体の切り替えです。 |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`、`Friends`、`Everyone` | `Friends` | ローカルプレイヤーのコライダーが誰の揺れものに触れるかを指定します。 |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`、`Friends`、`Everyone` | `Friends` | 誰のコライダーがローカルプレイヤーの揺れものに触れるかを指定します。 |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`、`Friends`、`Everyone` | `None` | ローカルプレイヤー以外の二者間の衝突です。`Friends` のときは両者ともローカルプレイヤーのフレンドである必要があります。 |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`、`HandAndFingers`、`Everything` | `Hands` | コライダーの親にあたる Humanoid ボーンに基づき、共有するコライダーの範囲を指定します。 |

コライダーの配置部位は、親を最大 20 階層さかのぼって、最も近い Humanoid ボーンから判定します。`Hands` は左右の手のボーンの階層下にあるコライダーを共有し、`HandAndFingers` は指のボーンも対象にします。`Everything` は、Humanoid ボーンの階層下にないものも含め、すべてのコライダーを共有します。

ゲームがローカルプレイヤー本人またはフレンドとして扱うのは、プレイヤーのアバターだけです。プロップではスポーンしたプレイヤーがフレンドかどうかを使いますが、ローカルプレイヤーがスポーンしたプロップは、本人にもフレンドにも該当しません。そのため、既定の `Friends` のままではローカルアバターの手は同じプレイヤーがスポーンしたプロップのクロスに触れず、触れるには `Everyone` が必要です。

### 手の既定コライダー [#default-hand-colliders]

すべての Humanoid アバターで手による接触が機能するよう、ゲームは左右の手のボーンの階層下を調べ、Dynamic Bone のコライダーと Magica Cloth 2 のカプセルコライダーのうち、存在しない種類をその手のボーンに追加します。大きさは手のボーンの長さを測って決めます。同じ種類のコライダーが手の階層下のどこかにすでにあれば、ゲームは追加せず、既存のものを手のコライダーとして扱います。手のコライダーを配置すれば、ほかのプレイヤーの揺れものと接触する範囲を調整できます。

### 共有されるコライダー [#which-colliders-are-shared]

Dynamic Bones では、`Bound` が `Inside` のコライダー、平面コライダー、サイズが `0.5` を超えるコライダーは共有されません。サイズはワールドスケールの最大成分に、半径、第 2 半径、高さのうち最も大きい値を掛けて求めます。Magica Cloth 2 では平面コライダーを共有しません。

Dynamic Bone のコライダーを共有しないようにするには、`HandCollider [NIC]` のようにゲームオブジェクト名の角括弧内に `NIC` を入れます。起動時にゲームが `\[.*NIC.*\]` のパターンと大文字・小文字を区別して照合し、一致したコライダーの相互衝突を無効にします。これにより、同じアバターのボーンにだけ作用します。Magica Cloth 2 のコライダーには、名前で無効にする設定はありません。

### Magica Cloth 2 の全体向け相互衝突 [#global-collisions-for-magica-cloth-2]

2026.4.0 以降、Magica Cloth 2 の相互衝突は、許可された全コライダーを個々のクロスに追加する代わりに、共通のコライダープールを使います。各クロスが受け取るのは、その基準点から 3 m 以内に基準点があるアバターとプロップのコライダーだけです。ゲームはプールを約 1 秒ごとに更新します。この処理により、プレイヤーが多いインスタンスで全体向けの相互衝突を有効にしても、処理が引っかかりにくくなります。Dynamic Bone の相互衝突にはこの距離制限がありません。

## 風 [#wind]

ゲーム内の風はすべて、`Assembly-CSharp.dll` の `ABI.CCK.Components.CVRWindZone` を通ります。このコンポーネントは CCK には含まれません。ワールドやプロップの読み込み時に、ゲームは見つかった Unity の `WindZone`、Magica Cloth 2 の `MagicaWindZone`、Magica Cloth 1 の風のコンポーネントそれぞれと同じオブジェクトに `CVRWindZone` を追加し、設定をコピーして、不足する対応コンポーネントを同じオブジェクトに作成します。これにより、一つの風の範囲で、Unity の風（Terrain の樹木など、Unity Wind Zone を参照するもの）、Magica Cloth 1、Magica Cloth 2、Dynamic Bones をまとめて動かせます。

風の発生源はプロップとワールドに限って使えます。Unity Wind Zone、`MagicaWindZone`、`CVRWindZone` はアバターでは許可されないため、アバター自体から髪などに風を当てることはできません。以前の Dynamic Bone の風の設定は廃止され、風は Dynamic Bones に常に適用されます。プロップの風を受けたくない閲覧者は、コンテンツフィルターでプロップの風の範囲を除去できます。

| `CVRWindZone` のフィールド | 既定値 | 範囲 | 説明 |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | 下の表を参照してください。 |
| `windMain` | `5` | `0` から `30` | 風の強さ。 |
| `windTurbulence` | `1` | `0` から `1` | |
| `radius` | `10` | | 球形のモードで使います。 |
| `boxSize` | `(10, 10, 10)` | | ボックス形状のモードで使います。 |
| `directionAngleX`、`directionAngleY` | `0` | `-180` から `180` | 方向を持つモードの風向き。オブジェクトを基準とします。 |
| `windPulseMagnitude` | `0.5` | `0` から `1` | Unity の風に渡します。 |
| `windPulseFrequency` | `0.5` | `0` から `10` | Unity の風と Magica Cloth 1 に渡します。 |
| `attenuation` | `1` から `0` へのイーズイン・イーズアウト | | 範囲の中心から端にかけての減衰。 |
| `isAddition` | `false` | | 風の加算。詳細は後述します。 |

| モード | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `radius` を使う `MagicaAreaWind` |
| `BoxDirectional` | Directional | Box | `boxSize` を使う `MagicaAreaWind` |
| `SphereRadial` | Spherical | Sphere radial | `radius` を使う `MagicaAreaWind` |

既存のコンポーネントを変換する場合、Unity Wind Zone の Directional は `GlobalDirectional`、Spherical は `SphereRadial` になります。強さ、乱流、パルスの二つの値は維持されます。`MagicaWindZone` からはモード、強さ、乱流、方向、減衰、サイズ、加算フラグを引き継ぎます。Magica Cloth 1 の指向性の風は `GlobalDirectional`、範囲を持つ風は `BoxDirectional` または `SphereDirectional` になります。変換元にない値には表の既定値を使います。

### Dynamic Bones における風の合成 [#how-dynamic-bones-combine-zones]

Dynamic Bones では、Magica Cloth 2 と同じ方法で風を合成します。毎フレーム、個々のボーンではなく、Dynamic Bones の一組につき一点（アバターまたはプロップのボーンの中心）で風をサンプリングします。

1. サンプリング点で無視できない強さの力を生じる風の範囲をすべて抽出します。全域に作用する風の範囲は体積が無限として扱います。
2. 加算を行わない範囲のうち、体積が最も小さいものの力を基準にします。ワールド全域の風の中に狭い突風の範囲がある場合、その範囲内では突風が基準になります。
3. 加算する範囲の力を、有効になった順に最大三つまで加えます。四つ目以降の加算範囲は無視します。

## 重力 [#gravity]

重力ゾーンやワールドの重力の変更は、揺れものにも影響します。ローカルクライアントはプレイヤーに適用中の重力の向きを移動パケットに入れ、ほかのクライアントは受け取った方向をアバターのコピーの Dynamic Bones、Magica Cloth 1、Magica Cloth 2 に適用します。各クライアントがインスタンス内の全アバターの重力を個別に調べる必要がなくなり、髪などがどのプレイヤーからも同じ方向に垂れて見えます。重力ゾーン自体については [Gravity Zone](/cck/components/gravity-zone) を参照してください。

## テレポート [#teleports]

リスポーンなどで補間なしのテレポートが起きると、ローカルクライアントは移動パケットに含まれる連続性カウンターを進めます。ローカルとリモートの両クライアントは、現在のポーズを保ったまま、アバターの Dynamic Bones、Magica Cloth 1、Magica Cloth 2 をリセットします。髪やクロスがマップを横切るほど伸びたり、細かく震えたりせず、新しい位置にすぐ移動します。このため、ゲームはアバター上の Magica 独自のテレポート検出を無効にしています。

## コンテンツフィルター [#content-filters]

閲覧側のコンテンツフィルターにより、表示前のアバターやプロップから揺れものが除去されることがあります。フィルターと既定値の一覧は[コンテンツフィルタリング](/cck/content-filtering)を参照してください。揺れものの各システムから除去されるものは次のとおりです。

| `Removable` フラグ | 除去対象 |
|------------------|---------|
| `DynamicBones` | `DynamicBone`、Magica Cloth 2 のボーンクロスとボーンスプリング、Magica Cloth 1 の `MagicaBoneCloth` と `MagicaBoneSpring` |
| `DynamicMesh` | Magica Cloth 2 のメッシュクロス、Magica Cloth 1 の `MagicaMeshCloth` |
| `DynamicBones` と `DynamicMesh` の両方 | Magica Cloth 1 の `MagicaMeshSpring`、`MagicaRenderDeformer`、`MagicaVirtualDeformer` |
| `DynamicsColliders` | `DynamicBoneCollider`、`DynamicBonePlaneCollider`、Magica Cloth 1 と 2 の全コライダー |
| `WindZone` | プロップ上の Unity の `WindZone`、`MagicaWindZone`、`CVRWindZone` |

2026.4.0 より前は、Dynamic Mesh フィルターで Magica Cloth 2 のメッシュクロスが除去されるのは、Dynamic Bones もフィルタリングされている場合に限られていました。現在はそれぞれのフィルターが、対応する種類のクロスを個別に除去します。

揺れものが除去されても、アバターの見た目が崩れないように作ります。たとえば、シミュレーション中だけスカートの形になる構成では、クロスをフィルタリングしたプレイヤーに意図した形が表示されません。

## 関連ページ [#related]

リモートアバターのカリングで揺れものがどうなるかは[スケーリングとカリング](/avatars/scaling-and-culling)に記載しています。[CVR Avatar](/cck/components/cvr-avatar) はアバターのルートコンポーネントです。Magica Cloth の配下にポインターを置かない理由は、[CVR Pointer](/cck/components/cvr-pointer) を参照してください。
