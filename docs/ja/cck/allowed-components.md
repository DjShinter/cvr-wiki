---
title: "使用可能なコンポーネント"
description: "現行のゲームビルドでアバター、プロップ、ワールドに使用できる Unity、サードパーティー、CCK のコンポーネントと、許可される Unity Event やアニメーションイベントの呼び出しを解説します。"
tags: [cck, avatars, props, worlds, components, unity-events, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentProfiles (Assembly-CSharp.dll)"
sourceHash: "0fd1e760b046"
---

ゲームはコンテンツ種別ごとに使用可能なコンポーネント型のリストを持ち、対象外のコンポーネントを読み込み時に破棄します。エディターで動作するコンポーネントがゲーム内に見当たらない場合や、コンポーネントがプロップやアバターで使えるかを調べるときに参照できます。

リストの出典は安定版 2026.4.0（public、ビルド 27217636）とスクリプティング対応ビルド（public-scripting、ビルド 27217775）です。[コンポーネントリファレンス](/cck/components/)の各バッジも同じリストに基づきます。アバターあたり 100 個のオーディオソースなどの上限は、[コンテンツの上限](/cck/content-limits)を参照してください。

## 許可リストの仕組み [#how-the-allow-list-works]

`ABI_RC.Core.Util.ContentFiltering.ContentProfiles` は型ごとに `ComponentRule` を一つ持ちます。ルールには使用先（`AllowedIn` の `Avatars`、`LocalAvatar`、`Props`、`Worlds`、メニューのプレビュー用の `AvatarPreview`）、除去対象となる閲覧者フィルターのカテゴリ（`Removable`）、個数の上限区分（`Limited`）を記録します。このルールから、リモートアバター、ローカルアバター（アバターのルールと `LocalAvatar` のルールを併用）、プレビュー、プロップ、ワールドの五つのプロファイルが作られます。

許可の判定にはコンポーネントの実行時の型が完全に一致する必要があります。許可された型から派生した型でも、専用ルールがなければ許可されません。旧版のポインターの派生型が個別に記載されているのはこのためです。独自スクリプトはリストに含まれないので、カスタムの `MonoBehaviour` はすべて除去されます。参照が欠落したスクリプトは処理を省略し、動作しないまま残ります。

コンポーネントを除去すると、同じゲームオブジェクト上で `[RequireComponent]` を通じてそれを必須とするコンポーネントも除去されます。Transform を除去するときは、ゲームオブジェクト全体が子ごと破棄されます。アバターでは `RectTransform` が許可されないため、UI オブジェクトとその子はすべて削除されます。

コンテンツのルートにあるアバターの `CVRAvatar` やプロップの `CVRSpawnable` はフィルターの対象外です。階層内に二つ目の `CVRAvatar` や `CVRSpawnable` がある場合は、ほかのコンポーネントと同様に検査して除去します。

## CCK コンポーネント [#cck-components]

各名前のリンクからコンポーネントのページを開けます。角括弧は、該当コンポーネントを除去できる[閲覧者フィルターのカテゴリ](#viewer-filter-categories)を示します。

| 使用可能なコンテンツ | コンポーネント |
|------------|------------|
| アバターのルートのみ | [CVR Avatar](/cck/components/cvr-avatar) |
| プロップのルート、ワールド | [CVR Spawnable](/cck/components/cvr-spawnable) |
| アバター、プロップ、ワールド | [CVR Animator Driver](/cck/components/cvr-animator-driver), [CVR Asset Info](/cck/components/cvr-asset-info), [CVR Audio Driver](/cck/components/cvr-audio-driver), [CVR Data Store](/cck/components/data-store), [CVR Distance Constrain](/cck/components/cvr-distance-constrain), [CVR Face Tracking](/cck/components/cvr-face-tracking), [CVR Leg](/cck/components/cvr-leg), [CVR Particle Sound](/cck/components/cvr-particle-sound) ［音声］, [CVR Blitter](/cck/components/cvr-blitter) ［カメラ］, [CVR Blitter Controller](/cck/components/cvr-blitter-controller) ［カメラ］, [CVR Camera Helper](/cck/components/cvr-camera-helper), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater) ［カメラ］, [CVR Line Renderer Helper](/cck/components/cvr-line-renderer-helper), [CVR Material Driver](/cck/components/cvr-material-driver), [CVR Material Updater](/cck/components/cvr-material-updater), [CVR Skybox Manipulator](/cck/components/cvr-skybox-manipulator), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) ［カメラ］, [Player Material Parser](/cck/components/player-material-parser), [CVR Pointer](/cck/components/cvr-pointer), [CVR Advanced Avatar Settings Pointer](/cck/components/cvr-advanced-avatar-settings-pointer), [CVR Toggle State Pointer](/cck/components/cvr-toggle-state-pointer), [CVR Movement Parent](/cck/components/cvr-movement-parent) ［移動親］ |
| アバター、プロップ | [CVR Material Data Provider](/cck/components/cvr-material-data-provider) ［カメラ］, [CVR Render Controller](/cck/components/cvr-render-controller) ［カメラ］ |
| ローカルアバター、プロップ、ワールド | [CVR Parameter Stream](/cck/components/cvr-parameter-stream), [CVR Snapping Point](/cck/components/cvr-snapping-point) |
| ローカルアバター、ワールド | [CVR Haptic Area Chest](/cck/components/cvr-haptic-area-chest) |
| ローカルアバターのみ | [FPR Exclusion](/cck/components/fpr-exclusion), [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), [CVR Toggle State Trigger](/cck/components/cvr-toggle-state-trigger) |
| プロップのみ | [CVR IK Angle Limit](/cck/components/cvr-ik-angle-limit), [CVR IK Hinge Limit](/cck/components/cvr-ik-hinge-limit), [CVR Movement Driver](/cck/components/cvr-movement-driver) |
| プロップ、ワールド | [CVR Attachment](/cck/components/cvr-attachment), [CVR Canvas Wrapper](/cck/components/cvr-canvas-wrapper), [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), [Damage](/cck/components/damage), [Fluid Volume](/cck/components/fluid-volume) ［流体領域］, [Force Applicator](/cck/components/force-applicator), [CVR Global Material Property Updater](/cck/components/cvr-global-material-property-updater), [Gravity Zone](/cck/components/gravity-zone) ［重力ゾーン］, [CVR Input Field Keyboard Handler](/cck/components/cvr-input-field-keyboard-handler), [CVR Interactable](/cck/components/cvr-interactable), [CVR Nav Controller](/cck/components/cvr-nav-controller), [Object Health](/cck/components/object-health), [Physics Influencer](/cck/components/physics-influencer), [CVR Pickup Object](/cck/components/cvr-pickup-object), [CVR Shared Physics Controller](/cck/components/cvr-shared-physics-controller), [CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger), [CVR Video Player](/cck/components/cvr-video-player) ［動画プレイヤー］, [CVR Wheel Controller](/cck/components/cvr-wheel-controller), [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| ワールドのみ | [CVR Audio Material Parser](/cck/components/cvr-audio-material-parser), [CVR Avatar Pickup Marker](/cck/components/cvr-avatar-pickup-marker), [Combat System](/cck/components/combat-system), [CVR Content Placard](/cck/components/cvr-content-placard), [Control Point](/cck/components/control-point), [CVR Distance LOD](/cck/components/cvr-distance-lod), [Game Instance Controller](/cck/components/game-instance-controller), [CVR GI Material Updater](/cck/components/cvr-gi-material-updater), [CVR Global Shader Updater](/cck/components/cvr-global-shader-updater), [Gun Controller](/cck/components/gun-controller), [CVR Haptic Zone](/cck/components/cvr-haptic-zone), [CVR LTCGI Adapter](/cck/components/cvr-ltcgi-adapter), [CVR Mirror](/cck/components/cvr-mirror), [CVR Object Sync](/cck/components/cvr-object-sync), [CVR Portal Marker](/cck/components/cvr-portal-marker), [Score Board Controller](/cck/components/score-board-controller), [Spawnable Pickup Marker](/cck/components/spawnable-pickup-marker), [CVR Variable Buffer](/cck/components/cvr-variable-buffer), [CVR World](/cck/components/cvr-world) |
| アバター、プロップ、ワールド（スクリプティング対応ビルドのみ） | [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) ［スクリプト］, および WASM のランタイム型 `WasmScripting.WasmRuntimeBehaviour` and `WasmScripting.WasmVMAnchor` |
| 使用不可 | [CVR Action](/cck/components/cvr-action), [CVR Advanced Avatar Settings Trigger Helper](/cck/components/cvr-advanced-avatar-settings-trigger-helper), [CVR Builder Spawnable](/cck/components/cvr-builder-spawnable), [CVR Object Library](/cck/components/cvr-object-library), [CVR Timeline Sync](/cck/components/cvr-timeline-sync), [CVR Translatable](/cck/components/cvr-translatable), [CVR Warp Point](/cck/components/cvr-warp-point), [CVR World Modifiers](/cck/components/cvr-world-modifiers) |
| エディター専用（CCK のビルド時に除去） | [CCK Build Action](/cck/components/build-action), [CVR Description](/cck/components/cvr-description) |

安定版には `CVRLuaClientBehaviour` のルールがないため、Lua スクリプトはアバター、プロップ、ワールドのすべてから除去され、スクリプティング対応ビルドでのみ動作します。

ゲームが読み込み時に自動で追加する型にもルールがあります。ポインターやトリガーの変換先である `NAK.Contacts.ContactSender`、`ContactReceiver`、`ContactAnimator` のほか、`Koneko.Sensors.Sensor`（全コンテンツ）と `CVRWindZone`（プロップ、ワールド）が該当します。これらを手動で追加する必要はありません。

## Unity コンポーネント [#unity-components]

| 使用可能なコンテンツ | コンポーネント |
|------------|------------|
| アバター、プロップ、ワールド | `Transform`, `Animator`, `AimConstraint`, `LookAtConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint`, `MeshFilter`, `MeshRenderer`, `SkinnedMeshRenderer`, `LineRenderer`, `TrailRenderer`, `LightProbeProxyVolume`, `Skybox` |
| アバター、プロップ、ワールド（閲覧者のフィルター対象） | `Camera` と `Projector` ［カメラ］, `Light` ［ライト］, `AudioSource` ［音声］, `AudioChorusFilter`, `AudioDistortionFilter`, `AudioEchoFilter`, `AudioHighPassFilter`, `AudioLowPassFilter`, `AudioReverbFilter` ［オーディオフィルター］, `ParticleSystem`, `ParticleSystemRenderer`, `ParticleSystemForceField` ［パーティクル］, `BoxCollider`, `CapsuleCollider`, `MeshCollider`, `SphereCollider` ［コライダー］ |
| アバター、プロップ、ワールド （物理演算） | `Rigidbody`, `WheelCollider`, `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `ConstantForce` |
| プロップ、ワールド | `RectTransform`, `WindZone` ［風の範囲］, `NavMeshAgent`, `NavMeshObstacle`, `OffMeshLink` |
| プロップ、ワールド （UI） | `Canvas`, `CanvasGroup`, `CanvasRenderer`, `GraphicRaycaster`, `Button`, `Dropdown`, `Image`, `RawImage`, `InputField`, `Text`, `Toggle`, `Slider`, `Scrollbar`, `ScrollRect`, `Mask`, `RectMask2D`, `LayoutElement`, `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `ContentSizeFitter`, `TextMeshPro`, `TextMeshProUGUI`, `TMP_Dropdown`, `TMP_InputField`, `MPImage` (Modern Procedural UI Kit) |
| ワールドのみ （描画） | `BillboardRenderer`, `FlareLayer`, `LensFlare`, `LightProbeGroup`, `LODGroup`, `OcclusionArea`, `OcclusionPortal`, `ReflectionProbe`, `SortingGroup`, `SpriteMask`, `SpriteRenderer`, `SpriteShapeRenderer`, `TextMesh`, `Grid`, `Tilemap`, `TilemapRenderer`, `PostProcessLayer`, `PostProcessVolume`, `VideoPlayer` |
| ワールドのみ （音声と物理演算） | `AudioReverbZone`, `ArticulationBody`, `CharacterController`, `Cloth`, `Terrain`, `TerrainCollider`, `Tree`,、およびすべての 2D 物理演算の型。対象は `Rigidbody2D`, `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `CustomCollider2D`, `EdgeCollider2D`, `PolygonCollider2D`, `TilemapCollider2D`, `ConstantForce2D`, `AreaEffector2D`, `BuoyancyEffector2D`, `PlatformEffector2D`, `PointEffector2D`, `SurfaceEffector2D`, `DistanceJoint2D`, `FixedJoint2D`, `FrictionJoint2D`, `HingeJoint2D`, `RelativeJoint2D`, `SliderJoint2D`, `SpringJoint2D`, `TargetJoint2D`, `WheelJoint2D` |
| ワールドのみ （ナビゲーション） | `NavMeshLink`, `NavMeshModifier`, `NavMeshModifierVolume`, `NavMeshSurface` |
| ワールドのみ （UI） | `AspectRatioFitter`, `CanvasScaler`, `EventTrigger`, `GridLayoutGroup`, `Outline`, `Shadow`, `PositionAsUV1`, `Selectable`, `ToggleGroup`, `PhysicsRaycaster`, `Physics2DRaycaster`, `PanelEventHandler`, `PanelRaycaster`, `SVGImage`, `MPImageBasic`, `TextContainer`, `TMP_ScrollbarEventHandler`, `TMP_SelectionCaret`, `TMP_SpriteAnimator`, `TMP_SubMesh`, `TMP_SubMeshUI`, およびゲーム側の `ABI_RC.Core.InteractionSystem.OnPointerEventHandler` |

プロップでは `Canvas` を World Space に設定し、アバターとプロップでは `Camera` に Target Texture を指定する必要があります。詳しくは[コンテンツの上限](/cck/content-limits)を参照してください。

## サードパーティーのコンポーネント [#third-party-components]

| パッケージ | アバター、プロップ、ワールド | プロップ、ワールド | ワールドのみ |
|---------|------------------------|---------------|-------------|
| Dynamic Bone | `DynamicBone` ［ボーンの揺れもの］, `DynamicBoneCollider`, `DynamicBonePlaneCollider` ［揺れもの用コライダー］ | | |
| Magica Cloth 1 と 2 | `MagicaCloth`, `MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` ［ボーンまたはメッシュの揺れもの］, `MagicaCapsuleCollider`, `MagicaPlaneCollider`, `MagicaSphereCollider` ［揺れもの用コライダー］ | `MagicaWindZone` ［風の範囲］ | `MagicaAreaWind`, `MagicaDirectionalWind`, `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` |
| Final IK | `AimIK`, `BipedIK`, `CCDIK`, `FABRIK`, `FABRIKRoot`, `FullBodyBipedIK`, `GrounderBipedIK`, `GrounderIK`, `IKExecutionOrder`, `LimbIK`, `LookAtIK`, `RotationLimitAngle`, `RotationLimitHinge`, `RotationLimitPolygonal`, `RotationLimitSpline`, `TwistRelaxer`, `VRIK` | | `AimController`, `AimIKJ`, `AimPoser`, `Amplifier`, `ArmIK`, `BodyTilt`, `CCDIKJ`, `EditorIK`, `FBBIKArmBending`, `FBBIKHeadEffector`, `FingerRig`, `GenericPoser`, `GrounderFBBIK`, `GrounderQuadruped`, `GrounderVRIK`, `HandPoser`, `HitReaction`, `HitReactionVRIK`, `IKJBoneParams`, `Inertia`, `InteractionObject`, `InteractionSystem`, `InteractionTarget`, `InteractionTrigger`, `LegIK`, `LookAtController`, `OffsetPose`, `PenetrationAvoidance`, `RagdollUtility`, `Recoil`, `ShoulderRotator`, `TrigonometricIK`, `VRIKLODController`, `VRIKRootController` |
| Steam Audio | `SteamAudioSource` ［オーディオフィルター］ | | `SteamAudioAmbisonicSource`, `SteamAudioBakedListener`, `SteamAudioBakedSource`, `SteamAudioDynamicObject`, `SteamAudioGeometry`, `SteamAudioListener`, `SteamAudioProbeBatch`, `SteamAudioStaticMesh` |
| Realistic Car Controller | | `RCC_CarControllerV3`, `RCC_DashboardInputs`, `RCC_DashboardObjects`, `RCC_Exhaust`, `RCC_Light`, `RCC_SuspensionArm`, `RCC_TrailerAttachPoint`, `RCC_TruckTrailer`, `RCC_UIDashboardObjects`, `RCC_WheelCollider` | リストにあるほかのすべての `RCC_` 型（AI、ウェイポイント、ダッシュボードの表示やボタン、スキッドマーク、ステーション、テレポーターなど） |
| Cinemachine | | | リストにある 40 種類すべての `Cinemachine` の型と `GroupWeightManipulator` |
| Gaia | | | Gaia と Procedural Worlds の型。対象には `GaiaGlobal`, `GaiaSceneLighting`, `GaiaSceneWater`, `GaiaUnderwaterEffects`, `PWSkyPostProcessingManager`, `Spawner`, `Stamper`, `WorldMap` および Kronnect の `VolumetricFog` が含まれます。 |
| Vegetation Studio Pro | | | `VegetationSystemPro`, `VegetationStudioManager`, `TerrainSystemPro`, `ColliderSystemPro`, マスク、接触反応、メッシュ地形、ベイクの各型、および `MapMagicInfiniteTerrain` |
| 環境アセットのパッケージ | | | Beautify (`Beautify`), Dynamic Fog and Mist, Volumetric Fog and Mist, Azure Sky (`Azure*` のコントローラーと `AzureWeatherZone`), AQUAS (23 種類すべての `AQUAS_` 型), The Vegetation Engine (`TVEManager`, `TVEElement`, `TVEPrefab` および `TVEGlobal*` の各型) |

Magica Cloth 2 は Cloth Type でカテゴリが決まります。Bone Cloth と Bone Spring はボーンの揺れもの、Mesh Cloth はメッシュの揺れものに分類されます。

## 閲覧者フィルターのカテゴリ [#viewer-filter-categories]

アバターやプロップから以下のカテゴリを除去するかどうかは、閲覧側のプレイヤーがフレンドとそれ以外のプレイヤーについて個別に設定します。ワールドにはこの除去処理は適用されません。アバターを強制表示する場合、カメラ、ライト、ボーンやメッシュの揺れもの、揺れもの用コライダー、スクリプトのフィルターは適用されません。

| カテゴリ | 除去対象 |
|----------|-----------------|
| 音声 | `AudioSource` と [CVR Particle Sound](/cck/components/cvr-particle-sound)。このカテゴリをフィルタリングすると、オーディオフィルターも除去されます。 |
| オーディオフィルター | Unity の 6 種類のオーディオフィルターと `SteamAudioSource`。 |
| 遠距離音声 | Spatial Blend が 1 未満のすべての `AudioSource`。 |
| パーティクル | パーティクルシステムと、そのレンダラーおよびフォースフィールド。 |
| カメラ | `Camera`、`Projector`、上の表で「カメラ」と記載されたレンダーテクスチャ関連コンポーネント。 |
| ライト | `Light` とパーティクルシステムの Lights モジュール。 |
| コライダー | ボックス、カプセル、メッシュ、球のコライダー。アバターではホイールコライダーも対象です。 |
| ボーンの揺れもの、メッシュの揺れもの、揺れもの用コライダー | 上の表に記載された Dynamic Bone と Magica Cloth の各コンポーネント。 |
| 移動親 | [CVR Movement Parent](/cck/components/cvr-movement-parent)。 |
| 動画プレイヤー、風の範囲、流体領域、重力ゾーン | 対応するプロップのコンポーネント。これらのカテゴリはプロップ専用です。 |
| スクリプト | Lua スクリプト自体は残りますが、起動しません。 |
| カスタムシェーダー | コンポーネントは除去せず、マテリアルのシェーダーを差し替えます。 |

## Unity Event の呼び出し先 [#unity-event-targets]

コンテンツの読み込み時に、次のコンポーネントの UnityEvent に登録された永続呼び出しを検査します。[CVR Attachment](/cck/components/cvr-attachment)、[CVR Interactable](/cck/components/cvr-interactable)（Method Call と座席イベント）、[CVR Snapping Point](/cck/components/cvr-snapping-point)、[CVR Video Player](/cck/components/cvr-video-player)、[Combat System](/cck/components/combat-system)、[Game Instance Controller](/cck/components/game-instance-controller)、[Object Health](/cck/components/object-health)、uGUI と TextMeshPro のコントロール、`MPImage`、`SVGImage`、`EventTrigger`、`MagicaAvatar`、`MagicaPhysicsManager`、`RCC_UIDashboardObjects`、Final IK の `InteractionObject` と `VRIK` の足音イベント、Cinemachine のカメライベント、`AzureTimeController` が対象です。

呼び出しが有効になるには、呼び出し先が設定され、その正確な型とメソッドが該当コンテンツ種別の `ABI_RC.Core.Util.UnityEventsHelper.AllowedEventFunctions` にあり、対象のオブジェクトが同じアバター、プロップ、ワールドの内部にある必要があります。それ以外の呼び出しは削除せず、呼び出し状態を Off にします。表のプロパティ名は、Unity Event のドロップダウンに表示されるセッターを指します。読み込み時に、旧 Rigidbody の `drag` は `linearDamping`、`angularDrag` は `angularDamping` に更新され、ゲームオブジェクトの `active` セッターは `SetActive` に変換されます。

| 対象 | 許可される呼び出し |
|--------|---------------|
| `GameObject` | `SetActive`, `active`。ワールドでは `name` も可 |
| `Transform`, `RectTransform` | `LookAt`, `SetAsFirstSibling`, `SetAsLastSibling`, `SetSiblingIndex`。ワールドでは `SetParent` も可 |
| `Animator` | `applyRootMotion`, `enabled`, `feetPivotActive`, `playbackTime`, `speed`, `stabilizeFeet`, `Play`, `PlayInFixedTime`, `ResetTrigger`, `SetTrigger`, `StartPlayback`, `StopPlayback`, `Update`, `WriteDefaultValues` |
| `AudioSource` | `bypassEffects`, `bypassListenerEffects`, `bypassReverbZones`, `clip`, `dopplerLevel`, `enabled`, `ignoreListenerPause`, `ignoreListenerVolume`, `loop`, `maxDistance`, `minDistance`, `mute`, `panStereo`, `pitch`, `playOnAwake`, `priority`, `reverbZoneMix`, `spatialBlend`, `spatialize`, `spatializePostEffects`, `spread`, `time`, `timeSamples`, `volume`, `Pause`, `Play`, `PlayDelayed`, `PlayOneShot`, `Stop`, `UnPause` |
| `ParticleSystem` | `time`, `useAutoRandomSeed`, `Clear`, `Emit`, `Pause`, `Play`, `Simulate`, `Stop`, `TriggerSubEmitter` |
| `ParticleSystemRenderer` | `allowOcclusionWhenDynamic`, `allowRoll`, `cameraVelocityScale`, `enabled`, `lengthScale`, `material`, `maxParticleSize`, `mesh`, `minParticleSize`, `normalDirection`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `shadowBias`, `sharedMaterial`, `velocityScale` |
| `ParticleSystemForceField` | `endRange`, `gravityFocus`, `length`, `multiplyDragByParticleSize`, `multiplyDragByParticleVelocity`, `startRange`, `vectorField` |
| `MeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `material`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `sharedMaterial` |
| `SkinnedMeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `rootBone`, `sharedMaterial`, `sharedMesh`, `skinnedMotionVectors`, `updateWhenOffscreen` |
| `LineRenderer` | `enabled`, `endWidth`, `loop`, `material`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `useWorldSpace`, `widthMultiplier`, `Simplify` |
| `TrailRenderer` | `allowOcclusionWhenDynamic`, `autodestruct`, `emitting`, `enabled`, `endWidth`, `material`, `minVertexDistance`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `time`, `widthMultiplier`, `Clear` |
| `MeshFilter`, `LightProbeProxyVolume`, `ConstantForce` | `mesh`, `sharedMesh` は MeshFilter。ほかの 2 種類は `enabled` |
| ボックス、球、カプセル、メッシュの各コライダー | `enabled`, `isTrigger`, `material`, `sharedMaterial`, 加えて `radius`（球、カプセル）、`height` と `direction`（カプセル）、`convex`（メッシュ） |
| `WheelCollider` | `brakeTorque`, `enabled`, `forceAppPointDistance`, `isTrigger`, `mass`, `material`, `motorTorque`, `radius`, `sharedMaterial`, `sprungMass`, `steerAngle`, `suspensionDistance`, `wheelDampingRate`, `ResetSprungMasses` |
| `Rigidbody` | `angularDamping`, `detectCollisions`, `linearDamping`, `freezeRotation`, `isKinematic`, `mass`, `maxAngularVelocity`, `maxDepenetrationVelocity`, `sleepThreshold`, `solverIterations`, `solverVelocityIterations`, `useGravity`, `ResetCenterOfMass`, `ResetInertiaTensor`, `SetDensity`, `Sleep`, `WakeUp` |
| 固定、ヒンジ、ばね、設定可能、キャラクターの各ジョイント | `autoConfigureConnectedAnchor`, `breakForce`, `breakTorque`, `connectedBody`, `connectedMassScale`, `enableCollision`, `enablePreprocessing`, `massScale`, 加えて `connectedAnchor`（固定）, `useLimits`, `useMotor`, `useSpring` （ヒンジ）, `damper`, `maxDistance`, `minDistance`, `spring`, `tolerance` （ばね）, `configuredInWorldSpace`, `projectionAngle`, `projectionDistance`, `swapBodies` （設定可能）, `enableProjection`, `projectionAngle`, `projectionDistance` （キャラクター） |
| `Cloth` | `bendingStiffness`, `collisionMassScale`, `damping`, `enableContinuousCollision`, `enabled`, `friction`, `selfCollisionDistance`, `selfCollisionStiffness`, `sleepThreshold`, `stiffnessFrequency`, `useGravity`, `useTethers`, `useVirtualParticles`, `worldAccelerationScale`, `worldVelocityScale`, `ClearTransformMotion`, `SetEnabledFading` |
| `Terrain` | 29 個のセッター `enabled`, `detailObjectDensity`, `detailObjectDistance`, `drawInstanced`, `drawTreesAndFoliage`, `treeBillboardDistance`, `treeDistance`, `terrainData`, `treeCrossFadeLength`, `treeMaximumFullLODCount`, `heightmapPixelError`, `heightmapMaximumLOD`, `basemapDistance`, `lightmapIndex`, `realtimeLightmapIndex`, `lightmapScaleOffset`, `realtimeLightmapScaleOffset`, `shadowCastingMode`, `reflectionProbeUsage`, `materialTemplate`, `drawHeightmap`, `allowAutoConnect`, `groupingID`, `patchBoundsMultiplier`, `treeLODBiasMultiplier`, `collectDetailPatches`, `editorRenderFlags`, `preserveTreePrototypeLayers`, `renderingLayerMask` |
| 6 種類のコンストレイント | `constraintActive`, `enabled`, `locked`, `weight`, `RemoveSource`, 加えて `worldUpObject`（Aim、Look At）、`roll` と `useUpObject`（Look At） |
| `NavMeshAgent` | `acceleration`, `agentTypeID`, `angularSpeed`, `areaMask`, `autoBraking`, `autoRepath`, `avoidancePriority`, `baseOffset`, `enabled`, `height`, `isStopped`, `radius`, `speed`, `stoppingDistance`, `updatePosition`, `updateRotation`, `updateUpAxis`, `ResetPath` |
| Final IK | `LookAtIK`, `CCDIK`, `LimbIK`, `FullBodyBipedIK`, `FABRIK`, `FABRIKRoot`: `enabled`, `Disable`, `UpdateSolverExternal`. `VRIK` では追加で `AutoDetectReferences`, `GuessHandOrientations`. `BipedIK`: `enabled`, `Disable`, `InitiateBipedIK`, `SetSpineWeight`, `SetToDefaults`, `UpdateBipedIK`, `UpdateSolverExternal`. `GrounderIK`, `GrounderBipedIK`: `enabled`, `ResetPosition`. 回転制限では `enabled`、`Disable`、およびポリゴンの回転制限を除いて `SetDefaultLocalRotation`。 `TwistRelaxer`: `enabled` |
| `Image` | `alphaHitTestMinimumThreshold`, `enabled`, `fillAmount`, `fillCenter`, `fillClockwise`, `fillOrigin`, `isMaskingGraphic`, `maskable`, `material`, `overrideSprite`, `pixelsPerUnitMultiplier`, `preserveAspect`, `raycastTarget`, `sprite`, `useSpriteMesh`, `CalculateLayoutInputHorizontal`, `CalculateLayoutInputVertical`, `DisableSpriteOptimizations`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetLayoutDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Text` | `alignByGeometry`, `enabled`, `font`, `fontSize`, `isMaskingGraphic`, `lineSpacing`, `maskable`, `material`, `raycastTarget`, `resizeTextForBestFit`, `resizeTextMaxSize`, `resizeTextMinSize`, `supportRichText`, `text`, および `DisableSpriteOptimizations` を除く `Image` と同じレイアウト・再描画要求用メソッド |
| `RawImage` | `enabled`, `isMaskingGraphic`, `maskable`, `material`, `raycastTarget`, `texture`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Canvas`, `GraphicRaycaster`, `CanvasGroup` | Canvas: `enabled`, `normalizedSortingGridSize`, `overridePixelPerfect`, `overrideSorting`, `pixelPerfect`, `planeDistance`, `referencePixelsPerUnit`, `scaleFactor`. Raycaster: `enabled`, `ignoreReversedGraphics`, `blockingObjects`, `blockingMask`. CanvasGroup（プロップとワールドのみ）: `enabled`, `alpha`, `interactable`, `blocksRaycasts` |
| `Button`, `Toggle`, `Dropdown` | Button: `enabled`, `image`, `interactable`, `targetGraphic`. Toggle では追加で `group`, `isOn`, `SetIsOnWithoutNotify`. Dropdown: `alphaFadeSpeed`, `captionImage`, `captionText`, `enabled`, `image`, `interactable`, `itemImage`, `itemText`, `targetGraphic`, `value`, `Hide`, `RefreshShownValue`, `SetValueWithoutNotify`, `Show` |
| レイアウト | `ContentSizeFitter`: `enabled`, `SetLayoutHorizontal`, `SetLayoutVertical`. `HorizontalLayoutGroup`, `VerticalLayoutGroup`: `childControl`、`childForceExpand`、`childScale` の 6 個のセッターと、`enabled`、`spacing`、4 種類のレイアウトメソッド |
| `TMP_InputField` | `enabled`, `text`, `SetTextWithoutNotify`, `ForceLabelUpdate`, `MoveTextEnd`, `MoveTextStart` |
| `enabled` のみ許可される CCK コンポーネント | Animator Driver, Material Driver, Material Updater, Movement Parent, Face Tracking, Particle Sound, Distance Constrain, Haptic Area Chest, すべてのポインターとトリガーのコンポーネント, Spawnable, Snapping Point, Global Material Property Updater, Nav Controller, Wheel Controller, Wheel Hub Controller, Combat System, Data Store, Timeline Sync |
| その他の CCK コンポーネント | Camera Helper: `TakeScreenshot`. Canvas Wrapper: `interactionDistance`, `UpdateColliderForRenderMode`. Input Field Keyboard Handler: `keyboardMode`. Skybox Manipulator: `SkyboxMaterial`, `UseCustomSkyboxMaterial`, `SkyboxMesh`, `UseCustomSkyboxMesh`, `CenterOnEye`, `OriginTransform`, `AlignToWorldSpace`, `LocalPosition`, `LocalRotation`, `LocalScale`. Audio Driver: `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound`. Parameter Stream: `CheckUpdate`. Pickup Object: `Drop`, `ResetLocation`, `ResetFlungStatus`, `IsPickupable`, `SetAutoHold`, `ForceRelease`, `ForcePickup`. Attachment: `Attach`, `DeAttach`. Interactable: `CustomTrigger`, `CustomTriggerAtIndex`, `CancelAllDelays`, `CancelDelayAtIndex`. Variable Buffer: `SetValue`. Object Health: `Respawn`, `Down`, `DealDamageManually`. Game Instance Controller: `EnemyScore`, `JoinTeamAutoBalance`, `LeaveTeam`, `OwnScore`, `StartGame`, `ToggleReady`, `TryJoinTeam`. Gun Controller: `GrantMagazineAmmo`, `GrantReserveAmmo`, `Reload`, `Shoot`, `ShootDown`, `ShootUp`. Video Player: `Next`, `Pause`, `Play`, `Previous`, `SetAudioMode`, `SetNetworkSync`, `SetUrl`. Shared Physics Controller: `SetDefaultUseGravity`, `SetDefaultIsKinematic`, `SetDefaultPlayerCollisionMode`. Leg: `SetUseTargetLocation`. いずれも `enabled` も使用可 |
| ピックアップマーカーと案内板 | Avatar Pickup Marker: `ShowAvatarDetailsPage`, `ChangeAvatar`, `SetGuid`. Spawnable Pickup Marker: `ShowSpawnableDetailsPage`, `SelectSpawnableForSpawn`, `SetGuid`. Content Placard: `SetAvatar`, `SetProp`, `SetWorld`, `SetGroup`, `SetProfile`, `Clear`, およびワールドに限り `PrimaryAction`、`OpenDetails`。いずれも `enabled` を使用可 |
| ワールドのみ | [CVR World](/cck/components/cvr-world): `ApplyMovementSettings`, `SetBaseMovementSpeed`, `SetSprintMultiplier`, `SetStrafeMultiplier`, `SetCrouchMultiplier`, `SetProneMultiplier`, `SetFlyMultiplier`, `SetInAirMovementMultiplier`, `SetJumpHeight`, `SetAirFriction`, `SetGravity`, `SetObjectGravity`, `SetPlayerGravityAlignmentMode`, `SetPlayerGravityCustomAlignmentValue`, `SetPlayerRemotePlayerVisibility`, `SetPlayerPropVisibility`. LTCGI Adapter: `SetGlobalState`, `SetVideoTexture`. Audio Material Parser、Custom Render Texture Updater、Global Shader Updater の `enabled` |
| Realistic Car Controller | `RCC_CarControllerV3`: `enabled`, `CheckGrounded`, `CreateWheelColliders`, `DetachTrailer`, `GearShiftDown`, `GearShiftTo`, `GearShiftUp`, `InitGears`, `KillEngine`, `KillOrStartEngine`, `PreviewSmokeParticle`, `Repair`, `SetCanControl`, `SetExternalControl`, `StartEngine`, `SetBehavior`. `RCC_WheelCollider`: `enabled`, `ApplyBrakeTorque`, `ApplyMotorTorque`, `CreateWheelColliders`, `SetBehavior`. `RCC_Light`, `RCC_Exhaust`: `enabled`, `CreateWheelColliders`, `SetBehavior`. `RCC_TruckTrailer`: `enabled`, `AttachTrailer`, `DetachTrailer`. ダッシュボード関連の型と `RCC_TrailerAttachPoint`: `enabled` |
| WASM（スクリプティング対応ビルドのみ） | `WasmRuntimeBehaviour`: `enabled`, `TriggerScriptEvent`, 型の異なる 5 種類の `TriggerScriptEvent`、5 種類の `_InternalEvent*Arg` セッター（[Unity Events の再接続](/wasm/unity-events-rewiring)を参照） |

Dynamic Bone や Magica Cloth のコンポーネント、`CanvasRenderer`、`PlayerMaterialParser` など、型がリストにあっても許可される呼び出しが一つもないものもあります。TextMeshPro のテキストコンポーネント（`TextMeshPro`、`TextMeshProUGUI`）は呼び出し先にできません。Unity Event で設定できる TextMeshPro のテキストは `TMP_InputField.text` だけです。

## アニメーションイベント [#animation-events]

Animator が使うクリップ内のアニメーションイベントも、同様にフィルタリングされます。次のいずれかの関数名を持つイベントだけが残り、ゲームは Animator と同じゲームオブジェクト上の該当コンポーネントにイベントを渡します。

| コンポーネント | 関数名 |
|-----------|----------------|
| [CVR Attachment](/cck/components/cvr-attachment) | `Attach`, `DeAttach` |
| [CVR Interactable](/cck/components/cvr-interactable) | `CustomTrigger` |
| [CVR Spawnable](/cck/components/cvr-spawnable) | `DestroyProp`, `DestroyThis` |
| [CVR Camera Helper](/cck/components/cvr-camera-helper) | `TakeScreenshot` |
| [CVR Audio Driver](/cck/components/cvr-audio-driver) | `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound` |

## 関連ページ [#related]

実装は `Assembly-CSharp.dll` の `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`、`ComponentRule`、`AllowedIn`、`Removable`、`Limited`、`ContentPermissions`、`ContentFilter`（以上はいずれも `ABI_RC.Core.Util.ContentFiltering` 名前空間）、および `ABI_RC.Core.Util.UnityEventsHelper`、`ABI_RC.Core.Util.AnimationEventsHelper` にあります。個数の制限は[コンテンツの上限](/cck/content-limits)、CCK の各コンポーネントは[コンポーネントリファレンス](/cck/components/)を参照してください。
