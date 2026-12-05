---
title: "ربط UnityEngine"
description: "أنواع Unity المتاحة من Lua في ChilloutVR عبر وحدات UnityEngine وUnityEngine.AI وUnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "16facd4ab164"
---

تنفّذ معظم العمليات التي يجريها نصك البرمجي في المشهد عبر هذه الوحدات الثلاث. يتيح لك `require("UnityEngine")` أنواع Unity الأساسية، ومنها البُنى الرياضية وكائنات GameObject وأنواع التصيير والحركة والفيزياء والصوت والجسيمات. ويتيح لك `require("UnityEngine.AI")` أنواع الملاحة، بينما يتيح لك `require("UnityEngine.UI")` مكوّنات uGUI. تحتفظ الأعضاء المغلّفة بأسمائها في Unity، ويمكنك عادةً تعديل كائنات تقع داخل محتواك فقط.

يشرح [دليل الربط](./bindings) طريقة عمل الأصناف المغلّفة، وتوضّح صفحة [السياق والأذونات](./context-and-permissions) قواعد الوصول. تستخدم بنية اللعبة الحالية Unity 6، لذا توفّر الأصناف المغلّفة أعضاء أحدث من Unity، مثل `PhysicsMaterial` (الاسم الذي حلّ محلّ `PhysicMaterial`) و`transformHandle` و`GetEntityId` و`Time.timeAsRational`.

## `UnityEngine`

```lua
UnityEngine = require("UnityEngine")
```

هذه أكبر الوحدات، لذا يلخّص كل صف صنفًا مغلّفًا. إذا ورد اسم صنف مغلّف في أحد الصفوف، فارجع إليه لمعرفة جميع الأعضاء المتاحة في بنية اللعبة.

### البُنى الأساسية للرياضيات والهندسة

تتاح هذه البُنى بصيغة `_LUASTRUCT_Scripted<Name>` وتُمرّر بالقيمة. توفّر الوحدة أيضًا مُنشئات لها، مثل `UnityEngine.NewVector3(x, y, z)` و`UnityEngine.NewQuaternion(...)`.

