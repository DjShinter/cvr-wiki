---
title: "ربط CCK وRCC"
description: "مكوّنات CCK وأنواع Realistic Car Controller المتاحة لنصوص Lua في ChilloutVR عبر وحدتَي CVR.CCK وRCC."
tags: [lua, api, bindings, cck]
source: "ABI.Scripting.CVRSTL.Common.Modules.CVR_CCKLuaModule (Assembly-CSharp.dll)"
sourceHash: "8c5786ddcee1"
---

تتيح وحدتان الوصول من Lua إلى مكوّنات CCK والمركبات. يوفّر `require("CVR.CCK")` 83 نوعًا من مكوّنات CCK مع تعداداتها وبعض مُنشئاتها، ويوفّر `require("RCC")` 20 نوعًا من Realistic Car Controller. عند نقل نص برمجي قديم، تجدر مراعاة أن `CVRAvatarPickupMarker` و`SpawnablePickupMarker` و`ControlPermission` الخاص بمشغّل الفيديو لم تعد متاحة في النسخة الحالية من اللعبة.

تلخّص الجداول أدناه وظيفة كل نوع وأهم أعضائه. يشرح [دليل الربط](./bindings) سلوك أنواع Unity وCCK في Lua، وتبيّن [صفحات مكوّنات CCK](/cck/) وظيفة كل مكوّن. يستطيع النص البرمجي قراءة أي مكوّن يمكنه الوصول إليه. يتطلّب ضبط حقل أن يقع المكوّن ضمن محتوى النص البرمجي نفسه، وكذلك معظم الدوال، لكن بعض الدوال تعمل على مكوّنات أي لاعب، ومنها `CVRSpawnable.SetValue` ومعظم دوال `CVRPickupObject` (`ForcePickup` و`ForceRelease` و`ResetLocation` و`SetAutoHold` ودوال ضبط إعادة الظهور و`UseDown` و`UseUp`) و`CVRAttachment.DeAttach` ودوال الضرر في `Health` و`ObjectHealth` و`CombatSystem` و`CVRAudioDriver.PlaySound` و`CallGlobalFunction` و`Crash` و`Destroy` في `CVRLuaClientBehaviour`. يمكن لنصوص المحتويات الأخرى استدعاء هذه الدوال على العناصر القابلة للاستدعاء أيضًا، لذا ينبغي تصميم العنصر بحيث يظل يعمل عند استدعاء إحدى هذه الدوال من الخارج.

## `CVR.CCK` [#cvrcck]

```lua
CCK = require("CVR.CCK")
```

تضمّ الوحدة 83 نوعًا من CCK، مصنّفة أدناه بحسب وظيفتها. يقتصر بعضها على نصوص العوالم، وهي `CVRVideoPlayer` وقوائم تشغيله، و`CVRVariableBuffer`.

### الأفاتار والإمساك بالكائنات [#avatar--pickup]

| النوع | الوصف |
| --- | --- |
| `CVRAvatar` | المكوّن الجذري للأفاتار، ويتيح `viewPosition` و`voicePosition` و`voiceParent` و`useVisemeLipsync` و`visemeMode` وإعدادات الرمش وحركة العينين و`WornByMe` و`WornByFriend` و`GetViewWorldPosition` و`GetVoiceWorldPosition`. |
| `CVRAvatarAdvancedTaggingEntry` | إدخال واحد للوسم المتقدّم في الأفاتار، يضمّ نوع الوسم وقناع الوسوم. |
| `CVRPickupObject` | مكوّن للإمساك بالكائنات، ويتيح `gripType` و`maximumGrabDistance` و`autoHold` و`disallowTheft` و`IsPickedUp` و`GrabbedBy` و`HeldBy` و`IsHeldByOther` و`IsGrabbedByMe` و`ControllerRay`. |
| `CVRAttachment` | يربط كائنًا بعظمة أو جهاز تتبّع، ويتيح `attachmentType` و`boneType` و`trackerType` و`IsAttached` و`Attach` و`DeAttach`. |
| `Pickupable`, `SnappingReference`, `CVRSnappingPoint` | أنواع تدعم الإمساك بالعناصر القابلة للاستدعاء وتثبيتها. |

