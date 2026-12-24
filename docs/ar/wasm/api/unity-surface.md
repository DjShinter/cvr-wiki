---
title: الواجهات المربوطة من UnityEngine
description: توليد ربط Unity وTMPro في اللعبة وتسمية دواله، والواجهات المخصّصة لنصوص العوالم، والقيود التي تفرضها فحوص صلاحية الوصول وضوابط الوسائط.
tags: [wasm, api, unity]
sourceHash: "5b05b72aa3d9"
---

تمرّ الاستدعاءات إلى واجهات Unity من النص البرمجي عبر أصناف ربط مولّدة، إذ يُخصّص لكل نوع مربوط صنف واحد اسمه `<Type>Links` يضمّ الدالتين `BindWorld` و`BindProp` للتسجيل في أداتَي ربط منفصلتَين. وتتوفّر لنصوص العوالم نحو 7,100 دالة من Unity، مقابل نحو 6,770 دالة لنصوص الأفاتارات والعناصر القابلة للاستدعاء، لأن إنشاء الكائنات وتغيير الحالة العمومية والحوسبة على معالج الرسوميات والتصيير المباشر لا تتاح إلا للعوالم. وتتحقّق اللعبة من النطاق في كل استدعاء، فيما تمرّ الاستدعاءات التي تتطلّب قيودًا إضافية عبر أصناف تحصر القيم ضمن حدود معيّنة أو ترفضها.

توضّح هذه الصفحة آلية الربط، وترد قائمة الأنواع كاملةً في [الأنواع والأعضاء المربوطة](bindings-surface.mdx).

## مواضع أصناف الربط [#where-the-binders-live]

