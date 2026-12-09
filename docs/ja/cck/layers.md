---
title: "レイヤー"
description: "ChilloutVR が予約する Unity のレイヤー、プロップで使えるレイヤー、ワールド読み込み時の予約済みレイヤーの処理、衝突マトリクス、カメラ専用レイヤーを解説します。"
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR は Unity の 32 レイヤーの多くに用途を割り当て、コンテンツに許可されていないレイヤーのオブジェクトを別のレイヤーへ移動します。ワールドの衝突やプレイヤーだけを通さない壁、特定のレイヤーに配置するプロップ、携帯カメラにだけ映すオブジェクトの設定に関わります。

## レイヤー一覧 [#the-layer-table]

CCK はプロジェクトの Tag Manager にレイヤー名を書き込みます。レイヤー 6 から 15 は常に CCK の名前に戻され、16 から 31 は設定した名前が維持されます。13 から 15 はゲームの `ABI_RC.Core.CVRLayers` の定数名と CCK の名前が異なるため、両方を示します。

| 番号 | CCK プロジェクトでの名前 | ゲーム内の定数 | 用途 | プロップで使用可 |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | 通常のジオメトリです。許可されていないレイヤーのオブジェクトもここに移されます。 | 可 |
| 1 | `TransparentFX` | `TransparentFX` | Unity の組み込みレイヤーです。 | 可 |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | レイキャストが当たりません。[Gravity Zone](/cck/components/gravity-zone) のトリガーが使います。アバターやプロップのパーティクルはこのレイヤーと衝突しません。 | 可 |
| 3 | （空欄） | `Layer3` | ゲームでは使いません。 | 不可 |
| 4 | `Water` | `Water` | [Fluid Volume](/cck/components/fluid-volume) のトリガーが使います。 | 可 |
| 5 | `UI` | `UI` | ワールドとプロップの UI に使います。携帯カメラでは個別に表示を切り替えられます。 | 可 |
| 6 | `PassPlayer` | `PassPlayer` | `Default` を遮り、プレイヤーは通します。 | 可 |
| 7 | `BlockPlayer` | `BlockPlayer` | プレイヤーを遮り、`Default` は通します。 | 可 |
| 8 | `PlayerLocal` | `PlayerLocal` | ローカルアバターとローカルプレイヤーの衝突判定に使います。 | 不可 |
| 9 | `PlayerClone` | `PlayerClone` | ゲームが予約しています。 | 不可 |
| 10 | `PlayerNetwork` | `PlayerNetwork` | ほかのプレイヤーのアバターに使います。 | 不可 |
| 11 | `MirrorReflection` | `MirrorReflection` | ミラーの **Reflect Players** プリセットに含まれ、プレイヤーのカメラにも描画されます。 | 可 |
| 12 | `Camera Only` | `CameraOnly` | 携帯カメラに映り、プレイヤーの視界には映りません。詳細は後述します。 | 可 |
| 13 | `CVRReserved1` | `CVRReserved2` | ゲーム本体のポストプロセスボリュームに使います。 | 不可 |
| 14 | `CVRReserved2` | `CVRReserved3` | ワールドのミラー同士が映り込まないように使います。 | 不可 |
| 15 | `CVRReserved3` | `UIInternal` | ゲームのメニューなど、内部 UI に使います。 | 不可 |
| 16 から 31 | `CVRContent1` から `CVRContent16` | `CVRContent1` から `CVRContent16` | ワールドで自由に使え、カスタム衝突マトリクスの対象になります。 | 不可 |

`PassPlayer` と `BlockPlayer` の挙動は、コンポーネントではなくゲームの物理設定で決まります。この物理設定はゲームコードに含まれないため、挙動はリリースノートに基づきます。2024r174 以降は `PassPlayer` が `Ignore Raycast` とも衝突します。ゲームのメニューはいずれのレイヤーとも衝突しなくなったため、これらのレイヤーに壁があってもメニュー操作を妨げません。三人称カメラは `PassPlayer` とレイヤー 2、4、8 から 14 を通過します。

## アバター [#avatars]

アバターではレイヤーを選択できません。フィルタリング時に、ローカルアバターの全ゲームオブジェクトは `PlayerLocal`（8）に、リモートアバターは `PlayerNetwork`（10）に移されます。ブロックされたアバターの代わりに表示されるアバターにも同じレイヤーが適用されます。メニューのアバタープレビューは `Camera Only`（12）に置かれ、プレビュー用カメラはそのレイヤーだけを描画します。

## プロップ [#props]

