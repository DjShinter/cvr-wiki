---
title: مرجع الواجهات البرمجية
description: الواجهات التي تتيحها CVR لنصوص WASM، وقواعد تسمية الاستيرادات، والربط المتاح لكلّ من العوالم والعناصر القابلة للاستدعاء والأفاتارات.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "6a68d70e660f"
---

تستدعي نصوص C# أعضاء أنواع Unity ومجموعة محدودة من أنواع CVR، منها `CVR.Player` و`CVR.Prop` و`WasmScripting.Networking`. يتحوّل كل استدعاء عند التصريف إلى استيراد WASM، وتحدّد اللعبة أداة الربط التي تبحث فيها عن تعريفه بحسب نوع المحتوى. فللعوالم أداة ربط خاصّة بها، وللعناصر القابلة للاستدعاء والأفاتارات أداة ربط مشتركة. وتضمّ أداة ربط العوالم كل ما تتيحه الأداة المشتركة، إلى جانب إنشاء الكائنات والتحكّم في الحالة العمومية للتصيير والفيزياء، وعمليات الحوسبة، والنوع `Input`، وواجهات World وWorldSettings وWorldPermissions وFileStorage.

يوثّق هذا القسم الربط المتاح عند استخدام CCK 4.0.3-Preview.2-WASM مع وحدة WASM 0.0.86، في نسخة اللعبة المؤرّخة في 2026-12-08 من فرع public-scripting (معرّف النسخة 27217775)، وهي الإصدار المستقر 2026.4.0 الذي يدعم البرمجة النصية.

## صفحات هذا القسم [#pages-in-this-section]

| الصفحة | ما تغطّيه |
| --- | --- |
| [الأنواع والأعضاء المربوطة](bindings-surface.mdx) | جميع أنواع Unity المربوطة مرتّبة حسب نطاق الأسماء، مع بيان ما يتاح للعوالم والعناصر القابلة للاستدعاء |
| [دوال مضيف CVR](cvr-bindings.md) | جميع استيرادات الوحدة `CVR` مرتّبة حسب واجهة البرمجة، مع بيان شروط الوصول |
| [LocalPlayer.CharacterController](character-controller.md) | حركة اللاعب المحلي وجاذبيته وقفزه ونقله آنيًا |
| [الواجهات المربوطة من UnityEngine](unity-surface.md) | دليل عملي لأنواع Unity التي ستستخدمها |
| [الواجهات غير المتاحة](not-exposed.md) | ما تستبعده البيئة المعزولة والبدائل المتاحة |
| [السمات المتاحة](available-attributes.md) | السمات التي تتعرّف عليها سلسلة أدوات WASM |
| [القراءة والكتابة باستخدام BufferReader وBufferWriter](buffer-reader-writer.md) | دوال مساعدة لحزم البيانات الثنائية في رسائل الشبكة وكتل بيانات الملفات |
| [إدخال CVR](cvr-input.md) | قراءة مدخلات اللاعب المحلي واستبدالها باستخدام `CVR.CVRInput` |
| [كاميرات CVR](cvr-camera.md) | عمليات التنفيذ الصوري لـ `CVR.CVRCamera` وحالتها في هذه البنية |
| [إعدادات العالم](world-settings.md) | التحكّم محليًا في ظهور العناصر القابلة للاستدعاء واللاعبين باستخدام `CVR.WorldSettings` |

## مسار الاستدعاء إلى اللعبة [#how-a-call-reaches-the-game]

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

يستند تصريف النص البرمجي إلى التعريفات الوسيطة في وحدة WASM من CCK، إذ يقابل كلّ عضو من أعضاء Unity أو CVR استيراد WASM، مثل `Transform_set_position_1` في الوحدة `UnityEngine`. وفي اللعبة، يتولّى تنفيذ الاستيراد مفوّض لدى المضيف في أداة ربط العوالم أو أداة ربط العناصر القابلة للاستدعاء. ويستدعي المفوّض `WasmAccessManager.CheckAccess` للتحقّق من صلاحية الوصول بحسب قناع المالك وقناع النطاق ونطاق الكائن المستهدف، ثم ينفّذ الاستدعاء الفعلي في Unity أو CVR.

تضمّ وحدة WASM التي ينزّلها CCK عند البناء التعريفات الوسيطة الخاصة بالضيف. أما على جانب المضيف، فتُولّد لكل نوع أصناف ربط تتبع النمط `WasmScripting.Bindings.<Namespace>.<Type>Links`، ومنها `WasmScripting.Bindings.UnityEngine.TransformLinks` في `Assembly-CSharp.dll`، ويحتفظ كلّ من CCK واللعبة بنسخة من هذه الأصناف. وكُتبت بعض تعريفات ربط Unity يدويًا في `WasmScripting.Bindings.Manual`، في حين تُعرّف واجهات CVR في أصناف ربط مثل `WasmScripting.PlayerBindings`.

## تسمية الاستيرادات [#import-naming]

تحمل وحدة WASM التي ينتمي إليها الاستيراد اسم نطاق الأسماء الذي يضمّ النوع المربوط في C#. ومن هذه الوحدات `UnityEngine` و`UnityEngine.AI` و`UnityEngine.Animations` و`UnityEngine.EventSystems` و`UnityEngine.Playables` و`UnityEngine.Rendering` و`UnityEngine.UI` و`Unity.AI.Navigation` و`TMPro`، وتندرج واجهات CVR ضمن وحدة `CVR`. وتُبنى أسماء الاستيرادات على النمط الموضّح في الجدول.

| النمط | مثال | المعنى |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | دالة، ويرقّم `<n>` صيغ التحميل الزائد |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | دالة قراءة خاصية |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | دالة ضبط خاصية |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | مُنشئ |

في أسماء الأنواع المتداخلة، تفصل الشرطة السفلية بين اسم النوع الحاوي واسم النوع المتداخل، كما في `ParticleSystem_MainModule`. وتتولّى التعريفات الوسيطة كتابة هذه الأسماء، فلا تظهر إلا في سجلّ البناء أو في رسالة توقّف قسري لتنفيذ WASM أو في [بيانات الربط](bindings-surface.mdx).

## أداتا ربط العوالم والعناصر القابلة للاستدعاء [#world-linker-versus-prop-linker]

عند بدء التشغيل، ينشئ `WasmManager` كائنَي `Linker` يشتركان في كائن `Engine` واحد. ويسجّل `BindingManager.BindWorld` التعريفات في أداة ربط العوالم، فيما يسجّلها `BindingManager.BindProp` في أداة ربط العناصر القابلة للاستدعاء. وعند تحميل المحتوى، ينشئ `WasmScriptingBridge` مثيل وحدة العالم باستخدام `WasmManager.WorldLinker`، وينشئ مثيل كل وحدة لأفاتار أو عنصر قابل للاستدعاء باستخدام `WasmManager.PropLinker`.

| مجموعة الربط | نصوص العوالم | نصوص العناصر القابلة للاستدعاء | نصوص الشخصيات الافتراضية |
| --- | --- | --- | --- |
| ربط Unity المولّد (معظم الأنواع) | نعم | نعم، وفق التحقق من صلاحية الوصول | يطرح استثناءً (راجع الملاحظة) |
| `Input` و`GraphicsBuffer` و`ComputeBuffer` و`ComputeShader` و`AvatarBuilder` ومُنشئات `RenderParams` وجميع استدعاءات `Graphics` باستثناء صيغة التحميل الزائد ذات الاثني عشر وسيطًا من `DrawMeshInstanced` | نعم | تنفيذ صوري | تنفيذ صوري |
| الأعضاء المخصّصة للعوالم من الأنواع المشتركة (مُنشئات الكائنات ودوال ضبط الحالة العمومية والتصيير المباشر) | نعم | تنفيذ صوري | تنفيذ صوري |
| `Object.Instantiate` و`GameObject.AddComponent` (ربط يدوي) | نعم | تنفيذ صوري | تنفيذ صوري |
| استيرادات التوافق مع Unity 2022 (`Rigidbody.velocity` و`drag` و`PhysicMaterial` و`Object.GetInstanceID` وغيرها، وترد التفاصيل في [استيرادات التوافق](unity-surface.md#compatibility-imports)) | نعم | نعم، وفق التحقق من صلاحية الوصول | يطرح استثناءً |
| `Debug.Log` و`Debug.LogWarning` و`Debug.LogError` (ربط يدوي دون تحقق من صلاحية الوصول) | نعم | نعم | نعم |
| `Object.Destroy` و`GameObject.GetComponent*` (ربط يدوي) | نعم | نعم، وفق التحقق من صلاحية الوصول | يطرح استثناءً |
| `CVR`، وتشمل Player وAvatar وAvatarPoint وLocalPlayer وLocalPlayer.CharacterController وNetworking وPortal وProp وWasmUtils | نعم | نعم | نعم (راجع الملاحظة) |
| `CVR`، وتشمل World وWorldSettings وWorldPermissions وFileStorage | نعم (يطرح كل عضو من `World` استثناء `NotImplementedException`) | تنفيذ صوري | تنفيذ صوري |

من بين أعضاء أنواع Unity المشتركة، يقتصر على العوالم ما ينشئ كائنات أو يغيّر الحالة العمومية. ومن هذه الأعضاء `new GameObject()` و`new Material()` و`new Mesh()` و`new Texture2D()` (جميع صيغ التحميل الزائد عدا واحدة) و`new RenderTexture()` و`new AnimationClip()` و`RenderTexture.GetTemporary` و`Sprite.Create`، وجميع دوال الضبط في `RenderSettings`، و`Shader.SetGlobal*` و`Physics.gravity` و`Time.timeScale` و`Random.InitState` ودوال ضبط الظلال في `QualitySettings`، وكذلك `NavMesh.AddNavMeshData` و`NavMeshSurface.BuildNavMesh` و`Camera.Render` ودوال مخزن الأوامر. وتعرضها صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) مرتّبةً بحسب النوع.

تُحمَّل وحدة العنصر القابل للاستدعاء أو الأفاتار حتى إذا استوردت دالة مخصّصة للعوالم، لأن `WasmVM.FillNonLinkedWithEmptyStubs` يضع قبل إنشاء مثيل الوحدة تنفيذًا صوريًا مكان كل استيراد لم تعرّفه أداة الربط. وعند استدعاء هذا التنفيذ تُصفَّر النتيجة من دون أثر أو استثناء، فتكون `0` أو `false` أو بنية مصفّرة أو سلسلة نصية فارغة. وتلتبس النتيجة حين يُفترض أن يعيد الاستدعاء كائنًا، إذ تُغلّف الوحدة المرجع `0` في كائن غير فارغ لأن `-1` وحده يدلّ على المرجع الفارغ. وهكذا يجتاز الكائن الناتج فحص القيمة الفارغة من دون أن يكون هو الكائن المطلوب.

لا يتعرّف `CVRScriptContext` في نسخة اللعبة هذه إلا على جذور العناصر القابلة للاستدعاء من نوع `CVRSpawnable` وجذور العوالم من نوع `CVRWorld`، ولذلك تكون قيمة سياق الكائن وسياق المالك عند جذر الأفاتار `None`. ويشترط `CheckAccess` أن يتقاطع قناع المالك مع سياق مالك النص البرمجي، وبما أن `None` لا يتقاطع مع أي قناع، فإن كل ربط يتضمّن التحقّق من صلاحية الوصول يطرح استثناء `WasmAccessDeniedException` في نصوص الأفاتارات، حتى لو كان يقبل أي هدف. ويشمل ذلك جميع أعضاء Unity باستثناء `Debug.Log` و`Debug.LogWarning` و`Debug.LogError` و`Object.GetHashCode` و`Object.ToString`، فضلًا عن جميع دوال التعديل في CVR. وتظلّ الأعضاء التي تعمل من دون هذا التحقّق متاحة، ومنها دوال القراءة في `Player` و`Avatar` و`AvatarPoint` و`Prop` و`Portal` ودوال القراءة في `LocalPlayer.CharacterController`، وكذلك `Networking.SendMessage` وبقية استدعاءات `Networking` و`WasmUtils.GetOwnerContext`. ويحدّد [مرجع الأنواع](types/) كلًّا من الأعضاء المربوطة التي تعمل في نصوص الأفاتارات، وعددها نحو 137 عضوًا. أما الشيفرة التي لا تستدعي المضيف أصلًا، كالعمليات الحسابية باستخدام `Vector3` و`Quaternion` و`Mathf`، فتُنفّذ داخل الوحدة نفسها وتعمل في جميع أنواع المحتوى.

## التحقق من صلاحية الوصول [#access-checks]

يتلقّى `CheckAccess` ثلاثة وسائط هي قناع المالك المطلوب وقناع النطاق المطلوب ونطاق الكائن المستهدف. ويكفي توزيع الربط على الأداتين السابقتين لتحديد ما يتاح لكل سياق كائن، فلا حاجة إلى فحص هذا السياق على حدة.

| البُعد | القيم | مصدر القيمة |
| --- | --- | --- |
| المالك | `Self` و`Other` و`Any` | للعناصر القابلة للاستدعاء، `Self` لدى عميل اللاعب الذي استدعى العنصر، و`Other` لدى بقية العملاء. للعوالم `Any`. للشخصيات الافتراضية `None` |
| النطاق | `Self` و`ExternalContent` و`GameInternal` و`Any` | لكل مرجع نطاقه. القيمة `Self` داخل محتواك، و`ExternalContent` خارجه، و`None` لأصول Prefab |

تتطلّب دوال القراءة في Unity عادةً النطاق `Self | ExternalContent`، فيما تتطلّب دوال الضبط النطاق `Self`، فيمكن للنص البرمجي قراءة المحتوى الآخر، لكن التعديل يقتصر على المحتوى الذي ينتمي إليه النص. أما الأعضاء على مستوى النوع وأعضاء أنواع القيم فلا تستهدف عادةً كائنًا بعينه، ولذلك يقتصر التحقّق فيها على سياق المالك. وينجح التحقّق في جميع نصوص العوالم والعناصر القابلة للاستدعاء، لكنه يظلّ يطرح استثناءً في نصوص الأفاتارات. وتظهر هذه الأعضاء في صفحات الأنواع بعبارة «أي هدف»، وترد تفاصيل التحقّق في صفحة [الأذونات](../permissions.md).

## قراءة الجداول [#reading-the-tables]

| العمود | المعنى |
| --- | --- |
| الاستيراد | الاسم في الوحدة `CVR` دون بادئة الوحدة. |
| المالك / النطاق | الأقنعة الممرّرة إلى `CheckAccess`. تعني `none` أن الربط لا يستدعي `CheckAccess` أصلًا. |

تُوصَف صيغ الاستدعاء بأنواع WASM. يمثّل `i32` قيمة من 32 بت، ويُستخدم أيضًا لمؤشّرات ذاكرة الضيف وأطوال البيانات، ويمثّل `i64` قيمة من 64 بت تُستخدم لمراجع الكائنات. أما `f32` و`f64` فيمثّلان أعدادًا بفاصلة عائمة.

## المراجع والذاكرة [#handles-and-memory]

تنتقل كائنات المضيف إلى الوحدة الضيفة في صورة مراجع من 64 بت. ويحمل كل مرجع فهرس الخانة في البتات الـ32 الأقل وزنًا ورقم نسخة الخانة في البتات الـ32 الأعلى وزنًا، بينما يحتفظ `WasmAccessManager` بالجدول الذي يربط المراجع بالكائنات.

المرجع ليس مؤشّرًا إلى الذاكرة، لذا ينبغي تجنّب إجراء عمليات حسابية عليه أو حفظه لاستخدامه لاحقًا. وعند تحرير الخانة يتغيّر رقم نسختها، فيؤدّي استخدام المرجع القديم إلى طرح استثناء `WasmInvalidHandleException` بالرسالة «Handle ... is stale». ويدلّ `-1` على المرجع الفارغ.

إذا أعاد الاستدعاء نتيجة متغيّرة الطول، كسلسلة نصية أو مصفوفة، استدعى المضيف الدالة `scripting_alloc(size)` التي يصدّرها الضيف، وكتب النتيجة في المخزن الذي تعيده، ثم أعاد مؤشّر المخزن وطول النتيجة. وتُطرح استثناءات المضيف داخل الوحدة الضيفة عبر `scripting_raise_exception`، فيمكن معالجتها باستخدام `try` و`catch` في C#.

## المصدر [#source]

| النوع | الأعضاء ذات الصلة |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld` و`BindProp` و`BindManualShared`. |
| `WasmManager` | `WorldLinker` و`PropLinker`. |
| `WasmScriptingBridge` | تحديد الرابط لكل نوع محتوى. |
| `CVRScriptContext` | تحديد سياق الكائن وسياق المالك. |
| `WasmAccessManager` | المراجع وتحديد النطاق و`CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` و`RegisterProp`. |
| `WasmScripting.Bindings.Legacy2022.Legacy2022Links` | استيرادات التوافق مع Unity 2022، المسجّلة في أداتَي الربط. |

## صفحات ذات صلة [#related]

ترد التفاصيل في صفحات [البنية](../architecture.md) و[الأذونات](../permissions.md) و[الحدود](../limits.md).
