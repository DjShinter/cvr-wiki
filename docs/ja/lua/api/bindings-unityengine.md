---
title: "UnityEngine のバインディング"
description: "ChilloutVR の Lua から UnityEngine、UnityEngine.AI、UnityEngine.UI の各モジュールを通じて利用できる Unity の型です。"
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

スクリプトからシーンを操作するときは、主にこの 3 つのモジュールを使います。`require("UnityEngine")` では Unity の主要な型（数学用の構造体、GameObject、レンダリング、アニメーション、物理演算、オーディオ、パーティクル）を、`require("UnityEngine.AI")` ではナビゲーション用の型を、`require("UnityEngine.UI")` では uGUI コンポーネントを利用できます。ラッパーでもメンバー名は Unity と同じです。書き込みの対象にできるのは、通常、スクリプト自身のコンテンツ内にあるオブジェクトだけです。

ラッパーの仕組みは[バインディング一覧](./bindings)、アクセスのルールは[実行コンテキストと権限](./context-and-permissions)を参照してください。現行のゲームビルドは Unity 6 で動くため、ラッパーには `PhysicsMaterial`（従来の `PhysicMaterial`）、`transformHandle`、`GetEntityId`、`Time.timeAsRational` など、新しい Unity メンバーが含まれます。

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

このモジュールには最も多くの型があるため、表にはラッパーごとに主なメンバーを挙げています。メンバーの全体を確認するには、各行に記載したゲームビルド内のラッパークラスを参照してください。

### 数学とジオメトリの基本型（構造体）

これらは `_LUASTRUCT_Scripted<Name>` として公開され、値渡しで扱われます。このモジュールには `UnityEngine.NewVector3(x, y, z)` や `UnityEngine.NewQuaternion(...)` など、各構造体のコンストラクターもあります。

| ラップされる型 | メンバー |
| --- | --- |
| `Vector2` | `x`、`y` のほか、算術演算、内積、線形補間、大きさを扱えます。`_LUASTRUCT_ScriptedVector2` を参照してください。 |
| `Vector2Int` | 整数の 2 次元ベクトルです。 |
| `Vector3` | `x`、`y`、`z` のほか、ベクトル演算全般を扱えます（`Cross`、`Dot`、`Lerp`、`Slerp`、`Project`、`Reflect`、`Distance`、`magnitude`、`normalized`）。 |
| `Vector3Int` | 整数の 3 次元ベクトルです。 |
| `Vector4` | `x`、`y`、`z`、`w` のほか、線形補間、射影、内積、距離を扱えます。 |
| `Quaternion` | `x`、`y`、`z`、`w`、`Euler`、`AngleAxis`、`LookRotation`、`Slerp`、`Inverse`、`RotateTowards` |
| `Matrix4x4` | 4×4 行列の基本操作を扱えます。 |
| `Color` | `r`、`g`、`b`、`a`、`Lerp`、`HSVToRGB`、`RGBToHSV` |
| `Color32` | 各チャンネルが 1 バイトの色です。 |
| `Rect` | `x`、`y`、`width`、`height`、`Contains`、`Overlaps`。 |
| `RectInt` | 整数座標の矩形です。 |
| `RectOffset` | 左右と上下の余白です。 |
| `Bounds` | 軸に平行な境界ボックスです。`center`、`extents`、`size`、`Contains`、`Encapsulate`、`Expand`、`Intersects`、`SqrDistance` を扱えます。 |
| `BoundsInt` | 整数座標の軸平行境界ボックスです。 |
| `BoneWeight` | スキンメッシュのボーンウェイトを表すタプルです。 |
| `BoundingSphere` | 中心と半径を保持します。 |
| `RaycastHit`、`RaycastHit2D` | `point`、`normal`、`distance`、`collider`、`transform`、`rigidbody`、`textureCoord`。 |
| `ContactPoint` | 衝突時の接触点です（`point`、`normal`、`separation`、`thisCollider`、`otherCollider`）。 |
| `ConstraintSource` | `sourceTransform`、`weight`。 |
| `JointDrive`、`JointLimits`、`JointMotor`、`JointSpring`、`SoftJointLimit`、`SoftJointLimitSpring` | 物理ジョイントのパラメーターを表す構造体です。 |
| `ArticulationDrive` | 多関節機構のドライブパラメーターです。 |
| `SphericalHarmonicsL2` | 環境光プローブの係数です。 |
| `WheelHit` | 車輪のコライダーと地面の接触情報です。 |
| `LayerMask` | レイヤーのビットマスクを扱うヘルパーです。 |

### 静的ヘルパー

