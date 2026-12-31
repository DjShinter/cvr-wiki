---
title: الواجهات غير المتاحة
description: "ما لا يمكن لنص WASM في ChilloutVR استخدامه، وما يحدث عند المحاولة (خطأ بناء أو استدعاء بلا أثر أو استثناء)، والبدائل المتاحة."
tags: [wasm, api, security]
source: "WasmScripting.WasmStubs (Assembly-CSharp.dll)"
sourceHash: "480103ba3e89"
---

يقتصر ما يمكن استخدامه في نصوص WASM على أنواع Unity المربوطة وواجهة ChilloutVR البرمجية وشيفرة C# العادية. توضّح هذه الصفحة أبرز الواجهات غير المتاحة، وما يحدث عند محاولة استخدامها، والبدائل الممكنة.

## سلوك الاستدعاء عند غياب الواجهة البرمجية [#how-a-missing-api-behaves]

يصرّف Unity النص البرمجي باستخدام واجهته البرمجية الكاملة، فيقبل المحرّر أعضاء غير موجودة في اللعبة. وتعتمد نتيجة ذلك على طبيعة الواجهة الغائبة.

| الحالة | النتيجة |
| --- | --- |
| النوع أو العضو غائب عن الواجهة البرمجية للنسخة المبنية (`Application` و`StartCoroutine` و`FindObjectOfType` وغيرها مما يرد في هذه الصفحة) | يفشل البناء بأحد الأخطاء CS0103 أو CS0117 أو CS0246 أو CS1061، رغم نجاح تصريف النص البرمجي في Unity |
| العضو موجود لكنه مخصّص للعوالم، والنص البرمجي تابع لعنصر قابل للاستدعاء أو أفاتار | يُصرّف الاستدعاء دون أثر عند تشغيله، ويعيد 0 أو `false` أو بنية مصفّرة أو `null` (بما في ذلك السلاسل النصية والمصفوفات من أعضاء Unity)، أو كائنًا غير حقيقي |
| العضو موجود لكن اللعبة لا تدعمه | يطرح استثناءً أو يُنفّذ بلا أثر في كل أنواع المحتوى، راجع [الواجهات الموجودة في الوحدة وغير المتاحة عند الاستدعاء](#in-the-module-but-not-callable) |

يشرح [مرجع الواجهات البرمجية](index.md#when-a-call-does-not-work-where-you-are) كل نتيجة ورسائل الأخطاء المرتبطة بها.

## Application وScreen وPlayerPrefs وتحميل الأصول [#application-screen-playerprefs-and-loading]

لا يتوفّر ربط لأيّ منها، ويفشل بناء الشيفرة التي تشير إليها.

| الواجهة البرمجية | البديل |
| --- | --- |
| `Application.platform`, `version`, `productName` | يمكن اختيار الشيفرة عند البناء باستخدام `#if CVR_SCRIPTING_CONTEXT_WORLD` أو `_PROP` أو `_AVATAR`، أو استدعاء `WasmUtils.GetObjectContext()` |
| `Application.Quit`, `OpenURL` | غير ممكن. تتحكّم اللعبة في العملية |
| `Application.persistentDataPath`, `streamingAssetsPath`, `PlayerPrefs` | [تخزين الملفات](../file-storage.md) في العوالم. لا يتاح التخزين للعناصر القابلة للاستدعاء والأفاتارات |
| `Screen`, `Cursor` | غير متاحين. تتحكّم اللعبة في النافذة |
| `Resources.Load`, `AssetBundle` | يمكن الإشارة إلى الأصول في حقول النص البرمجي. لا يستطيع المحتوى تحميل أصول لم تُرفع معه |
| `SceneManager`, `Scene` | غير متاحين. تتولّى اللعبة تحميل مشاهد العوالم بنفسها |

## العثور على الكائنات [#finding-objects]

تعمل `GameObject.Find(string)` في العوالم والعناصر القابلة للاستدعاء وتبحث في الكائنات النشطة لجميع المشاهد المحمّلة، لذا قد تعيد كائنات من محتوى آخر يمكن قراءتها دون تعديلها. ولا تتوفّر `GameObject.FindWithTag` و`FindGameObjectsWithTag` و`Object.FindObjectOfType` و`FindObjectsOfType` و`FindFirstObjectByType` و`FindObjectsByType` و`DontDestroyOnLoad` في النسخة المبنية. ويمكن الإشارة إلى الكائنات المطلوبة في الحقول أو البحث ضمن الكائن الجذري للمحتوى الخاص بالنص البرمجي باستعمال `Transform.Find` و`GetComponentsInChildren<T>()`.

## المدخلات في العناصر القابلة للاستدعاء والأفاتارات [#input-in-props-and-avatars]

تقتصر `UnityEngine.Input` على العوالم. وفي العناصر القابلة للاستدعاء والأفاتارات تُصرّف كل عمليات القراءة وتعيد `0` أو `false` أو `null` في حالة `Input.inputString`. ويمكن قراءة مدخلات اللاعب باستخدام [إدخال CVR](cvr-input.md)، الذي يعمل في كل أنواع المحتوى، أو استخدام مكوّنات التفاعل مع أحداث UnityEvent (راجع [إعادة توصيل أحداث Unity](../unity-events-rewiring.md)).

## مازجات الصوت وAudioListener [#audio-mixers-and-audiolistener]

لا يتوفّر ربط لـ `AudioMixer` و`AudioMixerSnapshot` و`AudioListener`. ولا يظهر `AudioMixerGroup` إلا بوصفه قيمة الخاصية `AudioSource.outputAudioMixerGroup`، ويتطلّب ضبطها أن يكون مصدر الصوت ومجموعة المزج كلاهما ضمن المحتوى الخاص بالنص البرمجي. وتوجّه اللعبة إلى مخرج المؤثرات الصوتية للعالم كلًا من مكوّن `AudioSource` الذي يضيفه نص العالم وقت التشغيل ومصدر الصوت الذي تستخدمه `AudioSource.PlayClipAtPoint`.

## الإجراءات التعاونية وInvoke [#coroutines-and-invoke]

لا تتوفّر `StartCoroutine` و`Invoke` و`InvokeRepeating` و`Coroutine` والأنواع `WaitFor*` في النسخة المبنية. ويمكن تنفيذ المهام التي تعتمد على التوقيت باستخدام مؤقّت خاص داخل `Update`، أو تحديث آلة حالات صغيرة فيه.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Blinker : WasmBehaviour
{
    public GameObject lamp;
    public float interval = 0.5f;
    float next;

    void Update()
    {
        if (Time.time < next) return;   // a timer in Update instead of a coroutine or Invoke
        next = Time.time + interval;
        lamp.SetActive(!lamp.activeSelf);
    }
}
```

## الربط المحدود في UnityEngine.Rendering [#most-of-unityenginerendering]

تتوفّر تسعة أنواع مربوطة من `UnityEngine.Rendering`، وهي `CommandBuffer` و`RenderTargetIdentifier` و`RenderTargetBinding` و`ShaderTagId` و`GlobalKeyword` و`LocalKeyword` و`LocalKeywordSpace` و`SortingGroup` و`SphericalHarmonicsL2`. ولا يتوفّر ربط لـ `AsyncGPUReadbackRequest` و`GraphicsFence` و`RendererList` و`ScriptableCullingParameters` وأنواع تتبّع الأشعة. ويقتصر إرفاق مخزن أوامر بكاميرا على العوالم.

## واجهات مخصّصة للعوالم [#world-only-apis]

توجد هذه الواجهات لكنها لا تعمل إلا في نصوص العوالم. تُصرّف استدعاءاتها في الأفاتارات والعناصر القابلة للاستدعاء دون أثر عند تشغيلها.

| المجموعة | الواجهات البرمجية |
| --- | --- |
| إنشاء الكائنات | `Object.Instantiate` و`GameObject.AddComponent` و`new GameObject()` و`new Material()` و`new Mesh()` ومُنشئات أنسجة التصيير وجميع مُنشئات الأنسجة باستثناء مُنشئ `Texture2D` ذي الوسائط الثمانية، و`Sprite.Create` و`AudioClip.Create` و`RenderTexture.GetTemporary` |
| الحالة المشتركة | دوال الضبط في `RenderSettings`، و`Shader.SetGlobal*` و`Physics.gravity` و`Time.timeScale` و`Random.InitState`، ودوال ضبط الظلال في `QualitySettings`، وبيانات NavMesh وروابطها |
| معالج الرسوميات والتصيير المباشر | `Graphics` (باستثناء صيغة تحميل زائد واحدة من `DrawMeshInstanced`)، و`GraphicsBuffer` و`ComputeBuffer` و`ComputeShader`، ومُنشئات `RenderParams` و`Camera.Render*` و`ReflectionProbe.RenderProbe` و`Texture2D.ReadPixels` |
| إعدادات مصدر الصوت | دالتا ضبط `AudioSource.priority` و`AudioSource.spatialize` (تتاح قراءة الخاصيتين في العناصر القابلة للاستدعاء) |
| الإدخال والأفاتارات | `Input` و`AvatarBuilder` |
| ChilloutVR | `World` و`WorldSettings` و`WorldPermissions` و`FileStorage` |

ترد القائمة الكاملة في قسم [الأعضاء المخصّصة للعوالم](unity-surface.md#world-only-members).

## الواجهات الموجودة في الوحدة وغير المتاحة عند الاستدعاء [#in-the-module-but-not-callable]

توجد هذه الأسماء في إحدى البيئتين اللتين يُصرّف النص البرمجي فيهما، أو في كلتيهما دون أن تعمل في اللعبة.

| الواجهة البرمجية | ما يحدث في نسخة اللعبة الحالية |
| --- | --- |
| `CVR.CVRClone` (`Create` و`GetCloneRoot` و`SetPosition` وبقية الأعضاء) | موجود في النسخة المبنية وغائب في Unity، لذا لا يُصرّف Unity النص الذي يستخدمه. وحتى في النسخة المبنية لا تنفّذ اللعبة هذه العمليات، إذ تُنفّذ جميع الاستدعاءات بلا أثر وتعيد `Create` نسخة غير حقيقية |
| `CVR.CVRCamera`, `CVRPlayerCamera`, `CVRPortableCamera` | موجودة في Unity وغائبة في النسخة المبنية، لذا يفشل البناء. راجع [كاميرات CVR](cvr-camera.md) |
| `CVR.WasmVM` (`GetThisVM` و`SendMessage` و`SubscribeToMessage` وبقية الأعضاء) | موجود في النسخة المبنية وغائب في Unity. جميع أعضائه بلا تنفيذ فعلي، فتعيد `null` أو `0` دون أثر |
| `CVR.CVRUtils.CrashVM()` | موجودة في النسخة المبنية وغائبة في Unity، لذا يلزم وضع الاستدعاء داخل `#if CVR_SCRIPTING_ENVIRONMENT`. وتعمل داخل اللعبة، إذ توقف جميع نصوص العالم أو نصوص نسخة العنصر القابل للاستدعاء أو الأفاتار المعني على العميل الحالي حتى يُحمّل المحتوى مجددًا (راجع [الحدود](../limits.md#what-a-call-that-runs-over-does)) |
| `catch (WasmAccessDeniedException)` | الصنف موجود في Unity وغائب بهذا الاسم في النسخة المبنية، لذا يفشل البناء. يمكن التقاط `Exception` |
| `UnityEngine.PhysicsMaterial` | يفشل البناء. يلزم استعمال اسم Unity 2022 وهو `PhysicMaterial`، الذي يعمل في العوالم والعناصر القابلة للاستدعاء (راجع [أسماء Unity 2022](#unity-2022-names)) |
| `Player.SetOriginPosition`, `Player.SetOriginRotation` | تطرحان استثناءً دائمًا. تسجّل اللعبة `NotImplementedException`، لكن النص البرمجي يتلقّى استثناءً يحمل الرسالة `The method or operation is not implemented.` (أو خطأ في صلاحية الوصول في الأفاتار)، لذا يمكن التقاط `Exception`. وتتاح الدالتان `LocalPlayer.CharacterController.SetPosition` و`SetRotation` بدلًا منهما |
| `World.GetCurrentWorld`, `World.Name`, `World.ContentId` | مخصّصة لنصوص العوالم فقط، وتطرح فيها دائمًا الاستثناء نفسه الذي يفيد بعدم تنفيذ العضو، لذا يمكن التقاط `Exception`. وفي العنصر القابل للاستدعاء أو الأفاتار تعيد `GetCurrentWorld` كائنًا غير حقيقي، وتطرح `Name` و`ContentId` استثناء `ArgumentNullException` |
| `Networking.GetInstanceOwner()` | تعيد كائن لاعب لا يمثّل لاعبًا حقيقيًا، راجع [الاتصال عبر الشبكة](../networking.md) |
| `AudioSource.SetSpatializerFloat` | تُنفّذ بلا أثر في كل أنواع المحتوى وتعيد `false`. وتظلّ القراءة متاحة عبر `GetSpatializerFloat`، ويمكن ضبط خصائص الصوت ثلاثي الأبعاد باستخدام `spatialBlend` و`spread` و`minDistance` و`maxDistance` |
| `GameObject.AddComponent<T>()` مع صنف من أصناف `WasmBehaviour` الخاصة بالمحتوى | يطرح استثناءً في العوالم والعناصر القابلة للاستدعاء. وينجح في وضع Play Mode في Unity، لذا لا يظهر الفشل إلا عند الاختبار داخل اللعبة. يمكن إضافة مكوّن التشغيل إلى الكائن في Unity وتفعيله عند الحاجة باستخدام `enabled` |
| `[DefaultExecutionOrder]`, `[WasmRuntimeInitializeOnLoadMethod]` | راجع [السمات المتاحة](available-attributes.md) |

## أسماء Unity 2022 [#unity-2022-names]

أُعدّت وحدة WASM في CCK استنادًا إلى Unity 2022، لذا تستخدم الأسماء الأقدم (`Rigidbody.velocity` و`drag` و`angularDrag` و`Object.GetInstanceID` و`TMP_Text.enableWordWrapping` و`PhysicMaterial` و`OffMeshLink` وغيرها)، في حين تعمل اللعبة على Unity 6. تحيل اللعبة الاستدعاءات بهذه الأسماء إلى الأعضاء المقابلة في Unity 6، فتتحكّم `velocity` و`drag` و`angularDrag` في قيم `linearVelocity` و`linearDamping` و`angularDamping` على الترتيب. وتعمل في العوالم والعناصر القابلة للاستدعاء وفق القواعد المعتادة للمحتوى الخاص بالنص البرمجي. ترد القائمة الكاملة في قسم [أسماء Unity 2022](unity-surface.md#unity-2022-names) من صفحة الواجهات المربوطة من UnityEngine.

| الحالة | النتيجة |
| --- | --- |
| استخدام اسم من Unity 6 مثل `Rigidbody.linearVelocity` أو `linearDamping` أو `angularDamping` أو `TMP_Text.textWrappingMode` أو `PhysicsMaterial` | يفشل البناء. يلزم استعمال اسم Unity 2022 |
| `TMP_TextInfo.Clear` أو `ClearLineInfo` | تُنفّذ الدالتان دون مسح أي بيانات |
| `Object.GetInstanceID` على كائن من محتوى آخر | يطرح استثناءً لأنه يتطلّب كائنًا ضمن المحتوى الخاص بالنص البرمجي. يمكن مقارنة الكائنات باستخدام `==` أو استعمال `GetHashCode()` |
| أيّ من هذه الأسماء في نص أفاتار | يطرح استثناءً شأنه شأن كل عضو يتحقّق من صلاحية الوصول |
| `Rigidbody2D` أو `ArticulationBody` أو `AreaEffector2D` أو `PointEffector2D` في عنصر قابل للاستدعاء | الأعضاء موجودة، لكن اللعبة لا تُبقي هذه المكوّنات إلا في العوالم، لذا لا يتوفّر في العنصر القابل للاستدعاء مكوّن لاستخدامها عليه |

## واجهات مربوطة بقيود [#bound-but-restricted]

تعمل هذه الواجهات ضمن حدود معيّنة. تتطلّب `Object.Destroy` و`DestroyImmediate` أن يكون الكائن من المحتوى الخاص بالنص البرمجي. ويمكن للاستدعاءات على كائنات من محتوى آخر قراءة هذه الكائنات دون تغييرها. وترفض جميع الاستدعاءات أصول Prefab التي لا تنتمي إلى أي مشهد، حتى عند القراءة، ويشمل ذلك `Instantiate`. لإنشاء نسخ من كائن في العالم، يمكن الاحتفاظ بكائن نموذجي معطّل في مشهد العالم وإنشاء مثيلات منه.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class Spawner : WasmBehaviour
{
    public GameObject template;   // a disabled object in this world's scene, not a prefab asset

    [ExternallyVisible]
    public void SpawnOne()
    {
        GameObject copy = Instantiate(template, transform.position, transform.rotation);
        copy.SetActive(true);
    }
}
```

## ScriptableObject وGizmos [#scriptableobject-and-gizmos]

يُصرّف `ScriptableObject` لكنه لا يضمّ أعضاء مربوطة، فلا يستطيع النص البرمجي قراءة البيانات في أصل ScriptableObject. ويمكن حفظ الإعدادات المشتركة في أصناف موسومة بـ `[Serializable]` ومعلنة بالكلمة المفتاحية `partial` أو في مكوّن تشغيل مخصّص للإعدادات (راجع [التسلسل](../serialization.md#your-own-classes-and-structs)). ويتوفّر `Gizmos` لتصريف شيفرة `OnDrawGizmos`، لكن جميع استدعاءات `Gizmos` بلا أثر داخل اللعبة.

## الوصول إلى الملفات والشبكة والنظام [#files-network-and-system-access]

لا يتاح نظام ملفات. يُصرّف `System.IO` لكن لا تصل أي بيانات إلى القرص، ويمكن حفظ البيانات باستخدام [تخزين الملفات](../file-storage.md) في العوالم. ولا يتاح الوصول إلى الشبكة أيضًا باستثناء [الاتصال عبر الشبكة](../networking.md) بين نسخ النص البرمجي، إذ لا تتاح مقابس الشبكة ولا HTTP. ويتوفّر إذنا العالم `HttpApiAllowed` و`HttpAllowedDomains`، لكن نسخة اللعبة الحالية لا تتضمّن واجهة HTTP برمجية لاستخدامهما.

تقرأ `DateTime.UtcNow` و`Stopwatch` الساعات الفعلية. وتأتي القيم العشوائية التي تطلبها بيئة التشغيل من النظام، مثل `Guid.NewGuid()` و`RandomNumberGenerator` والبذور الافتراضية، من مولّد غير آمن تشفيريًا، فلا ينبغي استخدامها عند توليد قيم سرّية. ويمكن كتابة المخرجات باستخدام `Debug.Log`، الذي يوجّهها إلى سجل اللعبة.

| الواجهة البرمجية | الحالة |
| --- | --- |
| `System.Diagnostics.Process` | لا تتاح عمليات النظام |
| `[DllImport]` | تُصرّف، لكن استدعاء الدالة يطرح `PlatformNotSupportedException` (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) لأن الشيفرة الأصلية للنظام غير متاحة للاستدعاء |
| `System.Reflection.Emit` | لا يدعمها المصرّف الذي يستخدمه CCK. ويكون الاستبطان العادي معطّلًا ما لم يُفعّل في `CCKWasmProjectDescriptor`، وهو ما يزيد حجم الوحدة كثيرًا |
| `System.Threading.Thread` و`Task` و`async` | تُصرّف، لكن للنص البرمجي خيط تنفيذ واحد، فلا تُنفّذ أي أعمال بالتوازي. يجب أن تصدر جميع استدعاءات Unity وCVR من خيط التنفيذ الرئيسي |

## الأحداث التي لا تُنفّذ [#events-that-never-run]

لا تستدعي اللعبة `OnGUI` أو `OnApplicationQuit` أو `OnApplicationFocus` أو `OnApplicationPause` أو `OnServerInitialized` أو `OnConnectedToServer` في مكوّن `WasmBehaviour`. تعرض صفحة [الأحداث](../events.md) الأحداث التي تستدعيها اللعبة.

## ملخّص [#summary]

| الغرض | الواجهة المتاحة |
| --- | --- |
| قراءة ملف أو الكتابة إليه | [تخزين الملفات](../file-storage.md) (في العالم، ويتطلّب إذن اللاعب) |
| إرسال البيانات إلى اللاعبين الآخرين | [الاتصال عبر الشبكة](../networking.md) |
| قراءة مدخلات لوحة المفاتيح أو الفأرة أو وحدات التحكّم | [إدخال CVR](cvr-input.md) في جميع أنواع المحتوى، و`Input` في العوالم |
| إنشاء كائنات وقت التشغيل | `Instantiate` لكائن نموذجي في مشهد العالم. لا تتاح العملية للعناصر القابلة للاستدعاء والأفاتارات |
| الانتظار قبل تنفيذ إجراء | مؤقّت داخل `Update` |
| قراءة هوية اللاعب | `Player.GetUserId()` مع إذن العالم `AccessUserIdentity` |
| تحميل أصل وقت التشغيل | الإشارة إليه في حقل قبل البناء |
| تنفيذ عمل على خيط تنفيذ آخر | غير ممكن |

## صفحات ذات صلة [#related]

تسرد صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) كل ما يتوفّر له ربط. وتتناول صفحة [الواجهات المربوطة من UnityEngine](unity-surface.md) الأعضاء المخصّصة للعوالم والحدود، وتشرح صفحة [الأذونات](../permissions.md) أسباب طرح الاستثناءات حتى في الاستدعاءات المربوطة.