### إعدادات الأفاتار المتقدّمة [#advanced-avatar-settings]

| النوع | الوصف |
| --- | --- |
| `CVRAdvancedAvatarSettingsPointer` | مثيل لمؤشّر القائمة. |
| `CVRAdvancedAvatarSettingsTrigger` | حيّز تشغيل لإعدادات الأفاتار المتقدّمة يستهدفه المؤشّر. |

### العناصر القابلة للاستدعاء والحالة المتزامنة عبر الشبكة [#spawnable--networked-state]

| النوع | الوصف |
| --- | --- |
| `CVRSpawnable` | المكوّن الجذري للعنصر القابل للاستدعاء، ويتيح `syncValues` و`subSyncs` و`SetValue` و`IsMine` و`SpawnedByMe` و`ownerId` و`propPrivacy` و`spawnableType` و`Delete`. تزيل `Delete()` العنصر المملوك للعميل من الجلسة لجميع اللاعبين عند استدعائها على عميل اللاعب الذي استدعى العنصر، أما على العملاء الآخرين فتخفيه محليًا فقط. ما زالت `ForceUpdate` و`SetSyncTickRate` متاحتين لضمان تحميل النصوص القديمة، لكنهما لا تؤثران في شيء. |
| `CVRSpawnableValue` | قيمة متزامنة واحدة في عنصر قابل للاستدعاء. |
| `CVRSpawnableMenuValue` | قيمة في عنصر قابل للاستدعاء مرتبطة بالقائمة (تُنشأ عبر `CCK.NewCVRSpawnableMenuValue()`). |
| `CVRSpawnableSubSync` | مزامنة مكوّن Transform فرعي في عنصر قابل للاستدعاء (يُنشأ عبر `CCK.NewCVRSpawnableSubSync()`). |
| `CVRSpawnableTrigger` | حيّز تشغيل في عنصر قابل للاستدعاء. |
| `CVRObjectSync`, `CVRObjectSyncTask` | يزامنان موضع كائن في العالم ودورانه وحالة تفعيله واللاعب الذي يمسكه لدى جميع اللاعبين في الجلسة. انظر [CVR Object Sync](/cck/components/cvr-object-sync). |
| `CVRParameterStream`, `CVRParameterStreamEntry` | يمرّران قيم اللعبة مثل الزمن والمدخلات وبيانات التتبّع إلى معاملات Animator أو مخازن المتغيّرات أو القيم المتزامنة. انظر [CVR Parameter Stream](/cck/components/cvr-parameter-stream). |
| `CVRVariableBuffer` | عدد بفاصلة عائمة يمكن لمكوّنات CCK الأخرى قراءته والتحكّم فيه عبر `value` و`defaultValue` و`SetValue`. يقتصر على نصوص العوالم. |

### مكوّنات ضبط القيم [#drivers]

| النوع | الوصف |
| --- | --- |
| `AnimatorDriver`, `AnimatorDriverTask`, `CVRAnimatorDriver` | يضبط سلوك الحالة `AnimatorDriver` معاملات Animator عند الدخول إلى حالة أو الخروج منها، وينسخ `CVRAnimatorDriver` قيم الخانات الخاضعة للحركة إلى معاملات مكوّنات Animator أخرى. انظر [Animator Driver](/cck/state-behaviours/animator-driver) و[CVR Animator Driver](/cck/components/cvr-animator-driver). |
| `BodyControl`, `BodyControlTask` | سلوك حالة يفعّل الحركيات العكسية (IK) لأحد أجزاء جسم اللاعب المحلي أو يعطّلها. انظر [BodyControl](/cck/state-behaviours/body-control). |
| `CVRAudioDriver`, `CVRAudioMaterialParser` | يبدّل `CVRAudioDriver` المقاطع التي يشغّلها مكوّن AudioSource (`PlaySound` و`PlayNext` و`PlayPrev`)، وينسخ `CVRAudioMaterialParser` بيانات الصوت إلى معاملات المظلّل. |
| `CVRMaterialDriver`, `CVRMaterialDriverTask`, `CVRMaterialUpdater`, `CVRGlobalMaterialPropertyUpdater`, `CVRGlobalShaderUpdater` | تضبط خصائص الخامات والمظلّلات استنادًا إلى خانات خاضعة للحركة، أو سرعة الكائن، أو قيم عمومية. |
| `CVRCustomRenderTextureUpdater` | يحدّث نسيج تصيير من نوع Custom Render Texture (CRT). |

