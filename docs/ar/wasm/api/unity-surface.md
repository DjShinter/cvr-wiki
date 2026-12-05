---
title: الواجهات المربوطة من UnityEngine
description: كيف تولّد اللعبة ربط Unity وTMPro وتسمّي أعضاءه، وما يقتصر منه على نصوص العوالم، وكيف تحدّد فحوص صلاحية الوصول وضوابط الوسائط طريقة استخدامها.
tags: [wasm, api, unity]
sourceHash: "a862361b513a"
---

عندما يستخدم نصّك البرمجي نوعًا من Unity، يمرّ الاستدعاء عبر صنف ربط مولّد. لكل نوع مربوط صنف واحد اسمه `<Type>Links` وفيه الدالتان `BindWorld` و`BindProp` للتسجيل في رابطين منفصلين. يتاح لنصوص العوالم نحو 6,970 دالة من Unity، ولنصوص الشخصيات الافتراضية والعناصر القابلة للاستدعاء نحو 6,640 دالة. تتمثّل الزيادة في إنشاء الكائنات وتغيير الحالة العمومية والحوسبة على معالج الرسوميات والتصيير المباشر، وكلها تقتصر على العوالم. يُفحص النطاق عند كل استدعاء، وتمرّ الاستدعاءات التي تتطلّب احتياطًا أكبر عبر أصناف تقيّد القيم ضمن نطاق أو ترفضها.

تجد القائمة الكاملة للأنواع المربوطة في [الأنواع والأعضاء المربوطة](bindings-surface.mdx). وتشرح هذه الصفحة كيف يعمل الربط.

## موضع أصناف الربط

