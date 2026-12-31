---
title: واجهات UnityEngine المتاحة
description: "سلوك واجهة Unity في نصوص WASM في ChilloutVR: أعضاء مخصّصة للعوالم، وحدود أمان الأنسجة والمظلّلات والفيزياء والصوت، وأسماء Unity 2022."
tags: [wasm, api, unity]
sourceHash: "0dd4bb909fad"
---

يستخدم النص البرمجي واجهة Unity البرمجية المعتادة، بما فيها `UnityEngine` و`UnityEngine.UI` و`TMPro` و`UnityEngine.AI` و`Unity.AI.Navigation` و`UnityEngine.Animations` و`UnityEngine.Rendering` و`UnityEngine.Playables` و`UnityEngine.EventSystems`. وتعمل معظم أعضائها كما في Unity. توضّح هذه الصفحة أوجه الاختلاف، ومنها ملكية الكائنات التي يمكن تعديلها، والواجهات المخصّصة لنصوص العوالم، والحدود التي تفرضها اللعبة على بعض الاستدعاءات، وأسماء Unity القديمة الواجب استخدامها. تسرد صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) كل عضو مربوط، ولكل نوع صفحة في [مرجع الأنواع](/wasm/api/types/).

## قراءة الكائنات وتعديلها [#reading-and-changing-objects]