モジュールのシングルトンからアクセスします。たとえば、`UnityEngine.Mathf.Sin(x)` のように呼び出せます。

| ラップされる型 | メンバー |
| --- | --- |
| `Mathf` | Unity の `Mathf` の静的メンバーすべてを利用できます。`Sin`、`Cos`、`Lerp`、`Clamp`、`PerlinNoise`、`Approximately` などがあります。 |
| `Time` | `time`、`deltaTime`、`fixedDeltaTime`、`timeScale`、`frameCount`。 |
| `Random` | `value`、`Range`、`insideUnitSphere`、`onUnitSphere`、`rotation`。 |
| `Physics` | `Raycast`、`SphereCast`、`BoxCast`、`OverlapSphere`、`CheckSphere`、`gravity`。詳しくは `_LUAINSTANCE_ScriptedPhysics` を参照してください。 |
| `Graphics` | ブリットや描画に使うヘルパーです。 |
| `ColorUtility` | `TryParseHtmlString`、`ToHtmlStringRGB`。 |
| `AnimatorUtility` | ヒューマノイドの Transform の最適化や、その解除を行います。 |
| `AudioRenderer`、`AudioSettings` | オーディオの再生設定です。 |
| `RenderSettings` | スカイボックス、環境光、フォグの設定です。 |
| `Compass` | モバイル端末のコンパスです。Lua から利用できますが、デスクトップでは動作しない場合があります。 |

### GameObject の階層、コンポーネント、Transform