يتيح `CVRCustomRenderTextureUpdater` الخاصية `updatePeriod : float` التي تحدّد الفاصل بين التحديثات بالثواني (تعني القيمة `0` التحديث في كل إطار). يمكن لأي نص برمجي قراءتها، ويقتصر ضبطها على المكوّن الواقع ضمن محتوى النص البرمجي نفسه. انظر [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater).

### التفاعل [#interaction]

| النوع | الوصف |
| --- | --- |
| `CVRInteractable` | يجعل الكائن قابلًا للتفاعل. تنفّذ `CustomTrigger()` إجراءات المشغّل المخصّص، وتنفّذ `CustomTriggerAtIndex(int)` إجراءً واحدًا بحسب فهرسه. |
| `CVRInteractableAction` | إجراء قابل للربط (`ActionRegister` و`ExecutionType` و`InteractionFilter` و`InteractionInput` و`InteractionInputModifier`). |
| `CVRInteractableActionData`, `CVRInteractableActionOperation` | بيانات عملية ذات نوع محدّد ضمن إجراء (`ActionType`). |
| `CVRToggleStatePointer`, `CVRToggleStateTrigger` | أحياز لتبديل الحالات. |
| `CVRAction` | مكوّن يعمل علامة لإجراء. |
| `CVRPointer` | مكوّن مؤشّر للقوائم والتفاعل. |
| `Interactable` | النوع الأساسي لـ `CVRInteractable`، ولذلك يتيح `CVRInteractable` أيضًا الأعضاء التالية للقراءة فقط. تبيّن `IsHovering` و`IsInteracting` ما إذا كان اللاعب المحلي يوجّه المؤشّر إلى الكائن أو يستمر بالضغط على زر التفاعل معه. تُرجع `HoveringController` و`InteractingController` شعاع وحدة تحكّم اللاعب المحلي من نوع [`ControllerRay`](./bindings#cvr) الذي ينفّذ ذلك (أو كائنًا فارغًا عند غيابه، لذا يلزم فحص `IsHovering` أو `IsInteracting` أولًا)، وتسرد `HoveringControllers` و`InteractingControllers` جميع الأشعة المعنية. تبيّن `IsInteractable` ما إذا كان زر التفاعل يعمل مع الكائن أصلًا، و`CanInteract` ما إذا كان متاحًا للاستخدام حاليًا، و`AllowMultipleInteractions` ما إذا كان يمكن لعدة أشعة استخدامه في آن واحد (وهو غير ممكن في `CVRInteractable` مطلقًا)، بينما تبيّن `IsInteractableWithinRange(position)` ما إذا كان الموضع `position` قريبًا بما يكفي لاستخدامه. |

### العالم والجلسة [#world--instance]

| النوع | الوصف |
| --- | --- |
| `CVRBuilderSpawnable` | تسجيل العناصر القابلة للاستدعاء من جهة العالم. |
| `CVRDataStore` | مكوّن لتخزين بيانات العالم. |
| `CVRDistanceConstrain`, `CVRDistanceLod`, `CVRDistanceLodGroup` | قيود ومستويات تفاصيل (LOD) تعتمد على المسافة. |
| `CVRMovementParent` | يجعل مكوّن Transform مرجعًا تتبعه حركة اللاعب. |
| `CVRNavController` | يدير شبكة الملاحة للذكاء الاصطناعي. |
| `CVRObjectCatalogCategory`, `CVRObjectCatalogEntry`, `CVRObjectLibrary` | فهارس ومكتبات كائنات العالم. |
| `CVRMirror` | مكوّن المرآة. |
| `CVRPortalMarker` | علامة تحدّد وجهة البوابة. |
| `CVRSkyboxManipulator` | التحكّم في خلفية السماء وقت التشغيل. |
| `CVRCameraHelper` | أداة للتعامل مع حجم الرؤية الهرمي للكاميرا. |
| `CVRBlitter` | ينقل بيانات نسيج RenderTexture. |
| `CVRSharedPhysicsController` | وحدة تحكّم في مشهد الفيزياء المشترك. |
| `FluidVolume` | حيّز قابل للسباحة فيه. |
| `GravityZone` | يستبدل الجاذبية داخل حيّز محدّد. |
| `GameInstanceController` | وحدة تحكّم خاصة بجلسة العالم. |
| `ScoreBoardController`, `ScoreBoardDisplayElementsTeam` | واجهة لوحة النتائج. |
| `ControlPoint` | هدف في صورة نقطة سيطرة. |

### التغذية الراجعة اللمسية وتتبّع الوجه [#haptics--face-tracking]

| النوع | الوصف |
| --- | --- |
| `CVRHapticZone`, `CVRHapticAreaChest` | مناطق اهتزاز. |
| `CVRFaceTracking` | الوصول إلى معاملات تتبّع الوجه. |
| `CVRParticleSound` | يشغّل صوتًا عند تصادم الجسيمات. |

يتيح `CVRFaceTracking` الأعضاء أدناه إلى جانب حقوله المعتادة. يمكن لأي نص برمجي قراءتها، ويقتصر ضبط خاصيتَي `PauseBuiltIn` على المكوّن الواقع ضمن محتوى النص البرمجي نفسه. توضح صفحة [CVR Face Tracking](/cck/components/cvr-face-tracking) ما تتحكّم فيه هذه الأعضاء.

| العضو | الوصف |
| --- | --- |
| `PauseBuiltInBlinking : bool` | للقراءة والكتابة. تحدّد ما إذا كان بإمكان المكوّن إيقاف الرمش المدمج مؤقتًا عند تعيين تعبير لإغلاق العين. |
| `PauseBuiltInGaze : bool` | للقراءة والكتابة. تحدّد ما إذا كان بإمكان المكوّن إيقاف حركة العين المدمجة مؤقتًا عند تعيين تعبير لاتجاه النظر. |
| `AnySyncExpressions(components) : bool, bool, bool` | دالة على مستوى النوع، تتاح عبر `CCK.CVRFaceTracking.AnySyncExpressions`. تتطلّب قائمة من مكوّنات تتبّع الوجه من C#، ولا يمكن إنشاء قائمة من هذا النوع في Lua. يؤدّي تمرير جدول يضمّ المكوّنات التي تُرجعها `GetComponent` إلى ظهور خطأ. لذلك يتعذّر استخدام هذه الدالة المساعدة من Lua في النسخة الحالية من اللعبة. |

عند استخدام نص برمجي مكتوب لنسخ الاختبار الليلية السابقة لـ 2026.4.0، يلزم حذف استخدام `IsLocal` و`OverridesBlinking` و`OverridesGaze` و`SyncUpdatedEyeExpressions` و`SyncUpdatedMouthExpressions` و`AnyBlinkingOverride` و`AnyGazeOverride`، فقد أُزيلت قبل صدور الإصدار المستقر.

### القتال والضرر [#combat--damage]

| النوع | الوصف |
| --- | --- |
| `CombatSystem` | قواعد القتال في العالم، وتشمل الصحة والدرع والحاجز الواقي وإعادة ظهور اللاعب المحلي. انظر [Combat System](/cck/components/combat-system). |
| `Damage`, `DamageHit` | أحداث الضرر. |
| `Health`, `ObjectHealth` | مكوّنات نقاط الصحة. |
| `GunController` | وحدة تحكّم في السلاح. |
| `ForceApplicator` | مصدر قوة للدفع أو الإزاحة إلى الخلف. |
| `PhysicsInfluencer` | تأثير فيزيائي خاص بكل كائن. |

### الفيديو [#video]

| النوع | الوصف |
| --- | --- |
| `CVRVideoPlayer` | مشغّل فيديو يقتصر على نصوص العوالم، ويتيح `Play` و`Pause` و`Next` و`Previous` و`SetVideo` و`SetTime` و`IsPlaying` و`CurrentPlaylist` و`CurrentPlaylistVideo` و`PlayerState`. |
| `CVRVideoPlayerPlaylist`, `CVRVideoPlayerPlaylistEntity` | قوائم التشغيل وإدخالاتها، وتقتصر على نصوص العوالم. |

### المظلّلات [#shaders]

| النوع | الوصف |
| --- | --- |
| `PlayerMaterialParser` | يحلّل قيم خصائص المظلّلات العمومية لكل لاعب. |

### الربط بالنصوص البرمجية [#scripting-bridge]

| النوع | الوصف |
| --- | --- |
| `CVRBaseLuaBehaviour` | الصنف الأساسي لجميع سلوكيات Lua في CVR. انظر [سلوك Lua](./lua-behaviour). |
| `CVRLuaClientBehaviour` | سلوك Lua يعمل لدى العميل في العناصر القابلة للاستدعاء والأفاتارات. |
| `CVRBaseLuaBehaviour.BoundObject` | إدخال واحد في Bound Objects يضمّ اسمًا ومرجعًا. |
| `CVRAssetInfo` | `AssetType` وGUID ومعلومات الرفع في جذر الأصل. |

### تعدادات CCK [#cck-enums]

تضمّ الوحدة أيضًا تعدادات CCK، لذا يمكن كتابة `CCK.PropPrivacy.owner` مباشرةً (القيمة الأخرى هي `CCK.PropPrivacy.everyone`). التعدادات هي `ActionRegister` و`ActionType` و`AnimatorType` و`AssetType` و`AttachmentType` و`AudioDataType` و`BodyMask` و`BoneType` و`CVRAvatarVisemeMode` و`CVRAvatarVoiceParent` و`ExecutionType` و`GripType` و`InteractionFilter` و`InteractionInput` و`InteractionInputModifier` و`PlayerState` و`PropPrivacy` و`ReferenceType` و`RespawnBehavior` و`SpawnableType` و`Tags` و`TaskType` و`TrackerType` و`Type` (`CVRMaterialDriverTask.Type`).

### إنشاء كائنات CCK [#creating-cck-objects]

تُستمدّ مثيلات معظم أنواع CCK من المشهد، ويمكن إنشاء مثيلات لبعضها من Lua.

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

| النوع | الوصف |
| --- | --- |
| `RCC` | الواجهة الرئيسية. يقتصر إنشاء مثيل منها واستخدام أعضائها على مستوى النوع على نصوص العوالم. |
| `RCC_CarControllerV3` | وحدة تحكّم في المركبة تشمل دواسة الوقود والكبح والتوجيه والغيار وإعدادات الصوت وتضرّر العجلات. |
| `RCC_CarControllerV3.ConfigureVehicleSubsteps` | بنية لإعداد الخطوات الفرعية للمحاكاة الفيزيائية. |
| `RCC_CarControllerV3.Gear` | بنية لنسبة نقل الحركة لكل غيار. |
| `RCC_Camera`, `RCC_CinematicCamera` | منظومات كاميرات المركبات. |
| `RCC_Caliper`, `RCC_Exhaust`, `RCC_Light`, `RCC_Mirror` | أجزاء تجميلية للمركبة. |
| `RCC_Core`, `RCC_Settings`, `RCC_Version`, `RCC_AssetPaths` | حالة RCC العمومية وإعداداته. |
| `RCC_FuelStation`, `RCC_RepairStation`, `RCC_Teleporter`, `RCC_Waypoint`, `RCC_SceneManager` | مكوّنات توضع في العالم لخدمة المركبات. |
| `RCC_Inputs` | بنية مدخلات دواسة الوقود والمكبح والتوجيه ومكبح اليد والقابض. |

تضمّ الوحدة تعدادات `AudioType` و`IndicatorsOn` و`WheelDamage` و`WheelType`، وكلّها أنواع متداخلة في `RCC_CarControllerV3`.
