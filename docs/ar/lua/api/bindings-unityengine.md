---
title: "الأنواع المربوطة في UnityEngine"
description: "مرجع أنواع Unity التي تصل إليها نصوص Lua في ChilloutVR عبر وحدات UnityEngine وUnityEngine.AI وUnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

يعتمد النص البرمجي على هذه الوحدات الثلاث في معظم ما ينفّذه داخل المشهد. يتيح `require("UnityEngine")` أنواع Unity الأساسية، من البُنى الرياضية وGameObject إلى أنواع التصيير والحركة والفيزياء والصوت والجسيمات، بينما يتيح `require("UnityEngine.AI")` أنواع الملاحة، ويتيح `require("UnityEngine.UI")` مكوّنات uGUI. وتحتفظ الأعضاء المربوطة بأسمائها في Unity، لكن تعديل كائن يتطلّب عادةً أن يكون ضمن المحتوى الذي ينتمي إليه النص البرمجي.

يبيّن [دليل الربط](./bindings) آلية عمل الأنواع المغلّفة، وتحدّد صفحة [السياق والأذونات](./context-and-permissions) قواعد الوصول إليها. ولأن النسخة الحالية من اللعبة تستخدم Unity 6، تشمل هذه الأنواع أسماء وأعضاء أحدث، مثل `PhysicsMaterial` الذي حلّ محلّ `PhysicMaterial`، إلى جانب `transformHandle` و`GetEntityId` و`Time.timeAsRational`.

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

هذه أكبر وحدات الربط الثلاث، لذا تعرض الجداول أبرز ما يتيحه كل نوع مغلّف. وعندما يُذكر اسم صنف مغلّف في الجدول، يكون تعريفه في نسخة اللعبة هو المرجع لقائمة أعضائه كاملةً.

### البُنى الرياضية والهندسية الأساسية [#core-math--geometry-structs]

تُعرَض هذه البُنى بأسماء تتّبع النمط `_LUASTRUCT_Scripted<Name>`، وتُمرَّر بالقيمة. وتوفّر الوحدة دوال لإنشائها، منها `UnityEngine.NewVector3(x, y, z)` و`UnityEngine.NewQuaternion(...)`.

| النوع المغلّف | الأعضاء |
| --- | --- |
| `Vector2` | المركّبتان `x` و`y`، والعمليات الحسابية والضرب النقطي والاستيفاء الخطي ومقدار المتّجه. وترد قائمة الأعضاء في `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | متّجه ثنائي الأبعاد بمركّبات صحيحة. |
| `Vector3` | المركّبات `x` و`y` و`z`، وجميع الأعضاء الرياضية (`Cross` و`Dot` و`Lerp` و`Slerp` و`Project` و`Reflect` و`Distance` و`magnitude` و`normalized`). |
| `Vector3Int` | متّجه ثلاثي الأبعاد بمركّبات صحيحة. |
| `Vector4` | المركّبات `x` و`y` و`z` و`w`، مع الاستيفاء الخطي والإسقاط والضرب النقطي وحساب المسافة. |
| `Quaternion` | `x` و`y` و`z` و`w`، و`Euler` و`AngleAxis` و`LookRotation` و`Slerp` و`Inverse` و`RotateTowards`. |
| `Matrix4x4` | العمليات الأساسية للمصفوفات ذات أربعة صفوف وأربعة أعمدة. |
| `Color` | `r` و`g` و`b` و`a`، و`Lerp` و`HSVToRGB` و`RGBToHSV`. |
| `Color32` | تمثيل للّون يخصّص بايتًا واحدًا لكل قناة. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | مستطيل تُمثَّل إحداثياته وأبعاده بأعداد صحيحة. |
| `RectOffset` | هوامش الجهات الأربع، اليسرى واليمنى والعلوية والسفلية. |
| `Bounds` | صندوق إحاطة توازي أضلاعه المحاور، ومن أعضائه `center` و`extents` و`size` و`Contains` و`Encapsulate` و`Expand` و`Intersects` و`SqrDistance`. |
| `BoundsInt` | صندوق إحاطة محاذٍ للمحاور تُمثَّل قيمه بأعداد صحيحة. |
| `BoneWeight` | مجموعة قيم تحدّد أوزان العظام عند تشويه المجسّم الشبكي. |
| `BoundingSphere` | المركز ونصف القطر. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | بيانات نقطة التلامس في التصادم (`point` و`normal` و`separation` و`thisCollider` و`otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | بُنى تخزّن معاملات المفاصل في نظام الفيزياء. |
| `ArticulationDrive` | معاملات محرّك المفصل في منظومة الأجسام المترابطة. |
| `SphericalHarmonicsL2` | المعاملات التي تمثّل الإضاءة المحيطة في المسبار. |
| `WheelHit` | عيّنة من بيانات تلامس مكوّن Wheel Collider مع الأرض. |
| `LayerMask` | دوال مساعدة للتعامل مع البتّات في أقنعة الطبقات. |

