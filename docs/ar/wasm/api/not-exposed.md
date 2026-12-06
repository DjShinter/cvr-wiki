---
title: الواجهات غير المتاحة
description: الواجهات التي لا تتيحها CVR لنصوص WASM في CCK 4.0.3-Preview.2-WASM، ونتائج محاولة استدعائها، والبدائل المتاحة.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

لا تتيح اللعبة لنصوص WASM إلا أنواع Unity التي لها أصناف ربط، ودوال المضيف في `CVR`، وعددًا محدودًا من استيرادات WASI التي لها تنفيذ صوري. فإذا استدعى النص البرمجي واجهة خارج هذه المجموعة، فإمّا أن يتعذّر تصريفه باستخدام تعريفات بيئة التشغيل الضيفة، وإمّا أن يُربط الاستدعاء بتنفيذ صوري فارغ يصفّر النتيجة. وتعرض الأقسام التالية أبرز الواجهات التي لا يشملها الربط والبدائل المتاحة لها.

## سلوك الاستدعاء عند غياب الربط [#how-a-missing-api-behaves]

تحدّد قائمة السماح الاستدعاءات المتاحة لكل نوع من المحتوى، فلا يعمل الاستدعاء إلا إذا كان استيراده معرّفًا في أداة الربط التي يستخدمها المحتوى. وتأتي هذه التعريفات من أصناف ربط Unity المولّدة في `WasmScripting.Bindings.*`، التي تعرضها صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx)، ومن دوال المضيف في `CVR`، التي تسردها صفحة [دوال مضيف CVR](cvr-bindings.md)، ومن التنفيذات الصورية لاستيرادات WASI وبيئة التشغيل في `WasmStubs`.