| الموضع | نطاق الأسماء (كلها في `Assembly-CSharp.dll`) | المحتويات |
| --- | --- | --- |
| CCK واللعبة | `WasmScripting.Bindings.<Namespace>` (مثل `WasmScripting.Bindings.UnityEngine.UI.ImageLinks`) | صنف ربط مولّد لكل نوع |
| CCK واللعبة | `WasmScripting.Bindings.Manual` | الأصناف المكتوبة يدويًا `DebugLinks` و`ObjectLinks` و`GameObjectLinks` و`GraphicsBufferLinks` |
| CCK واللعبة | `WasmScripting` | أصناف ضوابط الوسائط |
| اللعبة فقط، public-nightly | `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | استيرادات التوافق مع Unity 2022، ولا تسجّلها بنية public-scripting |

يستدعي `WasmScripting.Bindings.RegisterBindings` كل أصناف الربط، وتشير ترويسته إلى أنه مولّد آليًا. لدى CCK نسخة خاصة به لتشغيل النصوص في وضع الاختبار في المحرّر، ويستخدم عميل اللعبة نسخة اللعبة.

## وحدات الاستيراد وأسماؤها

يُعرَّف ربط Unity في وحدات استيراد WASM تحمل أسماء نطاقات الأسماء في .NET.

| وحدة الاستيراد | الدوال (رابط العوالم) |
| --- | --- |
| `UnityEngine` | نحو 5,110 |
| `TMPro` | 620 |
| `UnityEngine.UI` | 558 |
| `UnityEngine.Rendering` | 248 |
| `UnityEngine.AI` | 203 |
| `UnityEngine.Animations` | 137 |
| `Unity.AI.Navigation` | 71 |
| `UnityEngine.Playables` | 17 |
| `UnityEngine.EventSystems` | 6 |

تحصي هذه الأعداد الدوال المولّدة في بنية اللعبة. وتضيف أصناف الربط المكتوبة يدويًا بضع دوال أخرى (`Debug_fn_Log_1` و`Object_fn_Instantiate_1` وغيرها).

تتبع أسماء الدوال النمط `<Type>_<kind>_<Member>_<overload>`.

| الفئة | مثال | المعنى |
| --- | --- | --- |
| `get` | `Transform_get_position_1` | دالة قراءة خاصية |
| `set` | `Transform_set_position_1` | دالة ضبط خاصية |
| `fn` | `Transform_fn_Find_1`، `RenderTexture_fn_GetTemporary_3` | دالة، ورقم اللاحقة يحدّد صيغة التحميل الزائد |
| `ctor` | `GameObject_ctor_1`، `Material_ctor_2` | مُنشئ |

تُفصل أسماء الأنواع المتداخلة بشرطة سفلية في جزء النوع (`ParticleSystem_MainModule_get_duration_1`). استخدم واجهة Unity المعتادة دون كتابة هذه الأسماء. فبيئة التشغيل الضيفة التي ينزّلها CCK (الوحدة 0.0.86) تغلّف تلك الأسماء بالواجهة المعتادة.

## الرابطان

ينشئ `BindingManager` الرابطين مرة واحدة في كل جلسة.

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

يستدعي `BindProp` فقط `RegisterBindings.RegisterProp` وأصناف الربط اليدوية المشتركة. يستخدم محتوى العوالم `WasmManager.WorldLinker`، وتستخدم الشخصيات الافتراضية والعناصر القابلة للاستدعاء معًا `WasmManager.PropLinker` (`WasmScriptingBridge`). لذا تتاح لنص الشخصية الافتراضية الواجهات نفسها التي تتاح لنص العنصر القابل للاستدعاء.

يمكن تحميل الوحدة حتى لو غابت إحدى دوالها عن الرابط. فقبل إنشاء المثيل، يملأ `WasmVM` كل استيراد لم يجد له الرابط تعريفًا بتنفيذ صوري يصفّر النتائج. إذا استدعى نص عنصر قابل للاستدعاء دالة مخصّصة للعوالم، يحصل على `0` أو `false` أو بنية مصفّرة أو سلسلة نصية فارغة، دون طرح استثناء. وإذا كانت النتيجة كائنًا، يعود المرجع `0`. تغلّفه الوحدة على أنه كائن غير فارغ لأن `-1` وحده يدلّ على المرجع الفارغ، لكن المرجع لا يشير إلى الكائن الذي طلبته. إذا كان من المحتمل أن تعمل الشيفرة المشتركة في عنصر قابل للاستدعاء، فتحقّق من نوع المحتوى قبل الاعتماد على استدعاء يقتصر على العوالم.

## الأنواع المخصّصة للعوالم

تخلو `BindProp` من أي تنفيذ في سبعة أصناف ربط، هي `Input` و`Graphics` و`GraphicsBuffer` و`ComputeBuffer` و`ComputeShader` و`RenderParams` و`AvatarBuilder`. ويقتصر الربط اليدوي لـ `GraphicsBuffer.SetData` و`GetData` على العوالم أيضًا. في البنى الأقدم أتاح صنف التوافق مع Unity 2022 عضوين للعناصر القابلة للاستدعاء، هما صيغة التحميل الزائد من `Graphics.DrawMeshInstanced` ذات الاثني عشر وسيطًا (التي تنتهي بـ `Camera` و`LightProbeUsage` و`LightProbeProxyVolume`) و`RenderParams.lightProbeProxyVolume`. أوقفت بنية اللعبة الحالية تسجيل ذلك الصنف، فأصبح العضوان بلا ربط، وأصبح لكل استدعاء من `Graphics` في العناصر القابلة للاستدعاء تنفيذ صوري.

## الأعضاء المخصّصة للعوالم

حتى أصناف الربط المشتركة فيها أعضاء تغيب عن رابط العناصر القابلة للاستدعاء. وتشمل هذه الأعضاء عمليات إنشاء الكائنات وتغيير الحالة العمومية والتصيير المباشر.

| الفئة | الأعضاء |
| --- | --- |
| إنشاء الكائنات | `Object.Instantiate` (صيغ التحميل الزائد الأربع) و`GameObject.AddComponent` (ربط يدوي، `BindWorldOnly`) |
| إنشاء الكائنات | المُنشئات `GameObject` و`Material` و`Mesh` و`Texture2D` (جميع صيغ التحميل الزائد) و`Texture2DArray` و`Texture3D` و`Cubemap` و`CubemapArray` و`RenderTexture` و`CustomRenderTexture` و`AnimationClip` و`AnimatorOverrideController` و`AvatarMask` و`Font` و`TextAsset` و`ComputeBuffer` و`GraphicsBuffer` و`RenderParams`. كان صنف التوافق يربط `new PhysicMaterial(...)` للعناصر القابلة للاستدعاء، وأزالت بنية اللعبة الحالية ربطه من جميع السياقات. |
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

يمكنك قراءة هذه الخصائص من أيّ نوع من المحتوى، مثل `RenderSettings.fogColor` أو `Time.timeScale`. وتقتصر الكتابة عليها على العوالم.

## التحقّق من صلاحية الوصول

تحدّد كل دالة مولّدة الكائنات التي تشير إليها مراجعها وتستدعي `CheckAccess` قبل التعامل مع Unity، كما في المثال الآتي.

```csharp
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self, current.AccessManager.GetScope(selfId),
    "Transform_set_position_1");
