---
title: "UnityEngine のバインディング"
description: "ChilloutVR の Lua から UnityEngine、UnityEngine.AI、UnityEngine.UI の各モジュールを通じて利用できる Unity の型。"
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

シーン内でスクリプトが行う処理の大半は、次の 3 つのモジュールを使います。`require("UnityEngine")` は基本的な Unity の型（数学演算の構造体、GameObject、レンダリング、アニメーション、物理演算、オーディオ、パーティクル）、`require("UnityEngine.AI")` はナビゲーション用の型、`require("UnityEngine.UI")` は uGUI コンポーネントを提供します。メンバー名は Unity と同じなので、具体的な動作は Unity の公式ドキュメントで確認できます。アクセス可能なオブジェクトならどれでもメンバーを読み取れますが、セッターや状態を変更する大半のメソッドは、スクリプトが属するコンテンツ内のオブジェクトでのみ動作します（例外は[実行コンテキストと権限](./context-and-permissions#reading-and-changing-objects)を参照）。

Unity の各型で利用できるメンバーは一部に限られます。表には通常のスクリプトでよく使うメンバーを掲載しています。すべてのオーバーロードを列挙しているわけではありません。利用できないメンバーを使うとエラーになります。ゲームは Unity 6 で動作しているため、Lua でも `Rigidbody.linearVelocity`、`linearDamping`、`angularDamping` などの Unity 6 の名称を使用できます（旧名称の `velocity`、`drag`、`angularDrag` も別名として引き続き使えます）。`GetEntityId` や `Time.timeAsRational` などの新しいメンバーも利用できます。値や演算子、コンストラクターの扱い方は[バインディング一覧](./bindings)、アクセス制限は[実行コンテキストと権限](./context-and-permissions)で説明しています。

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

最も規模の大きいモジュールなので、表ではメンバーを一つずつ列挙する代わりに各型の概要を示します。`Mesh`、`MeshFilter`、`CharacterController`、`RenderSettings` の 4 種類はワールドスクリプト専用です。アバタースクリプトやプロップスクリプトでは、これらの型を使うと必ずエラーになります。

### 数学と幾何の基本型（構造体） [#core-math--geometry-structs]

これらは値型で、読み取ると値のコピーが得られます。`UnityEngine.Vector3(x, y, z)` のように型を呼び出すか、`UnityEngine.NewVector3(x, y, z)` や `UnityEngine.NewQuaternion(x, y, z, w)` などの対応する関数で作成します。

| 型 | メンバー |
| --- | --- |
| `Vector2` | `x`、`y` のほか、算術演算、内積、線形補間、大きさを扱えます。 |
| `Vector2Int` | 整数成分の 2 次元ベクトルです。 |
| `Vector3` | `x`、`y`、`z` のほか、ベクトル演算全般を利用できます（`Cross`、`Dot`、`Lerp`、`Slerp`、`Project`、`Reflect`、`Distance`、`magnitude`、`normalized`）。 |
| `Vector3Int` | 整数成分の 3 次元ベクトルです。 |
| `Vector4` | `x`、`y`、`z`、`w` のほか、線形補間、射影、内積、距離を扱えます。 |
| `Quaternion` | `x`、`y`、`z`、`w`、`Euler`、`AngleAxis`、`LookRotation`、`Slerp`、`Inverse`、`RotateTowards`。 |
| `Matrix4x4` | 4×4 行列の基本操作を扱います。 |
| `Color` | `r`、`g`、`b`、`a`、`Lerp`、`HSVToRGB`、`RGBToHSV`。 |
| `Color32` | 各カラーチャンネルが 1 バイトの色を表します。 |
| `Rect` | `x`、`y`、`width`、`height`、`Contains`、`Overlaps`。 |
| `RectInt` | 整数座標の矩形です。 |
| `RectOffset` | 左右と上下の余白を保持します。 |
| `Bounds` | 軸平行境界ボックスです。`center`、`extents`、`size`、`Contains`、`Encapsulate`、`Expand`、`Intersects`、`SqrDistance` を利用できます。 |
| `BoundsInt` | 整数座標の軸平行境界ボックスです。 |
| `BoneWeight` | スキンメッシュのボーンごとのウェイトをまとめたタプルです。 |
| `BoundingSphere` | 中心と半径を表します。 |
| `RaycastHit`、`RaycastHit2D` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`textureCoord`。 |
| `ContactPoint` | 衝突時の接触点です（`point`、`normal`、`separation`、`thisCollider`、`otherCollider`）。 |
| `ConstraintSource` | `sourceTransform`、`weight`。 |
| `JointDrive`、`JointLimits`、`JointMotor`、`JointSpring`、`SoftJointLimit`、`SoftJointLimitSpring` | 物理ジョイントのパラメーターを表す構造体です。 |
| `ArticulationDrive` | 多関節機構のドライブパラメーターを扱います。 |
| `SphericalHarmonicsL2` | 環境光プローブの係数です。 |
| `WheelHit` | 車輪のコライダーと地面の接触情報です。 |
| `LayerMask` | レイヤーのビットマスクを扱うヘルパーです。 |

### 静的ヘルパー [#static-helpers]

モジュールのシングルトンから利用します。たとえば `UnityEngine.Mathf.Sin(x)` のように呼び出します。

| 型 | メンバー |
| --- | --- |
| `Mathf` | Unity の `Mathf` を構成する静的メンバーをすべて利用できます。`Sin`、`Cos`、`Lerp`、`Clamp`、`PerlinNoise`、`Approximately` などです。 |
| `Time` | `time`、`deltaTime`、`fixedDeltaTime`、`timeScale`、`frameCount`。 |
| `Random` | `value`、`Range`、`insideUnitSphere`、`onUnitSphere`、`rotation`。 |
| `Physics` | `Raycast`、`SphereCast`、`BoxCast`、`Linecast`、`OverlapSphere`、`CheckSphere`、`gravity`、`AllLayers` を利用できます。`IgnoreLayerCollision` はワールドスクリプト専用です。位置と方向を指定して `Raycast` を呼び出す場合、引数は `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` で、ヒットしたかどうかを示すフラグと `RaycastHit` が返ります。 |
| `Graphics` | ブリットや描画用のヘルパーです。 |
| `ColorUtility` | `TryParseHtmlString`、`ToHtmlStringRGB`。 |
| `AnimatorUtility` | ヒューマノイドの Transform の最適化や最適化の解除に使います。 |
| `AudioRenderer`、`AudioSettings` | 再生設定を扱います。 |
| `RenderSettings` | ワールドスクリプト専用です。`skybox`、環境光（`ambientLight`、`ambientMode` など）、フォグ（`fog`、`fogColor`、`fogDensity` など）を扱えます。 |
| `Compass` | モバイル端末用のコンパスです。Lua に公開されていますが、デスクトップでは機能しない場合があります。 |

### GameObject の階層、コンポーネント、Transform [#gameobject-tree-components-transforms]

| 型 | 主なメンバー |
| --- | --- |
| `UnityEngine.Object` | すべての Unity オブジェクトの基底型です。`name`、`GetInstanceID`、`GetEntityId`、`ToString`、等値比較を利用できます。`Destroy` は利用できないため、オブジェクトを非表示にするには `SetActive(false)` を使います。 |
| `GameObject` | `name`、`tag`、`layer`、`activeSelf`、`activeInHierarchy`、`transform`、`SetActive`、`GetComponent(typeName)`、`GetComponentInChildren`、`GetComponents`、`TryGetComponent` を利用できます。`AddComponent` はありません。コンポーネントを検索するには型名を指定します。詳細は[コンポーネントヘルパー](./bindings#component-helpers)を参照してください。`UnityEngine.GameObject(name)` でオブジェクトを作成できます。`Instantiate` と `CreatePrimitive` はワールドスクリプト専用です。 |
| `Transform` | `position`、`localPosition`、`rotation`、`localRotation`、`eulerAngles`、`localEulerAngles`、`localScale`、`lossyScale`、`parent`、`root`、`forward`、`up`、`right`、`Translate`、`Rotate`、`LookAt`、`Find`、`childCount`、`GetChild`、`SetParent`、`IsChildOf`、`GetSiblingIndex`、`SetSiblingIndex`、`TransformPoint`、`InverseTransformPoint`、`TransformDirection`、`InverseTransformDirection`。 |
| `RectTransform` | `anchoredPosition`、`anchoredPosition3D`、`sizeDelta`、`pivot`、`anchorMin`、`anchorMax`、`offsetMin`、`offsetMax` が追加されています。 |
| `Component`、`Behaviour`、`MonoBehaviour`、`ScriptableObject`、`StateMachineBehaviour`、`TrackedReference` | 基底クラスの主なメンバーは `gameObject`、`transform`、`enabled` と等値比較です。 |

### レンダリングとメッシュ [#rendering--mesh]

| 型 | 補足 |
| --- | --- |
| `Renderer`、`MeshRenderer`、`SkinnedMeshRenderer`、`BillboardRenderer`、`CanvasRenderer` | `enabled`、`material`、`sharedMaterial`、`materials`、`sharedMaterials`、`bounds`、`sortingLayerName`、`sortingLayerID`、`sortingOrder`、`receiveShadows`、`shadowCastingMode` を利用できます。`SkinnedMeshRenderer` には `GetBlendShapeWeight`、`SetBlendShapeWeight`、`rootBone`、`bones` もあります。マテリアルを変更できるのはスクリプトが属するコンテンツ内のレンダラーに限られます。 |
| `Mesh` | ワールドスクリプト専用です。`vertices`、`normals`、`tangents`、`uv` から `uv8`、`colors`、`triangles`、`bounds`、`bindposes`、`boneWeights`、`blendShapeCount`、`GetBlendShapeName`、`SetVertices`、`SetTriangles`、`RecalculateNormals`、`RecalculateBounds`、`Clear` を利用できます。`UnityEngine.Mesh()` で作成できます。[実行時のメッシュ生成](../examples/runtime-mesh-gen)のサンプルでは立方体を作っています。 |
| `MeshFilter` | ワールドスクリプト専用です。`mesh` を扱えます。 |
| `Material` | `color`、`mainTexture`、`mainTextureOffset`、`mainTextureScale`、`shader`、`renderQueue`、`SetColor`、`SetFloat`、`SetInteger`、`SetVector`、`SetMatrix`、`SetTexture`、`GetColor`、`GetFloat`、`GetInteger`、`GetVector`、`HasProperty`、`EnableKeyword`、`DisableKeyword` を利用できます。Lua からマテリアルを作成することはできません。 |
| `Texture`、`Texture2D`、`Texture3D`、`RenderTexture`、`Cubemap`、`CubemapArray`、`GraphicsTexture` | `width`、`height`、`format`、`filterMode`、`wrapMode` を利用できます。`Texture2D` には `SetPixel`、`SetPixels`、`GetPixel`、`GetPixels`、`ReadPixels`、`Apply` もあります。Lua から作成できるのは `Cubemap` と `CubemapArray` に限られます。 |
| `Shader` | `Find(name)`、`isSupported`、`passCount`、`renderQueue`。 |
| `Camera` | `fieldOfView`、`nearClipPlane`、`farClipPlane`、`orthographic`、`orthographicSize`、`clearFlags`、`backgroundColor`、`cullingMask`、`targetTexture`、`Render`、`ScreenPointToRay`、`WorldToScreenPoint`、`ScreenToWorldPoint`、`ViewportToWorldPoint` のほか、多数の読み取り専用のレンダリングプロパティを利用できます。`GetSkyboxMaterial` はワールドスクリプト専用です。 |
| `Canvas` | `renderMode`、`worldCamera`、`sortingOrder`、`pixelPerfect`、`planeDistance`。 |
| `CanvasGroup` | `alpha`、`interactable`、`blocksRaycasts`。 |
| `LookAtConstraint`、`AimConstraint`、`ParentConstraint`、`PositionConstraint`、`RotationConstraint`、`ScaleConstraint` | `weight`、`constraintActive`、`AddSource`、`RemoveSource`。 |
| `Gradient` | `colorKeys`、`alphaKeys`、`Evaluate`、`mode`。 |
| `ScriptableCullingParameters` | カリングパイプラインのパラメーターを表す構造体です。 |

### アニメーション [#animation]

| 型 | 補足 |
| --- | --- |
| `Animator` | `runtimeAnimatorController`、`avatar`、`rootPosition`、`rootRotation`、`applyRootMotion`、`speed`、`updateMode`、`cullingMode`、`GetFloat`/`SetFloat`、`GetBool`/`SetBool`、`GetInteger`/`SetInteger`、`SetTrigger`、`ResetTrigger`、`IsInTransition`、`Play`、`CrossFade`、`GetCurrentAnimatorStateInfo`、`GetLayerWeight`、`SetLayerWeight`、`GetIKPosition`、`SetIKPosition`、`SetIKRotation`、`GetBoneTransform`。 |
| `Animation` | 従来のアニメーション用コンポーネントです（再生、クロスフェード、IsPlaying による再生状態の確認）。 |
| `AnimationClip` | `name`、`length`、`frameRate`、`wrapMode`、`events`。 |
| `AnimationCurve` | `keys`、`Evaluate`、`AddKey`、`MoveKey`。 |
| `AnimationEvent` | `functionName`、`time`、`floatParameter`、`intParameter`、`stringParameter`。 |
| `AnimationState` | 従来のアニメーションの状態を表します。 |
| `AnimatorOverrideController`、`RuntimeAnimatorController` | アニメーターコントローラーのアセットです。オーバーライドコントローラーには `this[clipName]` インデクサーがあります。 |
| `AnimatorControllerParameter` | `name`、`type`、`defaultFloat`、`defaultInt`、`defaultBool`。 |
| `Avatar`、`AvatarMask` | ヒューマノイドアバターのアセットとマスクです。 |
| `Motion` | ブレンドツリーのモーションの基底型です。 |

`AnimatorClipInfo`、`AnimatorStateInfo`、`AnimatorTransitionInfo` の各構造体も利用できます。Animator の情報を取得する際に返される値型です。

### 物理演算 [#physics]

| 型 | 補足 |
| --- | --- |
| `Rigidbody` | `mass`、`linearDamping`、`angularDamping`、`useGravity`、`isKinematic`、`linearVelocity`、`angularVelocity`、`position`、`rotation`、`AddForce`、`AddTorque`、`AddForceAtPosition`、`MovePosition`、`MoveRotation`、`Sleep`、`WakeUp`、`IsSleeping`。 |
| `ArticulationBody` | 多関節機構のドライブやジョイントの設定、`linearVelocity`、`AddForce` を扱います。 |
| `Collider`、`BoxCollider`、`SphereCollider`、`CapsuleCollider`、`MeshCollider`、`WheelCollider`、`TerrainCollider`、`CharacterController` | `enabled`、`isTrigger`、`material`、`sharedMaterial`、`bounds` のほか、型ごとに異なるサイズ関連のフィールド（`size`、`radius`、`center`、`height`）を利用できます。`CharacterController` はワールドスクリプト専用です。 |
| `CharacterJoint`、`ConfigurableJoint`、`FixedJoint`、`HingeJoint`、`SpringJoint`、`Joint` | 標準的な物理ジョイントのメンバーである `connectedBody`、`anchor`、`breakForce`、`xMotion`、`yMotion`、`zMotion` や軸ごとのドライブを扱えます。 |
| `Collision`、`Collision2D` | 衝突時に渡されるペイロードです。`relativeVelocity`、`contacts`、`impulse`、`gameObject`、`transform`、`rigidbody` を扱えます。 |
| `Cloth` | 布をシミュレーションするコンポーネントです。 |
| `ConstantForce`、`ConstantForce2D` | 一定の力を加えるコンポーネントです。 |
| `PhysicsMaterial2D` | 2D の物理マテリアルです。 |
| `PhysicsUpdateBehaviour2D` | 2D エフェクターの基底型です。 |

### 2D 物理演算 [#physics-2d]

| 型 | 補足 |
| --- | --- |
| `AnchoredJoint2D`、`Joint2D` | 2D ジョイントの基底型です。 |
| `AreaEffector2D`、`BuoyancyEffector2D`、`Effector2D` | 2D の領域に作用するエフェクターです。 |
| `BoxCollider2D`、`CapsuleCollider2D`、`CircleCollider2D`、`CompositeCollider2D`、`Collider2D` | 2D コライダーです。`size`、`radius`、`edgeRadius` や接触状態を調べるメンバーを扱えます。 |

### オーディオ [#audio]

| 型 | 補足 |
| --- | --- |
| `AudioSource` | `clip`、`outputAudioMixerGroup`、`volume`、`pitch`、`mute`、`loop`、`priority`、`spatialBlend`、`dopplerLevel`、`rolloffMode`、`minDistance`、`maxDistance`、`Play`、`PlayOneShot`、`Stop`、`Pause`、`UnPause`、`isPlaying`、`time`、`timeSamples`。 |
| `AudioListener` | コンポーネント自体の `enabled`、`velocityUpdateMode` を扱えます。リスナー全体の音量は利用できません。 |
| `AudioClip` | `length`、`samples`、`channels`、`frequency`、`loadState`、`GetData`。 |
| `AudioReverbZone` | 領域に適用する残響のプリセットです。 |
| `AudioBehaviour` | 基底クラスです。 |

### パーティクル [#particles]

`ParticleSystem` には次のモジュール用の型が用意されています。`Burst`、`ColliderData`、`CollisionModule`、`ColorBySpeedModule`、`ColorOverLifetimeModule`、`CustomDataModule`、`EmissionModule`、`EmitParams`、`ExternalForcesModule`、`ForceOverLifetimeModule`、`InheritVelocityModule`、`LifetimeByEmitterSpeedModule`、`LightsModule`、`LimitVelocityOverLifetimeModule`、`SubEmittersModule`、`MinMaxGradient`、`NoiseModule`、`Particle`、`PlaybackState`、`RotationBySpeedModule`、`RotationOverLifetimeModule`、`ShapeModule`、`SizeBySpeedModule`、`SizeOverLifetimeModule`、`TextureSheetAnimationModule`、`TrailModule`、`Trails`、`VelocityOverLifetimeModule`。それぞれ Unity の同名モジュールに対応し、有効、無効の切り替えやカーブの設定を扱えます。

### シーン、アセット、その他 [#misc--scene--assets]

| 型 | 補足 |
| --- | --- |
| `Scene` | `name`、`path`、`buildIndex`、`rootCount`、`isLoaded`、`IsValid`。 |
| `TextMesh` | 従来の 3D テキストです。`text`、`font`、`fontSize`、`color`、`alignment` を利用できます。 |
| `BillboardAsset` | 樹木やインポスター用のビルボードです。 |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| 型 | 概要 |
| --- | --- |
| `NavMesh` | NavMesh のクエリに使います。`SamplePosition`、`Raycast`、`CalculatePath`、`FindClosestEdge`、`AllAreas`、`GetAreaNames` とリンク関連のヘルパー（`IsLinkActive`、`SetLinkActive`、`IsLinkOccupied`、`IsLinkValid`、`GetLinkOwner`、`SetLinkOwner`）を利用できます。`UnityEngineAI.NavMesh.*` から呼び出します。 |
| `NavMeshAgent` | エージェント用のコンポーネントです。`destination`、`speed`、`angularSpeed`、`acceleration`、`stoppingDistance`、`SetDestination`、`ResetPath`、`Warp`、`isStopped`、`remainingDistance`、`pathStatus` を扱えます。 |
| `NavMeshData` | ベイク済みの NavMesh アセットです。 |
| `NavMeshHit` | `SamplePosition` や `Raycast` の結果を表す構造体です。`position`、`normal`、`distance`、`mask`、`hit` を扱えます。 |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| 型 | 概要 |
| --- | --- |
| `UIBehaviour` | uGUI の基底クラスです。`IsActive` と `IsDestroyed` を利用できます。 |
| `AnimationTriggers` | `Selectable` のトリガー名をまとめた型です（`normalTrigger`、`highlightedTrigger`、`pressedTrigger`、`selectedTrigger`、`disabledTrigger`）。 |
| `BaseMeshEffect` | UI メッシュを変形させるエフェクトの基底型です。 |
| `BaseRaycaster` | UI のレイキャスターの基底型です。 |
| `Button` | `interactable`、遷移、`OnSubmit` を扱えます。 |
| `CanvasScaler` | `uiScaleMode`、`referenceResolution`、`screenMatchMode`、`matchWidthOrHeight`、`dynamicPixelsPerUnit`。 |
| `Dropdown` | `value`、`options`、`captionText`、`captionImage`、`itemText`、`itemImage`、`template`。 |
| `FontData` | テキストのスタイルを表す構造体です。`font`、`fontSize`、`fontStyle`、`alignment` を利用できます。 |
| `Graphic` | 描画可能な UI 要素の基底型です。`color`、`raycastTarget`、`canvas`、`mainTexture`、`CrossFadeColor`、`CrossFadeAlpha` を扱えます。 |
| `GraphicRaycaster` | Canvas のレイキャスターです。`ignoreReversedGraphics`、`blockingObjects` を利用できます。 |
| `GridLayoutGroup` | `cellSize`、`spacing`、`startCorner`、`startAxis`、`constraint`、`constraintCount`、`childAlignment`。 |
| `HorizontalLayoutGroup`、`VerticalLayoutGroup`、`HorizontalOrVerticalLayoutGroup`、`LayoutGroup` | `spacing`、`childAlignment`、`childForceExpandWidth`/Height、`childControlWidth`/Height。 |
| `Image` | `sprite`、`color`、`type`、`fillMethod`、`fillAmount`、`preserveAspect`、`raycastTarget`。 |
| `InputField` | `text`、`placeholder`、`characterLimit`、`contentType`、`lineType`、`ActivateInputField`、`DeactivateInputField`、`Select`。 |
| `LayoutElement` | `preferredWidth`、`preferredHeight`、`minWidth`、`minHeight`、`flexibleWidth`、`flexibleHeight`、`ignoreLayout`。 |
| `Mask` | `showMaskGraphic`、`IsRaycastLocationValid`。 |
| `MaskableGraphic` | 子のグラフィックがマスク可能かどうかを示す `maskable` フラグを扱います。 |
| `Outline`、`Shadow` | `effectColor`、`effectDistance`、`useGraphicAlpha`。 |
| `Scrollbar` | `value`、`size`、`numberOfSteps`、`direction`。 |
| `Selectable` | 選択可能な UI 要素の基底型です。`interactable`、`targetGraphic`、`transition`、`colors`、`spriteState`、`animationTriggers`、`navigation`、`Select` を利用できます。 |
| `Slider` | `minValue`、`maxValue`、`value`、`wholeNumbers`、`direction`。 |
| `Text` | `text`、`font`、`fontSize`、`fontStyle`、`alignment`、`color`、`supportRichText`、`horizontalOverflow`、`verticalOverflow`、`resizeTextForBestFit`。 |
| `Toggle` | `isOn`、`group`、`graphic`。 |
| `ToggleGroup` | `allowSwitchOff`、`NotifyToggleOn`、`AnyTogglesOn`、`ActiveToggles`、`SetAllTogglesOff`。 |

uGUI のイベントプロパティ（`onClick`、`onValueChanged`、`onEndEdit`、`onSubmit`）は Lua から利用できません。ゲームにはこれらのイベントオブジェクトに対応する Lua の型がないため、読み取るとエラーになり、スクリプトからリスナーを追加することもできません。代わりに `value`、`isOn`、`text` を `Update` で読み取ります。プレイヤーがクリックするオブジェクトには [CVR Interactable](/cck/components/cvr-interactable) の Lua Function Call アクションを使います。
