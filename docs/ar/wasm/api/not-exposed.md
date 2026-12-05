---
title: الواجهات غير المتاحة
description: واجهات لا يصل إليها نص WASM في CVR مع CCK 4.0.3-Preview.2-WASM، وما يحدث عند محاولة استدعائها، وما يمكنك استخدامه بدلًا منها.
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "e901ebcda76f"
---

يقتصر وصول نص WASM على أنواع Unity التي لها أصناف ربط، ودوال مضيف `CVR`، وبضعة استدعاءات WASI ذات تنفيذ صوري. وما عدا ذلك إما أن يفشل تصريفه باستخدام بيئة التشغيل الضيفة، أو يرتبط بتنفيذ صوري فارغ يصفّر النتائج. تجد هنا أكثر الحالات التي قد تصادفها وما يمكنك استخدامه بدلًا منها.

## ماذا يحدث عند غياب واجهة

يعمل الربط وفق قائمة سماح. لا يعمل الاستدعاء إلا إذا كان استيراده معرّفًا في الرابط الذي يستخدمه محتواك. تأتي هذه التعريفات من أصناف ربط Unity المولّدة في `WasmScripting.Bindings.*` (راجع [الأنواع والأعضاء المربوطة](bindings-surface.mdx))، ودوال مضيف `CVR` (راجع [دوال مضيف CVR](cvr-bindings.md))، والتنفيذات الصورية لـ WASI وبيئة التشغيل في `WasmStubs`.