プロップで使えるのは、レイヤー 0、1、2、4、5、6、7、11、12 だけです（`ABI_RC.Core.Util.ContentFiltering.ComponentHandlers` のマスク `6391`）。プロップのバンドルをフィルタリングすると、ほかのレイヤーのオブジェクトはすべて `Default` に移されます。この処理はプレハブに対して一度行われるので、ビルド時に含めた内容すべてに適用されます。

以前のリリースノートでは `MirrorReflection` が一覧に載っていませんでしたが、現行のゲームビルドでは利用できます。

## ワールド [#worlds]

ワールドでは、ゲーム内部で使われる 9（`PlayerClone`）、13、14、15 を除く全レイヤーを使用できます。`CVRLayers.IsInternalLayer` が `true` を返すのはこの 4 つだけです。読み込み時に、これらのレイヤーにあるオブジェクトはすべて `Default` に移されます。対象にはシーン内のオブジェクト、後からワールドがスポーンするプレハブ、Terrain の樹木プロトタイプが含まれます。ワールドのミラーはミラーコンポーネント自体がレイヤー 14 に設定します（[CVR Mirror](/cck/components/cvr-mirror)を参照）。

Lua でも実行時に同じ制約があり、`GameObject.layer` に内部レイヤーを指定すると `InternalLayerUsedException` が発生します。プロップとアバターのレイヤーを検査するのはコンテンツの読み込み時だけなので、内部レイヤー以外は、プロップやアバターでも Lua から設定できます。

## 衝突マトリクス [#the-collision-matrix]

ゲームが変更するのは、少なくとも一方がコンテンツ用レイヤー（16 から 31）の組み合わせだけです。0 から 15 同士の衝突は常にゲーム側の物理設定に従い、変更できません。

カスタムマトリクスを使わなければ、`UI`（5）と `UIInternal`（15）を除くすべてのレイヤーが 16 から 31 と衝突します。[CVR World](/cck/components/cvr-world) の **Use Advanced Settings** と **Use Custom Collision Matrix** をオンにすると、該当する組み合わせに `collisionMatrix` が適用されます。Unity の Project Settings で Physics のマトリクスを設定し、アップロード前に Capture Collision Matrix で CCK に取り込みます。

| マトリクスの組み合わせ | ゲーム内での効果 |
|------------|----------------|
| 任意のレイヤーと 16 から 31 | 設定したマトリクスに基づき `Physics.IgnoreLayerCollision` が設定されます。 |
| `PlayerLocal`（8）と 16 から 31 | ローカルプレイヤーのコントローラーと三人称カメラがそのコンテンツ用レイヤーに衝突するかどうかも決まります。 |
| 0 から 15 同士 | 無視され、ゲームの設定が維持されます。 |

マトリクスはワールドの読み込み時に設定され、詳細設定を使わないワールドを読み込むと既定のマトリクスに戻ります。

## カメラと Camera Only レイヤー [#cameras-and-the-camera-only-layer]

ワールドに参照カメラがある場合、ゲームはそのカリングマスクを無視し、プレイヤーのカメラに 12（`Camera Only`）、13、15 を除く全レイヤーを描画します。参照カメラがない場合は既定マスクを使い、同じ 3 レイヤーを除外します。プレイヤーのカメラのポストプロセスにはレイヤー 13 のゲーム側ボリュームが常に含まれ、レイヤー 12 のボリュームは使われません。

携帯カメラはプレイヤーのカメラのマスクをもとに、レイヤー 12 を加え、15 を除きます。`UI`（5）、`PlayerLocal`（8）、`PlayerClone`（9）、`PlayerNetwork`（10）は個別に切り替えられ、レイヤー 12 のポストプロセスボリュームも読み取ります。パスカメラもレイヤー 12 を加えますが、5 と 15 を除外します。

このため、`Camera Only` のオブジェクトが映るのは、携帯カメラとそのパスモードだけです。普段は隠しておく補助オブジェクトや撮影用の背景、写真だけに適用するポストプロセスボリュームなどに使えます。ミラーには反射マスクにこのレイヤーが含まれる場合だけ映り、その場合は CCK に警告が表示されます。

## 関連ページ [#related]

読み込み時にレイヤーを変更する処理は[コンテンツフィルタリング](/cck/content-filtering)、ミラーのレイヤー処理は [CVR Mirror](/cck/components/cvr-mirror) を参照してください。

## 実装の参照先 [#source]

実装は `Assembly-CSharp.dll` の `ABI_RC.Core.CVRLayers`、`ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`、`ABI.CCK.Components.CVRWorld`、`ABI_RC.Core.Player.PlayerSetup`、`ABI_RC.Systems.Camera.PortableCamera` にあります。
