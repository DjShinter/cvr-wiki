---
title: "CCK と RCC のバインディング"
description: "ChilloutVR の Lua から CVR.CCK と RCC の各モジュールを通じて利用できる CCK コンポーネントと Realistic Car Controller の型です。"
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua から CCK コンポーネントと車両を扱うには、2 つのモジュールを使います。`require("CVR.CCK")` では CCK コンポーネントの 83 種類の型と、それらの列挙型や一部のコンストラクターを使えます。`require("RCC")` では Realistic Car Controller の 20 種類の型を使えます。古いスクリプトを移植するときは、現行のゲームビルドでは `CVRAvatarPickupMarker`、`SpawnablePickupMarker`、動画プレイヤーの `ControlPermission` にアクセスできなくなっている点に注意してください。

ラッパーの仕組みは[バインディング一覧](./bindings)、各コンポーネントの動作は [CCK コンポーネントのページ](/cck/)を参照してください。

## `CVR.CCK`

```lua
CCK = require("CVR.CCK")
```

このモジュールは 83 種類の CCK の型を登録します。下の表では用途ごとに紹介します。

### アバターとつかめるオブジェクト

| ラップされる型 | 概要 |
| --- | --- |
| `CVRAvatar` | アバターのルートコンポーネントです。`voicePitch`、`voiceGain`、ビジーム設定、`CVRAvatarVisemeMode`、`CVRAvatarVoiceParent` を扱えます。 |
| `CVRAvatarAdvancedTaggingEntry` | アバターの詳細タグ設定のエントリーです（タグの種類とタグマスク）。 |
| `CVRPickupObject` | オブジェクトをつかめるようにするコンポーネントです。`gripType`、`maximumGrabDistance`、`autoHold`、`disallowTheft`、`IsPickedUp`、`GrabbedBy`、`HeldBy`、`IsHeldByOther`、`IsGrabbedByMe` を扱えます。 |
| `CVRAttachment` | オブジェクトをボーンやトラッカーに取り付けます。`AttachmentType`、`BoneType`、`TrackerType` を扱えます。 |
| `Pickupable`、`SnappingReference`、`CVRSnappingPoint` | プロップをつかんだりスナップしたりするための型です。 |

### Advanced Avatar Settings

| ラップされる型 | 概要 |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | メニュー用ポインターのインスタンスです。 |
| `CVRAdvancedAvatarSettingsTrigger` | AAS のトリガー領域で、ポインターの対象になります。 |

### スポーン可能なアイテムとネットワーク上の状態

| ラップされる型 | 概要 |
| --- | --- |
| `CVRSpawnable` | プロップのルートコンポーネントです。`props`、`subSyncs`、スポーン時のメタデータ、`SpawnableType`、`PropPrivacy` を扱えます。 |
| `CVRSpawnableValue` | スポーン可能なアイテムの同期値を 1 つ保持します。 |
| `CVRSpawnableMenuValue` | メニューと連動する、スポーン可能なアイテムの値です（`CCK.NewCVRSpawnableMenuValue()` で作成します）。 |
| `CVRSpawnableSubSync` | スポーン可能なアイテムの子の Transform を同期します（`CCK.NewCVRSpawnableSubSync()` で作成します）。 |
| `CVRSpawnableTrigger` | スポーン可能なアイテムのトリガー領域です。 |
| `CVRObjectSync`、`CVRObjectSyncTask` | オブジェクトをネットワークで同期する汎用コンポーネントと、その同期を制御するタスクです（`TaskType`）。 |
| `CVRParameterStream`、`CVRParameterStreamEntry` | ネットワーク上のパラメーターストリームを扱います（`ReferenceType`）。 |
| `CVRVariableBuffer` | スクリプト間で共有する変数バッファーです。 |

### ドライバー

| ラップされる型 | 概要 |
| --- | --- |
| `AnimatorDriver`、`AnimatorDriverTask`、`CVRAnimatorDriver` | CCK のデータソースに応じて Animator パラメーターを制御します（`AnimatorType`）。 |
| `BodyControl`、`BodyControlTask` | 身体の IK を有効または無効にする領域です（`BodyMask`）。 |
| `CVRAudioDriver`、`CVRAudioMaterialParser` | オーディオデータでマテリアルを制御します（`AudioDataType`）。 |
| `CVRMaterialDriver`、`CVRMaterialDriverTask`、`CVRMaterialUpdater`、`CVRGlobalMaterialPropertyUpdater`、`CVRGlobalShaderUpdater` | 実行時にマテリアルやシェーダーを制御します（`Type`）。 |
| `CVRCustomRenderTextureUpdater` | Custom Render Texture（CRT）を更新します。 |

