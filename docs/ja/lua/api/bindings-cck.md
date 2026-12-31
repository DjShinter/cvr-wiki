---
title: "CCK と RCC のバインディング"
description: "ChilloutVR の Lua から CVR.CCK と RCC の各モジュールを通じて使える CCK コンポーネントと Realistic Car Controller の型。"
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

Lua から CCK コンポーネントや車両を操作するには、2 つのモジュールを使います。`require("CVR.CCK")` では 83 種類の CCK コンポーネントの型と関連する列挙型、一部のコンストラクターが使えます。`require("RCC")` では Realistic Car Controller の 20 種類の型が使えます。古いスクリプトを移植するときは、現行のゲームビルドで `CVRAvatarPickupMarker`、`SpawnablePickupMarker` および動画プレイヤーの `ControlPermission` にアクセスできなくなっている点に注意します。

以下の表は、各型でできることと主なメンバーをまとめたものです。Lua で Unity や CCK の型を扱う方法は[バインディング一覧](./bindings)、個々のコンポーネントの機能は [CCK コンポーネントのリファレンス](/cck/)で説明しています。アクセス可能なコンポーネントであれば読み取りができます。フィールドの設定や大半のメソッドの呼び出しは、スクリプトが属するコンテンツ内のコンポーネントに限られます。ただし、一部のメソッドはどのコンテンツのコンポーネントに対しても呼び出せます。たとえば `CVRSpawnable.SetValue`、`CVRPickupObject` の大半のメソッド（`ForcePickup`、`ForceRelease`、`ResetLocation`、`SetAutoHold`、リスポーン関連のセッター、`UseDown`、`UseUp`）、`CVRAttachment.DeAttach`、`Health`、`ObjectHealth`、`CombatSystem` のダメージ関連メソッド、`CVRAudioDriver.PlaySound`、および `CallGlobalFunction`、`Crash`、`Destroy`（`CVRLuaClientBehaviour` のメソッド）が該当します。制作したプロップに対しても、ほかのコンテンツのスクリプトからこれらを呼び出せるため、外部からの呼び出しによって正常に動作しなくなるような設計は避けます。

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

このモジュールで利用できる 83 種類の CCK の型を用途別に示します。そのうち `CVRVideoPlayer` とそのプレイリスト、および `CVRVariableBuffer` はワールドスクリプトでのみ動作します。

### アバターとつかめるオブジェクト [#avatar--pickup]

| 型 | 概要 |
| --- | --- |
| `CVRAvatar` | アバターのルートコンポーネントです。`viewPosition`、`voicePosition`、`voiceParent`、`useVisemeLipsync`、`visemeMode`、まばたきと視線移動の設定、`WornByMe`、`WornByFriend`、`GetViewWorldPosition`、`GetVoiceWorldPosition` を扱えます。 |
| `CVRAvatarAdvancedTaggingEntry` | アバターの詳細タグ設定 1 件分のデータです（タグの種類とタグマスク）。 |
| `CVRPickupObject` | オブジェクトをつかめるようにするコンポーネントです。`gripType`、`maximumGrabDistance`、`autoHold`、`disallowTheft`、`IsPickedUp`、`GrabbedBy`、`HeldBy`、`IsHeldByOther`、`IsGrabbedByMe`、`ControllerRay` を扱えます。 |
| `CVRAttachment` | オブジェクトをボーンまたはトラッカーに取り付けます。`attachmentType`、`boneType`、`trackerType`、`IsAttached`、`Attach`、`DeAttach` を利用できます。 |
| `Pickupable`、`SnappingReference`、`CVRSnappingPoint` | プロップの把持やスナップに使う型です。 |

### Advanced Avatar Settings [#advanced-avatar-settings]

| 型 | 概要 |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | メニューを操作するポインターのインスタンスです。 |
| `CVRAdvancedAvatarSettingsTrigger` | AAS のトリガー領域で、ポインターの操作対象です。 |

### スポーン可能なアイテムとネットワークでの状態共有 [#spawnable--networked-state]