إذا احتاجت الوحدة إلى استيراد لا يعرّفه الرابط، يسدّ `WasmVM.FillNonLinkedWithEmptyStubs` مكانه بتنفيذ صوري فارغ قبل إنشاء مثيل الوحدة. يصفّر التنفيذ الصوري نتائج الاستدعاء، فيعيد `0` أو `false` أو بنية مصفّرة أو سلسلة نصية فارغة من دون طرح استثناء. وإذا أعاد الاستدعاء كائنًا، فالنتيجة هي المرجع `0`. تغلّفه الوحدة على أنه كائن غير فارغ لأن `-1` وحده يدلّ على المرجع الفارغ، لذلك لا يكشف فحص القيمة الفارغة هذه الحالة. ويحدث الشيء نفسه إذا استدعى نص برمجي لشخصية افتراضية أو عنصر قابل للاستدعاء دالة مخصّصة للعوالم، لأن رابط العناصر القابلة للاستدعاء لا يعرّفها. راجع [قسم الرابطين في صفحة الواجهات المربوطة من UnityEngine](unity-surface.md#two-linkers).

## UnityEngine.Application

هذا النوع غير مربوط.

| العضو | ما يمكنك استخدامه |
| --- | --- |
| `Application.platform`، `version`، `productName` | غير متاحة. استخدم رموز التصريف الشرطي `CVR_SCRIPTING_CONTEXT_AVATAR` و`_PROP` و`_WORLD` لاختيار الشيفرة عند التصريف. |
| `Application.Quit`، `OpenURL` | غير متاحتين. تتحكّم CVR في العملية. |
| `Application.persistentDataPath`، `streamingAssetsPath` | غير متاحتين. استخدم [تخزين الملفات](../file-storage.md). |

## UnityEngine.Input (الشخصيات الافتراضية والعناصر القابلة للاستدعاء)

يقتصر ربط `Input` على العوالم. يمكنك في نصوص العوالم استدعاء `GetKey` و`GetKeyDown` و`GetAxis` و`GetButton` و`GetMouseButton` و`anyKey` و`inputString` والأعضاء ذات الصلة. وعندما تحجب CVR المدخلات، مثلما يحدث عند انتقال التركيز إلى قائمة، تعيد هذه الأعضاء جميعًا `0` أو `false` أو سلسلة نصية فارغة.

يخلو ربط الشخصيات الافتراضية والعناصر القابلة للاستدعاء من `Input`. استخدم واجهة الإدخال في CVR (راجع [إدخال CVR](cvr-input.md))، أو مكوّنات التفاعل مع أحداث UnityEvent ذات المستمعين الدائمين (راجع [إعادة توصيل أحداث Unity](../unity-events-rewiring.md)). ويفضّل استخدام واجهة الإدخال في CVR حتى في العوالم، لأن `Input` لا يمثّل أزرار وحدات التحكّم في الواقع الافتراضي بطريقة تفيدك.

## UnityEngine.Screen, PlayerPrefs, Resources, AssetBundle

هذه الأنواع كلها غير مربوطة.

| النوع | ملاحظات |
| --- | --- |
| `Screen` | تتحكّم CVR في النافذة. |
| `PlayerPrefs` | استخدم [تخزين الملفات](../file-storage.md) في العوالم. لا يمكن للشخصيات الافتراضية والعناصر القابلة للاستدعاء حفظ البيانات بين الجلسات. |
| `Resources.Load`، `AssetBundle` | لا يستطيع المحتوى تحميل أصول لم ترفعها معه. استخدم حقولًا محفوظة بالتسلسل للإشارة إلى الأصول. |

## UnityEngine.SceneManagement

هذا النطاق غير مربوط، بما فيه البنية `Scene` التي كانت متاحة في البنى السابقة. تتولّى CVR تحميل مشاهد العوالم بنفسها.

## مازجات الصوت وAudioListener

أُزيل ربط `AudioMixer` و`AudioMixerSnapshot` و`AudioListener`. لا يظهر `AudioMixerGroup` إلا بوصفه قيمة `AudioSource.outputAudioMixerGroup`. ولكي تضبط هذه القيمة، يجب أن يكون مصدر الصوت والمجموعة كلاهما داخل محتواك. إذا أضفت `AudioSource` في وقت التشغيل أو شغّلت مقطعًا عبر `AudioSource.PlayClipAtPoint`، يوجَّه الصوت تلقائيًا إلى مجموعة المزج الخاصة بالعالم.

## الإجراءات التعاونية وتعليمات تعليق التنفيذ

لا أصناف ربط لـ `Coroutine` أو `MonoBehaviour.StartCoroutine` أو أنواع `WaitFor*`. لتنفيذ مهام مؤقّتة، استخدم مؤقّتاتك في `Update` أو أنشئ آلة حالات صغيرة وحدّثها بنفسك.

## معظم أنواع UnityEngine.Rendering

يقتصر الربط على 9 أنواع من Rendering هي `CommandBuffer` و`RenderTargetIdentifier` و`RenderTargetBinding` و`ShaderTagId` و`GlobalKeyword` و`LocalKeyword` و`LocalKeywordSpace` و`SortingGroup` و`SphericalHarmonicsL2`. أُزيل ربط `AsyncGPUReadbackRequest` و`GraphicsFence` و`RendererList` و`ScriptableCullingParameters` وأنواع تتبّع الأشعة من `UnityEngine.Experimental.Rendering` وغيرها مما كان متاحًا في البنى السابقة. ولا يمكنك إرفاق مخزن أوامر بكاميرا إلا في العوالم.

## واجهات مخصّصة للعوالم

توجد هذه الواجهات في رابط العوالم وحده، لذا تُربط استدعاءاتها بتنفيذات صورية فارغة في نصوص الشخصيات الافتراضية والعناصر القابلة للاستدعاء.

| المجموعة | الواجهات |
| --- | --- |
| إنشاء الكائنات | `Object.Instantiate` و`GameObject.AddComponent` و`new GameObject()` و`new Material()` و`new Mesh()` ومُنشئات الأنسجة وأنسجة التصيير و`Sprite.Create` و`AudioClip.Create` و`RenderTexture.GetTemporary` |
| دوال ضبط الحالة العمومية | `RenderSettings.*` و`Shader.SetGlobal*` و`Physics.gravity` و`Time.timeScale` و`Random.InitState` وإعدادات الظلال في `QualitySettings` وبيانات NavMesh وروابطها |
| معالج الرسوميات والتصيير المباشر | `Graphics.Blit` وجميع صيغ التحميل الزائد لـ `Graphics.DrawMeshInstanced`، و`GraphicsBuffer` و`ComputeBuffer` و`ComputeShader` ومُنشئات `RenderParams` و`Camera.Render*` و`ReflectionProbe.RenderProbe` و`Texture2D.ReadPixels` |
| الإدخال والشخصيات الافتراضية | `Input` و`AvatarBuilder` |
| واجهات العوالم في CVR | `World` و`WorldSettings` و`WorldPermissions` و`FileStorage` |

تجد القائمة الكاملة في قسم [الأعضاء المخصّصة للعوالم](unity-surface.md#world-only-members) من صفحة الواجهات المربوطة من UnityEngine.

## واجهات تعرّفها الوحدة ولا يمكنك استدعاؤها

تُصرّف الشيفرة التي تستخدم بعض الأسماء بنجاح، لكن استدعاءاتها لا تعمل في أي نوع محتوى بسبب اختلاف تعريفات وحدة WASM في CCK عن بنية اللعبة.

| الواجهة | ما يحدث في بنية اللعبة الحالية |
| --- | --- |
| `CVR.CVRClone` (`Create` و`GetCloneRoot` و`SetPosition` وبقية الأعضاء) | تصرّح بها الوحدة، ولا يعرّف أيّ من الرابطين أي استيراد من نمط `CVRClone_*`. ترتبط جميع الاستدعاءات بتنفيذ صوري في العوالم والعناصر القابلة للاستدعاء والشخصيات الافتراضية. تعيد `Create` نسخة بالمرجع `0` من دون أن تنسخ أي كائن فعليًا. |
| `UnityEngine.PhysicsMaterial` و`PhysicMaterial` | تربط اللعبة `PhysicsMaterial`، لكن الوحدة لا تحتوي إلا على الاسم `PhysicMaterial` من Unity 2022. لذلك يفشل تصريف الشيفرة التي تستخدم `PhysicsMaterial`. وبما أن بنية اللعبة الحالية أزالت ربط `PhysicMaterial`، فكل استدعاء لأعضاء `PhysicMaterial` يرتبط بتنفيذ صوري. لا تستطيع النصوص البرمجية إنشاء خامات التصادم أو تعديلها. اضبطها على مكوّن Collider في المحرّر. |
| `Player.SetOriginPosition`، `Player.SetOriginRotation` | الدالتان مربوطتان، وكلتاهما تطرح دائمًا استثناء `NotImplementedException`. استخدم `LocalPlayer.CharacterController.SetPosition` و`SetRotation`. |
| `World.GetCurrentWorld`، `World.Name`، `World.ContentId` | هذه الأعضاء مربوطة للعوالم، وتطرح دائمًا استثناء `NotImplementedException`. أما في العناصر القابلة للاستدعاء والشخصيات الافتراضية، فلها تنفيذات صورية. |

## أسماء من Unity 2022 أزالت اللعبة ربطها

وُلّدت وحدة WASM في CCK باستخدام الربط الأقدم للعبة مع Unity 2022، ولا تزال تعرض تلك الأسماء. أزالت بنية اللعبة الحالية ذلك الربط، فاختفت 125 دالة مضيف من كلا الرابطين. إذا استخدمت إحدى هذه الدوال، يُصرّف نصك البرمجي ويُحمّل كالمعتاد. لكن الاستدعاء ينتهي إلى تنفيذ صوري فارغ في العوالم والعناصر القابلة للاستدعاء والشخصيات الافتراضية. فلا يُحدث أي أثر ويعيد `0` أو `false` أو متّجهًا صفريًا أو كائنًا بالمرجع `0`، من دون الإبلاغ عن خطأ. كذلك لا ربط لأسماء Unity 6 التي حلّت محلّ بعض تلك الأسماء (`linearVelocity` و`linearDamping` و`angularDamping` و`textWrappingMode`). تبيّن صفحة كل عضو في [مرجع الأنواع](/wasm/api/types/) أن استدعاءه بلا أثر، وتنبّهك إليه [أداة التحقق](../validator.mdx).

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

## واجهات متاحة بقيود

هذه الواجهات مربوطة، ويحدّد التحقق من النطاق ما يمكنك فعله بها.

الدالة `GameObject.Find` مربوطة لجميع أنواع المحتوى، وقد تعيد كائنات من محتوى آخر. تحمل تلك الكائنات النطاق `ExternalContent`، فيمكنك قراءتها دون تعديلها. وتتطلّب `Object.Destroy` و`DestroyImmediate` أن يكون الكائن المستهدف داخل محتواك.

لأصول Prefab النطاق `None`، لذا يُرفض أي استدعاء على مرجع إليها، حتى عند القراءة. والطريقة الوحيدة لاستخدامها هي `Instantiate`، التي تقتصر على العوالم.

## ScriptableObject

هذا النوع غير مدعوم. يظهر `ScriptableObject` فقط بوصفه نوعًا أساسيًا تشير إليه أنواع أخرى، ولا صنف ربط له. ولا ينتقل أي حقل يحمل `ScriptableObject` إلى الوحدة. ضع البيانات المشتركة في أصناف تحمل السمة `[WasmSerialized]` ضمن مكوّن `WasmBehaviour`، أو في حقول عادية ضمن مكوّن تشغيل تخصّصه للإعدادات. راجع [الحفظ بالتسلسل](../serialization.md).

## System.IO

لا يوجد نظام ملفات. تنفّذ `WasmStubs` استيرادات WASI تنفيذًا صوريًا على النحو الآتي.

| الاستيراد | السلوك |
| --- | --- |
| `fd_read`، `fd_write`، `fd_seek`، `fd_close`، `fd_filestat_get`، `fd_fdstat_get`، `fd_prestat_get`، ... | تعيد `8` (`EBADF`) |
| `path_open`، `path_filestat_get`، `path_readlink`، `path_unlink_file` | تعيد `0` من دون إخراج بيانات |
| `environ_get`، `environ_sizes_get` | تعيدان `0` مع مخرجات فارغة |
| `clock_time_get` | يقرأ قيم الساعات الفعلية |
| `random_get`، `mono_wasm_browser_entropy` | تملآن المخزن بقيم من `System.Random` |
| `sched_yield`، `poll_oneoff` | تعيدان `0` |

لحفظ البيانات بين جلسات العالم، استخدم [تخزين الملفات](../file-storage.md). وتذكّر أن مصدر العشوائية غير آمن لأغراض التشفير، لأن `random_get` يستخدم `System.Random`.

## System.Net ومقابس الشبكة

لا يمكنك استخدام TCP أو UDP أو HTTP مباشرةً. للتواصل مع لاعبين آخرين في الجلسة، استخدم [الاتصال عبر الشبكة](../networking.md). الإذنان `HttpApiAllowed` و`HttpAllowedDomains` موجودان ضمن أذونات العالم، لكن هذه البنية تخلو من دالة مضيف تدعم HTTP. راجع [أذونات العالم](../world-permissions.md).

## العمليات وP/Invoke وReflection.Emit

| الواجهة | الحالة |
| --- | --- |
| `System.Diagnostics.Process` | لا يمكنك تشغيل عمليات فرعية. |
| `[DllImport]` | لا تستورد الوحدة إلا الدوال التي يعرّفها رابط CVR. وينتهي أي استيراد آخر إلى تنفيذ صوري فارغ. |
| `System.Reflection.Emit` | غير متوافق مع سلسلة أدوات NativeAOT. يضبط المشروع المولّد أيضًا `IlcDisableReflection` ما لم تفعّل الانعكاس في `CCKWasmProjectDescriptor`. ويزيد تفعيله حجم الوحدة زيادة كبيرة. |

## خيوط التنفيذ والتنفيذ غير المتزامن

خيوط التنفيذ في WASM غير مفعّلة في إعدادات Wasmtime، ولا يستطيع `System.Threading.Thread` بدء خيط تنفيذ فعلي. تُصرّف الشيفرة التي تستخدم `Task` و`async`، لكن كل العمل يجري على خيط التنفيذ الوحيد للآلة الافتراضية أثناء استدعاء الحدث الذي بدأه. ويطرح كل ربط في Unity وCVR استثناء `InvalidOperationException` إذا استدعيته من خارج خيط التنفيذ الرئيسي.

## أحداث لا يرسلها المضيف

لا يرسل المضيف أيًا من الأحداث `OnGUI` أو `OnApplicationQuit` أو `OnApplicationFocus` أو `OnApplicationPause` أو `OnServerInitialized` أو `OnConnectedToServer`. راجع [الأحداث](../events.md).

## ملخّص

| ما تريد فعله | ما يمكنك استخدامه |
| --- | --- |
| قراءة ملف أو الكتابة فيه | [تخزين الملفات](../file-storage.md) (في العالم، ويتطلّب إذنًا) |
| إرسال بيانات إلى لاعبين آخرين | [الاتصال عبر الشبكة](../networking.md) |
| قراءة مدخلات لوحة المفاتيح أو الفأرة | `Input` في العوالم، أو [إدخال CVR](cvr-input.md) في جميع أنواع المحتوى |
| إنشاء كائنات في وقت التشغيل | `Instantiate` في العوالم. لا يتاح ذلك للشخصيات الافتراضية والعناصر القابلة للاستدعاء |
| قراءة هوية المستخدم | `Player.GetUserId()` مع إذن العالم `AccessUserIdentity` |
| تحميل أصل في وقت التشغيل | أضف مرجعًا إليه وقت البناء |
| تنفيذ مهمة على خيط آخر | غير ممكن |

## صفحات ذات صلة

تسرد صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) كل ما له ربط. وتشرح صفحة [الواجهات المربوطة من UnityEngine](unity-surface.md) الأعضاء المخصّصة للعوالم والتحققات التي تقيّد استخدامها، وتبيّن صفحة [الأذونات](../permissions.md) لماذا قد يطرح الاستدعاء المربوط استثناءً.