:::note[Coming in public-nightly]
ビルド 27128313（2026年12月3日）以降、`CVRCustomRenderTextureUpdater` ラッパーには、更新間隔を秒単位で指定する `updatePeriod : float` プロパティがあります（`0` なら毎フレーム更新します）。アバター、プロップ、ワールドのスクリプトは、コンポーネントのオーナーに関係なくこの値を読み取れます。イベントスクリプトでは読み取れません。値を設定できるのは、スクリプト自身のコンテンツ内にあるコンポーネントだけです（スコープは `SELF`）。詳しくは [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) を参照してください。
:::

### インタラクション

| ラップされる型 | 概要 |
| --- | --- |
| `CVRInteractable` | オブジェクトを操作できるようにします。`CustomTrigger()` はカスタムトリガーのアクションを発火させ、`CustomTriggerAtIndex(int)` は指定したインデックスのアクションを 1 つ発火させます。 |
| `CVRInteractableAction` | バインドできるアクション 1 件分の設定です（`ActionRegister`、`ExecutionType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`）。 |
| `CVRInteractableActionData`、`CVRInteractableActionOperation` | アクション内の処理に使う、型付きのペイロードです（`ActionType`）。 |
| `CVRToggleStatePointer`、`CVRToggleStateTrigger` | トグル状態を扱う領域です。 |
| `CVRAction` | アクションのマーカーとなるコンポーネントです。 |
| `CVRPointer` | メニューやインタラクションで使うポインターのコンポーネントです。 |
| `Interactable` | `ABI_RC.Core.InteractionSystem.Base` にある、操作可能なオブジェクトの基底クラスです。 |

### ワールドとインスタンス

| ラップされる型 | 概要 |
| --- | --- |
| `CVRBuilderSpawnable` | ワールド側でスポーン可能なアイテムを登録します。 |
| `CVRDataStore` | ワールドのデータストアを扱うコンポーネントです。 |
| `CVRDistanceConstrain`、`CVRDistanceLod`、`CVRDistanceLodGroup` | 距離に応じた制約や LOD を扱います。 |
| `CVRMovementParent` | Transform をプレイヤーの移動の親にします。 |
| `CVRNavController` | AI の NavMesh ナビゲーションを制御します。 |
| `CVRObjectCatalogCategory`、`CVRObjectCatalogEntry`、`CVRObjectLibrary` | ワールドのオブジェクトカタログやライブラリです。 |
| `CVRMirror` | ミラーのコンポーネントです。 |
| `CVRPortalMarker` | ポータルの移動先を示すマーカーです。 |
| `CVRSkyboxManipulator` | 実行時にスカイボックスを制御します。 |
| `CVRCameraHelper` | カメラの視錐台を扱うヘルパーです。 |
| `CVRBlitter` | RenderTexture をブリットします。 |
| `CVRSharedPhysicsController` | 共有の物理シーンを制御します。 |
| `FluidVolume` | 泳げる流体領域です。 |
| `GravityZone` | 領域内の重力を上書きします。 |
| `GameInstanceController` | インスタンス単位のコントローラーです。 |
| `ScoreBoardController`、`ScoreBoardDisplayElementsTeam` | スコアボードの UI です。 |
| `ControlPoint` | 占領の目標となる地点です。 |

### ハプティクスとフェイストラッキング

| ラップされる型 | 概要 |
| --- | --- |
| `CVRHapticZone`、`CVRHapticAreaChest` | ハプティックゾーンです。 |
| `CVRFaceTracking` | フェイストラッキングのパラメーターにアクセスできます。 |
| `CVRParticleSound` | パーティクルの衝突時に音を再生します。 |

:::note[Coming in public-nightly]
ビルド 27075534（2026年12月2日）以降、`CVRFaceTracking` ラッパーに下記のメンバーが追加されています。既存のプロパティと同様に、アバター、プロップ、ワールドのスクリプトは、コンポーネントのオーナーに関係なくこれらの値を読み取れます。イベントスクリプトでは読み取れません。2 つの `PauseBuiltIn` プロパティを書き換えられるのは、スクリプト自身のコンテンツ内にあるコンポーネントだけです（スコープは `SELF`）。静的ヘルパーは `CCK.CVRFaceTracking` から呼び出します。それぞれが何を制御するかは [CVR Face Tracking](/cck/components/cvr-face-tracking) を参照してください。

| メンバー | 説明 |
| --- | --- |
| `PauseBuiltInBlinking : bool` | 読み書きできます。このコンポーネントが目を閉じる表情を割り当てるとき、組み込みのまばたきを一時停止できるかどうかを指定します。 |
| `PauseBuiltInGaze : bool` | 読み書きできます。このコンポーネントが視線を動かす表情を割り当てるとき、組み込みの目の動きを一時停止できるかどうかを指定します。 |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | 静的メソッドです。リスト内でフェイストラッキングが有効なアクティブコンポーネントのうち、直近のローカル更新で、アイトラッキングデータを使って目の処理を行ったもの（`FaceMesh` が設定され、Unified Expressions モードの場合）か、口のトラッキングデータを使って口の処理を行ったもの（どちらのモードでも可）が 1 つでもあれば真を返します。どちらの処理が行われたかは `eyes` と `mouth` でわかります。リモート側のコピーは判定に含まれません。 |