| النوع المغلّف | الأعضاء |
| --- | --- |
| `Vector2` | `x` و`y`، والعمليات الحسابية والضرب النقطي والاستيفاء الخطي ومقدار المتّجه. راجع `_LUASTRUCT_ScriptedVector2`. |
| `Vector2Int` | متّجه ثنائي الأبعاد (2D) بقيم صحيحة. |
| `Vector3` | `x` و`y` و`z`، ومجموعة العمليات الرياضية الكاملة (`Cross` و`Dot` و`Lerp` و`Slerp` و`Project` و`Reflect` و`Distance` و`magnitude` و`normalized`). |
| `Vector3Int` | متّجه ثلاثي الأبعاد (3D) بقيم صحيحة. |
| `Vector4` | `x` و`y` و`z` و`w`، والاستيفاء الخطي والإسقاط والضرب النقطي والمسافة. |
| `Quaternion` | `x` و`y` و`z` و`w`، و`Euler` و`AngleAxis` و`LookRotation` و`Slerp` و`Inverse` و`RotateTowards`. |
| `Matrix4x4` | العمليات الأساسية لمصفوفة 4x4. |
| `Color` | `r` و`g` و`b` و`a`، و`Lerp` و`HSVToRGB` و`RGBToHSV`. |
| `Color32` | لون تُخزّن كل قناة فيه في بايت واحد. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | مستطيل بقيم صحيحة. |
| `RectOffset` | الهوامش اليسرى واليمنى والعلوية والسفلية. |
| `Bounds` | صندوق إحاطة محاذٍ للمحاور. يوفّر `center` و`extents` و`size` و`Contains` و`Encapsulate` و`Expand` و`Intersects` و`SqrDistance`. |
| `BoundsInt` | صندوق إحاطة محاذٍ للمحاور بقيم صحيحة. |
| `BoneWeight` | مجموعة قيم أوزان العظام في مجسّم شبكي مشوّه بالعظام. |
| `BoundingSphere` | المركز ونصف القطر. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | بيانات التلامس عند التصادم (`point` و`normal` و`separation` و`thisCollider` و`otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | بُنى معاملات المفاصل الفيزيائية. |
| `ArticulationDrive` | معاملات آلية تحريك تجميعة المفاصل. |
| `SphericalHarmonicsL2` | معاملات مسبار الإضاءة المحيطية. |
| `WheelHit` | عيّنة من تلامس WheelCollider مع الأرض. |
| `LayerMask` | دوال مساعدة للتعامل مع أقنعة الطبقات. |

### دوال مساعدة على مستوى النوع

تصل إليها عبر المثيل الوحيد للوحدة، مثل `UnityEngine.Mathf.Sin(x)`.

| النوع المغلّف | الأعضاء |
| --- | --- |
| `Mathf` | جميع أعضاء `Mathf` على مستوى النوع في Unity، ومنها `Sin` و`Cos` و`Lerp` و`Clamp` و`PerlinNoise` و`Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast` و`SphereCast` و`BoxCast` و`OverlapSphere` و`CheckSphere` و`gravity`. راجع `_LUAINSTANCE_ScriptedPhysics`. |
| `Graphics` | دوال مساعدة لنقل بيانات الأنسجة والرسم. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | تفعّل تحسين بيانات الموضع والدوران والمقياس للهيكل البشري أو تلغيه. |
| `AudioRenderer`, `AudioSettings` | إعدادات التشغيل الصوتي. |
| `RenderSettings` | خلفية السماء والإضاءة المحيطية والضباب. |
| `Compass` | بوصلة الأجهزة المحمولة. يمكنك الوصول إليها من Lua، وقد لا تعمل في وضع سطح المكتب. |

### تسلسل GameObject والمكوّنات وTransform

| النوع المغلّف | أبرز الأعضاء |
| --- | --- |
| `UnityEngine.Object` | الصنف الأساسي لجميع كائنات Unity. يوفّر `name` و`GetInstanceID` و`ToString` و`Destroy` و`DestroyImmediate` (تخضع للتحقّق من صلاحية الوصول)، ومقارنة الكائنات للتحقّق من تساويها. |
| `GameObject` | `name` و`tag` و`layer` و`activeSelf` و`activeInHierarchy` و`transform` و`SetActive` و`AddComponent(typeName)` و`GetComponent(typeName)` و`GetComponentInChildren` و`GetComponents` و`TryGetComponent`. يعتمد البحث عن المكوّنات على [الدوال المساعدة المشتركة للمكوّنات](./bindings#component-helpers). |
| `Transform` | `position` و`localPosition` و`rotation` و`localRotation` و`eulerAngles` و`localScale` و`parent` و`forward` و`up` و`right` و`Translate` و`Rotate` و`LookAt` و`Find`، وإمكانية المرور على الكائنات الفرعية، و`DetachChildren` و`SetParent` و`SetSiblingIndex` و`InverseTransformPoint` و`TransformDirection`. راجع `_LUAINSTANCE_ScriptedTransform`. |
| `RectTransform` | يضيف `anchoredPosition` و`sizeDelta` و`pivot` و`anchorMin` و`anchorMax` و`offsetMin` و`offsetMax` و`GetWorldCorners` و`GetLocalCorners`. راجع `_LUAINSTANCE_ScriptedRectTransform`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | واجهات الأصناف الأساسية. توفّر في الغالب `gameObject` و`transform` و`enabled` ومقارنة الكائنات للتحقّق من تساويها. |

### التصيير والمجسّمات الشبكية

| النوع المغلّف | ملاحظات |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled` و`material` و`sharedMaterial` و`materials` و`bounds` و`sortingLayer` و`sortingOrder` و`receiveShadows` و`shadowCastingMode`. يبدّل ضبط `material` الخامة، ويقتصر على نطاق `SELF`. راجع `_LUAINSTANCE_ScriptedMeshRenderer` و`_LUAINSTANCE_ScriptedSkinnedMeshRenderer`. |
| `Mesh` | `vertices` و`normals` و`tangents` و`uv` ومن `uv2` إلى `uv8`، و`colors` و`triangles` و`bounds` و`bindposes` و`boneWeights` و`blendShapeCount` و`GetBlendShapeName` و`SetVertices` و`SetTriangles` و`RecalculateNormals` و`RecalculateBounds` و`Clear`. راجع `_LUAINSTANCE_ScriptedMesh`. |
| `MeshFilter` | `mesh`, `sharedMesh`. |
| `Material` | `color`, `mainTexture`, `mainTextureOffset`, `mainTextureScale`, `shader`, `SetColor`, `SetFloat`, `SetInt`, `SetVector`, `SetMatrix`, `SetTexture`, `GetColor`, `GetFloat`, `GetVector`, `HasProperty`, `EnableKeyword`, `DisableKeyword`. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | أنواع الأنسجة الأساسية. تشمل `width` و`height` و`format` و`filterMode` و`wrapMode`. أُضيف `GraphicsTexture` (`UnityEngine.Rendering.GraphicsTexture`) في بنية اللعبة الحالية. يضيف `Texture2D` الأعضاء `SetPixel` و`SetPixels` و`GetPixel` و`Apply` و`EncodeToPNG` و`EncodeToJPG` و`LoadImage`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | راجع `_LUAINSTANCE_ScriptedCamera` لجميع الأعضاء. تشمل `fieldOfView` و`nearClipPlane` و`farClipPlane` و`orthographic` و`orthographicSize` و`clearFlags` و`backgroundColor` و`cullingMask` و`targetTexture` و`Render` و`ScreenPointToRay` و`WorldToScreenPoint` و`ScreenToWorldPoint` و`ViewportToWorldPoint`، والعديد من خصائص مسار التصيير المتاحة للقراءة فقط. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`, `SetSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | بنية معاملات مرحلة الاستبعاد في مسار التصيير. |

### الحركة

| النوع المغلّف | ملاحظات |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | مكوّن الحركة القديم (التشغيل والمزج التدريجي وIsPlaying). |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | حالة حركة من النظام القديم. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | أصول وحدات تحكّم Animator. تتيح وحدة تحكّم الاستبدال الوصول إلى المقاطع عبر خاصية الفهرسة `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | أصل الشخصية ذات الهيكل البشري وقناعه. |
| `Motion` | الصنف الأساسي للحركات في شجرة المزج. |

تتوفّر البُنى `AnimatorClipInfo` و`AnimatorStateInfo` و`AnimatorTransitionInfo` بصيغة مغلّفة أيضًا. وهي أنواع القيم التي تُرجعها استعلامات Animator.

### الفيزياء

| النوع المغلّف | ملاحظات |
| --- | --- |
| `Rigidbody` | `mass`, `drag`, `angularDrag`, `useGravity`, `isKinematic`, `velocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | صنف مغلّف لتجميعة مفاصل Physics-X. يوفّر إعدادات آليات التحريك والمفاصل، و`linearVelocity` و`AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled` و`isTrigger` و`material` و`sharedMaterial` و`bounds`، وحقول الأبعاد الخاصة بكل نوع (`size` و`radius` و`center` و`height`). |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | الأعضاء القياسية للمفاصل الفيزيائية. تشمل `connectedBody` و`anchor` و`breakForce` و`xMotion` و`yMotion` و`zMotion` وآلية تحريك لكل محور. |
| `Collision`, `Collision2D` | حمولة بيانات التصادم. تشمل `relativeVelocity` و`contacts` و`impulse` و`gameObject` و`transform` و`rigidbody`. |
| `Cloth` | مكوّن لمحاكاة القماش. |
| `ConstantForce`, `ConstantForce2D` | يطبّق قوة ثابتة. |
| `PhysicsMaterial2D` | خامة فيزيائية ثنائية الأبعاد (2D). |
| `PhysicsUpdateBehaviour2D` | الصنف الأساسي لمؤثّرات الفيزياء ثنائية الأبعاد (2D). |

### الفيزياء ثنائية الأبعاد (2D)

| النوع المغلّف | ملاحظات |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | الأصناف الأساسية للمفاصل ثنائية الأبعاد (2D). |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | مؤثّرات الحقول الفيزيائية ثنائية الأبعاد (2D). |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | مكوّنات Collider ثنائية الأبعاد (2D). توفّر `size` و`radius` و`edgeRadius` و`usedByComposite` واستعلامات التلامس. |

### الصوت

| النوع المغلّف | ملاحظات |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | `volume`, `pause`. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`, `SetData`. |
| `AudioReverbZone` | إعداد مسبق لتردّد الصدى في منطقة. |
| `AudioBehaviour` | الصنف الأساسي. |

### الجسيمات

يوفّر الصنف المغلّف `ParticleSystem` البُنى المتداخلة التالية: `Burst` و`ColliderData` و`CollisionModule` و`ColorBySpeedModule` و`ColorOverLifetimeModule` و`CustomDataModule` و`EmissionModule` و`EmitParams` و`ExternalForcesModule` و`ForceOverLifetimeModule` و`InheritVelocityModule` و`LifetimeByEmitterSpeedModule` و`LightsModule` و`LimitVelocityOverLifetimeModule` و`SubEmittersModule` و`MinMaxGradient` و`NoiseModule` و`Particle` و`PlaybackState` و`RotationBySpeedModule` و`RotationOverLifetimeModule` و`ShapeModule` و`SizeBySpeedModule` و`SizeOverLifetimeModule` و`TextureSheetAnimationModule` و`TrailModule` و`Trails` و`VelocityOverLifetimeModule`. تطابق كل بنية وحدة Unity التي تحمل الاسم نفسه، وتتيح خيارات تبديلها ومنحنيات حركتها. تجد جميع الأعضاء في `_LUAINSTANCE_ScriptedParticleSystem`.

### المشاهد والأصول وأنواع أخرى

| النوع المغلّف | ملاحظات |
| --- | --- |
| `Scene` | بنية المشهد. توفّر `name` و`path` و`buildIndex` و`rootCount` و`GetRootGameObjects`. |
| `TextMesh` | نص ثلاثي الأبعاد (3D) من النظام القديم. يوفّر `text` و`font` و`fontSize` و`color` و`alignment`. |
| `BillboardAsset` | لوحة ثنائية الأبعاد لتمثيل شجرة أو لتقريب شكل مجسّم. |

## `UnityEngine.AI`

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| النوع المغلّف | الوصف |
| --- | --- |
| `NavMesh` | دوال مساعدة عمومية على مستوى النوع للاستعلام عن شبكة الملاحة. تشمل `SamplePosition` و`Raycast` و`CalculatePath` و`FindClosestEdge` و`allAreas` و`GetAreaNames`، ودوال التعامل مع الروابط (`IsLinkActive` و`SetLinkActive` و`IsLinkOccupied` و`IsLinkValid` و`GetLinkOwner` و`SetLinkOwner`). تصل إليها عبر `UnityEngineAI.NavMesh.*`. راجع `_LUASTATIC_ScriptedNavMesh`. |
| `NavMeshAgent` | مكوّن وكيل الملاحة. يوفّر `destination` و`speed` و`angularSpeed` و`acceleration` و`stoppingDistance` و`SetDestination` و`ResetPath` و`Warp` و`isStopped` و`remainingDistance` و`pathStatus`. راجع `_LUAINSTANCE_ScriptedNavMeshAgent`. |
| `NavMeshData` | أصل يحفظ شبكة الملاحة بعد بنائها. |
| `NavMeshHit` | بنية النتيجة من `SamplePosition` أو `Raycast`. تشمل `position` و`normal` و`distance` و`mask` و`hit`. |

## `UnityEngine.UI`

```lua
UI = require("UnityEngine.UI")
```

| النوع المغلّف | الوصف |
| --- | --- |
| `UIBehaviour` | الصنف الأساسي في uGUI، ويضم `IsActive` و`IsDestroyed`. |
| `AnimationTriggers` | مجموعة أسماء المشغّلات لـ `Selectable` (`normalTrigger` و`highlightedTrigger` و`pressedTrigger` و`selectedTrigger` و`disabledTrigger`). |
| `BaseMeshEffect` | الصنف الأساسي لتأثيرات الواجهة التي تعدّل المجسّم الشبكي. |
| `BaseRaycaster` | الصنف الأساسي لفحص الإصابة بشعاع في واجهة المستخدم. |
| `Button` | الحدث `onClick`، والخاصية `interactable`، والانتقال، والدالة `OnSubmit`. راجع `_LUAINSTANCE_ScriptedButton`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`, `onValueChanged`. |
| `FontData` | بنية نمط النص. تشمل `font` و`fontSize` و`fontStyle` و`alignment`. |
| `Graphic` | الصنف الأساسي للعناصر القابلة للتصيير في الواجهة. يوفّر `color` و`material` و`raycastTarget` و`canvas` و`SetVerticesDirty` و`SetLayoutDirty`. |
| `GraphicRaycaster` | يفحص الإصابة بشعاع على Canvas. يوفّر `ignoreReversedGraphics` و`blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `onValueChanged`, `onEndEdit`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | علم `maskable` لعناصر الواجهة الرسومية الفرعية. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`, `onValueChanged`. |
| `Selectable` | الصنف الأساسي لعناصر الواجهة القابلة للتحديد. يوفّر `interactable` و`targetGraphic` و`transition` و`colors` و`spriteState` و`animationTriggers` و`navigation` و`Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`, `onValueChanged`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`, `onValueChanged`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |
