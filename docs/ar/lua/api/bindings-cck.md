---
title: "ربط CCK وRCC"
description: "مرجع مكوّنات CCK وأنواع Realistic Car Controller التي تتيحها وحدتا CVR.CCK وRCC لنصوص Lua في ChilloutVR."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "3e9728a02135"
---

تتيح وحدتان لنصوص Lua الوصول إلى مكوّنات CCK والمركبات. يوفّر `require("CVR.CCK")` الوصول إلى 83 نوعًا من مكوّنات CCK مع تعداداتها وبعض مُنشئاتها، فيما يوفّر `require("RCC")` الوصول إلى 20 نوعًا من Realistic Car Controller. وعند نقل نص برمجي قديم، يُراعى أن `CVRAvatarPickupMarker` و`SpawnablePickupMarker` و`ControlPermission` الخاص بمشغّل الفيديو لم تعد متاحة في النسخة الحالية من اللعبة.

ترد آلية عمل الأصناف المغلّفة في [دليل الربط](./bindings)، فيما توضّح [صفحات مكوّنات CCK](/cck/) وظيفة كل مكوّن على حدة.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

تسجّل الوحدة 83 نوعًا من CCK، وتعرضها الجداول الآتية بحسب وظائفها.

### الأفاتار والإمساك بالكائنات [#avatar--pickup]

| النوع المغلّف | الوصف |
| --- | --- |
| `CVRAvatar` | المكوّن الجذري للشخصية الافتراضية. يوفّر `voicePitch` و`voiceGain` وإعدادات أشكال الفم الصوتية و`CVRAvatarVisemeMode` و`CVRAvatarVoiceParent`. |
| `CVRAvatarAdvancedTaggingEntry` | إدخال واحد للوسم المتقدّم في شخصية افتراضية، ويضم نوع الوسم وقناع الوسوم. |
| `CVRPickupObject` | مكوّن للإمساك بالكائنات. يوفّر `gripType` و`maximumGrabDistance` و`autoHold` و`disallowTheft` و`IsPickedUp` و`GrabbedBy` و`HeldBy` و`IsHeldByOther` و`IsGrabbedByMe`. |
| `CVRAttachment` | يثبّت كائنًا إلى عظمة أو جهاز تتبّع. يوفّر `AttachmentType` و`BoneType` و`TrackerType`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | تدعم الإمساك بالعناصر القابلة للاستدعاء وتثبيتها. |

### إعدادات الأفاتار المتقدّمة [#advanced-avatar-settings]

| النوع المغلّف | الوصف |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | مثيل لمؤشّر القائمة. |
| `CVRAdvancedAvatarSettingsTrigger` | حيّز تشغبلة للاستدعاء وحالتها عبر الشبكة
### العناصر القابلة للاستدعاء والحالة المتزامنة عبر الشبكة [#spawnable--networked-state]

| النوع المغلّف | الوصف |
| --- | --- |
| `CVRSpawnable` | المكوّن الجذري للعنصر القابل للاستدعاء. يوفّر `props` و`subSyncs` والبيانات الوصفية للاستدعاء و`SpawnableType` و`PropPrivacy`. |
| `CVRSpawnableValue` | قيمة واحدة متزامنة على عنصر قابل للاستدعاء. |
| `CVRSpawnableMenuValue` | قيمة لعنصر قابل للاستدعاء مرتبطة بقائمة. أنشئها عبر `CCK.NewCVRSpawnableMenuValue()`. |
| `CVRSpawnableSubSync` | مزامنة بيانات الموضع والدوران والمقياس لجزء من عنصر قابل للاستدعاء. أنشئها عبر `CCK.NewCVRSpawnableSubSync()`. |
| `CVRSpawnableTrigger` | حيّز تشغيل على عنصر قابل للاستدعاء. |
| `CVRObjectSync`, `CVRObjectSyncTask` | مكوّن عام لمزامنة كائن عبر الشبكة، والمهمّة التي تديره (`TaskType`). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | معاملات تُنقل عبر تدفّق الشبكة. تشمل `ReferenceType`. |
| `CVRVariableBuffer` | مخزن متغيّرات مشترك بين النصوص البرمجية. |

### برامج التشغيل [#drivers]

| النوع المغلّف | الوصف |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | تضبط معاملات Animator من مصادر CCK (`AnimatorType`). |
| `BodyControl`, `BodyControlTask` | أحياز لتفعيل الحركة العكسية (IK) للجسم أو تعطيلها (`BodyMask`). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | تضبط الخامات بحسب الصوت (`AudioDataType`). |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | تضبط الخامات والمظلّلات وقت التشغيل (`Type`). |
| `CVRCustomRenderTextureUpdater` | يحدّث نسيج تصيير من نوع Custom Render Texture. |

:::note[قريبًا في public-nightly]
اعتبارًا من النسخة 27128313 (2026-12-03)، يتضمّن الصنف المغلّف `CVRCustomRenderTextureUpdater` الخاصية `updatePeriod : float`، التي تحدّد الفاصل بين التحديثات بالثواني، ويجري التحديث في كل إطار عند ضبطها على `0`. يمكن لنصوص الأفاتارات والعناصر القابلة للاستدعاء والعوالم قراءة الخاصية بصرف النظر عن مالك المكوّن، ولا تتاح قراءتها لنصوص الأحداث. ويقتصر ضبطها على المكوّنات الواقعة ضمن المحتوى الذي يتبعه النص البرمجي (نطاق `SELF`). وترد التفاصيل في صفحة [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).
:::

### التفاعل [#interaction]

| النوع المغلّف | الوصف |
| --- | --- |
| `CVRInteractable` | يجعل الكائن تفاعليًا. تنفّذ `CustomTrigger()` إجراءات المشغّل المخصّص، وتنفّذ `CustomTriggerAtIndex(int)` إجراءً واحدًا بحسب فهرسه. |
| `CVRInteractableAction` | إجراء واحد يمكنك ربطه (`ActionRegister` و`ExecutionType` و`InteractionFilter` و`InteractionInput` و`InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | حمولة بيانات تحدّد نوع العملية ضمن إجراء (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | أحياز لحالات التبديل. |
| `CVRAction` | مكوّن يعمل علامة لإجراء. |
| `CVRPointer` | مكوّن مؤشّر للقوائم أو التفاعل. |
| `Interactable` | الصنف الأساسي للكائنات التفاعلية، من نطاق الأسماء `ABI_RC.Core.InteractionSystem.Base`. |

### العالم والجلسة [#world--instance]

| النوع المغلّف | الوصف |
| --- | --- |
| `CVRBuilderSpawnable` | يسجّل العناصر القابلة للاستدعاء من جهة العالم. |
| `CVRDataStore` | مكوّن لتخزين بيانات العالم. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | قيود ومستويات تفاصيل (LOD) تعتمد على المسافة. |
| `CVRMovementParent` | يجعل Transform الكائن الأصل الذي تستند إليه حركة اللاعب. |
| `CVRNavController` | يدير شبكة الملاحة لوكلاء الذكاء الاصطناعي. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | فهارس ومكتبات لكائنات العالم. |
| `CVRMirror` | مكوّن مرآة. |
| `CVRPortalMarker` | علامة لوجهة البوابة. |
| `CVRSkyboxManipulator` | تحكّم في خلفية السماء وقت التشغيل. |
| `CVRCameraHelper` | دوال مساعدة للتعامل مع حجم الرؤية الهرمي للكاميرا. |
| `CVRBlitter` | ينقل بيانات نسيج التصيير RenderTexture. |
| `CVRSharedPhysicsController` | وحدة تحكّم في مشهد الفيزياء المشترك. |
| `FluidVolume` | حيّز يمكنك السباحة فيه. |
| `GravityZone` | يستبدل الجاذبية داخل الحيّز. |
| `GameInstanceController` | وحدة تحكّم لكل جلسة من العالم. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | واجهة لوحة النتائج. |
| `ControlPoint` | هدف على هيئة نقطة سيطرة. |

### التغذية الراجعة اللمسية وتتبّع الوجه [#haptics--face-tracking]

| النوع المغلّف | الوصف |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | مناطق التغذية الراجعة اللمسية. |
| `CVRFaceTracking` | يتيح الوصول إلى معاملات تتبّع الوجه. |
| `CVRParticleSound` | يشغّل صوتًا عند تصادم الجسيمات. |

:::note[قريبًا في public-nightly]
أضافت النسخة 27075534 (2026-12-02) إلى الصنف المغلّف `CVRFaceTracking` الأعضاء الواردة أدناه. وتسري عليها قواعد قراءة خصائص الصنف المغلّف الموجودة أصلًا، إذ يمكن لنصوص الأفاتارات والعناصر القابلة للاستدعاء والعوالم قراءتها بصرف النظر عن مالك المكوّن، ولا تتاح قراءتها لنصوص الأحداث. ويقتصر ضبط خاصيتَي `PauseBuiltIn` على المكوّنات الواقعة ضمن المحتوى الذي يتبعه النص البرمجي (نطاق `SELF`)، وتُستدعى الدالة المساعدة على مستوى النوع عبر `CCK.CVRFaceTracking`. وتبيّن صفحة [CVR Face Tracking](/cck/components/cvr-face-tracking) ما تتحكّم فيه هذه الأعضاء.

| العضو | الوصف |
| --- | --- |
| `PauseBuiltInBlinking : bool` | للقراءة والكتابة. تحدّد ما إذا كان بإمكان المكوّن إيقاف الرمش المدمج مؤقتًا عندما يربط تعبيرًا لإغلاق العين. |
| `PauseBuiltInGaze : bool` | للقراءة والكتابة. تحدّد ما إذا كان بإمكان المكوّن إيقاف حركة العين المدمجة مؤقتًا عندما يربط تعبيرًا لاتجاه النظر. |
| `AnySyncExpressions(components, out eyes, out mouth) : bool` | دالة على مستوى النوع. تُرجع قيمة منطقية صحيحة إذا كان هناك مكوّن نشط في القائمة مع تفعيل تتبّع الوجه، ونفّذ في آخر تحديث محلي مرحلة العينين مع توفّر بيانات تتبّعهما (بعد تعيين `FaceMesh` واستخدام وضع Unified Expressions)، أو مرحلة الفم مع توفّر بيانات تتبّعه (في أيّ من الوضعين). يبيّن `eyes` و`mouth` أيّ المرحلتين نُفّذت. تُستثنى النسخ البعيدة دائمًا. |

أزالت النسخة 27128313 (2026-12-03) بقية الأعضاء التي أُضيفت في النسخة 27075534، وهي `IsLocal` و`OverridesBlinking` و`OverridesGaze` و`SyncUpdatedEyeExpressions` و`SyncUpdatedMouthExpressions`، وكذلك العضوان `AnyBlinkingOverride` و`AnyGazeOverride` على مستوى النوع. ويلزم حذف استخدام هذه الأعضاء من أي نص برمجي كان يعتمد عليها في النسخة الليلية السابقة.
:::

### القتال والضرر [#combat--damage]

| النوع المغلّف | الوصف |
| --- | --- |
| `CombatSystem` | قواعد القتال (`RespawnBehavior`). |
| `Damage`, `DamageHit` | أحداث الضرر. |
| `Health`, `ObjectHealth` | مكوّنات نقاط الصحة. |
| `GunController` | وحدة التحكّم في السلاح. |
| `ForceApplicator` | مصدر قوة للدفع أو الإزاحة إلى الخلف. |
| `PhysicsInfluencer` | تأثير فيزيائي يُطبّق على كل كائن على حدة. |

### الفيديو [#video]

| النوع المغلّف | الوصف |
| --- | --- |
| `CVRVideoPlayer` | مشغّل فيديو. يوفّر `Play` و`Pause` و`Next` و`Previous` و`SetVideo` و`SetTime` و`IsPlaying` و`CurrentPlaylist` و`CurrentPlaylistVideo` (`PlayerState`). |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | تشغيل قوائم التشغيل. |

### المظلّلات [#shaders]

| النوع المغلّف | الوصف |
| --- | --- |
| `PlayerMaterialParser` | يحلّل قيم خصائص المظلّل العمومية لكل لاعب. |

### الربط بالنصوص البرمجية [#scripting-bridge]

| النوع المغلّف | الوصف |
| --- | --- |
| `CVRBaseLuaBehaviour` | الصنف الأساسي لكل سلوك Lua في CVR. راجع [سلوك Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | سلوك Lua يعمل لدى العميل على العناصر القابلة للاستدعاء أو الشخصيات الافتراضية. |
| `CVRBaseLuaBehaviour.BoundObject` | بنية تمثّل صفًا واحدًا في `BoundObjects`، يحتوي على اسم ومرجع. |
| `CVRAssetInfo` | `AssetType` وGUID وبيانات الرفع على جذر الأصل. |

### تعدادات وحدة CCK (من دون مثيل للصنف المغلّف) [#cck-module-enums-accessed-without-a-wrapper-instance]

يسجّل `CVR_CCKLuaModule` التعدادات عبر `UserData.CreateStatic`، فتتاح قيمها مباشرةً بصيغة مثل `CCK.PropPrivacy.Private`. وتشمل التعدادات المسجّلة `ActionRegister` و`ActionType` و`AnimatorType` و`AssetType` و`AttachmentType` و`AudioDataType` و`BodyMask` و`BoneType` و`CVRAvatarVisemeMode` و`CVRAvatarVoiceParent` و`ExecutionType` و`GripType` و`InteractionFilter` و`InteractionInput` و`InteractionInputModifier` و`PlayerState` و`PropPrivacy` و`ReferenceType` و`RespawnBehavior` و`SpawnableType` و`Tags` و`TaskType` و`TrackerType` و`Type` (`CVRMaterialDriverTask.Type`).

### مُنشئات وحدة CCK [#cck-module-constructors]

تأتي مثيلات معظم أنواع CCK من المشهد، ويمكن إنشاء مثيلات لبعضها من Lua، كما في الأمثلة الآتية.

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

| النوع المغلّف | الوصف |
| --- | --- |
| `RCC` | الواجهة الرئيسية. |
| `RCC_CarControllerV3` | وحدة تحكّم في المركبة. تشمل التسارع والكبح والتوجيه والغيار وإعدادات الصوت وتضرّر العجلات. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | بنية لإعداد الخطوات الفرعية لمحاكاة الفيزياء. |
| `RCC_CarControllerV3.Gear` | بنية لنسبة نقل الحركة لكل غيار. |
| `RCC_Camera`, `RCC_CinematicCamera` | هياكل كاميرات المركبات. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | أجزاء لتزيين المركبة. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | الحالة والإعدادات العمومية لـ RCC. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | مكوّنات تضعها في العالم لخدمة المركبات. |
| `RCC_Inputs` | بنية مدخلات لدواسة الوقود والمكبح والتوجيه ومكبح اليد والقابض. |

توفّر الوحدة تعدادات `AudioType` و`IndicatorsOn` و`WheelDamage` و`WheelType`، وكلّها أنواع متداخلة في `RCC_CarControllerV3`.