إذا احتاجت الوحدة إلى استيراد لا تعرّفه أداة الربط، وضع `WasmVM.FillNonLinkedWithEmptyStubs` مكانه تنفيذًا صوريًا فارغًا قبل إنشاء مثيل الوحدة. ويصفّر هذا التنفيذ النتيجة من دون طرح استثناء، فيعيد `0` أو `false` أو بنية مصفّرة أو سلسلة نصية فارغة. وإذا كان نوع النتيجة كائنًا، عاد الاستدعاء بالمرجع `0`، فتغلّفه الوحدة في كائن غير فارغ لأن `-1` وحده يدلّ على المرجع الفارغ. ولهذا لا يكشف فحص القيمة الفارغة أن الاستدعاء لم يُعِد الكائن المطلوب. ويسري السلوك نفسه عند استدعاء دالة مخصّصة للعوالم من نص برمجي لأفاتار أو عنصر قابل للاستدعاء، لأن أداة ربط العناصر القابلة للاستدعاء لا تعرّفها. وترد تفاصيل التوزيع في [قسم أداتَي الربط في صفحة الواجهات المربوطة من UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application [#unityengineapplication]

لا يتوفّر ربط لهذا النوع.

| العضو | ما يمكنك استخدامه |
| --- | --- |
| `Application.platform`، `version`، `productName` | غير متاحة. استخدم رموز التصريف الشرطي `CVR_SCRIPTING_CONTEXT_AVATAR` و`_PROP` و`_WORLD` لاختيار الشيفرة عند التصريف. |
| `Application.Quit`، `OpenURL` | غير متاحتين. تتحكّم CVR في العملية. |
| `Application.persistentDataPath`، `streamingAssetsPath` | غير متاحتين. استخدم [تخزين الملفات](../file-storage.md). |

## UnityEngine.Input (الأفاتارات والعناصر القابلة للاستدعاء) [#unityengineinput-avatars-and-props]

يقتصر ربط `Input` على العوالم، فتتاح لنصوصها الأعضاء `GetKey` و`GetKeyDown` و`GetAxis` و`GetButton` و`GetMouseButton` و`anyKey` و`inputString` وما يتصل بها. وعندما تحجب اللعبة المدخلات، كما يحدث مثلًا عندما يكون التركيز على قائمة، تُعيد هذه الأعضاء جميعًا `0` أو `false` أو سلسلة نصية فارغة.

لا يتوفّر ربط لـ `Input` في نصوص الأفاتارات والعناصر القابلة للاستدعاء، ويمكن فيها استخدام [إدخال CVR](cvr-input.md) أو مكوّنات التفاعل مع أحداث UnityEvent التي لها مستمعون دائمون، كما توضّح صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md). وتُفضّل واجهة الإدخال في CVR حتى في العوالم، لأن `Input` لا يوفّر طريقة عملية لقراءة أزرار وحدات التحكّم في الواقع الافتراضي.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle [#unityenginescreen-playerprefs-resources-assetbundle]

لا يتوفّر ربط لأيّ من هذه الأنواع.

| النوع | ملاحظات |
| --- | --- |
| `Screen` | تتحكّم CVR في النافذة. |
| `PlayerPrefs` | استخدم [تخزين الملفات](../file-storage.md) في العوالم. لا يمكن للشخصيات الافتراضية والعناصر القابلة للاستدعاء حفظ البيانات بين الجلسات. |
| `Resources.Load`، `AssetBundle` | لا يستطيع المحتوى تحميل أصول لم ترفعها معه. استخدم حقولًا محفوظة بالتسلسل للإشارة إلى الأصول. |

## UnityEngine.SceneManagement [#unityenginescenemanagement]

لا يتوفّر ربط لأيّ نوع في نطاق الأسماء هذا، بما في ذلك البنية `Scene` التي أتاحتها النسخ السابقة. وتتولّى اللعبة بنفسها تحميل مشاهد العوالم.

## مازجات الصوت وAudioListener [#audio-mixers-and-audiolistener]

لم يعد الربط متاحًا لـ `AudioMixer` و`AudioMixerSnapshot` و`AudioListener`. ولا يظهر `AudioMixerGroup` إلا بوصفه قيمة الخاصية `AudioSource.outputAudioMixerGroup`، التي لا يمكن ضبطها إلا إذا كان مصدر الصوت ومجموعة المزج كلاهما ضمن المحتوى الذي ينتمي إليه النص البرمجي. وتوجّه اللعبة الصوت تلقائيًا إلى مجموعة المزج الخاصة بالعالم إذا أُضيف `AudioSource` وقت التشغيل أو شُغّل مقطع صوتي عبر `AudioSource.PlayClipAtPoint`.

## الإجراءات التعاونية وتعليمات تعليق التنفيذ [#coroutines-and-yield-instructions]

لا يتوفّر ربط لـ `Coroutine` أو `MonoBehaviour.StartCoroutine` أو الأنواع `WaitFor*`، لذلك تُنفّذ المهام التي تعتمد على التوقيت إمّا بمؤقّتات يديرها النص البرمجي داخل `Update` وإمّا بآلة حالات صغيرة يتولّى النص البرمجي تحديثها.

## الربط المتاح في UnityEngine.Rendering [#most-of-unityenginerendering]

لم يبقَ من أنواع التصيير المربوطة سوى 9 أنواع هي `CommandBuffer` و`RenderTargetIdentifier` و`RenderTargetBinding` و`ShaderTagId` و`GlobalKeyword` و`LocalKeyword` و`LocalKeywordSpace` و`SortingGroup` و`SphericalHarmonicsL2`. ومن الأنواع التي أُزيل ربطها بعد أن كانت متاحة في النسخ السابقة `AsyncGPUReadbackRequest` و`GraphicsFence` و`RendererList` و`ScriptableCullingParameters` وأنواع تتبّع الأشعة من `UnityEngine.Experimental.Rendering`. ويقتصر إرفاق مخزن أوامر بكاميرا على العوالم.

## واجهات مخصّصة للعوالم [#world-only-apis]

لا تعرّف هذه الواجهات سوى أداة ربط العوالم، ولذلك تُحال استدعاءاتها في نصوص الأفاتارات والعناصر القابلة للاستدعاء إلى تنفيذات صورية فارغة.

| المجموعة | الواجهات |
| --- | --- |
| إنشاء الكائنات | `Object.Instantiate` و`GameObject.AddComponent` و`new GameObject()` و`new Material()` و`new Mesh()` ومُنشئات الأنسجة وأنسجة التصيير و`Sprite.Create` و`AudioClip.Create` و`RenderTexture.GetTemporary` |
| دوال ضبط الحالة العمومية | `RenderSettings.*` و`Shader.SetGlobal*` و`Physics.gravity` و`Time.timeScale` و`Random.InitState` وإعدادات الظلال في `QualitySettings` وبيانات NavMesh وروابطها |
| معالج الرسوميات والتصيير المباشر | `Graphics.Blit` وجميع صيغ التحميل الزائد لـ `Graphics.DrawMeshInstanced`، و`GraphicsBuffer` و`ComputeBuffer` و`ComputeShader` ومُنشئات `RenderParams` و`Camera.Render*` و`ReflectionProbe.RenderProbe` و`Texture2D.ReadPixels` |
| الإدخال والشخصيات الافتراضية | `Input` و`AvatarBuilder` |
| واجهات العوالم في CVR | `World` و`WorldSettings` و`WorldPermissions` و`FileStorage` |

ترد القائمة الكاملة في قسم [الأعضاء المخصّصة للعوالم](unity-surface.md#world-only-members) من صفحة الواجهات المربوطة من UnityEngine.

## واجهات معلنة في الوحدة وغير متاحة عند الاستدعاء [#in-the-module-but-not-callable]

قد يقبل المصرّف بعض الأسماء من دون أن تعمل استدعاءاتها في أيّ نوع من المحتوى، إذ تختلف تعريفات وحدة WASM في CCK عن التعريفات المتاحة في نسخة اللعبة.

| الواجهة | ما يحدث في بنية اللعبة الحالية |
| --- | --- |
| `CVR.CVRClone` (`Create` و`GetCloneRoot` و`SetPosition` وبقية الأعضاء) | تصرّح بها الوحدة، ولا يعرّف أيّ من الرابطين أي استيراد من نمط `CVRClone_*`. ترتبط جميع الاستدعاءات بتنفيذ صوري في العوالم والعناصر القابلة للاستدعاء والشخصيات الافتراضية. تعيد `Create` نسخة بالمرجع `0` من دون أن تنسخ أي كائن فعليًا. |
| `UnityEngine.PhysicsMaterial` و`PhysicMaterial` | تربط اللعبة `PhysicsMaterial`، لكن الوحدة لا تحتوي إلا على الاسم `PhysicMaterial` من Unity 2022. لذلك يفشل تصريف الشيفرة التي تستخدم `PhysicsMaterial`. وبما أن بنية اللعبة الحالية أزالت ربط `PhysicMaterial`، فكل استدعاء لأعضاء `PhysicMaterial` يرتبط بتنفيذ صوري. لا تستطيع النصوص البرمجية إنشاء خامات التصادم أو تعديلها. اضبطها على مكوّن Collider في المحرّر. |
| `Player.SetOriginPosition`، `Player.SetOriginRotation` | الدالتان مربوطتان، وكلتاهما تطرح دائمًا استثناء `NotImplementedException`. استخدم `LocalPlayer.CharacterController.SetPosition` و`SetRotation`. |
| `World.GetCurrentWorld`، `World.Name`، `World.ContentId` | هذه الأعضاء مربوطة للعوالم، وتطرح دائمًا استثناء `NotImplementedException`. أما في العناصر القابلة للاستدعاء والشخصيات الافتراضية، فلها تنفيذات صورية. |

## أسماء Unity 2022 غير المربوطة في نسخة اللعبة الحالية [#unity-2022-names-the-game-no-longer-binds]

وُلّدت وحدة WASM في CCK من تعريفات الربط الأقدم للعبة في Unity 2022، ولا تزال الأسماء الواردة فيها متاحة للتصريف. لكن نسخة اللعبة الحالية أزالت تلك التعريفات، فغابت 125 دالة مضيف عن أداتَي الربط. ويُصرَّف النص البرمجي الذي يستخدم إحدى هذه الدوال ويُحمَّل كالمعتاد، غير أن استدعاءها يُحال إلى تنفيذ صوري فارغ في العوالم والعناصر القابلة للاستدعاء والأفاتارات على السواء. فلا يترتّب عليه أي أثر، ويعيد `0` أو `false` أو متّجهًا صفريًا أو كائنًا يحمل المرجع `0` من دون الإبلاغ عن خطأ. ولا يتوفّر ربط لأسماء Unity 6 التي حلّت محلّ بعض تلك الأسماء، وهي `linearVelocity` و`linearDamping` و`angularDamping` و`textWrappingMode`. وتبيّن صفحة كل عضو معنيّ في [مرجع الأنواع](/wasm/api/types/) أن استدعاءه بلا أثر، كما تشير [أداة التحقق](../validator.mdx) إلى استخدامه.

| ما أُزيل | ما يمكنك استخدامه |
| --- | --- |
| `Rigidbody.velocity` | اقرأ السرعة باستخدام `rb.GetPointVelocity(rb.worldCenterOfMass)`، وغيّرها باستخدام `rb.AddForce(target - current, ForceMode.VelocityChange)`. لا تزال `angularVelocity` تعمل. |
| `Rigidbody.drag`، `angularDrag`، `SetDensity` | اضبط التخميد والكتلة في Inspector، أو استخدم `mass` التي لا تزال مربوطة. |
| `Rigidbody2D.velocity`، `drag`، `angularDrag`، `isKinematic` | استخدم `AddForce` و`bodyType`. اضبط التخميد في Inspector. |
| `ArticulationBody.velocity` | لا بديل مربوط. |
| `Object.GetInstanceID`، `ColliderHit.instanceID`، `RaycastHit.colliderInstanceID` | قارن الكائنات مباشرةً، أو استخدم `GetHashCode()`، أو اقرأ `RaycastHit.collider`. |
| `PhysicMaterial` (جميع الأعضاء) | اضبط الخامة على مكوّن Collider في المحرّر. |
| `Physics.BakeMesh`، `Physics.autoSyncTransforms`، `Physics2D.autoSyncTransforms`، `Physics2D.velocityThreshold` | لا بديل مربوط. |
| `Physics2D`، وتشمل `BoxCastNonAlloc` و`CapsuleCastNonAlloc` و`CircleCastNonAlloc` و`LinecastNonAlloc` وبعض صيغ التحميل الزائد لـ `RaycastNonAlloc` و`GetRayIntersectionNonAlloc` | استخدم دوال الفحص التي تخصّص ذاكرة، مثل `Physics2D.Raycast` و`Physics2D.BoxCast`. |
| `Collider2D.usedByComposite` و`ContactFilter2D.NoFilter` و`AreaEffector2D` و`PointEffector2D` (العضوان `drag` و`angularDrag` في النوعين الأخيرين) | لا بديل مربوط. |
| `Light.shape`، `Light.cookieSize` | اضبطهما في Inspector. |
| `ParticleSystem.SetTrails`، `RenderParams.lightProbeProxyVolume`، `Sprite.GetPhysicsShapeCount`، `GetPhysicsShapePointCount` | لا بديل مربوط. |
| `OffMeshLink` (جميع الأعضاء)، `OffMeshLinkData.offMeshLink`، `NavMeshLinkInstance.Remove`، `owner`، `valid` | استخدم `NavMeshLink` من `Unity.AI.Navigation`. |
| `TMP_Text.enableWordWrapping`، `enableKerning`، `SetText(string, bool)` | اضبط التفاف النص وتباعد أزواج المحارف في Inspector. لا تزال `SetText(string)` و`text` تعملان. |
| `TMP_Asset` وأعضاؤه `hashCode` و`instanceID` و`materialHashCode`، و`TMP_FontAsset.version`، و`TMP_SpriteAsset.version`، و`TMP_CharacterInfo` وعضواه `spriteAsset` و`spriteIndex`، و`TMP_TextInfo.Clear` و`ClearLineInfo` | لا بديل مربوط. |
| `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`، و`TMP_Dropdown.OptionData(string, Sprite)`، و`Graphics.DrawMeshInstanced` مع `LightProbeProxyVolume`، و`BaseMeshEffect.ModifyMesh(Mesh)` | استخدم صيغ التحميل الزائد الأخرى للعضو نفسه. |

## واجهات متاحة بقيود [#things-that-exist-but-are-restricted]

تتوفّر تعريفات الربط لهذه الواجهات، لكن العمليات التي تسمح بها تتوقّف على نتيجة التحقّق من نطاق الكائن المستهدف.

تتوفّر الدالة `GameObject.Find` لجميع أنواع المحتوى، وقد تعيد كائنات من محتوى آخر. وتحمل الكائنات الناتجة في هذه الحالة النطاق `ExternalContent`، فتجوز قراءتها دون تعديلها. وتشترط `Object.Destroy` و`DestroyImmediate` أن يكون الكائن المستهدف ضمن المحتوى الذي ينتمي إليه النص البرمجي.

تحمل الأصول من نوع Prefab النطاق `None`، فيُرفض كل استدعاء يستهدف مرجعًا إليها، بما في ذلك عمليات القراءة. ولا يتاح استخدام هذه الأصول إلا بإنشاء مثيل منها عبر `Instantiate`، وهي عملية تقتصر على العوالم.

## ScriptableObject [#scriptableobject]

لا تدعم الواجهة هذا النوع، إذ لا يظهر `ScriptableObject` إلا بوصفه نوعًا أساسيًا تشير إليه أنواع أخرى، ولا صنف ربط له. ولذلك لا يُنقل إلى الوحدة أي حقل يحمل قيمة من نوع `ScriptableObject`. ويمكن وضع البيانات المشتركة في أصناف تحمل السمة `[WasmSerialized]` ضمن مكوّن `WasmBehaviour`، أو في حقول عادية في مكوّن تشغيل مخصّص للإعدادات. وترد التفاصيل في صفحة [التسلسل](../serialization.md).

## System.IO [#systemio]

لا تتوفّر للوحدة إمكانية الوصول إلى نظام ملفات، وتوفّر `WasmStubs` تنفيذات صورية لاستيرادات WASI، يبيّن الجدول سلوكها.

| الاستيراد | السلوك |
| --- | --- |
| `fd_read`، `fd_write`، `fd_seek`، `fd_close`، `fd_filestat_get`، `fd_fdstat_get`، `fd_prestat_get`، ... | تعيد `8` (`EBADF`) |
| `path_open`، `path_filestat_get`، `path_readlink`، `path_unlink_file` | تعيد `0` من دون إخراج بيانات |
| `environ_get`، `environ_sizes_get` | تعيدان `0` مع مخرجات فارغة |
| `clock_time_get` | يقرأ قيم الساعات الفعلية |
| `random_get`، `mono_wasm_browser_entropy` | تملآن المخزن بقيم من `System.Random` |
| `sched_yield`، `poll_oneoff` | تعيدان `0` |

تتيح واجهة [تخزين الملفات](../file-storage.md) حفظ بيانات العالم بين الجلسات. ولا يصلح مصدر العشوائية لأغراض التشفير، لأن `random_get` يستمدّ القيم من `System.Random`.

## System.Net ومقابس الشبكة [#systemnet-and-sockets]

لا تتاح لنصوص WASM اتصالات TCP أو UDP أو HTTP مباشرةً، وتتولّى واجهة [الاتصال عبر الشبكة](../networking.md) تبادل البيانات مع اللاعبين الآخرين في الجلسة. وتشمل [أذونات العالم](../world-permissions.md) الإذنين `HttpApiAllowed` و`HttpAllowedDomains`، لكن نسخة اللعبة هذه لا توفّر دالة مضيف لاستخدام HTTP.

## العمليات وP/Invoke وReflection.Emit [#processes-pinvoke-and-reflectionemit]

| الواجهة | الحالة |
| --- | --- |
| `System.Diagnostics.Process` | لا يمكنك تشغيل عمليات فرعية. |
| `[DllImport]` | لا تستورد الوحدة إلا الدوال التي يعرّفها رابط CVR. وينتهي أي استيراد آخر إلى تنفيذ صوري فارغ. |
| `System.Reflection.Emit` | غير متوافق مع سلسلة أدوات NativeAOT. يضبط المشروع المولّد أيضًا `IlcDisableReflection` ما لم تفعّل الانعكاس في `CCKWasmProjectDescriptor`. ويزيد تفعيله حجم الوحدة زيادة كبيرة. |

## خيوط التنفيذ والتنفيذ غير المتزامن [#threads-and-async]

لا تفعّل إعدادات Wasmtime خيوط التنفيذ في WASM، ولذلك يتعذّر على `System.Threading.Thread` بدء خيط تنفيذ فعلي. ويقبل المصرّف الشيفرة التي تستخدم `Task` و`async`، لكن العمل كلّه يجري على خيط التنفيذ الوحيد للآلة الافتراضية أثناء معالجة الحدث الذي بدأ العمل. كذلك يطرح كل ربط في Unity وCVR استثناء `InvalidOperationException` عند استدعائه من أي خيط غير خيط التنفيذ الرئيسي.

## الأحداث المستثناة من الإرسال [#disallowed-events]

لا يرسل المضيف الأحداث `OnGUI` و`OnApplicationQuit` و`OnApplicationFocus` و`OnApplicationPause` و`OnServerInitialized` و`OnConnectedToServer`. وترد تفاصيل إرسال الأحداث في صفحة [الأحداث](../events.md).

## ملخّص [#summary]

| ما تريد فعله | ما يمكنك استخدامه |
| --- | --- |
| قراءة ملف أو الكتابة فيه | [تخزين الملفات](../file-storage.md) (في العالم، ويتطلّب إذنًا) |
| إرسال بيانات إلى لاعبين آخرين | [الاتصال عبر الشبكة](../networking.md) |
| قراءة مدخلات لوحة المفاتيح أو الفأرة | `Input` في العوالم، أو [إدخال CVR](cvr-input.md) في جميع أنواع المحتوى |
| إنشاء كائنات في وقت التشغيل | `Instantiate` في العوالم. لا يتاح ذلك للشخصيات الافتراضية والعناصر القابلة للاستدعاء |
| قراءة هوية المستخدم | `Player.GetUserId()` مع إذن العالم `AccessUserIdentity` |
| تحميل أصل في وقت التشغيل | أضف مرجعًا إليه وقت البناء |
| تنفيذ مهمة على خيط آخر | غير ممكن |

## صفحات ذات صلة [#related]

تجمع صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) كل ما يتوفّر له ربط، وتفصّل صفحة [الواجهات المربوطة من UnityEngine](unity-surface.md) الأعضاء المخصّصة للعوالم وضوابط الوسائط. وتوضّح صفحة [الأذونات](../permissions.md) أسباب طرح الاستثناءات حتى في الاستدعاءات التي لها ربط.