val.position = position;
```

يحدّد الرابط مسبقًا ما يحقّ للنص استدعاؤه، لذلك لم يعد نوع المحتوى وسيطًا هنا. ويتحقّق الفحص من الأمرين الآتيين.

| ما يُفحص | القيم |
| --- | --- |
| نطاق كل مرجع يستخدمه الاستدعاء | `Self` (داخل محتواك)، أو `ExternalContent` (أي شيء آخر في المشهد، بما فيه كائنات CVR)، أو `None` (أصول من نوع Prefab لا يمكنك الوصول إليها) |
| مالك النص البرمجي الجاري تشغيله | `Self` أو `Other` للعناصر القابلة للاستدعاء، و`Any` للعوالم |

تستخدم أصناف الربط المولّدة الأقنعة التالية.

| فئة العضو | قناع النطاق | الأثر |
| --- | --- | --- |
| دوال القراءة والدوال المخصّصة للقراءة فقط | `Self` أو `ExternalContent` | يمكنك قراءة كل ما في المشهد، بما فيه اللاعبون وكائنات اللعبة نفسها، باستثناء الأصول من نوع Prefab. |
| دوال الضبط ودوال التعديل | `Self` | لا يمكنك تعديل سوى الكائنات داخل محتواك. ويُفحص أيضًا نطاق الكائنات التي تمرّرها كوسائط. |
| الأعضاء على مستوى النوع | `Self` أو `Self` / `ExternalContent` | يُمرّر نطاق الهدف بالقيمة `Any`، فينجح فحص النطاق دائمًا ولا يبقى سوى فحص المالك. |

تمرّر أصناف الربط المولّدة كلها قيمة المالك `Any`. في بنية اللعبة هذه، لا يتعرّف `CVRScriptContext` إلا على `CVRSpawnable` (عنصر قابل للاستدعاء) و`CVRWorld` (عالم). لذلك يكون سياق المالك للكائن الجذري للشخصية الافتراضية هو `None`، وهي قيمة لا تجتاز الفحص حتى إذا كان قناع المالك `Any`. ولهذا تُرفض جميع استدعاءات Unity التي تشغّل `CheckAccess` من نصوص الشخصيات الافتراضية. راجع [الأذونات](../permissions.md).

إذا فشل الفحص، يُطرح `WasmAccessDeniedException` داخل الوحدة الضيفة برسالة مثل `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` ويطرح كل ربط أيضًا `InvalidOperationException` إذا استدعيته خارج خيط التنفيذ الرئيسي.

### الكائنات التي تعيدها فحوص الإصابة بشعاع واستعلامات التداخل

قد تعيد `Physics.Raycast` و`OverlapSphere` وغيرها من الاستعلامات مكوّنات Collider تابعة للاعبين أو الشخصيات الافتراضية أو عناصر أخرى قابلة للاستدعاء أو للعبة نفسها. يمنح `WasmScripting.WasmAccessManager.GetWrappedObjectScope` كل كائن موجود فعليًا في المشهد النطاق `Self` (داخل محتواك) أو `ExternalContent` (كل ما عداه، بما فيه الكائنات التي تحمل الوسم `ABI_INTERNAL_OBJECT`). لذلك تجتاز قراءة `transform` أو `gameObject` أو `parent` أو `position` لمكوّن Collider من هذه الاستعلامات الفحص في بنية اللعبة الحالية. ويصرّح تعداد اللعبة أيضًا بالقيمة `GameInternal` من دون أن يسندها إلى أي كائن.

يطرح الاستدعاء استثناءً في ثلاث حالات. قد يكون نطاق المرجع `None` (أصلًا من نوع Prefab)، أو يكون الكائن قد أُتلف منذ حصولك على المرجع (`WasmInvalidHandleException`، أي إن المرجع لم يعد صالحًا)، أو تكون قد استدعيت دالة ضبط عليه (وهي تتطلّب النطاق `Self`). افحص `WasmUtils.GetScopeContext(obj)` قبل تتبّع التسلسل الهرمي للكائن الذي أصابه الشعاع لتفادي الحالات الثلاث بكلفة بسيطة. راجع [دليل برمجة العناصر القابلة للاستدعاء](../prop-scripting.md#raycasting-from-a-prop).

## ضوابط الوسائط

تمرّ بعض عمليات الربط عبر أصناف تضبط الوسائط قبل استدعاء Unity. وهذه الأصناف هي `WasmScripting.WasmEngineGuards` و`WasmScripting.WasmGlobalStateGuards` و`WasmScripting.WasmShaderGuards` و`WasmScripting.WasmTextureGuards` و`WasmScripting.WasmInputGate`. ولدى CCK نسخ مطابقة في نطاق الأسماء `WasmScripting` الخاص به (Assembly-CSharp.dll).

| الضابط | ما يفرضه |
| --- | --- |
| `WasmTextureGuards` | ترفض مُنشئات الأنسجة و`RenderTexture.GetTemporary` أي بُعد يزيد على 16384 وأي نسيج يتجاوز 1 GiB. ويطرح إنشاء نسيج دون تهيئة (`createUninitialized: true`) استثناءً. تُحرَّر الأنسجة المؤقتة التي تركها النص البرمجي عند إلغاء تحميل العالم. |
| `WasmShaderGuards` | لا تقبل `Shader.SetGlobal*` إلا معرّفًا من `Shader.PropertyToID` لاسم يبدأ بـ `_CCK` أو `_AudioTexture` أو `_Udon`. وتُعاد القيم العمومية المكتوبة إلى وضعها الأصلي عند إلغاء تحميل العالم. |
| `WasmGlobalStateGuards` | يجب أن يكون مقدار الجاذبية محدودًا وألّا يتجاوز 1000. تُحصر مسافة الظلال في النطاق 0..10000 ومواضع تقسيم مراحل الظلال في النطاق 0..1. ويجب أن تقع فهارس الطبقات والمناطق ضمن 0..31. يتتبّع الضابط بيانات NavMesh والروابط وإعدادات الوكلاء التي تضيفها النصوص البرمجية، ولا تحذف `RemoveSettings` إلا الإعدادات التي أنشأها هذا العالم. |
| `WasmEngineGuards` | تستبعد الكتابة إلى `Light.cullingMask` الطبقات من 13 إلى 15 (القناع `57344`). تتطلّب `AudioClip.Create` من 1 إلى 8 قنوات، وترددًا من 1000 إلى 192000 Hz، وما لا يزيد على 48,000,000 عيّنة إجمالًا. توجّه `AudioSource.PlayClipAtPoint` و`GameObject.AddComponent<AudioSource>` المخرجات إلى مجموعة مزج الصوت الخاصة بالعالم. وتحذف `Destroy` الكائن أيضًا من قائمة تنظيف المحتوى. |
| `WasmInputGate` | تعيد قراءات `Input` القيمة `0` أو `false` أو سلسلة نصية فارغة حين يحجب CVR المدخلات، مثلما يحدث عندما يكون التركيز على قائمة. |

عند إلغاء تحميل العالم، يعيد `WasmGlobalStateGuards.RestoreAll` الحالة العمومية إلى وضعها الأصلي. يضبط `Time.timeScale = 1` ويعيد الجاذبية إلى `(0, -9.81, 0)`، ويستعيد جميع أقنعة تصادم الطبقات ثنائية الأبعاد ومسافة الظلال ومراحلها، وينظّف حالة المظلّلات والأنسجة وبيانات NavMesh كما سبق.

## استيرادات التوافق

كانت البنى السابقة تسجّل `Legacy2022Links.Register` في نهاية كلّ من `RegisterWorld` و`RegisterProp`، مع السماح بتعريف اسم سبق تسجيله في الرابط. عرّف هذا الربط نحو 130 اسم استيراد من صنف ربط Unity 2022 الأقدم لكي تظلّ الوحدات المبنيّة على الواجهات السابقة قابلة للربط. وشمل ذلك أسماء `PhysicMaterial_*` (تسمّي Unity 6 النوع `PhysicsMaterial`) و`OffMeshLink_*` و`NavMeshLinkInstance_*` وأعضاء أقدم من `Physics2D` و`Rigidbody2D` وعدّة أعضاء من `TMP_Text`. اقتصر وجود صنف الربط على اللعبة طوال هذه الفترة.

أوقفت بنية public-scripting التي يتابعها هذا الموقع تسجيله، وتواصل بنية public-nightly تسجيله. لا تزال وحدة WASM في CCK تستورد تلك الأسماء، فتملؤها اللعبة بتنفيذات صورية فارغة. إذا استخدمت إحدى هذه الدوال، يُصرّف النص ويُحمّل كالمعتاد، لكن الاستدعاء يعيد قيمة افتراضية من دون أي أثر. تسرد صفحة [الواجهات غير المتاحة](not-exposed.md#unity-2022-names-the-game-no-longer-binds) هذه الأسماء وبدائلها.

## صفحات ذات صلة

تسرد صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) كل نوع مربوط وتميّز الأنواع المخصّصة للعوالم. وتغطّي صفحة [الواجهات غير المتاحة](not-exposed.md) ما لا ربط له. تجد قواعد النطاق والمالك كاملةً في [الأذونات](../permissions.md)، وتوثيق وحدة الاستيراد `CVR` في [دوال مضيف CVR](cvr-bindings.md).
