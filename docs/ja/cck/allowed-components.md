---
title: "使用可能なコンポーネント"
description: "現在のゲームビルドでアバター、プロップ、ワールドに使用できる Unity、サードパーティー、CCK のコンポーネントと、許可される Unity Event やアニメーションイベントの呼び出し、対象外の処理を解説します。"
tags: [cck, avatars, props, worlds, components, unity-events, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentProfiles (Assembly-CSharp.dll)"
sourceHash: "d5c72fa6b23c"
---

ゲームはコンテンツ種別ごとにコンポーネントの型の許可リストを持ち、リストに含まれないものはコンテンツの読み込み時に破棄します。エディターでは動作するのにゲーム内で消えてしまう場合や、ワールド専用コンポーネントを使ってプロップやアバターを作成しようとしている場合に確認できます。

リストは通常版のビルド 27800784（2026 年 12 月 31 日）から取得したものです。スクリプティング対応ビルドと記載した行は、スクリプティング対応ビルド（public-scripting、ビルド 27800895）に基づきます。[コンポーネントリファレンス](/cck/components/) のコンポーネントごとのバッジも同じリストを参照しています。アバター 1 体につき Audio Source は 100 個までといった上限は、[コンテンツの上限](/cck/content-limits) を参照してください。

## 許可リストの仕組み [#how-the-allow-list-works]

ゲームが受け入れるコンポーネントの型ごとに、1 つのルールがあります。ルールには、その型を保持できるコンテンツの種類（ほかのプレイヤーのアバター、自分のアバター、プロップ、ワールド、メニュー内のアバタープレビュー）、どの閲覧者フィルターのカテゴリで除去されるか、どの個数制限が適用されるかが定められています。ルールがない型は、どのクライアントでも、あらゆるコンテンツの読み込み時に毎回除去されます。

ゲームは各コンポーネントの型が完全に一致するかを確認します。許可対象のコンポーネントから派生したスクリプトも、専用のルールがなければ許可されません。旧式のポインターの派生クラスが個別に記載されているのはこのためです。独自の C# スクリプトにはルールがないので、カスタムの `MonoBehaviour` はすべて除去されます。スクリプティング対応ビルドの WASM スクリプトは例外です。CCK はビルド時に各 `WasmBehaviour` をゲームが許可するコンポーネントに変換します。ただし、アバターやプロップでは表示する側のプレイヤーの Scripts フィルターによって除去される場合があります（[閲覧者フィルターのカテゴリ](#viewer-filter-categories) を参照）。スクリプトが欠落しているコンポーネント（クラスがプロジェクト内に存在しないもの）は処理が省略され、動作しません。

ゲームがコンポーネントを除去すると、同じ GameObject 上で `[RequireComponent]` によってそのコンポーネントを必須としているものも除去されます。許可されない Transform を除去すると、GameObject 全体が子も含めて削除されます。アバターでは `RectTransform` が許可されないため、UI オブジェクトとその配下にあるすべてのオブジェクトが削除されます。

コンテンツのルート自体（アバターの `CVRAvatar` やプロップの `CVRSpawnable`）が除去されることはありません。階層内に 2 つ目の `CVRAvatar` や `CVRSpawnable` があると、ほかのコンポーネントと同様に検査の対象となり、除去されます。

## 除去されたコンポーネントの確認 [#finding-out-what-was-removed]

コンポーネントは通知なしで除去されるため、プレイヤーには何が起きたか分かりません。確認するには Settings を開いて Experimental に移動し、Content Filter の Enable Verbose Logging を有効にします。コンテンツを読み込み（アバターやワールドなら [ローカルテストビルド](/cck/testing-and-performance#testing-local-builds) で十分ですが、Build & Test ではプロップがスポーンしないため、プロップはアップロードしてからスポーンします）、`Player.log`（[ゲームログ](/logs) を参照）で次の行を検索します。

| ログ行 | 意味 |
|----------|---------------|
| `Destroying <Type> on <GameObject>.` | このコンテンツ種別に対するルールがない、閲覧者フィルターや個数制限によって除去された、またはアバターのカメラに Target Texture がないなど、[コンテンツの上限](/cck/content-limits) のルールに違反しています。 |
| `UnityEvent calls without a target are not allowed.` | 永続呼び出しの対象オブジェクトが設定されていないため、無効になりました。 |
| `UnityEvent calls to <Namespace.Type> are not whitelisted.` | 対象の型には許可された呼び出しがありません。 |
| `UnityEvent calls to <Namespace.Type>.<method> are not whitelisted.` | 対象の型は有効ですが、このメソッドまたはセッターは許可されていません。 |
| `UnityEvent calls to <Namespace.Type>.<method> are not whitelisted for <Avatars, Props or Worlds>.` | 呼び出しは許可されていますが、このコンテンツ種別では使用できません。 |
| `UnityEvent calls to objects outside of the content are not allowed.` | 対象がアバター、プロップ、ワールドの外部にあります。 |
| `Error filtering component of type <Type> on GameObject <name>. This component is now being destroyed.` | コンポーネントの検査に失敗したため、安全のためにゲームが除去しました。このログは設定が無効でも記録されます。 |

この設定を有効にすると、読み込まれるすべてのアバター、プロップ、ワールドについて、検査にかかった時間も含めて記録されます。確認が済んだら無効に戻します。

## CCK コンポーネント [#cck-components]

各名前のリンクからコンポーネントのページを開けます。角括弧内は、そのコンポーネントを除去できる閲覧者フィルターのカテゴリです（[閲覧者フィルターのカテゴリ](#viewer-filter-categories) を参照）。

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
| プロップ、ワールド | [CVR Attachment](/cck/components/cvr-attachment), [CVR Canvas Wrapper](/cck/components/cvr-canvas-wrapper), [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), [Damage](/cck/components/damage), [Fluid Volume](/cck/components/fluid-volume) ［流体ボリューム］, [Force Applicator](/cck/components/force-applicator), [CVR Global Material Property Updater](/cck/components/cvr-global-material-property-updater), [Gravity Zone](/cck/components/gravity-zone) ［重力ゾーン］, [CVR Input Field Keyboard Handler](/cck/components/cvr-input-field-keyboard-handler), [CVR Interactable](/cck/components/cvr-interactable), [CVR Nav Controller](/cck/components/cvr-nav-controller), [Object Health](/cck/components/object-health), [Physics Influencer](/cck/components/physics-influencer), [CVR Pickup Object](/cck/components/cvr-pickup-object), [CVR Shared Physics Controller](/cck/components/cvr-shared-physics-controller), [CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger), [CVR Video Player](/cck/components/cvr-video-player) ［動画プレイヤー］, [CVR Wheel Controller](/cck/components/cvr-wheel-controller), [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| ワールドのみ | [CVR Audio Material Parser](/cck/components/cvr-audio-material-parser), [CVR Avatar Pickup Marker](/cck/components/cvr-avatar-pickup-marker), [Combat System](/cck/components/combat-system), [CVR Content Placard](/cck/components/cvr-content-placard), [Control Point](/cck/components/control-point), [CVR Distance LOD](/cck/components/cvr-distance-lod), [Game Instance Controller](/cck/components/game-instance-controller), [CVR GI Material Updater](/cck/components/cvr-gi-material-updater), [CVR Global Shader Updater](/cck/components/cvr-global-shader-updater), [Gun Controller](/cck/components/gun-controller), [CVR Haptic Zone](/cck/components/cvr-haptic-zone), [CVR LTCGI Adapter](/cck/components/cvr-ltcgi-adapter), [CVR Mirror](/cck/components/cvr-mirror), [CVR Object Sync](/cck/components/cvr-object-sync), [CVR Portal Marker](/cck/components/cvr-portal-marker), [Score Board Controller](/cck/components/score-board-controller), [Spawnable Pickup Marker](/cck/components/spawnable-pickup-marker), [CVR Variable Buffer](/cck/components/cvr-variable-buffer), [CVR World](/cck/components/cvr-world) |
| スクリプティング対応ビルドのアバター、プロップ、ワールドのみ | [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) ［スクリプト］、WASM スクリプト（CCK ビルド後の `WasmBehaviour` コンポーネント） ［スクリプト］ |
| 許可対象外 | [CVR Action](/cck/components/cvr-action), [CVR Advanced Avatar Settings Trigger Helper](/cck/components/cvr-advanced-avatar-settings-trigger-helper), [CVR Builder Spawnable](/cck/components/cvr-builder-spawnable), [CVR Object Library](/cck/components/cvr-object-library), [CVR Timeline Sync](/cck/components/cvr-timeline-sync), [CVR Translatable](/cck/components/cvr-translatable), [CVR Warp Point](/cck/components/cvr-warp-point), [CVR World Modifiers](/cck/components/cvr-world-modifiers) |
| エディター専用（CCK のビルド時に除去） | [CCK Build Action](/cck/components/build-action), [CVR Description](/cck/components/cvr-description) |

通常版では Lua と WASM スクリプトのルールがないため、すべてのアバター、プロップ、ワールドから除去されます。動作するのはスクリプティング対応ビルド（public-scripting）のみです。

## Unity コンポーネント [#unity-components]

| 使用可能なコンテンツ | コンポーネント |
|------------|------------|
| アバター、プロップ、ワールド | `Transform`, `Animator`, `AimConstraint`, `LookAtConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint`, `MeshFilter`, `MeshRenderer`, `SkinnedMeshRenderer`, `LineRenderer`, `TrailRenderer`, `LightProbeProxyVolume`, `Skybox` |
| アバター、プロップ、ワールド（閲覧者フィルターの対象） | `Camera` と `Projector` ［カメラ］, `Light` ［ライト］, `AudioSource` ［音声］, `AudioChorusFilter`, `AudioDistortionFilter`, `AudioEchoFilter`, `AudioHighPassFilter`, `AudioLowPassFilter`, `AudioReverbFilter` ［音声フィルター］, `ParticleSystem`, `ParticleSystemRenderer`, `ParticleSystemForceField` ［パーティクル］, `BoxCollider`, `CapsuleCollider`, `MeshCollider`, `SphereCollider` ［コライダー］ |
| アバター、プロップ、ワールド（物理演算） | `Rigidbody`, `WheelCollider`, `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `ConstantForce` |
| プロップ、ワールド | `RectTransform`, `WindZone` ［風ゾーン］, `NavMeshAgent`, `NavMeshObstacle`, `OffMeshLink` |
| プロップ、ワールド（UI） | `Canvas`, `CanvasGroup`, `CanvasRenderer`, `GraphicRaycaster`, `Button`, `Dropdown`, `Image`, `RawImage`, `InputField`, `Text`, `Toggle`, `Slider`, `Scrollbar`, `ScrollRect`, `Mask`, `RectMask2D`, `LayoutElement`, `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `ContentSizeFitter`, `TextMeshPro`, `TextMeshProUGUI`, `TMP_Dropdown`, `TMP_InputField`, `MPImage` (Modern Procedural UI Kit) |
| ワールドのみ（描画） | `BillboardRenderer`, `FlareLayer`, `LensFlare`, `LightProbeGroup`, `LODGroup`, `OcclusionArea`, `OcclusionPortal`, `ReflectionProbe`, `SortingGroup`, `SpriteMask`, `SpriteRenderer`, `SpriteShapeRenderer`, `TextMesh`, `Grid`, `Tilemap`, `TilemapRenderer`, `PostProcessLayer`, `PostProcessVolume`, `VideoPlayer` |
| ワールドのみ（音声と物理演算） | `AudioReverbZone`, `ArticulationBody`, `CharacterController`, `Cloth`, `Terrain`, `TerrainCollider`, `Tree`、およびすべての 2D 物理演算の型：`Rigidbody2D`, `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `CustomCollider2D`, `EdgeCollider2D`, `PolygonCollider2D`, `TilemapCollider2D`, `ConstantForce2D`, `AreaEffector2D`, `BuoyancyEffector2D`, `PlatformEffector2D`, `PointEffector2D`, `SurfaceEffector2D`, `DistanceJoint2D`, `FixedJoint2D`, `FrictionJoint2D`, `HingeJoint2D`, `RelativeJoint2D`, `SliderJoint2D`, `SpringJoint2D`, `TargetJoint2D`, `WheelJoint2D` |
| ワールドのみ（ナビゲーション） | `NavMeshLink`, `NavMeshModifier`, `NavMeshModifierVolume`, `NavMeshSurface` |
| ワールドのみ（UI） | `AspectRatioFitter`, `CanvasScaler`, `EventTrigger`, `GridLayoutGroup`, `Outline`, `Shadow`, `PositionAsUV1`, `Selectable`, `ToggleGroup`, `PhysicsRaycaster`, `Physics2DRaycaster`, `PanelEventHandler`, `PanelRaycaster`, `SVGImage`, `MPImageBasic`, `TextContainer`, `TMP_ScrollbarEventHandler`, `TMP_SelectionCaret`, `TMP_SpriteAnimator`, `TMP_SubMesh`、`TMP_SubMeshUI` |

プロップでは `Canvas` を World Space に設定する必要があり、アバターとプロップでは `Camera` に Target Texture が必要です。詳細は [コンテンツの上限](/cck/content-limits) を参照してください。

## サードパーティーのコンポーネント [#third-party-components]

| パッケージ | アバター、プロップ、ワールド | プロップ、ワールド | ワールドのみ |
|---------|------------------------|---------------|-------------|
| Dynamic Bone | `DynamicBone` ［ボーンの揺れもの］, `DynamicBoneCollider`, `DynamicBonePlaneCollider` ［揺れもの用コライダー］ | | |
| Magica Cloth 1 と 2 | `MagicaCloth` ［クロスの種類に応じてボーンまたはメッシュの揺れもの］, `MagicaBoneCloth`, `MagicaBoneSpring` ［ボーンの揺れもの］, `MagicaMeshCloth` ［メッシュの揺れもの］, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` ［ボーンとメッシュの揺れものの両方］, `MagicaCapsuleCollider`, `MagicaPlaneCollider`, `MagicaSphereCollider` ［揺れもの用コライダー］ | `MagicaWindZone` ［風ゾーン］ | `MagicaAreaWind`, `MagicaDirectionalWind`, `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` |
| Final IK | `AimIK`, `BipedIK`, `CCDIK`, `FABRIK`, `FABRIKRoot`, `FullBodyBipedIK`, `GrounderBipedIK`, `GrounderIK`, `IKExecutionOrder`, `LimbIK`, `LookAtIK`, `RotationLimitAngle`, `RotationLimitHinge`, `RotationLimitPolygonal`, `RotationLimitSpline`, `TwistRelaxer`, `VRIK` | | `AimController`, `AimIKJ`, `AimPoser`, `Amplifier`, `ArmIK`, `BodyTilt`, `CCDIKJ`, `EditorIK`, `FBBIKArmBending`, `FBBIKHeadEffector`, `FingerRig`, `GenericPoser`, `GrounderFBBIK`, `GrounderQuadruped`, `GrounderVRIK`, `HandPoser`, `HitReaction`, `HitReactionVRIK`, `IKJBoneParams`, `Inertia`, `InteractionObject`, `InteractionSystem`, `InteractionTarget`, `InteractionTrigger`, `LegIK`, `LookAtController`, `OffsetPose`, `PenetrationAvoidance`, `RagdollUtility`, `Recoil`, `ShoulderRotator`, `TrigonometricIK`, `VRIKLODController`, `VRIKRootController` |
| Steam Audio | `SteamAudioSource` ［音声フィルター］ | | `SteamAudioAmbisonicSource`, `SteamAudioBakedListener`, `SteamAudioBakedSource`, `SteamAudioDynamicObject`, `SteamAudioGeometry`, `SteamAudioListener`, `SteamAudioProbeBatch`, `SteamAudioStaticMesh` |
| Realistic Car Controller | | `RCC_CarControllerV3`, `RCC_DashboardInputs`, `RCC_DashboardObjects`, `RCC_Exhaust`, `RCC_Light`, `RCC_SuspensionArm`, `RCC_TrailerAttachPoint`, `RCC_TruckTrailer`, `RCC_UIDashboardObjects`, `RCC_WheelCollider` | リストにあるその他すべての `RCC_` 型（AI、ウェイポイント、ダッシュボードの表示やボタン、スリップ痕、ステーション、テレポーターなど） |
| Vegetation Studio Pro | | | `VegetationSystemPro`, `VegetationStudioManager`, `ColliderSystemPro`, `BiomeMaskArea`, `PersistentVegetationStorage`, `RuntimePrefabSpawner`, `RuntimeObjectInfo`, `VegetationItemInstanceInfo`、`UnityTerrain` |
| 環境用パッケージ | | | Azure Sky (`Azure*` コントローラーと `AzureWeatherZone`), AQUAS (`AQUAS_Camera`, `AQUAS_Caustics`, `AQUAS_Container`, `AQUAS_Reflection`, `AQUAS_ReflectNot`、`AQUAS_UnderwaterParameters`), The Vegetation Engine (`TVEManager` と 8 種類の `TVEGlobal*` 型) |

2026.6.0 以降、ワールドで保持される Vegetation Studio Pro、AQUAS、The Vegetation Engine の型は表に記載したものだけです。それ以外の Vegetation Studio Pro の型にはルールがなく、`TerrainSystemPro`、`QualityManager`、`WindController` やマスク、接触反応、メッシュ地形、ベイク用の型もワールドの読み込み時に除去されます。AQUAS ではほかの型がなくなったことで浮力、波紋、泡、投影グリッド、水中エフェクトが動作しなくなり、The Vegetation Engine では `TVEElement` と `TVEPrefab` が失われます。削除された AQUAS の型と `MapMagicInfiniteTerrain` はゲーム自体に存在しなくなったため、使用し続けているワールドではスクリプトが欠落し、動作しません。

Magica Cloth 2 のカテゴリはクロスの種類によって決まります。Bone Cloth と Bone Spring はボーンの揺れもの、Mesh Cloth はメッシュの揺れものに分類されます。

Cinemachine（`GroupWeightManipulator` を含む）、Gaia と Procedural Worlds、Beautify、Dynamic Fog and Mist、Volumetric Fog and Mist は現在のビルドにルールがありません。2026.6.0 以降は Vegetation Studio Pro、AQUAS、The Vegetation Engine の大半も同様で、リストにないほかの型と同じくワールドから除去されます。また、プレイヤーのカメラはワールドの参照カメラに設定された Beautify の設定を引き継がなくなりました。

## 閲覧者フィルターのカテゴリ [#viewer-filter-categories]

各プレイヤーは、アバターやプロップから除去するカテゴリをフレンドとそれ以外に分けて設定できます。Settings の Content Filters タブにはアバター用とプロップ用のリストが 1 つずつあります。ワールドにはこのフィルターが適用されません。アバターを強制表示すると（Quick Menu のプレイヤーリストにある Avatar Visibility の Force Show）、カメラ、ライト、ボーンの揺れもの、メッシュの揺れもの、揺れもの用コライダー、スクリプトのカテゴリは適用されなくなります。プロップを強制表示しても、いずれのカテゴリも解除されません。

| カテゴリ | メニューの設定 | 除去対象 |
|----------|--------------|-----------------|
| 音声 | Loud Audio | 音量にかかわらず、すべての `AudioSource` と [CVR Particle Sound](/cck/components/cvr-particle-sound) を除去します。このカテゴリがフィルター対象の場合、音声フィルターも除去されます。 |
| 音声フィルター | Audio Filters | Unity の 6 種類の音声フィルターと `SteamAudioSource`。 |
| 長距離音声 | Long Range Audio | 除去されるコンポーネントはありません。代わりに、アバターとプロップのオーディオソースやパーティクル音声はゲームの空間音響処理で短距離用として扱われます（[コンテンツフィルター](/cck/content-filtering#audio) を参照）。 |
| パーティクル | Particle Systems | パーティクルシステムと、そのレンダラー、フォースフィールド。 |
| カメラ | Cameras | `Camera`、`Projector`、上表でカメラと記載したレンダーテクスチャ関連のコンポーネント。 |
| ライト | Lights | `Light` とパーティクルシステムの Lights モジュール。 |
| コライダー | Collider/Trigger（プロップでは Prop Animator Triggers Interaction 内） | Box、Capsule、Mesh、Sphere の各コライダーと、アバターの場合は Wheel Collider も除去します。 |
| ボーンの揺れもの | Bone Dynamics | Dynamic Bone と Magica Cloth のボーンクロス、ボーンスプリング。 |
| メッシュの揺れもの | Cloth Dynamics | Magica Cloth のメッシュクロス。Magica Cloth 1 のメッシュスプリング、レンダーデフォーマー、仮想デフォーマーは、このカテゴリとボーンの揺れものの両方がフィルター対象の場合にだけ除去されます。 |
| 揺れもの用コライダー | Dynamics Colliders | Dynamic Bone と Magica Cloth のコライダー。 |
| 移動親 | Enable Movement Parent（Interactions タブ） | [CVR Movement Parent](/cck/components/cvr-movement-parent)。 |
| 動画プレイヤー、風ゾーン、流体ボリューム、重力ゾーン | Video Players, Wind Zones, Fluid Volumes, Gravity Zones | プロップにある該当コンポーネントです。これらのカテゴリはプロップにのみ存在します。 |
| スクリプト | Scripts | Lua スクリプトは残りますが、起動されません。スクリプティング対応ビルドでは WASM スクリプトが除去されるため、そのプレイヤーのクライアントにあるコピーには一切存在しません。 |
| カスタムシェーダー | Custom Shaders | マテリアルのシェーダーが置き換わります。コンポーネントは除去されません。 |

既定の設定と Interactions タブの衝突設定は [コンテンツフィルター](/cck/content-filtering#filter-settings) を参照してください。

## Unity Event の対象 [#unity-event-targets]

コンテンツの読み込み時に、次のコンポーネントの UnityEvent に登録した永続呼び出しが検査されます。[CVR Attachment](/cck/components/cvr-attachment)、[CVR Interactable](/cck/components/cvr-interactable)（Method Call 操作と座席イベント）、[CVR Snapping Point](/cck/components/cvr-snapping-point)、[CVR Video Player](/cck/components/cvr-video-player)、[Combat System](/cck/components/combat-system)、[Game Instance Controller](/cck/components/game-instance-controller)、[Object Health](/cck/components/object-health)、uGUI と TextMeshPro のコントロール、`MPImage`、`SVGImage`、`EventTrigger`、`MagicaAvatar`、`MagicaPhysicsManager`、`RCC_UIDashboardObjects`、Final IK の `InteractionObject` と `VRIK` の足音イベント、`AzureTimeController` です。

呼び出しが残るには、対象が設定され、その正確な型とメソッドが下表で該当コンテンツ種別に対して許可されており、対象オブジェクトが同じアバター、プロップ、ワールド内にある必要があります。条件を満たさない呼び出しは削除されず、呼び出しの状態が Off に設定されます。詳細ログには理由が記録されます（[除去されたコンポーネントの確認](#finding-out-what-was-removed) を参照）。下表のプロパティはすべてセッターで、Unity Event のドロップダウンにもそのように表示されます。Rigidbody の旧名称は読み込み時に更新され、`drag` は `linearDamping` に、`angularDrag` は `angularDamping` に、GameObject の `active` セッターは `SetActive` に置き換わります。

| 対象 | 許可される呼び出し |
|--------|---------------|
| `GameObject` | `SetActive`, `active`; `name` はワールドのみ |
| `Transform`, `RectTransform` | `LookAt`, `SetAsFirstSibling`, `SetAsLastSibling`, `SetSiblingIndex`; `SetParent` はワールドのみ |
| `Animator` | `applyRootMotion`, `enabled`, `feetPivotActive`, `playbackTime`, `speed`, `stabilizeFeet`, `Play`, `PlayInFixedTime`, `ResetTrigger`, `SetTrigger`, `StartPlayback`, `StopPlayback`, `Update`, `WriteDefaultValues` |
| `AudioSource` | `bypassEffects`, `bypassListenerEffects`, `bypassReverbZones`, `clip`, `dopplerLevel`, `enabled`, `ignoreListenerPause`, `ignoreListenerVolume`, `loop`, `maxDistance`, `minDistance`, `mute`, `panStereo`, `pitch`, `playOnAwake`, `reverbZoneMix`, `spatialBlend`, `spatializePostEffects`, `spread`, `time`, `timeSamples`, `volume`, `Pause`, `Play`, `PlayDelayed`, `PlayOneShot`, `Stop`, `UnPause`; `spatialize` はワールドのみ。`priority` はどのコンテンツからも設定できません |
| `ParticleSystem` | `time`, `useAutoRandomSeed`, `Clear`, `Emit`, `Pause`, `Play`, `Simulate`, `Stop`, `TriggerSubEmitter` |
| `ParticleSystemRenderer` | `allowOcclusionWhenDynamic`, `allowRoll`, `cameraVelocityScale`, `enabled`, `lengthScale`, `material`, `maxParticleSize`, `mesh`, `minParticleSize`, `normalDirection`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `shadowBias`, `sharedMaterial`, `velocityScale` |
| `ParticleSystemForceField` | `endRange`, `gravityFocus`, `length`, `multiplyDragByParticleSize`, `multiplyDragByParticleVelocity`, `startRange`, `vectorField` |
| `MeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `material`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `sharedMaterial` |
| `SkinnedMeshRenderer` | `allowOcclusionWhenDynamic`, `enabled`, `lightProbeProxyVolumeOverride`, `probeAnchor`, `receiveShadows`, `rendererPriority`, `rootBone`, `sharedMaterial`, `sharedMesh`, `skinnedMotionVectors`, `updateWhenOffscreen` |
| `LineRenderer` | `enabled`, `endWidth`, `loop`, `material`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `useWorldSpace`, `widthMultiplier`, `Simplify` |
| `TrailRenderer` | `allowOcclusionWhenDynamic`, `autodestruct`, `emitting`, `enabled`, `endWidth`, `material`, `minVertexDistance`, `probeAnchor`, `receiveShadows`, `sharedMaterial`, `startWidth`, `time`, `widthMultiplier`, `Clear` |
| `MeshFilter`, `LightProbeProxyVolume`, `ConstantForce` | MeshFilter は `mesh`、`sharedMesh`。ほかの 2 つは `enabled` |
| Box、Sphere、Capsule、Mesh の各コライダー | `enabled`, `isTrigger`, `material`, `sharedMaterial`、加えて `radius` （Sphere、Capsule）、 `height` と `direction`（Capsule）、`convex`（Mesh） |
| `WheelCollider` | `brakeTorque`, `enabled`, `forceAppPointDistance`, `isTrigger`, `mass`, `material`, `motorTorque`, `radius`, `sharedMaterial`, `sprungMass`, `steerAngle`, `suspensionDistance`, `wheelDampingRate`, `ResetSprungMasses` |
| `Rigidbody` | `angularDamping`, `detectCollisions`, `linearDamping`, `freezeRotation`, `isKinematic`, `mass`, `maxAngularVelocity`, `maxDepenetrationVelocity`, `sleepThreshold`, `solverIterations`, `solverVelocityIterations`, `useGravity`, `ResetCenterOfMass`, `ResetInertiaTensor`, `SetDensity`, `Sleep`, `WakeUp` |
| Fixed、Hinge、Spring、Configurable、Character の各 Joint | `autoConfigureConnectedAnchor`, `breakForce`, `breakTorque`, `connectedBody`, `connectedMassScale`, `enableCollision`, `enablePreprocessing`, `massScale`、加えて `connectedAnchor` （Fixed）、 `useLimits`, `useMotor`, `useSpring` （Hinge）、 `damper`, `maxDistance`, `minDistance`, `spring`, `tolerance` （Spring）、 `configuredInWorldSpace`, `projectionAngle`, `projectionDistance`, `swapBodies` （Configurable）、 `enableProjection`, `projectionAngle`, `projectionDistance` （Character） |
| `Cloth` | `bendingStiffness`, `collisionMassScale`, `damping`, `enableContinuousCollision`, `enabled`, `friction`, `selfCollisionDistance`, `selfCollisionStiffness`, `sleepThreshold`, `stiffnessFrequency`, `useGravity`, `useTethers`, `useVirtualParticles`, `worldAccelerationScale`, `worldVelocityScale`, `ClearTransformMotion`, `SetEnabledFading` |
| `Terrain` | 29 個のセッター： `enabled`, `detailObjectDensity`, `detailObjectDistance`, `drawInstanced`, `drawTreesAndFoliage`, `treeBillboardDistance`, `treeDistance`, `terrainData`, `treeCrossFadeLength`, `treeMaximumFullLODCount`, `heightmapPixelError`, `heightmapMaximumLOD`, `basemapDistance`, `lightmapIndex`, `realtimeLightmapIndex`, `lightmapScaleOffset`, `realtimeLightmapScaleOffset`, `shadowCastingMode`, `reflectionProbeUsage`, `materialTemplate`, `drawHeightmap`, `allowAutoConnect`, `groupingID`, `patchBoundsMultiplier`, `treeLODBiasMultiplier`, `collectDetailPatches`, `editorRenderFlags`, `preserveTreePrototypeLayers`, `renderingLayerMask` |
| 6 種類の Constraint | `constraintActive`, `enabled`, `locked`, `weight`, `RemoveSource`、加えて `worldUpObject` （Aim、Look At）、`roll`, `useUpObject` （Look At） |
| `NavMeshAgent` | `acceleration`, `agentTypeID`, `angularSpeed`, `areaMask`, `autoBraking`, `autoRepath`, `avoidancePriority`, `baseOffset`, `enabled`, `height`, `isStopped`, `radius`, `speed`, `stoppingDistance`, `updatePosition`, `updateRotation`, `updateUpAxis`, `ResetPath` |
| Final IK | `LookAtIK`, `CCDIK`, `LimbIK`, `FullBodyBipedIK`, `FABRIK`, `FABRIKRoot`: `enabled`, `Disable`, `UpdateSolverExternal`。`VRIK` ではさらに `AutoDetectReferences`, `GuessHandOrientations`。`BipedIK`: `enabled`, `Disable`, `InitiateBipedIK`, `SetSpineWeight`, `SetToDefaults`, `UpdateBipedIK`, `UpdateSolverExternal`。`GrounderIK`, `GrounderBipedIK`: `enabled`, `ResetPosition`。回転制限用コンポーネント： `enabled`, `Disable`, および `SetDefaultLocalRotation`（RotationLimitPolygonal を除く）. `TwistRelaxer`: `enabled` |
| `Image` | `alphaHitTestMinimumThreshold`, `enabled`, `fillAmount`, `fillCenter`, `fillClockwise`, `fillOrigin`, `isMaskingGraphic`, `maskable`, `material`, `overrideSprite`, `pixelsPerUnitMultiplier`, `preserveAspect`, `raycastTarget`, `sprite`, `useSpriteMesh`, `CalculateLayoutInputHorizontal`, `CalculateLayoutInputVertical`, `DisableSpriteOptimizations`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetLayoutDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Text` | `alignByGeometry`, `enabled`, `font`, `fontSize`, `isMaskingGraphic`, `lineSpacing`, `maskable`, `material`, `raycastTarget`, `resizeTextForBestFit`, `resizeTextMaxSize`, `resizeTextMinSize`, `supportRichText`, `text`, および `Image` と共通のレイアウトや更新フラグのメソッド（`DisableSpriteOptimizations` を除く） |
| `RawImage` | `enabled`, `isMaskingGraphic`, `maskable`, `material`, `raycastTarget`, `texture`, `RecalculateClipping`, `RecalculateMasking`, `SetAllDirty`, `SetMaterialDirty`, `SetNativeSize`, `SetVerticesDirty` |
| `Canvas`, `GraphicRaycaster`, `CanvasGroup` | Canvas: `enabled`, `normalizedSortingGridSize`, `overridePixelPerfect`, `overrideSorting`, `pixelPerfect`, `planeDistance`, `referencePixelsPerUnit`, `scaleFactor`。Raycaster: `enabled`, `ignoreReversedGraphics`, `blockingObjects`, `blockingMask`。CanvasGroup（プロップとワールドのみ）： `enabled`, `alpha`, `interactable`, `blocksRaycasts` |
| `Button`, `Toggle`, `Dropdown` | Button: `enabled`, `image`, `interactable`, `targetGraphic`。Toggle ではさらに `group`, `isOn`, `SetIsOnWithoutNotify`。Dropdown: `alphaFadeSpeed`, `captionImage`, `captionText`, `enabled`, `image`, `interactable`, `itemImage`, `itemText`, `targetGraphic`, `value`, `Hide`, `RefreshShownValue`, `SetValueWithoutNotify`, `Show` |
| レイアウト | `ContentSizeFitter`: `enabled`, `SetLayoutHorizontal`, `SetLayoutVertical`。`HorizontalLayoutGroup`, `VerticalLayoutGroup`: `childControl`、`childForceExpand`、`childScale` の 6 個のセッター、 `enabled`, `spacing`、および 4 個のレイアウト用メソッド |
| `TMP_InputField` | `enabled`, `text`, `SetTextWithoutNotify`, `ForceLabelUpdate`, `MoveTextEnd`, `MoveTextStart` |
| `enabled` のみ許可される CCK コンポーネント | Animator Driver, Material Driver, Material Updater, Movement Parent, Face Tracking, Particle Sound, Distance Constrain, Haptic Area Chest, すべてのポインターとトリガーのコンポーネント, Spawnable, Snapping Point, Global Material Property Updater, Nav Controller, Wheel Controller, Wheel Hub Controller, Combat System, Data Store, Timeline Sync |
| その他の CCK コンポーネント | Camera Helper: `TakeScreenshot`。Canvas Wrapper: `interactionDistance`, `UpdateColliderForRenderMode`。Input Field Keyboard Handler: `keyboardMode`。Skybox Manipulator: `SkyboxMaterial`, `UseCustomSkyboxMaterial`, `SkyboxMesh`, `UseCustomSkyboxMesh`, `CenterOnEye`, `OriginTransform`, `AlignToWorldSpace`, `LocalPosition`, `LocalRotation`, `LocalScale`。Audio Driver: `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound`。Parameter Stream: `CheckUpdate`。Pickup Object: `Drop`, `ResetLocation`, `ResetFlungStatus`, `IsPickupable`, `SetAutoHold`, `ForceRelease`, `ForcePickup`。Attachment: `Attach`, `DeAttach`。Interactable: `CustomTrigger`, `CustomTriggerAtIndex`, `CancelAllDelays`, `CancelDelayAtIndex`。Variable Buffer: `SetValue`。Object Health: `Respawn`, `Down`, `DealDamageManually`。Game Instance Controller: `EnemyScore`, `JoinTeamAutoBalance`, `LeaveTeam`, `OwnScore`, `StartGame`, `ToggleReady`, `TryJoinTeam`。Gun Controller: `GrantMagazineAmmo`, `GrantReserveAmmo`, `Reload`, `Shoot`, `ShootDown`, `ShootUp`。Video Player: `Next`, `Pause`, `Play`, `Previous`, `SetAudioMode`, `SetNetworkSync`, `SetUrl`。Shared Physics Controller: `SetDefaultUseGravity`, `SetDefaultIsKinematic`, `SetDefaultPlayerCollisionMode`。Leg: `SetUseTargetLocation`。これらはすべて `enabled` も設定できます |
| Pickup Marker と Content Placard | Avatar Pickup Marker: `ShowAvatarDetailsPage`, `ChangeAvatar`, `SetGuid`。Spawnable Pickup Marker: `ShowSpawnableDetailsPage`, `SelectSpawnableForSpawn`, `SetGuid`。Content Placard: `SetAvatar`, `SetProp`, `SetWorld`, `SetGroup`, `SetProfile`, `Clear`, ワールドではさらに `PrimaryAction`、`OpenDetails`。すべて `enabled` も設定できます |
| ワールドのみ | [CVR World](/cck/components/cvr-world): `ApplyMovementSettings`, `SetBaseMovementSpeed`, `SetSprintMultiplier`, `SetStrafeMultiplier`, `SetCrouchMultiplier`, `SetProneMultiplier`, `SetFlyMultiplier`, `SetInAirMovementMultiplier`, `SetJumpHeight`, `SetAirFriction`, `SetGravity`, `SetObjectGravity`, `SetPlayerGravityAlignmentMode`, `SetPlayerGravityCustomAlignmentValue`, `SetPlayerRemotePlayerVisibility`, `SetPlayerPropVisibility`。LTCGI Adapter: `SetGlobalState`, `SetVideoTexture`。Audio Material Parser、Custom Render Texture Updater、Global Shader Updater の `enabled` |
| Realistic Car Controller | `RCC_CarControllerV3`: `enabled`, `CheckGrounded`, `CreateWheelColliders`, `DetachTrailer`, `GearShiftDown`, `GearShiftTo`, `GearShiftUp`, `InitGears`, `KillEngine`, `KillOrStartEngine`, `PreviewSmokeParticle`, `Repair`, `SetCanControl`, `SetExternalControl`, `StartEngine`, `SetBehavior`。`RCC_WheelCollider`: `enabled`, `ApplyBrakeTorque`, `ApplyMotorTorque`, `CreateWheelColliders`, `SetBehavior`。`RCC_Light`, `RCC_Exhaust`: `enabled`, `CreateWheelColliders`, `SetBehavior`。`RCC_TruckTrailer`: `enabled`, `AttachTrailer`, `DetachTrailer`。ダッシュボード関連の型と `RCC_TrailerAttachPoint`： `enabled` |
| 独自の WASM スクリプト（スクリプティング対応ビルドのみ） | `public` メソッドの呼び出し。`WasmBehaviour` 内のメソッドに `[ExternallyVisible]` が付き、引数なし、または引数が `int`、`float`、`string`、`bool`、`UnityEngine.Object` のいずれか 1 つである場合に限ります。CCK はビルド時に各呼び出しをゲームが許可する形式に変換します（[UnityEvent の参照先の付け替え](/wasm/unity-events-rewiring) を参照）。`enabled` も引き続き設定できます。 |

許可リストにあっても、呼び出しが一切許可されていない型があります。Dynamic Bone や Magica Cloth のコンポーネント、`CanvasRenderer`、`PlayerMaterialParser` などです。TextMeshPro のテキストコンポーネント（`TextMeshPro`、`TextMeshProUGUI`）は対象外のため、Unity Event からテキストを設定できません。この方法で設定できる TextMeshPro のテキストは `TMP_InputField.text` だけです。

## アニメーションイベント [#animation-events]

Animator で使うクリップ内のアニメーションイベントは、コンテンツの読み込み時にフィルターを通ります。関数名が次のいずれかに一致するイベントだけが残り、Animator と同じ GameObject にある対応するコンポーネントで実行されます。それ以外のイベントはクリップから除去されるため、独自のスクリプトはアニメーションイベントから呼び出せません。スクリプティング対応ビルドの WASM スクリプトも同様で、Unity Event から呼び出します。

| コンポーネント | 関数名 |
|-----------|----------------|
| [CVR Attachment](/cck/components/cvr-attachment) | `Attach`, `DeAttach` |
| [CVR Interactable](/cck/components/cvr-interactable) | `CustomTrigger` |
| [CVR Spawnable](/cck/components/cvr-spawnable) | `DestroyProp`, `DestroyThis` |
| [CVR Camera Helper](/cck/components/cvr-camera-helper) | `TakeScreenshot` |
| [CVR Audio Driver](/cck/components/cvr-audio-driver) | `SetAudioClip`, `PlaySound`, `PlayNext`, `PlayPrev`, `SelectRandomSound` |

## 関連ページ [#related]

個数の上限は [コンテンツの上限](/cck/content-limits)、プレイヤーのフィルター設定と読み込み時のその他の処理は [コンテンツフィルター](/cck/content-filtering)、各 CCK コンポーネントの詳細は [コンポーネントリファレンス](/cck/components/) を参照してください。