ビルド 27128313（2026年12月3日）では、ビルド 27075534 で追加されたほかのメンバーが削除されました。対象は `IsLocal`、`OverridesBlinking`、`OverridesGaze`、`SyncUpdatedEyeExpressions`、`SyncUpdatedMouthExpressions` と、静的メソッドの `AnyBlinkingOverride`、`AnyGazeOverride` です。以前のナイトリービルド用のスクリプトで使っている場合は、該当する呼び出しや参照を削除してください。
:::

### 戦闘とダメージ

| ラップされる型 | 概要 |
| --- | --- |
| `CombatSystem` | 戦闘ルールを設定します（`RespawnBehavior`）。 |
| `Damage`、`DamageHit` | ダメージのイベントです。 |
| `Health`、`ObjectHealth` | 体力を管理するコンポーネントです。 |
| `GunController` | ゲーム内の銃を制御します。 |
| `ForceApplicator` | 押し出しやノックバックを発生させます。 |
| `PhysicsInfluencer` | オブジェクト単位で物理挙動に影響を与えます。 |

### 動画

| ラップされる型 | 概要 |
| --- | --- |
| `CVRVideoPlayer` | 動画プレイヤーです。`Play`、`Pause`、`Next`、`Previous`、`SetVideo`、`SetTime`、`IsPlaying`、`CurrentPlaylist`、`CurrentPlaylistVideo` を扱えます（`PlayerState`）。 |
| `CVRVideoPlayerPlaylist`、`CVRVideoPlayerPlaylistEntity` | プレイリストの再生を扱います。 |

### シェーダー

| ラップされる型 | 概要 |
| --- | --- |
| `PlayerMaterialParser` | プレイヤーごとのグローバルなシェーダープロパティの値を解析します。 |

### スクリプトとの連携

| ラップされる型 | 概要 |
| --- | --- |
| `CVRBaseLuaBehaviour` | CVR のすべての Lua Behaviour の基底クラスです。[Lua Behaviour](./lua-behaviour) を参照してください。 |
| `CVRLuaClientBehaviour` | プロップやアバターで、クライアント側で動く Lua Behaviour です。 |
| `CVRBaseLuaBehaviour.BoundObject` | `BoundObjects` の 1 行分を表す構造体です（名前と参照）。 |
| `CVRAssetInfo` | アセットのルートにある `AssetType`、GUID、アップロード情報を扱います。 |

### CCK モジュールの列挙型（ラッパーのインスタンスは不要）

`CVR_CCKLuaModule` は `UserData.CreateStatic` を使って列挙型を登録するため、`CCK.PropPrivacy.Private` と直接書けます。登録される列挙型は、`ActionRegister`、`ActionType`、`AnimatorType`、`AssetType`、`AttachmentType`、`AudioDataType`、`BodyMask`、`BoneType`、`CVRAvatarVisemeMode`、`CVRAvatarVoiceParent`、`ExecutionType`、`GripType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`、`PlayerState`、`PropPrivacy`、`ReferenceType`、`RespawnBehavior`、`SpawnableType`、`Tags`、`TaskType`、`TrackerType`、`Type`（`CVRMaterialDriverTask.Type`）です。

### CCK モジュールのコンストラクター

ほとんどの CCK の型はシーンから取得しますが、次の型は Lua から作成できます。

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC`（Realistic Car Controller）

```lua
RCC = require("RCC")
```

| ラップされる型 | 概要 |
| --- | --- |
| `RCC` | RCC の主な操作をまとめた窓口です。 |
| `RCC_CarControllerV3` | 車両コントローラーです。アクセル、ブレーキ、操舵、ギア、オーディオ設定、車輪のダメージを扱います。 |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | 物理演算のサブステップを設定する構造体です。 |
| `RCC_CarControllerV3.Gear` | ギアごとのギア比を表す構造体です。 |
| `RCC_Camera`、`RCC_CinematicCamera` | 車両用のカメラリグです。 |
| `RCC_Caliper`、`RCC_Exhaust`、`RCC_Light`、`RCC_Mirror` | 車両の外観に関わるパーツです。 |
| `RCC_Core`、`RCC_Settings`、`RCC_Version`、`RCC_AssetPaths` | RCC 全体の状態や設定を扱います。 |
| `RCC_FuelStation`、`RCC_RepairStation`、`RCC_Teleporter`、`RCC_Waypoint`、`RCC_SceneManager` | ワールドに配置して車両をサポートするコンポーネントです。 |
| `RCC_Inputs` | アクセル、ブレーキ、操舵、ハンドブレーキ、クラッチの入力を表す構造体です。 |

このモジュールの列挙型は `AudioType`、`IndicatorsOn`、`WheelDamage`、`WheelType` です。すべて `RCC_CarControllerV3` の入れ子になっています。