### الدوال المساعدة على مستوى النوع [#static-helpers]

تتاح هذه الدوال من خلال المثيل الوحيد للوحدة، كما في `UnityEngine.Mathf.Sin(x)`.

| النوع المغلّف | الأعضاء |
| --- | --- |
| `Mathf` | جميع أعضاء `Mathf` على مستوى النوع في Unity، ومنها `Sin` و`Cos` و`Lerp` و`Clamp` و`PerlinNoise` و`Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast` و`SphereCast` و`BoxCast` و`OverlapSphere` و`CheckSphere` و`gravity`. وترد قائمة الأعضاء في `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | دوال مساعدة للرسم والنسخ بين الأنسجة. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | دوال لتفعيل تحسين مكوّنات Transform في الهيكل البشري أو إلغائه. |
| `AudioRenderer`, `AudioSettings` | إعدادات تشغيل الصوت. |
| `RenderSettings` | إعدادات خلفية السماء والإضاءة المحيطة والضباب. |
| `Compass` | بوصلة الأجهزة المحمولة. تتاح في Lua، لكن قد لا يكون لاستخدامها أثر على أجهزة سطح المكتب. |

### التسلسل الهرمي لـ GameObject والمكوّنات وTransform [#gameobject-tree-components-transforms]

| النوع المغلّف | أبرز الأعضاء |
| --- | --- |
| `UnityEngine.Object` | الصنف الأساسي لجميع كائنات Unity، ومن أعضائه `name` و`GetInstanceID` و`ToString`، وكذلك `Destroy` و`DestroyImmediate` اللتان تخضعان للتحقّق من صلاحية الوصول. ويدعم الصنف أيضًا مقارنة الكائنات للتحقّق من تساويها. |
| `GameObject` | `name` و`tag` و`layer` و`activeSelf` و`activeInHierarchy` و`transform` و`SetActive` و`AddComponent(typeName)` و`GetComponent(typeName)` و`GetComponentInChildren` و`GetComponents` و`TryGetComponent`. ويجري البحث عن المكوّنات عن طريق [الدوال المشتركة للتعامل مع المكوّنات](./bindings#component-helpers). |
| `Transform` | `position` و`localPosition` و`rotation` و`localRotation` و`eulerAngles` و`localScale` و`parent` و`forward` و`up` و`right` و`Translate` و`Rotate` و`LookAt` و`Find`، وإمكانية المرور على الكائنات الفرعية واحدًا تلو الآخر، فضلًا عن `DetachChildren` و`SetParent` و`SetSiblingIndex` و`InverseTransformPoint` و`TransformDirection`. وترد قائمة الأعضاء في `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | يضيف `anchoredPosition` و`sizeDelta` و`pivot` و`anchorMin` و`anchorMax` و`offsetMin` و`offsetMax` و`GetWorldCorners` و`GetLocalCorners`. وترد قائمة الأعضاء في `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | أعضاء الأصناف الأساسية، وتقتصر في الغالب على `gameObject` و`transform` و`enabled` ومقارنة الكائنات للتحقّق من تساويها. |

### التصيير والمجسّمات الشبكية [#rendering--mesh]

| النوع المغلّف | ملاحظات |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled` و`material` و`sharedMaterial` و`materials` و`bounds` و`sortingLayer` و`sortingOrder` و`receiveShadows` و`shadowCastingMode`. يؤدّي ضبط `material` إلى استبدال الخامة، وهي عملية يقتصر السماح بها على نطاق `SELF`. وترد التفاصيل في `_LUAINSTANCE_ScriptedMeshRenderer` و`_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices` و`normals` و`tangents`، و`uv` ومن `uv2` إلى `uv8`، إلى جانب `colors` و`triangles` و`bounds` و`bindposes` و`boneWeights` و`blendShapeCount` و`GetBlendShapeName` و`SetVertices` و`SetTriangles` و`RecalculateNormals` و`RecalculateBounds` و`Clear`. وترد قائمة الأعضاء في `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | تشمل أنواع الأنسجة الأساسية أعضاء مثل `width` و`height` و`format` و`filterMode` و`wrapMode`. أُضيف `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) في النسخة الحالية من اللعبة، ويتيح `Texture2D` أيضًا `SetPixel` و`SetPixels` و`GetPixel` و`Apply` و`EncodeToPNG` و`EncodeToJPG` و`LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | ترد قائمة الأعضاء كاملةً في `_LUAINSTANCE_ScriptedCamera`، ومنها `fieldOfView` و`nearClipPlane` و`farClipPlane` و`orthographic` و`orthographicSize` و`clearFlags` و`backgroundColor` و`cullingMask` و`targetTexture` و`Render` و`ScreenPointToRay` و`WorldToScreenPoint` و`ScreenToWorldPoint` و`ViewportToWorldPoint`، إلى جانب خصائص كثيرة للقراءة فقط تخصّ مسار التصيير. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | بنية تجمع معاملات مرحلة الاستبعاد في مسار التصيير. |

### الحركة [#animation]

| النوع المغلّف | ملاحظات |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | مكوّن الحركة في النظام القديم، ويتيح التشغيل والتلاشي المتبادل والاستعلام عن حالة التشغيل عبر IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | حالة حركة في نظام الحركة القديم. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | أصول وحدات التحكّم في الحركة، وتتيح وحدة التحكّم لاستبدال الحركات الوصول إلى المقاطع عبر خاصية الفهرسة `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | أصل Avatar للهيكل البشري وقناعه. |
| `Motion` | الصنف الأساسي للحركة في شجرة المزج. |

