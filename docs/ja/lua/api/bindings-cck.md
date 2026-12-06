---
title: "CCK と RCC のバインディング"
description: "ChilloutVR の Lua スクリプトから CVR.CCK と RCC を読み込むと利用できる、CCK コンポーネントと Realistic Car Controller の型をまとめています。"
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

Lua から CCK コンポーネントや車両を扱うときは、対象に応じて 2 つのモジュールを使い分けます。`require("CVR.CCK")` を呼び出すと、CCK コンポーネントの 83 種類の型と関連する列挙型、一部のコンストラクターを利用でき、`require("RCC")` を呼び出すと Realistic Car Controller の 20 種類の型を利用できます。以前のスクリプトを移植する場合、現行のゲームビルドでは `CVRAvatarPickupMarker`、`SpawnablePickupMarker`、CVR Video Player の `ControlPermission` にアクセスできなくなっている点に注意が必要です。

ラッパー全般の仕組みは[バインディング一覧](./bindings)で説明しています。個々のコンポーネントの動作は、[CCK コンポーネントのリファレンス](/cck/)で確認できます。

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

このモジュールは 83 種類の CCK の型を登録型を、用途別に示します。

### アバターとつかめるオブジェクト [#avatar--pickup]

| ラップされる型 | 概要 |
| --- | --- |
| `CVRAvatar` | アバターのルートコンポーネントです。`voicePitch`、`voiceGain`、ビジーム設定、`CVRAvatarVisemeMode`、`CVRAvatarVoiceParent` を扱えます。 |
| `CVRAvatarAdvancedTaggingEntry` | アバターの詳細タグ設定のエントリーです（タグの種類とタグマスク）。 |
| `CVRPickupObject` | オブジェクトをつかめるようにするコンポーネントです。`gripType`、`maximumGrabDistance`、`autoHold`、`disallowTheft`、`IsPickedUp`、`GrabbedBy`、`HeldBy`、`IsHeldByOther`、`IsGrabbedByMe` を扱えます。 |
| `CVRAttachment` | オブジェクトをボーンやトラッカーに取り付けます。`AttachmentType`、`BoneType`、`TrackerType` を扱えます。 |
| `Pickupable`、`SnappingReference`、`CVRSnappingPoint` | プロップをつかんだりスナップしたりするための型です。 |

### Advanced Avatar Settings [#advanced-avatar-settings]

| ラップされる型 | 概要 |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | メニュー用ポインターのインスタンスです。 |
| `CVRAdvancedAvatarSettingsTrigger` | AAS のトリガー領域で、ポインターの対象になります。 |

### スポーン可能なアイテムとネットワークでの状態共有 [#spawnable--networked-state]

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

### ドライバー [#drivers]

| ラップされる型 | 概要 |
| --- | --- |
| `AnimatorDriver`、`AnimatorDriverTask`、`CVRAnimatorDriver` | CCK のデータソースに応じて Animator パラメーターを制御します（`AnimatorType`）。 |
| `BodyControl`、`BodyControlTask` | 身体の IK を有効または無効にする領域です（`BodyMask`）。 |
| `CVRAudioDriver`、`CVRAudioMaterialParser` | オーディオデータでマテリアルを制御します（`AudioDataType`）。 |
| `CVRMaterialDriver`、`CVRMaterialDriverTask`、`CVRMaterialUpdater`、`CVRGlobalMaterialPropertyUpdater`、`CVRGlobalShaderUpdater` | 実行時にマテリアルやシェーダーを制御します（`Type`）。 |
| `CVRCustomRenderTextureUpdater` | Custom Render Texture（CRT）を更新します。 |

:::note[public-nightly での変更予定]
ビルド 27128313（2026年12月3日）以降、`CVRCustomRenderTextureUpdater` ラッパーには、更新間隔を秒単位で指定する `updatePeriod : float` プロパティがあり、`0` を設定すると毎フレーム更新します。この値はコンポーネントのオーナーにかかわらず、アバタースクリプト、プロップスクリプト、ワールドスクリプトから読み取れます。イベントスクリプトでの読み取りは許可されていません。値を設定できるのは、スクリプトが属するコンテンツ内のコンポーネントに限られます（`SELF` スコープ）。更新の仕組みは [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) で説明しています。
:::

### インタラクション [#interaction]

| ラップされる型 | 概要 |
| --- | --- |
| `CVRInteractable` | オブジェクトを操作できるようにします。`CustomTrigger()` はカスタムトリガーのアクションを発火させ、`CustomTriggerAtIndex(int)` は指定したインデックスのアクションを 1 つ発火させます。 |
| `CVRInteractableAction` | バインドできるアクション 1 件分の設定です（`ActionRegister`、`ExecutionType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`）。 |
| `CVRInteractableActionData`、`CVRInteractableActionOperation` | アクション内の処理に使う、型付きのペイロードです（`ActionType`）。 |
| `CVRToggleStatePointer`、`CVRToggleStateTrigger` | トグル状態を扱う領域です。 |
| `CVRAction` | アクションのマーカーとなるコンポーネントです。 |
| `CVRPointer` | メニューやインタラクションで使うポインターのコンポーネントです。 |
| `Interactable` | `ABI_RC.Core.InteractionSystem.Base` にある、操作可能なオブジェクトの基底クラスです。 |

### ワールドとインスタンス [#world--instance]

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

### ハプティクスとフェイストラッキング [#haptics--face-tracking]

| ラップされる型 | 概要 |
| --- | --- |
| `CVRHapticZone`、`CVRHapticAreaChest` | ハプティックゾーンです。 |
| `CVRFaceTracking` | フェイストラッキングのパラメーターにアクセスできます。 |
| `CVRParticleSound` | パーティクルの衝突時に音を再生します。 |

:::note[public-nightly での変更予定]
以下のメンバーは、ビルド 27075534（2026年12月2日）で `CVRFaceTracking` ラッパーに追加されました。既存のプロパティと同様に、アバタースクリプト、プロップスクリプト、ワールドスクリプトでは、コンポーネントのオーナーを問わず読み取れます。イベントスクリプトには読み取り権限がありません。`PauseBuiltIn` で始まる 2 つのプロパティに書き込めるのは、スクリプトが属するコンテンツ内のコンポーネントに限られます（`SELF` スコープ）。静的メソッドは `CCK.CVRFaceTracking` から呼び出します。各メンバーが何を制御するかは、[CVR Face Tracking](/cck/components/cvr-face-tracking) で確認できます。

| メンバー | 説明 |
| --- | --- |
| `PauseBuiltInBlinking : bool` | 読み書きできます。このコンポーネントが目を閉じる表情を割り当てるとき、組み込みのまばたきを一時停止できるかどうかを指定します。 |
| `PauseBuiltInGaze : bool` | 読み書きできます。このコンポーネントが視線を動かす表情を割り当てるとき、組み込みの目の動きを一時停止できるかどうかを指定します。 |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | 静的メソッドです。リスト内でフェイストラッキングが有効なアクティブコンポーネントのうち、直近のローカル更新で、アイトラッキングデータを使って目の処理を行ったもの（`FaceMesh` が設定され、Unified Expressions モードの場合）か、口のトラッキングデータを使って口の処理を行ったもの（どちらのモードでも可）が 1 つでもあれば真を返します。どちらの処理が行われたかは `eyes` と `mouth` でわかります。リモート側のコピーは判定に含まれません。 |

ビルド 27128313（2026年12月3日）では、ビルド 27075534 で追加されたメンバーのうち、`IsLocal`、`OverridesBlinking`、`OverridesGaze`、`SyncUpdatedEyeExpressions`、`SyncUpdatedMouthExpressions` と、静的メソッドの `AnyBlinkingOverride`、`AnyGazeOverride` が削除されました。以前のナイトリービルドでこれらを使っていたスクリプトでは、該当する参照や呼び出しを削除する必要があります。
:::

### 戦闘とダメージ [#combat--damage]

| ラップされる型 | 概要 |
| --- | --- |
| `CombatSystem` | 戦闘ルールを設定します（`RespawnBehavior`）。 |
| `Damage`、`DamageHit` | ダメージのイベントです。 |
| `Health`、`ObjectHealth` | 体力を管理するコンポーネントです。 |
| `GunController` | ゲーム内の銃を制御します。 |
| `ForceApplicator` | 押し出しやノックバックを発生させます。 |
| `PhysicsInfluencer` | オブジェクト単位で物理挙動に影響を与えます。 |

### 動画 [#video]

| ラップされる型 | 概要 |
| --- | --- |
| `CVRVideoPlayer` | 動画プレイヤーです。`Play`、`Pause`、`Next`、`Previous`、`SetVideo`、`SetTime`、`IsPlaying`、`CurrentPlaylist`、`CurrentPlaylistVideo` を扱えます（`PlayerState`）。 |
| `CVRVideoPlayerPlaylist`、`CVRVideoPlayerPlaylistEntity` | プレイリストの再生を扱います。 |

### シェーダー [#shaders]

| ラップされる型 | 概要 |
| --- | --- |
| `PlayerMaterialParser` | プレイヤーごとのグローバルなシェーダープロパティの値を解析します。 |

### スクリプトとの連携 [#scripting-bridge]

| ラップされる型 | 概要 |
| --- | --- |
| `CVRBaseLuaBehaviour` | CVR のすべての Lua Behaviour の基底クラスです。[Lua Behaviour](./lua-behaviour) を参照してください。 |
| `CVRLuaClientBehaviour` | プロップやアバターで、クライアント側で動く Lua Behaviour です。 |
| `CVRBaseLuaBehaviour.BoundObject` | `BoundObjects` の 1 行分を表す構造体です（名前と参照）。 |
| `CVRAssetInfo` | アセットのルートにある `AssetType`、GUID、アップロード情報を扱います。 |

### CCK モジュールの列挙型 [#cck-module-enums-accessed-without-a-wrapper-instance]

`CVR_CCKLuaModule` は列挙型を `UserData.CreateStatic` で登録します。ラッパーのインスタンスを用意せずに、`CCK.PropPrivacy.Private` のように列挙値を直接参照できます。登録されるのは `ActionRegister`、`ActionType`、`AnimatorType`、`AssetType`、`AttachmentType`、`AudioDataType`、`BodyMask`、`BoneType`、`CVRAvatarVisemeMode`、`CVRAvatarVoiceParent`、`ExecutionType`、`GripType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`、`PlayerState`、`PropPrivacy`、`ReferenceType`、`RespawnBehavior`、`SpawnableType`、`Tags`、`TaskType`、`TrackerType`、`Type`（`CVRMaterialDriverTask.Type`）です。

### CCK モジュールのコンストラクター [#cck-module-constructors]

CCK の型は多くの場合、シーンからインスタンスを取得して使います。以下の型は、コンストラクターを呼び出して Lua からインスタンスを作成できます。

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC`（Realistic Car Controller） [#rcc-realistic-car-controller]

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

このモジュールが公開する列挙型は `AudioType`、`IndicatorsOn`、`WheelDamage`、`WheelType` で、いずれも `RCC_CarControllerV3` の入れ子の型です。