تقبل أعضاء القراءة (دوال قراءة الخصائص والدوال التي تكتفي بإرجاع قيمة) المحتوى الخاص بالنص البرمجي وغيره من المحتوى في المشهد. أما الأعضاء التي تغيّر شيئًا (دوال الضبط ودوال مثل `SetActive` أو `AddForce` أو `Play`) فتتطلّب أن ينتمي الكائن إلى المحتوى الخاص بالنص البرمجي، ويخضع أي كائن يُمرّر إليها للتحقّق نفسه، لذا تتطلّب `renderer.sharedMaterial = material` أن يكون كل من مكوّن التصيير والخامة من المحتوى نفسه. ليس للأعضاء على مستوى النوع مثل `Physics.Raycast` أو `Time.time` أو `Camera.main` كائن مستهدف، وتعمل في جميع نصوص العوالم والعناصر القابلة للاستدعاء. توضّح صفحة [مرجع الواجهة البرمجية](index.md#your-own-content) ما يُعدّ من المحتوى الخاص بالنص البرمجي.

تُعدّ الأصول المشار إليها من حقول النص البرمجي (الخامات والمجسّمات الشبكية والأنسجة والمقاطع الصوتية) ملكًا لمحتواه. أما الأصل الذي يُقرأ من كائن آخر فيتبع ملكية ذلك الكائن. فالخامة المقروءة من مكوّن تصيير في عنصر آخر قابل للاستدعاء جزء من محتوى آخر، ويمكن قراءة خصائصها دون تعديلها أو إسنادها إلى مكوّنات التصيير الخاصة بمحتوى النص.

يطرح الاستدعاء المرفوض استثناءً برسالة مثل `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` وفي نسخة اللعبة الحالية، يطرح كل عضو يتحقّق من صلاحية الوصول استثناءً في نصوص الأفاتارات، حتى أعضاء القراءة. ولا تعمل فيها إلا `Debug.Log` و`Debug.LogWarning` و`Debug.LogError` و`Object.ToString` و`Object.GetHashCode`.

### الكائنات الناتجة عن فحوص الأشعّة والتداخل [#objects-returned-by-raycasts-and-overlaps]

قد تعيد `Physics.Raycast` و`OverlapSphere` والاستعلامات الأخرى مكوّنات Collider للاعبين أو الأفاتارات أو العناصر الأخرى القابلة للاستدعاء أو اللعبة نفسها. ويمكن قراءة `transform` أو `gameObject` أو `parent` أو `position` لمثل هذا المكوّن بصرف النظر عن مالكه. ويطرح الاستدعاء عليه استثناءً عند محاولة تعديله (فهو من محتوى آخر)، أو إذا أُتلف الكائن بعد إجراء الاستعلام. ينبغي التحقّق من `WasmUtils.GetScopeContext(hit.collider)` قبل تعديل أي كائن يصيبه الشعاع. ويضمّ [دليل برمجة العناصر القابلة للاستدعاء](../prop-scripting.md) مثالًا كاملًا لفحص الإصابة بشعاع.

## الأنواع المخصّصة للعوالم [#world-only-types]

تعمل جميع أعضاء هذه الأنواع في نصوص العوالم فقط. وفي العناصر القابلة للاستدعاء والأفاتارات ينجح تصريفها بلا أثر.

| النوع | الوظيفة |
| --- | --- |
| `Input` | قراءة مدخلات لوحة المفاتيح والفأرة والأزرار (انظر [المدخلات](#input)) |
| `ComputeBuffer` و`ComputeShader` و`GraphicsBuffer` | مخازن معالج الرسوميات وإطلاق العمليات الحسابية عليه، بما في ذلك `GraphicsBuffer.SetData` و`GetData` |
| `AvatarBuilder` | `BuildHumanAvatar` و`BuildGenericAvatar` |
| `Graphics` | الرسم المباشر و`Blit`. توجد صيغة تحميل زائد مشتركة هي `DrawMeshInstanced` ذات الوسائط الاثني عشر، التي تنتهي بـ `Camera` و`LightProbeUsage` و`LightProbeProxyVolume`. وفي عنصر قابل للاستدعاء، يجب أن يكون المجسّم الشبكي والخامة وكتلة الخصائص والكاميرا وحيّز مسابر الإضاءة من المحتوى الخاص بالنص البرمجي أو بقيمة `null` |
| `RenderParams` | جميع المُنشئات والخصائص باستثناء `lightProbeProxyVolume` التي يمكن استخدامها في العناصر القابلة للاستدعاء |

## الأعضاء المخصّصة للعوالم [#world-only-members]

تعمل الأعضاء التالية من الأنواع المشتركة في نصوص العوالم فقط. فهي تنشئ الكائنات، أو تغيّر حالة مشتركة على مستوى الجلسة، أو تصيّر مباشرةً. وفي العناصر القابلة للاستدعاء والأفاتارات ينجح تصريفها بلا أثر.

| المجموعة | الأعضاء |
| --- | --- |
| إنشاء الكائنات | `Object.Instantiate` (جميع صيغ التحميل الزائد) و`GameObject.AddComponent` |
| إنشاء الكائنات | مُنشئات `GameObject` و`Material` و`Mesh` و`Texture2D` (جميع صيغ التحميل الزائد باستثناء `Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)`) و`Texture2DArray` و`Texture3D` و`Cubemap` و`CubemapArray` و`RenderTexture` و`CustomRenderTexture` و`AnimationClip` و`AnimatorOverrideController` و`AvatarMask` و`Font` و`TextAsset` و`ComputeBuffer` و`GraphicsBuffer` و`RenderParams` |
| إنشاء الكائنات | `Sprite.Create` و`AudioClip.Create` و`RenderTexture.GetTemporary` و`ReleaseTemporary` و`Texture2D.PackTextures` و`Collider2D.CreateMesh` |
| الحالة المشتركة | جميع دوال ضبط `RenderSettings` (الضباب والإضاءة المحيطة وخلفية السماء والشمس والانعكاسات) |
| الحالة المشتركة | `Shader.SetGlobal*` |
| الحالة المشتركة | `Physics.gravity` و`Physics2D.gravity` و`Physics2D.SetLayerCollisionMask` |
| الحالة المشتركة | `Time.timeScale` و`Random.InitState` |
| الحالة المشتركة | `QualitySettings.shadowDistance` و`shadowCascade2Split` و`shadowCascade4Split` |
| الحالة المشتركة | `NavMesh.AddNavMeshData` و`AddLink` و`RemoveNavMeshData` و`RemoveLink` و`RemoveAllNavMeshData` و`CreateSettings` و`RemoveSettings` و`SetAreaCost` و`CalculateTriangulation` ودالة ضبط `avoidancePredictionTime` |
| الحالة المشتركة | `NavMeshSurface.BuildNavMesh` و`UpdateNavMesh` و`AddData` و`RemoveData` |
| الحالة المشتركة | `Canvas.ForceUpdateCanvases` و`ParticleSystem.SetMaximumPreMappedBufferCounts` |
| التصيير المباشر | `Camera.Render` و`RenderWithShader` و`RenderToCubemap` و`RenderDontRestore` و`SetTargetBuffers` و`SetupCurrent` و`CopyFrom`، و`AddCommandBuffer` و`AddCommandBufferAsync` و`RemoveCommandBuffer` و`RemoveCommandBuffers` و`GetCommandBuffers` |
| التصيير المباشر | `ReflectionProbe.RenderProbe` و`BlendCubemap` و`UpdateCachedState` |
| التصيير المباشر | `Texture2D.ReadPixels` |
| إعدادات الصوت | دالتا ضبط `AudioSource.priority` و`AudioSource.spatialize` |

تظلّ قراءة هذه الخصائص ممكنة في العناصر القابلة للاستدعاء، مثل `RenderSettings.fogColor` أو `Time.timeScale` أو `AudioSource.priority`، وتقتصر الكتابة فيها على العوالم. ويعمل عضوان من أسماء Unity 2022 القديمة في العناصر القابلة للاستدعاء رغم أن مجموعتهما مخصّصة للعوالم، وهما `new PhysicMaterial(...)` ومُنشئ `Texture2D` ذو الوسائط الثمانية. كما تعمل مُنشئات القيم مثل `new MaterialPropertyBlock()` أو `new Gradient()` أو `new Keyframe(...)` في العناصر القابلة للاستدعاء.

لا يحدث `AudioSource.SetSpatializerFloat` أي أثر في أي نوع محتوى ويعيد `false` (انظر [الأعضاء غير المتاحة](not-exposed.md#in-the-module-but-not-callable)).

## الحدود وقواعد الأمان [#limits-and-safety-rules]

تتحقّق اللعبة من بعض الاستدعاءات أو تقيّد قيمها ضمن نطاق محدّد. وتتسبّب القيم الخارجة عن الحدود في طرح استثناء بالرسالة المبينة (تسجّله اللعبة بوصفه `InvalidOperationException`)، أو تُقيّد ضمن النطاق من دون رسالة.

| المجال | القاعدة | نتيجة تجاوز الحدّ |
| --- | --- | --- |
| حجم النسيج | العرض والارتفاع والعمق من 1 إلى 16384، وبحدّ أقصى 1 GiB لكل نسيج أو نسيج تصيير (بما في ذلك سلسلة مستويات mip) | يطرح `Texture dimensions are out of range: ...` أو `Texture size is too large to be constructed at runtime: ...`، أو لأنسجة التصيير `RenderTexture size is too large: ...` |
| الأنسجة غير المهيّأة | تُرفض `createUninitialized: true` | يطرح `Uninitialized texture creation is not allowed ...` |
| خصائص المظلّل العمومية | لا تقبل `Shader.SetGlobal*` إلا معرّفًا من `Shader.PropertyToID` لاسم يبدأ بـ `_CCK` أو `_AudioTexture` أو `_Udon`. لا توجد إلا صيغ التحميل الزائد التي تقبل المعرّف | يطرح `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| الجاذبية | يجب أن تكون `Physics.gravity` و`Physics2D.gravity` قيمًا منتهية بمقدار لا يتجاوز 1000 | يطرح `Physics.gravity magnitude is capped at 1000.` أو `Physics.gravity must be a finite number.` (و`Physics2D.gravity magnitude is capped at 1000.` و`Physics2D.gravity must be a finite number.` للخاصية `Physics2D.gravity`) |
| الظلال | تُقيّد `QualitySettings.shadowDistance` ضمن النطاق من 0 إلى 10000، وحدود تقسيم نطاقات الظلال ضمن النطاق من 0 إلى 1 | تُقيّد القيمة |
| الطبقات والمناطق | طبقات `Physics2D.SetLayerCollisionMask` ومناطق `NavMesh.SetAreaCost` من 0 إلى 31 | يطرح `Layer index must be 0..31.` أو `Area index must be 0..31.` |
| NavMesh | تُقيّد `NavMesh.avoidancePredictionTime` ضمن النطاق من 0 إلى 60. لا تزيل `NavMesh.RemoveSettings` إلا إعدادات الوكلاء التي أنشأها العالم | تُقيّد القيمة، أو يُطرح `Only agent settings created by this world's scripts can be removed.` |
| الإضاءة | تستبعد `Light.cullingMask` الطبقات 13 و14 و15 التي تحجزها اللعبة لنفسها | تُصفّر البتات المقابلة |
| المقاطع الصوتية | تتطلّب `AudioClip.Create` من قناة واحدة إلى 8 قنوات، وتردّدًا من 1000 إلى 192000 هرتز، و48,000,000 عيّنة على الأكثر في مجموع القنوات | يطرح `AudioClip.Create: invalid length/channels/frequency.` أو `... clip is too large to be created at runtime.` |

تشغّل `AudioSource.PlayClipAtPoint` المقطع بصوت ثلاثي الأبعاد بالكامل، مع تقييد مستوى الصوت ضمن النطاق من 0 إلى 1، وتوجّهه عبر مخرج المؤثّرات الصوتية للعالم. وتضبط اللعبة أولويته ومعالجة صوته المكاني كما تضبط أصوات العالم أو العناصر القابلة للاستدعاء، بحسب نوع النص البرمجي الذي شغّله. ويُوجّه أيضًا أي مكوّن `AudioSource` يضيفه نص العالم باستخدام `AddComponent` إلى مخرج المؤثّرات الصوتية للعالم.

يحدّث النص البرمجي التالي للعالم خاصية مظلّل عمومية يمكن لأي خامة في العالم قراءتها باسم `_CCKPulse`:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GlobalPulse : WasmBehaviour
{
    int pulseId;

    void Start()
    {
        // Only ids from Shader.PropertyToID for names starting with _CCK, _AudioTexture or _Udon are accepted.
        pulseId = Shader.PropertyToID("_CCKPulse");
    }

    void Update()
    {
        Shader.SetGlobalFloat(pulseId, Mathf.Sin(Time.time) * 0.5f + 0.5f);
    }
}
```

## الإعدادات التي تُعاد إلى قيمها عند إلغاء تحميل العالم [#what-resets-when-the-world-unloads]

عند مغادرة اللاعب للعالم، تعيد اللعبة الحالة المشتركة إلى قيمها كي لا يمتدّ أثرها إلى العالم التالي. تعود `Time.timeScale` إلى 1، والجاذبية إلى `(0, -9.81, 0)` في الفيزياء ثلاثية الأبعاد وثنائية الأبعاد، وتعود جميع أقنعة تصادم الطبقات ثنائية الأبعاد إلى تضمين جميع الطبقات، ومسافة الظلال إلى 50 بأربعة نطاقات للظلال وحدود التقسيم الافتراضية. وتُمسح خصائص المظلّلات العمومية التي كتبتها النصوص البرمجية، وتُحرّر أنسجة التصيير المؤقّتة التي لم تُحرّرها النصوص، وتُزال بيانات NavMesh وروابطها وإعدادات الوكلاء التي أضافتها النصوص. وتُعاد أيضًا إعدادات حركة اللاعب المحلي إلى قيمها، انظر [LocalPlayer.CharacterController](character-controller.md). وداخل العالم تظلّ الإعدادات على حالها، لذا يلزم إعادتها عند انتهاء اللحظة التي تطلّبت تغييرها برمجيًا.

## المدخلات [#input]

تعمل `UnityEngine.Input` (`GetKey` و`GetKeyDown` و`GetAxis` و`GetButton` و`GetMouseButton` و`anyKey` و`inputString` وغيرها) في نصوص العوالم فقط. وفي نسخة اللعبة الحالية، لا تُحجب هذه القراءات، لذا تصل إلى النص البرمجي أيضًا ضغطة مفتاح من اللاعب أثناء استخدام قائمة. وعند الحاجة إلى تفادي ذلك، يمكن للنص تجاهل المفاتيح ما دامت واجهته الخاصة خارج الاستخدام. ولا تتيح `Input` معلومات مفيدة عن وحدات تحكّم الواقع الافتراضي، ولا تتاح أصلًا للعناصر القابلة للاستدعاء والأفاتارات، لذا تكون [مدخلات CVR](cvr-input.md) الخيار الأنسب عادةً.

## أسماء Unity 2022 [#unity-2022-names]

أُعدّت وحدة WASM الخاصة بـ CCK انطلاقًا من Unity 2022، بينما تعمل اللعبة على Unity 6 التي تغيّرت فيها أسماء عدّة أعضاء. ويجب استخدام أسماء Unity 2022 في النص البرمجي لتوجّه اللعبة الاستدعاءات إلى أعضاء Unity 6 المقابلة. وتعمل تلك الأسماء في العوالم والعناصر القابلة للاستدعاء وفق قواعد الملكية المعتادة، وتطرح استثناءً في الأفاتارات شأنها شأن كل عضو يخضع للتحقّق.

| الاسم في الشيفرة | العضو المقابل في اللعبة |
| --- | --- |
| `Rigidbody.velocity` و`ArticulationBody.velocity` و`Rigidbody2D.velocity` | `linearVelocity` |
| `Rigidbody.drag` و`angularDrag`، والخاصيتان نفسيهما في `Rigidbody2D` و`AreaEffector2D` و`PointEffector2D` | `linearDamping` و`angularDamping` |
| `PhysicMaterial` ومُنشئاته وجميع خصائصه | `PhysicsMaterial` |
| `Physics2D.velocityThreshold` (للقراءة فقط) | `Physics2D.bounceThreshold` |

تعمل الأعضاء التالية أيضًا بصيغتها في إصدار 2022، وهي `Object.GetInstanceID` و`RaycastHit.colliderInstanceID` و`ColliderHit.instanceID` و`Rigidbody.SetDensity` و`Rigidbody2D.isKinematic` و`Collider2D.usedByComposite` و`ContactFilter2D.NoFilter` و`Light.shape` و`cookieSize` و`ParticleSystem.SetTrails` و`Sprite.GetPhysicsShapeCount` و`GetPhysicsShapePointCount` و`Physics.BakeMesh`، ومن `Physics` و`Physics2D` دوال قراءة `autoSyncTransforms`، ومن `Physics2D` دوال الفحص `BoxCastNonAlloc` و`CapsuleCastNonAlloc` و`CircleCastNonAlloc` و`LinecastNonAlloc` و`RaycastNonAlloc` و`GetRayIntersectionNonAlloc`، و`OffMeshLink` و`OffMeshLinkData.offMeshLink` و`NavMeshLinkInstance.Remove` و`owner` و`valid` و`NavMeshLink.costModifier` (من النوع `int` في النص البرمجي)، ومُنشئ `GlobalKeyword` و`Create` و`name` و`ToString` ودوال الكلمات المفتاحية في `CommandBuffer` التي تقبل هذا النوع، وأعضاء `TMP_Text` و`TMP_Asset` و`TMP_FontAsset` و`TMP_SpriteAsset` و`TMP_CharacterInfo` مثل `TMP_Text.enableWordWrapping` و`enableKerning`، وصيغ التحميل الزائد `TMP_Text.SetText(string, bool)` و`TMP_Dropdown.OptionData(string, Sprite)` و`Texture2D(int, int, TextureFormat, int, bool, bool, bool, string)` و`BaseMeshEffect.ModifyMesh(Mesh)`.

| الحالة | النتيجة |
| --- | --- |
| استخدام اسم من Unity 6 مثل `linearVelocity` أو `linearDamping` أو `textWrappingMode` أو `PhysicsMaterial` | يفشل البناء لأن العضو غير موجود في الوحدة |
| `Object.GetInstanceID`، ودوال قراءة خصائص النوع `TMP_Asset` وهي `hashCode` و`instanceID` و`materialHashCode`، أو `TMP_FontAsset.version` أو `TMP_SpriteAsset.version` على محتوى آخر | يُطرح استثناء لأن هذه القراءات تتطلّب المحتوى الخاص بالنص البرمجي. يمكن مقارنة الكائنات باستخدام `==` أو استخدام `GetHashCode()` بدلًا من ذلك |
| `TMP_TextInfo.Clear` أو `ClearLineInfo` | تعملان دون مسح أيّ شيء |

## صفحات ذات صلة [#related]

تسرد صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) جميع الأنواع والأعضاء المربوطة، وتغطّي صفحة [الأعضاء غير المتاحة](not-exposed.md) ما ينقص منها، وتوثّق صفحة [واجهة CVR البرمجية](cvr-bindings.md) أنواع ChilloutVR.
