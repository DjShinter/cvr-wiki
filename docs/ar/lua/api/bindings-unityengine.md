---
title: "ربط UnityEngine"
description: "أنواع Unity المتاحة لنصوص Lua في ChilloutVR عبر وحدات UnityEngine وUnityEngine.AI وUnityEngine.UI."
tags: [lua, api, bindings, unity]
source: "ABI.Scripting.CVRSTL.Common.Modules.UnityEngineLuaModule (Assembly-CSharp.dll)"
sourceHash: "b7b9d572684d"
---

تتم معظم العمليات التي يجريها النص البرمجي في المشهد عبر هذه الوحدات الثلاث. يتيح `require("UnityEngine")` أنواع Unity الأساسية (البُنى الرياضية وكائنات GameObject والتصيير والحركة والفيزياء والصوت والجسيمات)، ويتيح `require("UnityEngine.AI")` أنواع الملاحة، بينما يتيح `require("UnityEngine.UI")` مكوّنات uGUI. تحتفظ الأعضاء بأسمائها في Unity، لذا يوضّح توثيق Unity نفسه وظائفها. يمكن قراءة أعضاء أي كائن يمكن للنص البرمجي الوصول إليه، لكن دوال الضبط ومعظم الدوال التي تعدّل الكائنات لا تعمل إلا على الكائنات الواقعة ضمن محتوى النص البرمجي نفسه (ترد الاستثناءات في [السياق والأذونات](./context-and-permissions#reading-and-changing-objects)).

لا تتاح جميع أعضاء أنواع Unity. تسرد الجداول الأعضاء التي تحتاج إليها معظم النصوص البرمجية دون استقصاء جميع صيغ التحميل الزائد، ويؤدي استخدام عضو غير متاح إلى ظهور خطأ. تعمل اللعبة على Unity 6، لذا تتاح في Lua أسماء Unity 6 مثل `Rigidbody.linearVelocity` و`linearDamping` و`angularDamping` (وتظل الأسماء القديمة `velocity` و`drag` و`angularDrag` صالحة كأسماء بديلة)، بالإضافة إلى أعضاء أحدث مثل `GetEntityId` و`Time.timeAsRational`. يشرح [دليل الربط](./bindings) آلية عمل القيم وعوامل التشغيل والمُنشئات، وترد قواعد الوصول في [السياق والأذونات](./context-and-permissions).

## `UnityEngine` [#unityengine]

```lua
UnityEngine = require("UnityEngine")
```

هذه أكبر الوحدات، لذا يلخّص كل صف أبرز خصائص النوع ودواله. تقتصر أربعة أنواع على نصوص العوالم، وهي `Mesh` و`MeshFilter` و`CharacterController` و`RenderSettings`. يؤدي أي استخدام لها في نص أفاتار أو عنصر قابل للاستدعاء إلى ظهور خطأ.

### الرياضيات والهندسة الأساسية (البُنى) [#core-math--geometry-structs]

هذه أنواع قيمة، أي إن قراءتها تُرجع نسخة منها. تُنشأ باستدعاء النوع مباشرةً، كما في `UnityEngine.Vector3(x, y, z)`، أو باستخدام الدالة المقابلة له، مثل `UnityEngine.NewVector3(x, y, z)` و`UnityEngine.NewQuaternion(x, y, z, w)`.

| النوع | الأعضاء |
| --- | --- |
| `Vector2` | `x` و`y`، والعمليات الحسابية والضرب النقطي والاستيفاء الخطي ومقدار المتّجه. |
| `Vector2Int` | متّجه ثنائي الأبعاد بمركّبات صحيحة. |
| `Vector3` | `x` و`y` و`z`، ومجموعة الأعضاء الرياضية الكاملة (`Cross` و`Dot` و`Lerp` و`Slerp` و`Project` و`Reflect` و`Distance` و`magnitude` و`normalized`). |
| `Vector3Int` | متّجه ثلاثي الأبعاد بمركّبات صحيحة. |
| `Vector4` | `x` و`y` و`z` و`w`، والاستيفاء الخطي والإسقاط والضرب النقطي وحساب المسافة. |
| `Quaternion` | `x`, `y`, `z`, `w`، و`Euler`, `AngleAxis`, `LookRotation`, `Slerp`, `Inverse`, `RotateTowards`. |
| `Matrix4x4` | العمليات الأساسية للمصفوفات ذات الأبعاد 4x4. |
| `Color` | `r`, `g`, `b`, `a`، و`Lerp`, `HSVToRGB`, `RGBToHSV`. |
| `Color32` | لون مُمثّل ببايت لكل قناة. |
| `Rect` | `x`, `y`, `width`, `height`, `Contains`, `Overlaps`. |
| `RectInt` | مستطيل بإحداثيات وأبعاد صحيحة. |
| `RectOffset` | الهوامش اليسرى واليمنى والعلوية والسفلية. |
| `Bounds` | صندوق إحاطة محاذٍ للمحاور، ويتيح `center` و`extents` و`size` و`Contains` و`Encapsulate` و`Expand` و`Intersects` و`SqrDistance`. |
| `BoundsInt` | صندوق إحاطة محاذٍ للمحاور بقيم صحيحة. |
| `BoneWeight` | مجموعة قيم لأوزان العظام في مجسّم شبكي يتحرّك مع العظام. |
| `BoundingSphere` | المركز ونصف القطر. |
| `RaycastHit`, `RaycastHit2D` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `textureCoord`. |
| `ContactPoint` | نقطة التلامس عند التصادم (`point` و`normal` و`separation` و`thisCollider` و`otherCollider`). |
| `ConstraintSource` | `sourceTransform`, `weight`. |
| `JointDrive`, `JointLimits`, `JointMotor`, `JointSpring`, `SoftJointLimit`, `SoftJointLimitSpring` | بُنى معاملات المفاصل الفيزيائية. |
| `ArticulationDrive` | معاملات آلية تحريك تجميعة المفاصل. |
| `SphericalHarmonicsL2` | معاملات مسبار الإضاءة المحيطة. |
| `WheelHit` | عيّنة من بيانات تلامس Wheel Collider مع الأرض. |
| `LayerMask` | دوال مساعدة للتعامل مع قناع بتات الطبقات. |

### الدوال المساعدة على مستوى النوع [#static-helpers]

تتاح هذه الأعضاء عبر المثيل الوحيد للوحدة، كما في `UnityEngine.Mathf.Sin(x)`.

| النوع | الأعضاء |
| --- | --- |
| `Mathf` | جميع أعضاء `Mathf` على مستوى النوع في Unity، ومنها `Sin` و`Cos` و`Lerp` و`Clamp` و`PerlinNoise` و`Approximately`. |
| `Time` | `time`, `deltaTime`, `fixedDeltaTime`, `timeScale`, `frameCount`. |
| `Random` | `value`, `Range`, `insideUnitSphere`, `onUnitSphere`, `rotation`. |
| `Physics` | `Raycast` و`SphereCast` و`BoxCast` و`Linecast` و`OverlapSphere` و`CheckSphere` و`gravity` و`AllLayers`. تقتصر `IgnoreLayerCollision` على نصوص العوالم. عند تمرير موضع واتجاه، تستقبل `Raycast` الوسائط `(origin, direction, maxDistance, layerMask, queryTriggerInteraction)` وتُرجع مؤشّر الإصابة و`RaycastHit`. |
| `Graphics` | دوال مساعدة لنقل بيانات الأنسجة والرسم. |
| `ColorUtility` | `TryParseHtmlString`, `ToHtmlStringRGB`. |
| `AnimatorUtility` | تفعيل تحسين مكوّنات Transform في الهيكل البشري أو إلغاؤه. |
| `AudioRenderer`, `AudioSettings` | إعدادات تشغيل الصوت. |
| `RenderSettings` | يقتصر على نصوص العوالم. `skybox`، والإضاءة المحيطة (`ambientLight` و`ambientMode` وما يتعلّق بهما)، والضباب (`fog` و`fogColor` و`fogDensity` وما يتعلّق بها). |
| `Compass` | بوصلة الأجهزة المحمولة. تتاح في Lua، لكن قد لا يكون لها أثر على أجهزة سطح المكتب. |

### التسلسل الهرمي لكائنات GameObject والمكوّنات وTransform [#gameobject-tree-components-transforms]

| النوع | أبرز الأعضاء |
| --- | --- |
| `UnityEngine.Object` | الصنف الأساسي لجميع كائنات Unity، ويتيح `name` و`GetInstanceID` و`GetEntityId` و`ToString` والمقارنة للتحقّق من تساوي الكائنات. لا تتاح `Destroy`، لذا يمكن إخفاء الكائنات باستخدام `SetActive(false)`. |
| `GameObject` | `name` و`tag` و`layer` و`activeSelf` و`activeInHierarchy` و`transform` و`SetActive` و`GetComponent(typeName)` و`GetComponentInChildren` و`GetComponents` و`TryGetComponent`. لا تتاح `AddComponent`. تتلقّى دوال البحث عن المكوّنات اسم النوع، كما هو موضّح في [الدوال المساعدة للتعامل مع المكوّنات](./bindings#component-helpers). تنشئ `UnityEngine.GameObject(name)` كائنًا، وتقتصر `Instantiate` و`CreatePrimitive` على نصوص العوالم. |
| `Transform` | `position`, `localPosition`, `rotation`, `localRotation`, `eulerAngles`, `localEulerAngles`, `localScale`, `lossyScale`, `parent`, `root`, `forward`, `up`, `right`, `Translate`, `Rotate`, `LookAt`, `Find`, `childCount`, `GetChild`, `SetParent`, `IsChildOf`, `GetSiblingIndex`, `SetSiblingIndex`, `TransformPoint`, `InverseTransformPoint`, `TransformDirection`, `InverseTransformDirection`. |
| `RectTransform` | يضيف `anchoredPosition` و`anchoredPosition3D` و`sizeDelta` و`pivot` و`anchorMin` و`anchorMax` و`offsetMin` و`offsetMax`. |
| `Component`, `Behaviour`, `MonoBehaviour`, `ScriptableObject`, `StateMachineBehaviour`, `TrackedReference` | أعضاء الأصناف الأساسية، وأبرزها `gameObject` و`transform` و`enabled` والمقارنة للتحقّق من التساوي. |

### التصيير والمجسّمات الشبكية [#rendering--mesh]

| النوع | ملاحظات |
| --- | --- |
| `Renderer`, `MeshRenderer`, `SkinnedMeshRenderer`, `BillboardRenderer`, `CanvasRenderer` | `enabled` و`material` و`sharedMaterial` و`materials` و`sharedMaterials` و`bounds` و`sortingLayerName` و`sortingLayerID` و`sortingOrder` و`receiveShadows` و`shadowCastingMode`. يضيف `SkinnedMeshRenderer` كلًا من `GetBlendShapeWeight` و`SetBlendShapeWeight` و`rootBone` و`bones`. يقتصر تغيير الخامة على مكوّنات التصيير الواقعة ضمن محتوى النص البرمجي نفسه. |
| `Mesh` | يقتصر على نصوص العوالم. `vertices` و`normals` و`tangents` ومن `uv` إلى `uv8` و`colors` و`triangles` و`bounds` و`bindposes` و`boneWeights` و`blendShapeCount` و`GetBlendShapeName` و`SetVertices` و`SetTriangles` و`RecalculateNormals` و`RecalculateBounds` و`Clear`. يُنشأ باستخدام `UnityEngine.Mesh()`، ويعرض [مثال إنشاء مجسّم شبكي وقت التشغيل](../examples/runtime-mesh-gen) طريقة بناء مكعّب. |
| `MeshFilter` | يقتصر على نصوص العوالم. `mesh`. |
| `Material` | `color` و`mainTexture` و`mainTextureOffset` و`mainTextureScale` و`shader` و`renderQueue` و`SetColor` و`SetFloat` و`SetInteger` و`SetVector` و`SetMatrix` و`SetTexture` و`GetColor` و`GetFloat` و`GetInteger` و`GetVector` و`HasProperty` و`EnableKeyword` و`DisableKeyword`. يتعذّر إنشاء الخامات من Lua. |
| `Texture`, `Texture2D`, `Texture3D`, `RenderTexture`, `Cubemap`, `CubemapArray`, `GraphicsTexture` | `width` و`height` و`format` و`filterMode` و`wrapMode`. يضيف `Texture2D` كلًا من `SetPixel` و`SetPixels` و`GetPixel` و`GetPixels` و`ReadPixels` و`Apply`. لا يمكن إنشاء أيّ من هذه الأنواع في Lua سوى `Cubemap` و`CubemapArray`. |
| `Shader` | `Find(name)`, `isSupported`, `passCount`, `renderQueue`. |
| `Camera` | `fieldOfView` و`nearClipPlane` و`farClipPlane` و`orthographic` و`orthographicSize` و`clearFlags` و`backgroundColor` و`cullingMask` و`targetTexture` و`Render` و`ScreenPointToRay` و`WorldToScreenPoint` و`ScreenToWorldPoint` و`ViewportToWorldPoint`، بالإضافة إلى العديد من خصائص التصيير التي تتاح للقراءة فقط. تقتصر `GetSkyboxMaterial` على نصوص العوالم. |
| `Canvas` | `renderMode`, `worldCamera`, `sortingOrder`, `pixelPerfect`, `planeDistance`. |
| `CanvasGroup` | `alpha`, `interactable`, `blocksRaycasts`. |
| `LookAtConstraint`, `AimConstraint`, `ParentConstraint`, `PositionConstraint`, `RotationConstraint`, `ScaleConstraint` | `weight`, `constraintActive`, `AddSource`, `RemoveSource`. |
| `Gradient` | `colorKeys`, `alphaKeys`, `Evaluate`, `mode`. |
| `ScriptableCullingParameters` | بنية معاملات مرحلة الاستبعاد في مسار التصيير. |

### الحركة [#animation]

| النوع | ملاحظات |
| --- | --- |
| `Animator` | `runtimeAnimatorController`, `avatar`, `rootPosition`, `rootRotation`, `applyRootMotion`, `speed`, `updateMode`, `cullingMode`, `GetFloat`/`SetFloat`, `GetBool`/`SetBool`, `GetInteger`/`SetInteger`, `SetTrigger`, `ResetTrigger`, `IsInTransition`, `Play`, `CrossFade`, `GetCurrentAnimatorStateInfo`, `GetLayerWeight`, `SetLayerWeight`, `GetIKPosition`, `SetIKPosition`, `SetIKRotation`, `GetBoneTransform`. |
| `Animation` | مكوّن الحركة في النظام القديم، ويتيح التشغيل والتلاشي المتبادل والاستعلام عن حالة التشغيل عبر IsPlaying. |
| `AnimationClip` | `name`, `length`, `frameRate`, `wrapMode`, `events`. |
| `AnimationCurve` | `keys`, `Evaluate`, `AddKey`, `MoveKey`. |
| `AnimationEvent` | `functionName`, `time`, `floatParameter`, `intParameter`, `stringParameter`. |
| `AnimationState` | حالة حركة في نظام الحركة القديم. |
| `AnimatorOverrideController`, `RuntimeAnimatorController` | أصول وحدات التحكّم في الحركة. تتيح وحدة التحكّم لاستبدال الحركات الوصول إلى المقاطع باستخدام خاصية الفهرسة `this[clipName]`. |
| `AnimatorControllerParameter` | `name`, `type`, `defaultFloat`, `defaultInt`, `defaultBool`. |
| `Avatar`, `AvatarMask` | أصل Avatar للهيكل البشري وقناعه. |
| `Motion` | الصنف الأساسي للحركة في شجرة المزج. |

تتاح أيضًا البُنى `AnimatorClipInfo` و`AnimatorStateInfo` و`AnimatorTransitionInfo`، وهي أنواع القيمة التي تُرجعها استعلامات مكوّن Animator.

### الفيزياء [#physics]

| النوع | ملاحظات |
| --- | --- |
| `Rigidbody` | `mass`, `linearDamping`, `angularDamping`, `useGravity`, `isKinematic`, `linearVelocity`, `angularVelocity`, `position`, `rotation`, `AddForce`, `AddTorque`, `AddForceAtPosition`, `MovePosition`, `MoveRotation`, `Sleep`, `WakeUp`, `IsSleeping`. |
| `ArticulationBody` | تجميعة مفاصل تشمل إعدادات آليات التحريك والمفاصل، إلى جانب `linearVelocity` و`AddForce`. |
| `Collider`, `BoxCollider`, `SphereCollider`, `CapsuleCollider`, `MeshCollider`, `WheelCollider`, `TerrainCollider`, `CharacterController` | `enabled` و`isTrigger` و`material` و`sharedMaterial` و`bounds`، وحقول الأبعاد الخاصة بكل نوع (`size` و`radius` و`center` و`height`). يقتصر `CharacterController` على نصوص العوالم. |
| `CharacterJoint`, `ConfigurableJoint`, `FixedJoint`, `HingeJoint`, `SpringJoint`, `Joint` | الأعضاء القياسية للمفاصل الفيزيائية، ومنها `connectedBody` و`anchor` و`breakForce` و`xMotion` و`yMotion` و`zMotion` وآلية تحريك لكل محور. |
| `Collision`, `Collision2D` | حمولة بيانات التصادم، وتشمل `relativeVelocity` و`contacts` و`impulse` و`gameObject` و`transform` و`rigidbody`. |
| `Cloth` | مكوّن لمحاكاة القماش. |
| `ConstantForce`, `ConstantForce2D` | مكوّنات تطبّق قوة ثابتة. |
| `PhysicsMaterial2D` | خامة للفيزياء ثنائية الأبعاد. |
| `PhysicsUpdateBehaviour2D` | الصنف الأساسي لمؤثّرات الفيزياء ثنائية الأبعاد. |

### الفيزياء ثنائية الأبعاد [#physics-2d]

| النوع | ملاحظات |
| --- | --- |
| `AnchoredJoint2D`, `Joint2D` | الأصناف الأساسية للمفاصل ثنائية الأبعاد. |
| `AreaEffector2D`, `BuoyancyEffector2D`, `Effector2D` | مؤثّرات الحقول الفيزيائية ثنائية الأبعاد. |
| `BoxCollider2D`, `CapsuleCollider2D`, `CircleCollider2D`, `CompositeCollider2D`, `Collider2D` | مكوّنات التصادم ثنائية الأبعاد، وتتيح `size` و`radius` و`edgeRadius` واستعلامات التلامس. |

### الصوت [#audio]

| النوع | ملاحظات |
| --- | --- |
| `AudioSource` | `clip`, `outputAudioMixerGroup`, `volume`, `pitch`, `mute`, `loop`, `priority`, `spatialBlend`, `dopplerLevel`, `rolloffMode`, `minDistance`, `maxDistance`, `Play`, `PlayOneShot`, `Stop`, `Pause`, `UnPause`, `isPlaying`, `time`, `timeSamples`. |
| `AudioListener` | المكوّن نفسه (`enabled` و`velocityUpdateMode`). لا تتاح خاصية مستوى الصوت العمومي لمستمع الصوت. |
| `AudioClip` | `length`, `samples`, `channels`, `frequency`, `loadState`, `GetData`. |
| `AudioReverbZone` | إعداد مسبق للصدى داخل منطقة. |
| `AudioBehaviour` | الصنف الأساسي. |

### الجسيمات [#particles]

يتضمّن `ParticleSystem` أنواع الوحدات التالية: `Burst` و`ColliderData` و`CollisionModule` و`ColorBySpeedModule` و`ColorOverLifetimeModule` و`CustomDataModule` و`EmissionModule` و`EmitParams` و`ExternalForcesModule` و`ForceOverLifetimeModule` و`InheritVelocityModule` و`LifetimeByEmitterSpeedModule` و`LightsModule` و`LimitVelocityOverLifetimeModule` و`SubEmittersModule` و`MinMaxGradient` و`NoiseModule` و`Particle` و`PlaybackState` و`RotationBySpeedModule` و`RotationOverLifetimeModule` و`ShapeModule` و`SizeBySpeedModule` و`SizeOverLifetimeModule` و`TextureSheetAnimationModule` و`TrailModule` و`Trails` و`VelocityOverLifetimeModule`. يطابق كل نوع الوحدة التي تحمل الاسم نفسه في Unity، ويتيح خيارات تبديلها ومنحنياتها.

### المشاهد والأصول والأنواع الأخرى [#misc--scene--assets]

| النوع | ملاحظات |
| --- | --- |
| `Scene` | `name`, `path`, `buildIndex`, `rootCount`, `isLoaded`, `IsValid`. |
| `TextMesh` | نص ثلاثي الأبعاد من النظام القديم، ويتيح `text` و`font` و`fontSize` و`color` و`alignment`. |
| `BillboardAsset` | أصل للوحة تواجه الكاميرا لتمثيل شجرة أو محاكاة مظهر مجسّم. |

## `UnityEngine.AI` [#unityengineai]

```lua
UnityEngineAI = require("UnityEngine.AI")
```

| النوع | الوصف |
| --- | --- |
| `NavMesh` | استعلامات شبكة الملاحة، ومنها `SamplePosition` و`Raycast` و`CalculatePath` و`FindClosestEdge` و`AllAreas` و`GetAreaNames`، ودوال مساعدة للتعامل مع الروابط (`IsLinkActive` و`SetLinkActive` و`IsLinkOccupied` و`IsLinkValid` و`GetLinkOwner` و`SetLinkOwner`). تتاح عبر `UnityEngineAI.NavMesh.*`. |
| `NavMeshAgent` | مكوّن يتحكّم في تنقّل الوكيل، ويتيح `destination` و`speed` و`angularSpeed` و`acceleration` و`stoppingDistance` و`SetDestination` و`ResetPath` و`Warp` و`isStopped` و`remainingDistance` و`pathStatus`. |
| `NavMeshData` | أصل شبكة الملاحة المحسوبة مسبقًا. |
| `NavMeshHit` | بنية تحمل نتيجة `SamplePosition` أو `Raycast`، وتشمل `position` و`normal` و`distance` و`mask` و`hit`. |

## `UnityEngine.UI` [#unityengineui]

```lua
UI = require("UnityEngine.UI")
```

| النوع | الوصف |
| --- | --- |
| `UIBehaviour` | الصنف الأساسي في uGUI، ويتيح `IsActive` و`IsDestroyed`. |
| `AnimationTriggers` | مجموعة أسماء معاملات الإطلاق في `Selectable` (`normalTrigger` و`highlightedTrigger` و`pressedTrigger` و`selectedTrigger` و`disabledTrigger`). |
| `BaseMeshEffect` | الصنف الأساسي لتأثيرات الواجهة التي تعدّل المجسّم الشبكي. |
| `BaseRaycaster` | الصنف الأساسي لمكوّنات فحص الإصابة بشعاع في الواجهة. |
| `Button` | `interactable` وإعداد الانتقال و`OnSubmit`. |
| `CanvasScaler` | `uiScaleMode`, `referenceResolution`, `screenMatchMode`, `matchWidthOrHeight`, `dynamicPixelsPerUnit`. |
| `Dropdown` | `value`, `options`, `captionText`, `captionImage`, `itemText`, `itemImage`, `template`. |
| `FontData` | بنية لنمط النص، تشمل `font` و`fontSize` و`fontStyle` و`alignment`. |
| `Graphic` | الصنف الأساسي لعناصر الواجهة القابلة للتصيير، ويتيح `color` و`raycastTarget` و`canvas` و`mainTexture` و`CrossFadeColor` و`CrossFadeAlpha`. |
| `GraphicRaycaster` | مكوّن لفحص إصابة عناصر Canvas بشعاع، ويتيح `ignoreReversedGraphics` و`blockingObjects`. |
| `GridLayoutGroup` | `cellSize`, `spacing`, `startCorner`, `startAxis`, `constraint`, `constraintCount`, `childAlignment`. |
| `HorizontalLayoutGroup`, `VerticalLayoutGroup`, `HorizontalOrVerticalLayoutGroup`, `LayoutGroup` | `spacing`, `childAlignment`, `childForceExpandWidth`/Height, `childControlWidth`/Height. |
| `Image` | `sprite`, `color`, `type`, `fillMethod`, `fillAmount`, `preserveAspect`, `raycastTarget`. |
| `InputField` | `text`, `placeholder`, `characterLimit`, `contentType`, `lineType`, `ActivateInputField`, `DeactivateInputField`, `Select`. |
| `LayoutElement` | `preferredWidth`, `preferredHeight`, `minWidth`, `minHeight`, `flexibleWidth`, `flexibleHeight`, `ignoreLayout`. |
| `Mask` | `showMaskGraphic`, `IsRaycastLocationValid`. |
| `MaskableGraphic` | مؤشّر الحالة `maskable` للعناصر الرسومية الفرعية. |
| `Outline`, `Shadow` | `effectColor`, `effectDistance`, `useGraphicAlpha`. |
| `Scrollbar` | `value`, `size`, `numberOfSteps`, `direction`. |
| `Selectable` | الصنف الأساسي لعناصر الواجهة القابلة للتحديد، ويتيح `interactable` و`targetGraphic` و`transition` و`colors` و`spriteState` و`animationTriggers` و`navigation` و`Select`. |
| `Slider` | `minValue`, `maxValue`, `value`, `wholeNumbers`, `direction`. |
| `Text` | `text`, `font`, `fontSize`, `fontStyle`, `alignment`, `color`, `supportRichText`, `horizontalOverflow`, `verticalOverflow`, `resizeTextForBestFit`. |
| `Toggle` | `isOn`, `group`, `graphic`. |
| `ToggleGroup` | `allowSwitchOff`, `NotifyToggleOn`, `AnyTogglesOn`, `ActiveToggles`, `SetAllTogglesOff`. |

لا يمكن استخدام خصائص أحداث uGUI (`onClick` و`onValueChanged` و`onEndEdit` و`onSubmit`) من Lua. فاللعبة لا توفّر نسخة من كائنات الأحداث هذه في Lua، لذا تؤدّي قراءة إحداها إلى ظهور خطأ، ويتعذّر على النص البرمجي إضافة مستمعين إليها. يمكن قراءة `value` أو `isOn` أو `text` في `Update`، وعند الحاجة إلى التعامل مع نقر اللاعب على عنصر، يُستخدم مكوّن [CVR Interactable](/cck/components/cvr-interactable) مع إجراء Lua Function Call.