| 型 | 概要 |
| --- | --- |
| `CVRSpawnable` | プロップのルートコンポーネントです。`syncValues`、`subSyncs`、`SetValue`、`IsMine`、`SpawnedByMe`、`ownerId`、`propPrivacy`、`spawnableType`、`Delete` を扱えます。自身が所有するプロップに対して `Delete()` を呼び出すと、スポーンしたプレイヤーのクライアントから呼び出した場合は全員のクライアントから削除され、ほかのクライアントから呼び出した場合はそのクライアントでのみ非表示になります。`ForceUpdate` と `SetSyncTickRate` は古いスクリプトを読み込めるように残されていますが、呼び出しても何も起こりません。 |
| `CVRSpawnableValue` | スポーン可能なアイテムの同期値 1 件分です。 |
| `CVRSpawnableMenuValue` | スポーン可能なアイテムのメニューと連動する値です（`CCK.NewCVRSpawnableMenuValue()` で作成）。 |
| `CVRSpawnableSubSync` | スポーン可能なアイテムの子の Transform の同期に使います（`CCK.NewCVRSpawnableSubSync()` で作成）。 |
| `CVRSpawnableTrigger` | スポーン可能なアイテムのトリガー領域です。 |
| `CVRObjectSync`、`CVRObjectSyncTask` | ワールド内のオブジェクトの位置、回転、アクティブ状態、保持しているプレイヤーをインスタンス内の全員で同期します。詳細は [CVR Object Sync](/cck/components/cvr-object-sync) を参照してください。 |
| `CVRParameterStream`、`CVRParameterStreamEntry` | 時間や入力、トラッキングなどのゲーム内の値を Animator パラメーター、変数バッファー、同期値に渡します。詳細は [CVR Parameter Stream](/cck/components/cvr-parameter-stream) を参照してください。 |
| `CVRVariableBuffer` | ほかの CCK コンポーネントが読み取ったり制御したりできる浮動小数点値です。`value`、`defaultValue`、`SetValue` を扱えます。ワールドスクリプト専用です。 |

### ドライバー [#drivers]

| 型 | 概要 |
| --- | --- |
| `AnimatorDriver`、`AnimatorDriverTask`、`CVRAnimatorDriver` | `AnimatorDriver` はアニメーションの状態に入ったときや抜けたときに Animator パラメーターを設定するステートビヘイビアです。`CVRAnimatorDriver` はアニメーションで変化するスロットの値をほかの Animator のパラメーターにコピーします。詳細は [Animator Driver](/cck/state-behaviours/animator-driver) と [CVR Animator Driver](/cck/components/cvr-animator-driver) を参照してください。 |
| `BodyControl`、`BodyControlTask` | ローカルプレイヤーの身体の部位ごとに IK の有効、無効を切り替えるステートビヘイビアです。詳細は [BodyControl](/cck/state-behaviours/body-control) を参照してください。 |
| `CVRAudioDriver`、`CVRAudioMaterialParser` | `CVRAudioDriver` は AudioSource で再生するクリップを切り替えます（`PlaySound`、`PlayNext`、`PlayPrev`）。`CVRAudioMaterialParser` はオーディオデータをシェーダーパラメーターに渡します。 |
| `CVRMaterialDriver`、`CVRMaterialDriverTask`、`CVRMaterialUpdater`、`CVRGlobalMaterialPropertyUpdater`、`CVRGlobalShaderUpdater` | アニメーションで変化するスロット、オブジェクトの速度、グローバルな値をもとにマテリアルやシェーダーのプロパティを設定します。 |
| `CVRCustomRenderTextureUpdater` | Custom Render Texture（CRT）を更新します。 |

`CVRCustomRenderTextureUpdater` の `updatePeriod : float` プロパティは更新間隔を秒単位で表します（`0` なら毎フレーム更新）。どのスクリプトからでも読み取れますが、設定できるのはスクリプトが属するコンテンツ内のコンポーネントに限られます。詳細は [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) を参照してください。

### インタラクション [#interaction]

| 型 | 概要 |
| --- | --- |
| `CVRInteractable` | オブジェクトを操作可能にします。`CustomTrigger()` はカスタムトリガーに設定されたアクションを発火させ、`CustomTriggerAtIndex(int)` はインデックスで指定したアクション 1 件を発火させます。 |
| `CVRInteractableAction` | バインド可能なアクション 1 件分です（`ActionRegister`、`ExecutionType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`）。 |
| `CVRInteractableActionData`、`CVRInteractableActionOperation` | アクションの処理内容を表す型付きのペイロードです（`ActionType`）。 |
| `CVRToggleStatePointer`、`CVRToggleStateTrigger` | トグル状態を切り替えるための領域です。 |
| `CVRAction` | アクションの目印となるコンポーネントです。 |
| `CVRPointer` | メニューやインタラクションに使うポインターのコンポーネントです。 |
| `Interactable` | `CVRInteractable` の基底型であるため、`CVRInteractable` からも次の読み取り専用メンバーを利用できます。`IsHovering` と `IsInteracting` では、ローカルプレイヤーが対象にポインターを合わせているか、操作ボタンを押し続けているかをそれぞれ確認できます。`HoveringController` と `InteractingController` はそれぞれの操作を行っているローカルプレイヤーの [`ControllerRay`](./bindings#cvr) を返します（該当するものがない場合は空のオブジェクトなので、先に `IsHovering` または `IsInteracting` を確認します）。`HoveringControllers` と `InteractingControllers` は該当するレイをすべて列挙します。`IsInteractable` は操作ボタンによる操作に対応しているか、`CanInteract` は現在操作可能か、`AllowMultipleInteractions` は複数のレイから同時に操作できるか（`CVRInteractable` では不可）、`IsInteractableWithinRange(position)` は `position` が操作可能な距離内にあるかを示します。 |

### ワールドとインスタンス [#world--instance]

| 型 | 概要 |
| --- | --- |
| `CVRBuilderSpawnable` | ワールド側でスポーン可能なアイテムを登録します。 |
| `CVRDataStore` | ワールド用のデータストアのコンポーネントです。 |
| `CVRDistanceConstrain`、`CVRDistanceLod`、`CVRDistanceLodGroup` | 距離に応じた制約や LOD を扱います。 |
| `CVRMovementParent` | プレイヤーが指定の Transform の動きに追従するようにします。 |
| `CVRNavController` | AI の NavMesh による移動を制御します。 |
| `CVRObjectCatalogCategory`、`CVRObjectCatalogEntry`、`CVRObjectLibrary` | ワールド用のオブジェクトカタログとライブラリです。 |
| `CVRMirror` | ミラーを制御するコンポーネントです。 |
| `CVRPortalMarker` | ポータルの移動先を示すマーカーです。 |
| `CVRSkyboxManipulator` | 実行時のスカイボックスを制御します。 |
| `CVRCameraHelper` | カメラの視錐台を扱うヘルパーです。 |
| `CVRBlitter` | RenderTexture に対してブリット処理を行います。 |
| `CVRSharedPhysicsController` | 共有の物理シーンを制御します。 |
| `FluidVolume` | プレイヤーが泳げる領域です。 |
| `GravityZone` | 領域内の重力を上書きします。 |
| `GameInstanceController` | インスタンス単位のコントローラーです。 |
| `ScoreBoardController`、`ScoreBoardDisplayElementsTeam` | スコアボードの UI です。 |
| `ControlPoint` | 占領目標となる地点です。 |

### ハプティクスとフェイストラッキング [#haptics--face-tracking]

| 型 | 概要 |
| --- | --- |
| `CVRHapticZone`、`CVRHapticAreaChest` | ハプティックゾーンを設定します。 |
| `CVRFaceTracking` | フェイストラッキングのパラメーターを扱います。 |
| `CVRParticleSound` | パーティクルが衝突したときに音を再生します。 |

`CVRFaceTracking` ではコンポーネントの通常のフィールドに加え、以下のメンバーが利用できます。どのスクリプトからも読み取れますが、`PauseBuiltIn` で始まる 2 つのプロパティの設定は、スクリプトが属するコンテンツ内のコンポーネントに限られます。制御対象は [CVR Face Tracking](/cck/components/cvr-face-tracking) で確認できます。

| メンバー | 説明 |
| --- | --- |
| `PauseBuiltInBlinking : bool` | 読み書き可能です。目を閉じる表情をこのコンポーネントが割り当てる際に、ゲーム標準のまばたきを一時停止してよいかを指定します。 |
| `PauseBuiltInGaze : bool` | 読み書き可能です。視線を動かす表情をこのコンポーネントが割り当てる際に、ゲーム標準の視線移動を一時停止してよいかを指定します。 |
| `AnySyncExpressions(components) : bool, bool, bool` | 静的メソッドで、`CCK.CVRFaceTracking.AnySyncExpressions` からアクセスします。引数にはフェイストラッキングのコンポーネントを格納した C# のリストが必要ですが、Lua では作成できません。`GetComponent` で取得したコンポーネントを Lua のテーブルにまとめて渡してもエラーになります。現行のゲームビルドでは、このヘルパーを Lua から利用できません。 |

2026.4.0 より前のナイトリービルド向けに書いたスクリプトでは、`IsLocal`、`OverridesBlinking`、`OverridesGaze`、`SyncUpdatedEyeExpressions`、`SyncUpdatedMouthExpressions`、`AnyBlinkingOverride`、`AnyGazeOverride` を取り除きます。安定版がリリースされる前にこれらのメンバーは再び削除されました。

### 戦闘とダメージ [#combat--damage]

| 型 | 概要 |
| --- | --- |
| `CombatSystem` | ワールドの戦闘ルールを管理し、ローカルプレイヤーの体力、アーマー、シールド、リスポーンを制御します。詳細は [Combat System](/cck/components/combat-system) を参照してください。 |
| `Damage`、`DamageHit` | ダメージ発生時のイベントです。 |
| `Health`、`ObjectHealth` | HP を管理するコンポーネントです。 |
| `GunController` | 銃を制御するコンポーネントです。 |
| `ForceApplicator` | 押し出しやノックバックを発生させます。 |
| `PhysicsInfluencer` | オブジェクトごとの物理挙動に影響を与えます。 |

### 動画 [#video]

| 型 | 概要 |
| --- | --- |
| `CVRVideoPlayer` | ワールドスクリプト専用です。動画プレイヤーの `Play`、`Pause`、`Next`、`Previous`、`SetVideo`、`SetTime`、`IsPlaying`、`CurrentPlaylist`、`CurrentPlaylistVideo`、`PlayerState` を利用できます。 |
| `CVRVideoPlayerPlaylist`、`CVRVideoPlayerPlaylistEntity` | ワールドスクリプト専用です。プレイリストとその各エントリーを扱います。 |

### シェーダー [#shaders]

| 型 | 概要 |
| --- | --- |
| `PlayerMaterialParser` | プレイヤーごとのグローバルなシェーダーの値を処理します。 |

### スクリプトとの連携 [#scripting-bridge]

| 型 | 概要 |
| --- | --- |
| `CVRBaseLuaBehaviour` | CVR の Lua コンポーネントすべての基底クラスです。[Lua Behaviour](./lua-behaviour) を参照してください。 |
| `CVRLuaClientBehaviour` | プロップやアバターでクライアント側で動作する Lua コンポーネントです。 |
| `CVRBaseLuaBehaviour.BoundObject` | Bound Objects のエントリー 1 件分です（名前と参照）。 |
| `CVRAssetInfo` | アセットのルートにある `AssetType`、GUID、アップロード情報を扱います。 |

### CCK の列挙型 [#cck-enums]

モジュールには CCK の列挙型も含まれているため、`CCK.PropPrivacy.owner` のように直接指定できます（もう一方の値は `CCK.PropPrivacy.everyone` です）。列挙型は `ActionRegister`、`ActionType`、`AnimatorType`、`AssetType`、`AttachmentType`、`AudioDataType`、`BodyMask`、`BoneType`、`CVRAvatarVisemeMode`、`CVRAvatarVoiceParent`、`ExecutionType`、`GripType`、`InteractionFilter`、`InteractionInput`、`InteractionInputModifier`、`PlayerState`、`PropPrivacy`、`ReferenceType`、`RespawnBehavior`、`SpawnableType`、`Tags`、`TaskType`、`TrackerType`、`Type`（`CVRMaterialDriverTask.Type`）です。

### CCK オブジェクトの作成 [#creating-cck-objects]

大半の CCK の型はシーンから取得しますが、一部は Lua から作成できます。

```lua
CCK.NewCVRDistanceLodGroup()
CCK.NewCVRObjectCatalogCategory()
CCK.NewCVRObjectCatalogEntry()
CCK.NewCVRSpawnableMenuValue()
CCK.NewCVRSpawnableSubSync()
CCK.NewCVRSpawnableValue()
```

## `RCC` (Realistic Car Controller) [#rcc-realistic-car-controller]

```lua
RCC = require("RCC")
```

| 型 | 概要 |
| --- | --- |
| `RCC` | RCC の主要な操作窓口です。インスタンスの作成と静的メンバーの利用はワールドスクリプトに限られます。 |
| `RCC_CarControllerV3` | 車両のコントローラーです。アクセル、ブレーキ、ステアリング、ギア、オーディオ設定、車輪の損傷を扱います。 |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | 物理サブステップの設定を表す構造体です。 |
| `RCC_CarControllerV3.Gear` | ギアごとのギア比を表す構造体です。 |
| `RCC_Camera`、`RCC_CinematicCamera` | 車両用のカメラリグです。 |
| `RCC_Caliper`、`RCC_Exhaust`、`RCC_Light`、`RCC_Mirror` | 車両の外観を構成する部品です。 |
| `RCC_Core`、`RCC_Settings`、`RCC_Version`、`RCC_AssetPaths` | RCC 全体の状態と設定を扱います。 |
| `RCC_FuelStation`、`RCC_RepairStation`、`RCC_Teleporter`、`RCC_Waypoint`、`RCC_SceneManager` | ワールドに配置する車両向けの補助機能です。 |
| `RCC_Inputs` | 入力を表す構造体です（アクセル、ブレーキ、ステアリング、ハンドブレーキ、クラッチ）。 |

モジュール内の列挙型は `AudioType`、`IndicatorsOn`、`WheelDamage`、`WheelType` で、いずれも `RCC_CarControllerV3` の入れ子の型です。