تُرجع استعلامات مكوّن Animator قيمًا من البُنى المغلّفة `AnimatorClipInfo` و`AnimatorStateInfo` و`AnimatorTransitionInfo`.

### الفيزياء [#physics]

| النوع المغلّف | ملاحظات |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | نوع مغلّف لتجميعة المفاصل في Physics-X، يتيح إعدادات محرّكات المفاصل والمفاصل نفسها، إلى جانب `linearVelocity` و`AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled` و`isTrigger` و`material` و`sharedMaterial` و`bounds`، إضافةً إلى حقول الأبعاد بحسب النوع (`size` و`radius` و`center` و`height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | تشمل الأعضاء القياسية للمفاصل الفيزيائية `connectedBody` و`anchor` و`breakForce` و`xMotion` و`yMotion` و`zMotion`، وآلية تحريك لكل محور. |
| `Collision`, `Collision2D` | حمولة بيانات التصادم، وتشمل `relativeVelocity` و`contacts` و`impulse` و`gameObject` و`transform` و`rigidbody`. |
| `Cloth` | مكوّن لمحاكاة القماش. |
| `ConstantForce`, `ConstantForce2D` | مكوّنات تطبّق قوة ثابتة. |
| `PhysicsMaterial2D` | خامة للفيزياء ثنائية الأبعاد. |
| `PhysicsUpdateBehaviour2D` | الصنف الذي تستند إليه مؤثّرات الفيزياء ثنائية الأبعاد. |

### الفيزياء ثنائية الأبعاد [#physics-2d]

| النوع المغلّف | ملاحظات |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | الأصناف التي تستند إليها المفاصل ثنائية الأبعاد. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | مؤثّرات تعمل ضمن حقول فيزيائية ثنائية الأبعاد. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | مكوّنات التصادم ثنائية الأبعاد، وتتيح `size` و`radius` و`edgeRadius` و`usedByComposite`، إلى جانب استعلامات التلامس. |

### الصوت [#audio]

| النوع المغلّف | ملاحظات |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | إعداد مسبق للصدى داخل منطقة. |
| `AudioBehaviour` | الصنف الأساسي. |

### الجسيمات [#particles]

يتيح النوع المغلّف `ParticleSystem` بُنى متداخلة، هي `Burst` و`ColliderData` و`CollisionModule` و`ColorBySpeedModule` و`ColorOverLifetimeModule` و`CustomDataModule` و`EmissionModule` و`EmitParams` و`ExternalForcesModule` و`ForceOverLifetimeModule` و`InheritVelocityModule` و`LifetimeByEmitterSpeedModule` و`LightsModule` و`LimitVelocityOverLifetimeModule` و`SubEmittersModule` و`MinMaxGradient` و`NoiseModule` و`Particle` و`PlaybackState` و`RotationBySpeedModule` و`RotationOverLifetimeModule` و`ShapeModule` و`SizeBySpeedModule` و`SizeOverLifetimeModule` و`TextureSheetAnimationModule` و`TrailModule` و`Trails` و`VelocityOverLifetimeModule`. وتطابق كل بنية نظيرتها في Unity بالاسم، وتتيح خيارات التبديل ومنحنيات الحركة الخاصة بها. وترد قائمة الأعضاء كاملةً في `_LUAINSTANCE_ScriptedParticleSystem`.

### المشاهد والأصول والأنواع الأخرى [#misc--scene--assets]

| النوع المغلّف | ملاحظات |
| --- | --- |
| `Scene` | بنية تمثّل المشهد، وتضمّ `name` و`path` و`buildIndex` و`rootCount` و`GetRootGameObjects`. |
| `TextMesh` | نص ثلاثي الأبعاد من النظام القديم، ويتيح `text` و`font` و`fontSize` و`color` و`alignment`. |
| `BillboardAsset` | أصل للوحة تمثّل شجرة أو تحاكي مظهر مجسّم. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| النوع المغلّف | الوصف |
| --- | --- |
| `NavMesh` | دوال عمومية على مستوى النوع للاستعلام عن شبكة الملاحة، منها `SamplePosition` و`Raycast` و`CalculatePath` و`FindClosestEdge` و`allAreas` و`GetAreaNames`، ودوال للتعامل مع الروابط (`IsLinkActive` و`SetLinkActive` و`IsLinkOccupied` و`IsLinkValid` و`GetLinkOwner` و`SetLinkOwner`). تتاح هذه الأعضاء عبر `UnityEngineAI.NavMesh.*`، وترد قائمتها كاملةً في `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | مكوّن يتحكّم في تنقّل الوكيل، ويتيح `destination` و`speed` و`angularSpeed` و`acceleration` و`stoppingDistance` و`SetDestination` و`ResetPath` و`Warp` و`isStopped` و`remainingDistance` و`pathStatus`. وترد قائمة الأعضاء في `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | أصل يحتوي على بيانات شبكة الملاحة المحسوبة مسبقًا. |
| `NavMeshHit` | بنية تحمل نتيجة `SamplePosition` أو `Raycast`، وتشمل `position` و`normal` و`distance` و`mask` و`hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| النوع المغلّف | الوصف |
| --- | --- |
| `UIBehaviour` | الصنف الأساسي في uGUI، ومن أعضائه `IsActive` و`IsDestroyed`. |
| `AnimationTriggers` | أسماء معاملات إطلاق الحركة في `Selectable`، وهي `normalTrigger` و`highlightedTrigger` و`pressedTrigger` و`selectedTrigger` و`disabledTrigger`. |
| `BaseMeshEffect` | الصنف الأساسي لتأثيرات الواجهة التي تغيّر المجسّم الشبكي للعنصر. |
| `BaseRaycaster` | الصنف الأساسي للمكوّنات التي تفحص إصابة عناصر الواجهة بشعاع. |
| `Button` | الحدث `onClick` والخاصية `interactable` وإعداد الانتقال والدالة `OnSubmit`. وترد قائمة الأعضاء في `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | بنية تجمع إعدادات نمط النص، وهي `font` و`fontSize` و`fontStyle` و`alignment`. |
| `Graphic` | الصنف الأساسي للعناصر التي يمكن تصييرها في الواجهة، ويتيح `color` و`material` و`raycastTarget` و`canvas` و`SetVerticesDirty` و`SetLayoutDirty`. |
| `GraphicRaycaster` | مكوّن يفحص إصابة عناصر Canvas بشعاع، ومن أعضائه `ignoreReversedGraphics` و`blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | مؤشّر الحالة `maskable` للعناصر الرسومية الفرعية. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | الصنف الأساسي لعناصر الواجهة التي يمكن تحديدها، ويتيح `interactable` و`targetGraphic` و`transition` و`colors` و`spriteState` و`animationTriggers` و`navigation` و`Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