| ラップされる型 | 主なメンバー |
| --- | --- |
| `UnityEngine.Object` | Unity の全オブジェクトの基底クラスです。`name`、`GetInstanceID`、`ToString`、`Destroy`、`DestroyImmediate`（アクセス制限あり）と等値比較を利用できます。 |
| `GameObject` | `name`、`tag`、`layer`、`activeSelf`、`activeInHierarchy`、`transform`、`SetActive`、`AddComponent(typeName)`、`GetComponent(typeName)`、`GetComponentInChildren`、`GetComponents`、`TryGetComponent`。コンポーネントの検索には共通の[コンポーネントヘルパー](./bindings#component-helpers)を使います。 |
| `Transform` | `position`、`localPosition`、`rotation`、`localRotation`、`eulerAngles`、`localScale`、`parent`、`forward`、`up`、`right`、`Translate`、`Rotate`、`LookAt`、`Find`、子の反復処理、`DetachChildren`、`SetParent`、`SetSiblingIndex`、`InverseTransformPoint`、`TransformDirection`。詳しくは `_LUAINSTANCE_ScriptedTransform` を参照してください。 |
| `RectTransform` | `anchoredPosition`、`sizeDelta`、`pivot`、`anchorMin`、`anchorMax`、`offsetMin`、`offsetMax`、`GetWorldCorners`、`GetLocalCorners` が追加されています。詳しくは `_LUAINSTANCE_ScriptedRectTransform` を参照してください。 |
| `Component`、`Behaviour`、`MonoBehaviour`、`ScriptableObject`、`StateMachineBehaviour`、`TrackedReference` | これらの基底クラスでは主に `gameObject`、`transform`、`enabled` と等値比較を利用できます。 |

### レンダリングとメッシュ

| ラップされる型 | 補足 |
| --- | --- |
| `Renderer`、`MeshRenderer`、`SkinnedMeshRenderer`、`BillboardRenderer`、`CanvasRenderer` | `enabled`、`material`、`sharedMaterial`、`materials`、`bounds`、`sortingLayer`、`sortingOrder`、`receiveShadows`、`shadowCastingMode`。`material` に値を設定すると、マテリアルが入れ替わります。設定できるのは `SELF` スコープ内だけです。詳しくは `_LUAINSTANCE_ScriptedMeshRenderer` と `_LUAINSTANCE_ScriptedSkinnedMeshRenderer` を参照してください。 |
| `Mesh` | `vertices`、`normals`、`tangents`、`uv`、`uv2`～`uv8`、`colors`、`triangles`、`bounds`、`bindposes`、`boneWeights`、`blendShapeCount`、`GetBlendShapeName`、`SetVertices`、`SetTriangles`、`RecalculateNormals`、`RecalculateBounds`、`Clear`。詳しくは `_LUAINSTANCE_ScriptedMesh` を参照してください。 |
| `MeshFilter` | `mesh`、`sharedMesh`。 |
| `Material` | `color`、`mainTexture`、`mainTextureOffset`、`mainTextureScale`、`shader`、`SetColor`、`SetFloat`、`SetInt`、`SetVector`、`SetMatrix`、`SetTexture`、`GetColor`、`GetFloat`、`GetVector`、`HasProperty`、`EnableKeyword`、`DisableKeyword`。 |
| `Texture`、`Texture2D`、`Texture3D`、`RenderTexture`、`Cubemap`、`CubemapArray`、`GraphicsTexture` | テクスチャの基本型です。`width`、`height`、`format`、`filterMode`、`wrapMode` を利用できます。`GraphicsTexture`（`UnityEngine.Rendering.GraphicsTexture`）は現行のゲームビルドで追加されました。`Texture2D` ではさらに `SetPixel`、`SetPixels`、`GetPixel`、`Apply`、`EncodeToPNG`、`EncodeToJPG`、`LoadImage` を利用できます。 |
| `Shader` | `Find(name)`、`isSupported`、`passCount`、`renderQueue`。 |
| `Camera` | メンバーの一覧は `_LUAINSTANCE_ScriptedCamera` を参照してください。`fieldOfView`、`nearClipPlane`、`farClipPlane`、`orthographic`、`orthographicSize`、`clearFlags`、`backgroundColor`、`cullingMask`、`targetTexture`、`Render`、`ScreenPointToRay`、`WorldToScreenPoint`、`ScreenToWorldPoint`、`ViewportToWorldPoint` のほか、レンダリングパイプラインの読み取り専用プロパティが多数あります。 |
| `Canvas` | `renderMode`、`worldCamera`、`sortingOrder`、`pixelPerfect`、`planeDistance`。 |
| `CanvasGroup` | `alpha`、`interactable`、`blocksRaycasts`。 |
| `LookAtConstraint`、`AimConstraint`、`ParentConstraint`、`PositionConstraint`、`RotationConstraint`、`ScaleConstraint` | `weight`、`constraintActive`、`AddSource`、`RemoveSource`、`SetSource`。 |
| `Gradient` | `colorKeys`、`alphaKeys`、`Evaluate`、`mode`。 |
| `ScriptableCullingParameters` | カリングパイプラインのパラメーターを表す構造体です。 |

### アニメーション

| ラップされる型 | 補足 |
| --- | --- |
| `Animator` | `runtimeAnimatorController`、`avatar`、`rootPosition`、`rootRotation`、`applyRootMotion`、`speed`、`updateMode`、`cullingMode`、`GetFloat`／`SetFloat`、`GetBool`／`SetBool`、`GetInteger`／`SetInteger`、`SetTrigger`、`ResetTrigger`、`IsInTransition`、`Play`、`CrossFade`、`GetCurrentAnimatorStateInfo`、`GetLayerWeight`、`SetLayerWeight`、`GetIKPosition`、`SetIKPosition`、`SetIKRotation`、`GetBoneTransform`。 |
| `Animation` | 旧式のアニメーションコンポーネントです。再生やクロスフェード、IsPlaying による再生状態の確認ができます。 |
| `AnimationClip` | `name`、`length`、`frameRate`、`wrapMode`、`events`。 |
| `AnimationCurve` | `keys`、`Evaluate`、`AddKey`、`MoveKey`。 |
| `AnimationEvent` | `functionName`、`time`、`floatParameter`、`intParameter`、`stringParameter`。 |
| `AnimationState` | 旧式のアニメーションの状態です。 |
| `AnimatorOverrideController`、`RuntimeAnimatorController` | Animator コントローラーのアセットです。オーバーライドコントローラーには `this[clipName]` インデクサーがあります。 |
| `AnimatorControllerParameter` | `name`、`type`、`defaultFloat`、`defaultInt`、`defaultBool`。 |
| `Avatar`、`AvatarMask` | ヒューマノイドアバターのアセットとマスクです。 |
| `Motion` | ブレンドツリーのモーションの基底クラスです。 |

`AnimatorClipInfo`、`AnimatorStateInfo`、`AnimatorTransitionInfo` の各構造体にもラッパーがあります。いずれも Animator の状態を問い合わせたときに返される値型です。

### 物理演算

| ラップされる型 | 補足 |
| --- | --- |
| `Rigidbody` | `mass`、`drag`、`angularDrag`、`useGravity`、`isKinematic`、`velocity`、`angularVelocity`、`position`、`rotation`、`AddForce`、`AddTorque`、`AddForceAtPosition`、`MovePosition`、`MoveRotation`、`Sleep`、`WakeUp`、`IsSleeping`。 |
| `ArticulationBody` | Physics-X の多関節機構のラッパーです。ドライブやジョイントの設定、`linearVelocity`、`AddForce` を扱えます。 |
| `Collider`、`BoxCollider`、`SphereCollider`、`CapsuleCollider`、`MeshCollider`、`WheelCollider`、`TerrainCollider`、`CharacterController` | `enabled`、`isTrigger`、`material`、`sharedMaterial`、`bounds` のほか、型に応じたサイズのフィールドがあります（`size`、`radius`、`center`、`height`）。 |
| `CharacterJoint`、`ConfigurableJoint`、`FixedJoint`、`HingeJoint`、`SpringJoint`、`Joint` | 標準的な物理ジョイントのメンバーです。`connectedBody`、`anchor`、`breakForce`、`xMotion`、`yMotion`、`zMotion` のほか、軸ごとのドライブを扱えます。 |
| `Collision`、`Collision2D` | 衝突時のペイロードです。`relativeVelocity`、`contacts`、`impulse`、`gameObject`、`transform`、`rigidbody` を扱えます。 |
| `Cloth` | 布のシミュレーションを行うコンポーネントです。 |
| `ConstantForce`、`ConstantForce2D` | 一定の力を加えます。 |
| `PhysicsMaterial2D` | 2D の物理マテリアルです。 |
| `PhysicsUpdateBehaviour2D` | 2D エフェクターの基底クラスです。 |

### 2D の物理演算

| ラップされる型 | 補足 |
| --- | --- |
| `AnchoredJoint2D`、`Joint2D` | 2D ジョイントの基底クラスです。 |
| `AreaEffector2D`、`BuoyancyEffector2D`、`Effector2D` | 2D の領域に作用するエフェクターです。 |
| `BoxCollider2D`、`CapsuleCollider2D`、`CircleCollider2D`、`CompositeCollider2D`、`Collider2D` | 2D コライダーです。`size`、`radius`、`edgeRadius`、`usedByComposite` のほか、接触状態を調べるメンバーがあります。 |

### オーディオ

| ラップされる型 | 補足 |
| --- | --- |
| `AudioSource` | `clip`、`outputAudioMixerGroup`、`volume`、`pitch`、`mute`、`loop`、`priority`、`spatialBlend`、`dopplerLevel`、`rolloffMode`、`minDistance`、`maxDistance`、`Play`、`PlayOneShot`、`Stop`、`Pause`、`UnPause`、`isPlaying`、`time`、`timeSamples`。 |
| `AudioListener` | `volume`、`pause`。 |
| `AudioClip` | `length`、`samples`、`channels`、`frequency`、`loadState`、`GetData`、`SetData`。 |
| `AudioReverbZone` | 領域内に適用する残響のプリセットです。 |
| `AudioBehaviour` | 基底クラスです。 |

### パーティクル

`ParticleSystem` ラッパーには、次の構造体が入れ子の型として含まれます。`Burst`、`ColliderData`、`CollisionModule`、`ColorBySpeedModule`、`ColorOverLifetimeModule`、`CustomDataModule`、`EmissionModule`、`EmitParams`、`ExternalForcesModule`、`ForceOverLifetimeModule`、`InheritVelocityModule`、`LifetimeByEmitterSpeedModule`、`LightsModule`、`LimitVelocityOverLifetimeModule`、`SubEmittersModule`、`MinMaxGradient`、`NoiseModule`、`Particle`、`PlaybackState`、`RotationBySpeedModule`、`RotationOverLifetimeModule`、`ShapeModule`、`SizeBySpeedModule`、`SizeOverLifetimeModule`、`TextureSheetAnimationModule`、`TrailModule`、`Trails`、`VelocityOverLifetimeModule`。それぞれが Unity の同名モジュールに対応し、トグルやアニメーションカーブにアクセスできます。メンバーの一覧は `_LUAINSTANCE_ScriptedParticleSystem` を参照してください。

### シーン、アセット、その他

| ラップされる型 | 補足 |
| --- | --- |
| `Scene` | シーンの構造体です。`name`、`path`、`buildIndex`、`rootCount`、`GetRootGameObjects` を扱えます。 |
| `TextMesh` | 旧式の 3D テキストです。`text`、`font`、`fontSize`、`color`、`alignment` を扱えます。 |
| `BillboardAsset` | 樹木やインポスターに使うビルボードです。 |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| ラップされる型 | 概要 |
| --- | --- |
| `NavMesh` | NavMesh 全体の問い合わせに使う静的なヘルパーです。`SamplePosition`、`Raycast`、`CalculatePath`、`FindClosestEdge`、`allAreas`、`GetAreaNames` と、リンクを扱うヘルパー（`IsLinkActive`、`SetLinkActive`、`IsLinkOccupied`、`IsLinkValid`、`GetLinkOwner`、`SetLinkOwner`）があります。`UnityEngineAI.NavMesh.*` から呼び出せます。詳しくは `_LUASTATIC_ScriptedNavMesh` を参照してください。 |
| `NavMeshAgent` | エージェントのコンポーネントです。`destination`、`speed`、`angularSpeed`、`acceleration`、`stoppingDistance`、`SetDestination`、`ResetPath`、`Warp`、`isStopped`、`remainingDistance`、`pathStatus` を扱えます。詳しくは `_LUAINSTANCE_ScriptedNavMeshAgent` を参照してください。 |
| `NavMeshData` | ベイク済みの NavMesh アセットです。 |
| `NavMeshHit` | `SamplePosition` や `Raycast` の結果を表す構造体です。`position`、`normal`、`distance`、`mask`、`hit` を扱えます。 |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| ラップされる型 | 概要 |
| --- | --- |
| `UIBehaviour` | `IsActive` と `IsDestroyed` を備えた uGUI の基底クラスです。 |
| `AnimationTriggers` | `Selectable` のトリガー名をまとめた型です（`normalTrigger`、`highlightedTrigger`、`pressedTrigger`、`selectedTrigger`、`disabledTrigger`）。 |
| `BaseMeshEffect` | メッシュを変形する UI エフェクトの基底クラスです。 |
| `BaseRaycaster` | UI のレイキャスターの基底クラスです。 |
| `Button` | `onClick` イベント、`interactable`、遷移、`OnSubmit` を扱えます。詳しくは `_LUAINSTANCE_ScriptedButton` を参照してください。 |
| `CanvasScaler` | `uiScaleMode`、`referenceResolution`、`screenMatchMode`、`matchWidthOrHeight`、`dynamicPixelsPerUnit`。 |
| `Dropdown` | `value`、`options`、`captionText`、`captionImage`、`itemText`、`itemImage`、`template`、`onValueChanged`。 |
| `FontData` | テキストのスタイルを表す構造体です。`font`、`fontSize`、`fontStyle`、`alignment` を扱えます。 |
| `Graphic` | 画面に描画できる UI 要素の基底クラスです。`color`、`material`、`raycastTarget`、`canvas`、`SetVerticesDirty`、`SetLayoutDirty` を扱えます。 |
| `GraphicRaycaster` | Canvas 用のレイキャスターです。`ignoreReversedGraphics` と `blockingObjects` を扱えます。 |
| `GridLayoutGroup` | `cellSize`、`spacing`、`startCorner`、`startAxis`、`constraint`、`constraintCount`、`childAlignment`。 |
| `HorizontalLayoutGroup`、`VerticalLayoutGroup`、`HorizontalOrVerticalLayoutGroup`、`LayoutGroup` | `spacing`、`childAlignment`、`childForceExpandWidth`/Height、`childControlWidth`/Height |
| `Image` | `sprite`、`color`、`type`、`fillMethod`、`fillAmount`、`preserveAspect`、`raycastTarget`。 |
| `InputField` | `text`、`placeholder`、`characterLimit`、`contentType`、`lineType`、`onValueChanged`、`onEndEdit`、`ActivateInputField`、`DeactivateInputField`、`Select`。 |
| `LayoutElement` | `preferredWidth`、`preferredHeight`、`minWidth`、`minHeight`、`flexibleWidth`、`flexibleHeight`、`ignoreLayout`。 |
| `Mask` | `showMaskGraphic`、`IsRaycastLocationValid`。 |
| `MaskableGraphic` | 子のグラフィックをマスクできるかどうかを指定する `maskable` フラグがあります。 |
| `Outline`、`Shadow` | `effectColor`、`effectDistance`、`useGraphicAlpha`。 |
| `Scrollbar` | `value`、`size`、`numberOfSteps`、`direction`、`onValueChanged`。 |
| `Selectable` | 選択できる UI 要素の基底クラスです。`interactable`、`targetGraphic`、`transition`、`colors`、`spriteState`、`animationTriggers`、`navigation`、`Select` を扱えます。 |
| `Slider` | `minValue`、`maxValue`、`value`、`wholeNumbers`、`direction`、`onValueChanged`。 |
| `Text` | `text`、`font`、`fontSize`、`fontStyle`、`alignment`、`color`、`supportRichText`、`horizontalOverflow`、`verticalOverflow`、`resizeTextForBestFit`。 |
| `Toggle` | `isOn`、`group`、`graphic`、`onValueChanged`。 |
| `ToggleGroup` | `allowSwitchOff`、`NotifyToggleOn`、`AnyTogglesOn`、`ActiveToggles`、`SetAllTogglesOff`。 |