| الموضع | نطاق الأسماء (كلها في `Assembly-CSharp.dll`) | المحتويات |
| --- | --- | --- |
| CCK واللعبة | `WasmScripting.Bindings.<Namespace>` (مثل `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | صنف ربط مولّد لكل نوع |
| CCK واللعبة | `WasmScripting.Bindings.Manual` | الأصناف المكتوبة يدويًا `DebugLinks` و`ObjectLinks` و`GameObjectLinks` و`GraphicsBufferLinks` |
| CCK واللعبة | `WasmScripting` | أصناف ضوابط الوسائط |
| اللعبة فقط | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | استيرادات التوافق مع Unity 2022، المسجّلة في أداتَي الربط |

يستدعي `WasmScripting.Bindings.RegisterBindings` جميع أصناف الربط، وتبيّن ترويسة شيفرته أنه مولّد آليًا. ويضمّ CCK نسخته الخاصة كي يتمكّن وضع الاختبار في المحرّر من تشغيل النصوص البرمجية، فيما يعمل عميل اللعبة بنسخة اللعبة.

## وحدات الاستيراد وأسماؤها [#import-modules-and-names]

تندرج دوال ربط Unity ضمن وحدات استيراد WASM تُسمّى بحسب نطاق الأسماء المقابل في .NET.

| وحدة الاستيراد | الدوال (رابط العوالم) |
| --- | --- |
| `UnityEngine` | نحو 5,200 |
| `TMPro` | 639 |
| `UnityEngine.UI` | 559 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 224 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

تشمل هذه الأعداد الدوال المولّدة في نسخة اللعبة، بما فيها [استيرادات التوافق](#compatibility-imports)، وتضيف إليها أصناف الربط المكتوبة يدويًا بضع دوال أخرى (`Debug_fn_Log_1` و`Object_fn_Instantiate_1` وغيرها).

تأتي أسماء الدوال على صيغة `<Type>_<kind>_<Member>_<overload>`.

| الفئة | مثال | المعنى |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | دالة قراءة خاصية |
| `set` | `Transform_set_position_1` | دالة ضبط خاصية |
| `fn` | `Transform_fn_Find_1`، `RenderTexture_fn_GetTemporary_3` | دالة، ورقم اللاحقة يحدّد صيغة التحميل الزائد |
| `ctor` | `GameObject_ctor_1`، `Material_ctor_2` | مُنشئ |

في الأنواع المتداخلة، تفصل الشرطة السفلية بين أسماء الأنواع في جزء النوع من اسم الدالة (`ParticleSystem_MainModule_get_duration_1`). ولا تُكتب أسماء الاستيراد هذه في النص البرمجي، لأن بيئة التشغيل الضيفة التي ينزّلها CCK (الوحدة 0.0.86) تغلّفها بواجهة Unity المعتادة.

## أداتا الربط [#two-linkers]

ينشئ `BindingManager` أداتَي الربط مرّة واحدة لكل جلسة.

```csharp
public static void BindWorld(Linker linker) {
    WasmStubs.DefineWasmStubs(linker);
    RegisterBindings.RegisterWorld(linker);
    BindManualShared(linker);
    ObjectLinks.BindWorldOnly(linker);
    GameObjectLinks.BindWorldOnly(linker);
    GraphicsBufferLinks.Bind(linker);
    // ... CVR world APIs
}
```

تقتصر استدعاءات `BindProp` على `RegisterBindings.RegisterProp` وأصناف الربط المشتركة المكتوبة يدويًا. ويُربط محتوى العوالم باستخدام `WasmManager.WorldLinker`، فيما تُربط الأفاتارات والعناصر القابلة للاستدعاء باستخدام `WasmManager.PropLinker`. ويتولّى `WasmScriptingBridge` هذا الاختيار، فتتاح لنصوص الأفاتارات واجهات العناصر القابلة للاستدعاء نفسها، إذ لا توجد مجموعة واجهات مستقلّة للأفاتارات.

لا يمنع غياب دالة عن أداة الربط تحميل الوحدة، لأن `WasmVM` يوفّر قبل إنشاء المثيل تنفيذًا صوريًا يصفّر نتائج كل استيراد تعذّر ربطه. لذلك يعيد استدعاء دالة مخصّصة للعوالم من نص عنصر قابل للاستدعاء `0` أو `false` أو بنية مصفّرة أو سلسلة نصية فارغة، من دون طرح استثناء. وإذا كانت الدالة تُرجع كائنًا، تتلقّى الوحدة المرجع `0` وتغلّفه على أنه كائن غير فارغ، إذ إن `-1` وحده يدلّ على المرجع الفارغ، مع أن الكائن الناتج غير الكائن المطلوب. وإذا كان من المحتمل تشغيل الشيفرة المشتركة ضمن عنصر قابل للاستدعاء، يلزم التحقّق من نوع المحتوى قبل الاعتماد على أي استدعاء يقتصر على العوالم.

## الأنواع المخصّصة للعوالم [#world-only-types]

تخلو الدالة `BindProp` من أي تنفيذ في أصناف ربط سبعة أنواع، هي `Input` و`Graphics` و`GraphicsBuffer` و`ComputeBuffer` و`ComputeShader` و`RenderParams` و`AvatarBuilder`. ويقتصر الربط المكتوب يدويًا للدالتين `GraphicsBuffer.SetData` و`GetData` على العوالم أيضًا. ويسجّل صنف ربط التوافق الدوال نفسها في أداتَي الربط، فيعيد إتاحة عضوين من هذه الأنواع للعناصر القابلة للاستدعاء، هما صيغة التحميل الزائد ذات الاثني عشر وسيطًا من `Graphics.DrawMeshInstanced` (التي تنتهي وسائطها بـ `Camera` و`LightProbeUsage` و`LightProbeProxyVolume`) و`RenderParams.lightProbeProxyVolume`. وعند استخدام صيغة `DrawMeshInstanced` هذه في نصّ عنصر قابل للاستدعاء، يجب أن تكون قيمة كلٍّ من الشبكة والخامة وكتلة الخصائص والكاميرا وحيّز مسبار الإضاءة فارغة أو أن يشير كلٌّ منها إلى كائن ضمن المحتوى الذي ينتمي إليه النص البرمجي. وتمرّ سائر استدعاءات `Graphics` وجميع مُنشئات `RenderParams` عبر تنفيذات صورية في العناصر القابلة للاستدعاء.

## الأعضاء المخصّصة للعوالم [#world-only-members]

تضمّ أصناف الربط المشتركة نفسها أعضاء تستثنيها أداة ربط العناصر القابلة للاستدعاء، وهي أعضاء تُستخدم لإنشاء الكائنات أو تغيير الحالة العمومية أو التصيير المباشر.

| الفئة | الأعضاء |
| --- | --- |
| إنشاء الكائنات | `Object.Instantiate` (صيغ التحميل الزائد الأربع) و`GameObject.AddComponent` (ربط يدوي، `BindWorldOnly`) |
| إنشاء الكائنات | المُنشئات `GameObject` و`Material` و`Mesh` و`Texture2D` (جميع صيغ التحميل الزائد باستثناء `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`) و`Texture2DArray` و`Texture3D` و`Cubemap` و`CubemapArray` و`RenderTexture` و`CustomRenderTexture` و`AnimationClip` و`AnimatorOverrideController` و`AvatarMask` و`Font` و`TextAsset` و`ComputeBuffer` و`GraphicsBuffer` و`RenderParams`. يضيف صنف ربط التوافق `new PhysicMaterial(...)` ومُنشئ `Texture2D` ذا الوسائط الثمانية إلى أداتَي الربط، فيعمل كلاهما في العناصر القابلة للاستدعاء. |
| إنشاء الكائنات | دوال الإنشاء `Sprite.Create` و`AudioClip.Create` و`RenderTexture.GetTemporary` و`ReleaseTemporary` و`Texture2D.PackTextures` و`Collider2D.CreateMesh` |
| الحالة العمومية | جميع دوال ضبط `RenderSettings` (الضباب والإضاءة المحيطية وخلفية السماء والشمس والانعكاسات) |
| الحالة العمومية | `Shader.SetGlobal*` |
| الحالة العمومية | `Physics.gravity` و`Physics2D.gravity` و`Physics2D.SetLayerCollisionMask` |
| الحالة العمومية | `Time.timeScale` و`Random.InitState` |
| الحالة العمومية | `QualitySettings.shadowDistance` و`shadowCascade2Split` و`shadowCascade4Split` |
| الحالة العمومية | `NavMesh.AddNavMeshData` و`AddLink` و`RemoveNavMeshData` و`RemoveLink` و`RemoveAllNavMeshData` و`CreateSettings` و`RemoveSettings` و`SetAreaCost` و`CalculateTriangulation` و`avoidancePredictionTime` |
| الحالة العمومية | `NavMeshSurface.BuildNavMesh` و`UpdateNavMesh` و`AddData` و`RemoveData` |
| الحالة العمومية | `Canvas.ForceUpdateCanvases` و`ParticleSystem.SetMaximumPreMappedBufferCounts` |
| التصيير المباشر | `Camera.Render` و`RenderWithShader` و`RenderToCubemap` و`RenderDontRestore` و`SetTargetBuffers` و`SetupCurrent` و`CopyFrom` وعائلة الدوال `AddCommandBuffer` و`RemoveCommandBuffer` |
| التصيير المباشر | `ReflectionProbe.RenderProbe` و`BlendCubemap` و`UpdateCachedState` |
| التصيير المباشر | `Texture2D.ReadPixels` |

تظلّ قراءة هذه الخصائص، ومنها `RenderSettings.fogColor` و`Time.timeScale`، متاحة لجميع أنواع المحتوى، فيما تقتصر الكتابة إليها على العوالم.

## التحقّق من صلاحية الوصول [#access-checks]

قبل التعامل مع Unity، تحدّد كل دالة مولّدة الكائنات التي تشير إليها المراجع المستخدمة في الاستدعاء، ثم تستدعي `CheckAccess` كما في المثال الآتي.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

تحدّد أداة الربط مسبقًا الدوال التي يمكن للنص البرمجي استدعاؤها، ولذلك لم يعد نوع المحتوى وسيطًا في فحص صلاحية الوصول. ويُفحص في هذه المرحلة نطاق كل مرجع ومالك النص البرمجي.

| ما يُفحص | القيم |
| --- | --- |
| نطاق كل مرجع يستخدمه الاستدعاء | `Self` (داخل محتواك)، أو `ExternalContent` (أي شيء آخر في المشهد، بما فيه كائنات CVR)، أو `None` (أصول من نوع Prefab لا يمكنك الوصول إليها) |
| مالك النص البرمجي الجاري تشغيله | `Self` أو `Other` للعناصر القابلة للاستدعاء، و`Any` للعوالم |

تختلف أقنعة النطاق التي تستخدمها أصناف الربط المولّدة بحسب فئة العضو.

| فئة العضو | قناع النطاق | الأثر |
| --- | --- | --- |
| دوال القراءة والدوال المخصّصة للقراءة فقط | `Self` أو `ExternalContent` | يمكنك قراءة كل ما في المشهد، بما فيه اللاعبون وكائنات اللعبة نفسها، باستثناء الأصول من نوع Prefab. |
| دوال الضبط ودوال التعديل | `Self` | لا يمكنك تعديل سوى الكائنات داخل محتواك. ويُفحص أيضًا نطاق الكائنات التي تمرّرها كوسائط. |
| الأعضاء على مستوى النوع | `Self` أو `Self` / `ExternalContent` | يُمرّر نطاق الهدف بالقيمة `Any`، فينجح فحص النطاق دائمًا ولا يبقى سوى فحص المالك. |

تمرّر جميع أصناف الربط المولّدة القيمة `Any` لقناع المالك. لكن `CVRScriptContext` في نسخة اللعبة هذه لا يتعرّف إلا على `CVRSpawnable` (عنصر قابل للاستدعاء) و`CVRWorld` (عالم)، ولهذا يحصل جذر الأفاتار على سياق المالك `None`، الذي لا يجتاز التحقّق حتى مع القناع `Any`. ونتيجةً لذلك، تُرفض جميع استدعاءات Unity الواردة من نصوص الأفاتارات إذا كانت تستدعي `CheckAccess`. وترد التفاصيل في صفحة [الأذونات](../permissions.md).

يؤدّي فشل التحقّق إلى طرح الاستثناء `WasmAccessDeniedException` داخل الوحدة الضيفة، مصحوبًا برسالة مثل `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` وتطرح أيّ دالة ربط الاستثناء `InvalidOperationException` عند استدعائها خارج خيط التنفيذ الرئيسي.

### نتائج فحوص الإصابة بشعاع واستعلامات التداخل [#objects-returned-by-raycasts-and-overlaps]

قد تعيد استعلامات مثل `Physics.Raycast` و`OverlapSphere` مكوّنات Collider تخصّ اللاعبين أو الأفاتارات أو عناصر أخرى قابلة للاستدعاء أو اللعبة نفسها. ويسند `WasmScripting.WasmAccessManager.GetWrappedObjectScope` إلى كل كائن موجود فعليًا في المشهد النطاق `Self` إذا كان ضمن محتوى النص البرمجي، أو `ExternalContent` لسائر الكائنات، بما فيها ما يحمل الوسم `ABI_INTERNAL_OBJECT`. ولذلك تجتاز قراءة `transform` أو `gameObject` أو `parent` أو `position` من مكوّن Collider أعاده أحد هذه الاستعلامات فحص صلاحية الوصول في نسخة اللعبة الحالية. ويضمّ التعداد في اللعبة القيمة `GameInternal` أيضًا، لكنها لا تُسند إلى أي كائن.

يطرح الاستدعاء استثناءً في ثلاث حالات، وهي أن يكون نطاق المرجع `None` (أي إن الكائن أصل من نوع Prefab)، أو أن يكون الكائن قد أُتلف بعد الحصول على مرجعه (`WasmInvalidHandleException`، أي إن المرجع لم يعد صالحًا)، أو أن تُستدعى على الكائن دالة ضبط (وهي تتطلّب النطاق `Self`). ويمكن الاحتراز من الحالات الثلاث بكلفة زهيدة من خلال استدعاء `WasmUtils.GetScopeContext(obj)` للتحقّق من النطاق قبل تتبّع التسلسل الهرمي للكائن الذي أصابه الشعاع. وترد التفاصيل في [دليل برمجة العناصر القابلة للاستدعاء](../prop-scripting.md#raycasting-from-a-prop).

## ضوابط الوسائط [#guards]

تُمرّر بعض دوال الربط استدعاءاتها إلى Unity عبر أصناف تضبط الوسائط، وهي `WasmScripting.WasmEngineGuards` و`WasmScripting.WasmGlobalStateGuards` و`WasmScripting.WasmShaderGuards` و`WasmScripting.WasmTextureGuards` و`WasmScripting.WasmInputGate`. ويضمّ CCK نسخًا مطابقة من هذه الأصناف في نطاق الأسماء `WasmScripting` ضمن تجميعته (Assembly-CSharp.dll).

| الضابط | ما يفرضه |
| --- | --- |
| `WasmTextureGuards` | ترفض مُنشئات الأنسجة و`RenderTexture.GetTemporary` أي بُعد يزيد على 16384 وأي نسيج يتجاوز 1 GiB. ويطرح إنشاء نسيج دون تهيئة (`createUninitialized: true`) استثناءً. تُحرَّر الأنسجة المؤقتة التي تركها النص البرمجي عند إلغاء تحميل العالم. |
| `WasmShaderGuards` | لا تقبل `Shader.SetGlobal*` إلا معرّفًا من `Shader.PropertyToID` لاسم يبدأ بـ `_CCK` أو `_AudioTexture` أو `_Udon`. وتُعاد القيم العمومية المكتوبة إلى وضعها الأصلي عند إلغاء تحميل العالم. |
| `WasmGlobalStateGuards` | يجب أن يكون مقدار الجاذبية محدودًا وألّا يتجاوز 1000. تُحصر مسافة الظلال في النطاق 0..10000 ومواضع تقسيم مراحل الظلال في النطاق 0..1. ويجب أن تقع فهارس الطبقات والمناطق ضمن 0..31. يتتبّع الضابط بيانات NavMesh والروابط وإعدادات الوكلاء التي تضيفها النصوص البرمجية، ولا تحذف `RemoveSettings` إلا الإعدادات التي أنشأها هذا العالم. |
| `WasmEngineGuards` | تستبعد الكتابة إلى `Light.cullingMask` الطبقات من 13 إلى 15 (القناع `57344`). تتطلّب `AudioClip.Create` من 1 إلى 8 قنوات، وترددًا من 1000 إلى 192000 Hz، وما لا يزيد على 48,000,000 عيّنة إجمالًا. توجّه `AudioSource.PlayClipAtPoint` و`GameObject.AddComponent<AudioSource>` المخرجات إلى مجموعة مزج الصوت الخاصة بالعالم. وتحذف `Destroy` الكائن أيضًا من قائمة تنظيف المحتوى. |
| `WasmInputGate` | تعيد قراءات `Input` القيمة `0` أو `false` أو سلسلة نصية فارغة حين يحجب CVR المدخلات، مثلما يحدث عندما يكون التركيز على قائمة. |

يتولّى `WasmGlobalStateGuards.RestoreAll` إعادة ضبط الحالة العمومية عند إلغاء تحميل العالم، فيضبط `Time.timeScale = 1`، ويعيد الجاذبية إلى `(0, -9.81, 0)`، ويستعيد جميع أقنعة تصادم الطبقات ثنائية الأبعاد ومسافة الظلال ومراحلها. ويشمل ذلك أيضًا تنظيف المظلّلات والأنسجة وبيانات NavMesh على النحو المبيّن أعلاه.

## استيرادات التوافق [#compatibility-imports]

وُلّدت وحدة WASM في CCK استنادًا إلى Unity 2022، بينما تعمل اللعبة على Unity 6، حيث تغيّرت أسماء بعض تلك الأعضاء أو تواقيعها. ويستدعي كلٌّ من `RegisterBindings.RegisterWorld` و`RegisterBindings.RegisterProp` الدالة `WasmScripting.Bindings.Legacy2022.Legacy2022Links.Register` في نهايته، مع السماح بإعادة تعريف أسماء سبق تسجيلها. وبذلك تُسجَّل الدوال الـ134 نفسها في أداة ربط العوالم وأداة ربط العناصر القابلة للاستدعاء. ويقتصر وجود صنف الربط هذا على اللعبة، وتسجّله نسختا public-scripting وpublic-nightly.

تعالج معظم هذه الدوال استيرادات لا يعرّفها أيّ صنف ربط في Unity 6، وتحيل كل استدعاء إلى العضو المقابل باسمه الجديد.

| الاسم في وحدة CCK | ما تشغّله اللعبة |
| --- | --- |
| `Rigidbody.velocity` و`ArticulationBody.velocity` و`Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag` و`angularDrag` (وكذلك في `Rigidbody2D` و`AreaEffector2D` و`PointEffector2D`) | `linearDamping` و`angularDamping` |
| `PhysicMaterial` (المُنشئات وجميع الخصائص) | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (للقراءة فقط) | `Physics2D.bounceThreshold` |

وتستدعي الدوال الباقية الأعضاء بأسمائها نفسها. وتشمل `Object.GetInstanceID` و`RaycastHit.colliderInstanceID` و`ColliderHit.instanceID` و`Rigidbody.SetDensity` و`Rigidbody2D.isKinematic` و`Collider2D.usedByComposite` و`ContactFilter2D.NoFilter` و`Light.shape` و`cookieSize` و`ParticleSystem.SetTrails` و`Sprite.GetPhysicsShapeCount` و`GetPhysicsShapePointCount` و`Physics.BakeMesh`. وتشمل أيضًا دوال قراءة الخاصية `autoSyncTransforms` في `Physics` و`Physics2D`، ودوال الفحص `BoxCastNonAlloc` و`CapsuleCastNonAlloc` و`CircleCastNonAlloc` و`LinecastNonAlloc` في `Physics2D`، إلى جانب أربع صيغ تحميل زائد من `RaycastNonAlloc` وصيغتين من `GetRayIntersectionNonAlloc`. وتضمّ القائمة كذلك `OffMeshLink` و`OffMeshLinkData.offMeshLink` و`NavMeshLinkInstance.Remove` و`owner` و`valid`، وأعضاء `TMP_Text` و`TMP_Asset` و`TMP_FontAsset` و`TMP_SpriteAsset` و`TMP_CharacterInfo`، وبعض صيغ التحميل الزائد (`TMP_Text.SetText(string, bool)` و`TMP_Dropdown.OptionData(string, Sprite)` ومُنشئ `Texture2D` ذو الوسائط الثمانية و`BaseMeshEffect.ModifyMesh(Mesh)`). وتتوفّر تعريفات الربط للدالتين `TMP_TextInfo.Clear` و`ClearLineInfo`، لكن اللعبة تكتفي بالتحقّق من صلاحية الوصول عند استدعائهما، فلا تمسحان أيّ بيانات.

تحلّ تسع دوال محلّ تعريفات ربط سبق أن سجّلتها أصناف الربط المولّدة، لأن الوحدة تستخدم توقيعًا مختلفًا عند استدعائها. وتشمل `NavMeshLink.costModifier` (قيمتها عدد صحيح في الوحدة وعدد بفاصلة عائمة في Unity 6)، وصيغ التحميل الزائد من `EnableKeyword` و`DisableKeyword` و`SetKeyword` في `CommandBuffer` التي تأخذ `GlobalKeyword`، وكذلك مُنشئ `GlobalKeyword` وأعضاءه `Create` و`name` و`ToString`. وتمثّل الوحدة `GlobalKeyword` بمرجع، وتقبله دوال التوافق بهذه الصيغة.

تستخدم جميع دوال التوافق قناع المالك `Any` وأقنعة النطاق المعتادة. فتقبل معظم دوال القراءة أهدافًا من النطاق `Self` أو `ExternalContent`، فيما تتطلّب دوال الضبط والتعديل النطاق `Self`. وتتطلّب بعض عمليات القراءة أيضًا النطاق `Self`، وهي `Object.GetInstanceID` ودوال قراءة `hashCode` و`instanceID` و`materialHashCode` في `TMP_Asset`، وكذلك `TMP_FontAsset.version` و`TMP_SpriteAsset.version`. لذلك يطرح `GetInstanceID` استثناءً عند استدعائه على كائن يخصّ لاعبًا آخر أو عنصرًا آخر قابلًا للاستدعاء. وفي الأفاتارات تطرح جميع دوال التوافق استثناءً، شأنها شأن كل استدعاء يتحقّق من صلاحية الوصول.

## صفحات ذات صلة [#related]

تسرد صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) جميع الأنواع التي يتوفّر لها ربط، وتحدّد ما يقتصر منها على العوالم، فيما تعرض صفحة [الواجهات غير المتاحة](not-exposed.md) ما لا يتوفّر له ربط. وترد قواعد النطاق والمالك كاملة في صفحة [الأذونات](../permissions.md)، وتوثيق وحدة الاستيراد `CVR` في صفحة [دوال مضيف CVR](cvr-bindings.md).
