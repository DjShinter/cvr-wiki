---
title: مرجع واجهة البرمجة
description: ما يمكنك استدعاؤه من نص WASM في CVR، وكيف تُسمّى الاستيرادات، وما يتاح من الربط لنصوص العوالم والعناصر القابلة للاستدعاء والشخصيات الافتراضية.
tags: [wasm, api, reference]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a2f8c283798a"
---

يمكنك من نص C# استدعاء أنواع Unity ومجموعة صغيرة من أنواع CVR (`CVR.Player` و`CVR.Prop` و`WasmScripting.Networking` وغيرها). يُصرّف كل استدعاء إلى استيراد WASM، وتبحث اللعبة عن تعريفه في أحد رابطين. تستخدم رابط العوالم لنصوص العوالم، ورابط العناصر القابلة للاستدعاء لنصوص تلك العناصر والشخصيات الافتراضية. يضمّ رابط العوالم كل ما يضمّه رابط العناصر القابلة للاستدعاء، ويتيح أيضًا إنشاء الكائنات والتحكّم في الحالة العمومية للتصيير والفيزياء وعمليات الحوسبة، إلى جانب `Input` وواجهات World وWorldSettings وWorldPermissions وFileStorage.

يغطي هذا القسم CCK 4.0.3-Preview.2-WASM (وحدة WASM 0.0.86) مع بنية اللعبة public-scripting بتاريخ 2026-11-28 (البنية 27001621).

## صفحات هذا القسم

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

## كيف يصل الاستدعاء إلى اللعبة

```mermaid
flowchart LR
  script["Your C# call"] --> imp["WASM import"] --> host["Linker delegate<br/>and access check"] --> call["Unity or CVR"]
```

عند التصريف، تعتمد على تعريفات وسيطة في وحدة WASM التابعة لـ CCK. تحوّل هذه التعريفات كل عضو من Unity أو CVR إلى استيراد WASM، مثل الاستيراد `Transform_set_position_1` من الوحدة `UnityEngine`. في اللعبة، يتولّى الاستيرادَ مفوّضٌ لدى المضيف في رابط العوالم أو رابط العناصر القابلة للاستدعاء. ينفّذ المفوّض `WasmAccessManager.CheckAccess` للتحقّق من المالك والنطاق ونطاق الهدف، ثم ينفّذ الاستدعاء الفعلي في Unity أو CVR.

تأتي تعريفات الضيف الوسيطة ضمن وحدة WASM التي ينزّلها CCK وقت البناء. أما تعريفات المضيف، فتُولّد لكل نوع على هيئة أصناف تتبع النمط `WasmScripting.Bindings.<Namespace>.<Type>Links`، مثل `WasmScripting.Bindings.UnityEngine.TransformLinks`، داخل `Assembly-CSharp.dll`. يحتفظ كل من CCK واللعبة بنسخة منها. كُتب ربط بعض أعضاء Unity يدويًا في `WasmScripting.Bindings.Manual`، وتجد واجهات CVR في أصناف ربط مثل `WasmScripting.PlayerBindings`.

## تسمية الاستيرادات

ينتمي كل استيراد إلى وحدة WASM تحمل اسم نطاق C# للنوع المربوط. تشمل هذه الوحدات `UnityEngine` و`UnityEngine.AI` و`UnityEngine.Animations` و`UnityEngine.EventSystems` و`UnityEngine.Playables` و`UnityEngine.Rendering` و`UnityEngine.UI` و`Unity.AI.Navigation` و`TMPro`، بالإضافة إلى `CVR` لواجهات CVR. تتبع أسماء الاستيرادات الأنماط الآتية.

| النمط | مثال | المعنى |
| --- | --- | --- |
| `<Type>_fn_<Method>_<n>` | `Player_fn_GetUserId_1` | دالة، ويرقّم `<n>` صيغ التحميل الزائد |
| `<Type>_get_<Property>_<n>` | `World_get_Name_1` | دالة قراءة خاصية |
| `<Type>_set_<Property>_<n>` | `Transform_set_position_1` | دالة ضبط خاصية |
| `<Type>_ctor_<n>` | `GameObject_ctor_1` | مُنشئ |

تفصل الشرطة السفلية اسم النوع المتداخل عن اسم النوع الذي يحتويه (`ParticleSystem_MainModule`). تكتب التعريفات الوسيطة هذه الأسماء نيابةً عنك، لذا لا تراها إلا عند قراءة سجل البناء أو رسالة خطأ تنفيذ من WASM أو [بيانات الربط](bindings-surface.mdx).

## رابط العوالم ورابط العناصر القابلة للاستدعاء

عند بدء التشغيل، ينشئ `WasmManager` كائنَي `Linker` يستخدمان كائن `Engine` واحدًا. يملأ `BindingManager.BindWorld` رابط العوالم، ويملأ `BindingManager.BindProp` رابط العناصر القابلة للاستدعاء. عند تحميل المحتوى، ينشئ `WasmScriptingBridge` مثيل وحدة العالم باستخدام `WasmManager.WorldLinker`، ومثيل كل وحدة لشخصية افتراضية أو عنصر قابل للاستدعاء باستخدام `WasmManager.PropLinker`.

| مجموعة الربط | نصوص العوالم | نصوص العناصر القابلة للاستدعاء | نصوص الشخصيات الافتراضية |
| --- | --- | --- | --- |
| ربط Unity المولّد (معظم الأنواع) | نعم | نعم، وفق التحقق من صلاحية الوصول | يطرح استثناءً (راجع الملاحظة) |
| `Input` و`GraphicsBuffer` و`ComputeBuffer` و`ComputeShader` و`AvatarBuilder` ومُنشئات `RenderParams` وجميع استدعاءات `Graphics` | نعم | تنفيذ صوري | تنفيذ صوري |
| الأعضاء المخصّصة للعوالم من الأنواع المشتركة (مُنشئات الكائنات ودوال ضبط الحالة العمومية والتصيير المباشر) | نعم | تنفيذ صوري | تنفيذ صوري |
| `Object.Instantiate` و`GameObject.AddComponent` (ربط يدوي) | نعم | تنفيذ صوري | تنفيذ صوري |
| `Debug.Log` و`Debug.LogWarning` و`Debug.LogError` (ربط يدوي دون تحقق من صلاحية الوصول) | نعم | نعم | نعم |
| `Object.Destroy` و`GameObject.GetComponent*` (ربط يدوي) | نعم | نعم، وفق التحقق من صلاحية الوصول | يطرح استثناءً |
| `CVR`، وتشمل Player وAvatar وAvatarPoint وLocalPlayer وLocalPlayer.CharacterController وNetworking وPortal وProp وWasmUtils | نعم | نعم | نعم (راجع الملاحظة) |
| `CVR`، وتشمل World وWorldSettings وWorldPermissions وFileStorage | نعم (يطرح كل عضو من `World` استثناء `NotImplementedException`) | تنفيذ صوري | تنفيذ صوري |

الأعضاء المخصّصة للعوالم من الأنواع المشتركة هي أعضاء Unity التي تنشئ كائنات أو تغيّر الحالة العمومية. من أمثلتها `new GameObject()` و`new Material()` و`new Mesh()` و`new Texture2D()` و`new RenderTexture()` و`new AnimationClip()` و`RenderTexture.GetTemporary` و`Sprite.Create`، وجميع دوال الضبط في `RenderSettings`، و`Shader.SetGlobal*` و`Physics.gravity` و`Time.timeScale` و`Random.InitState` ودوال ضبط الظلال في `QualitySettings`، و`NavMesh.AddNavMeshData` و`NavMeshSurface.BuildNavMesh` و`Camera.Render` ودوال مخزن الأوامر. تسردها صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) حسب النوع.

تظلّ وحدة العنصر القابل للاستدعاء أو الشخصية الافتراضية قابلة للتحميل حتى لو استوردت دالة مخصّصة للعوالم. قبل إنشاء مثيل الوحدة، يعرّف `WasmVM.FillNonLinkedWithEmptyStubs` كل استيراد لم يجد له الرابط تعريفًا على أنه تنفيذ صوري يصفّر النتائج. لا يُحدث الاستدعاء أي أثر ولا يطرح استثناءً، ويعيد `0` أو `false` أو بنية مصفّرة أو سلسلة نصية فارغة. انتبه إلى الاستدعاءات التي تعيد كائنًا. فهي تعيد المرجع `0`، وتغلّفه الوحدة على أنه كائن غير فارغ لأن `-1` وحده يدلّ على المرجع الفارغ. لذلك يجتاز المرجع فحص القيمة الفارغة من دون أن يشير إلى الكائن الذي طلبته.

في هذه البنية من اللعبة، لا يتعرّف `CVRScriptContext` إلا على الكائنات الجذرية من النوعين `CVRSpawnable` (للعناصر القابلة للاستدعاء) و`CVRWorld` (للعوالم). لذا يكون سياق الكائن وسياق المالك كلاهما `None` عند جذر الشخصية الافتراضية. يشترط `CheckAccess` أن يتقاطع قناع المالك مع سياق مالك النص البرمجي، ولا يتقاطع `None` مع أي قناع. لذلك يطرح كل ربط يتحقّق من صلاحية الوصول استثناء `WasmAccessDeniedException` في نصوص الشخصيات الافتراضية، حتى إن كان التحقق يقبل أي هدف. يشمل ذلك جميع أعضاء Unity باستثناء `Debug.Log` و`Debug.LogWarning` و`Debug.LogError` و`Object.GetHashCode` و`Object.ToString`، ويشمل كل دوال التعديل في CVR. وتظلّ الأعضاء التي لا تتحقّق من صلاحية الوصول صالحة للاستخدام. منها دوال القراءة في `Player` و`Avatar` و`AvatarPoint` و`Prop` و`Portal`، ودوال القراءة في `LocalPlayer.CharacterController`، و`Networking.SendMessage` وبقية استدعاءات `Networking`، و`WasmUtils.GetOwnerContext`. يعمل نحو 137 عضوًا مربوطًا في نصوص الشخصيات الافتراضية، ويبيّن [مرجع الأنواع](types/) كلًّا منها. أما الشيفرة التي لا تستدعي المضيف أصلًا، مثل العمليات الحسابية باستخدام `Vector3` و`Quaternion` و`Mathf`، فتعمل داخل الوحدة في جميع أنواع المحتوى.

## التحقق من صلاحية الوصول

يأخذ `CheckAccess` ثلاثة وسائط هي قناع المالك المطلوب، وقناع النطاق المطلوب، ونطاق الكائن المستهدف. ويتولّى فصل الرابطين الموضّح أعلاه تحديد ما يتاح لكل سياق كائن، لذلك لا يُفحص هذا السياق هنا كبُعد مستقل.

| البُعد | القيم | مصدر القيمة |
| --- | --- | --- |
| المالك | `Self` و`Other` و`Any` | للعناصر القابلة للاستدعاء، `Self` لدى عميل اللاعب الذي استدعى العنصر، و`Other` لدى بقية العملاء. للعوالم `Any`. للشخصيات الافتراضية `None` |
| النطاق | `Self` و`ExternalContent` و`GameInternal` و`Any` | لكل مرجع نطاقه. القيمة `Self` داخل محتواك، و`ExternalContent` خارجه، و`None` لأصول Prefab |

تتطلّب دوال القراءة في Unity عادةً النطاق `Self | ExternalContent`، بينما تتطلّب دوال الضبط النطاق `Self`. يمكنك بذلك قراءة محتوى الآخرين وتعديل محتواك وحده. وعادةً لا تستهدف الأعضاء على مستوى النوع وأعضاء أنواع القيم كائنًا. يقتصر التحقق فيها على سياق المالك، فينجح في كل نصوص العوالم والعناصر القابلة للاستدعاء ويظلّ يطرح استثناءً في نصوص الشخصيات الافتراضية. تعرضها صفحات الأنواع بعبارة «أي هدف». راجع [الأذونات](../permissions.md).

## قراءة الجداول

| العمود | المعنى |
| --- | --- |
| الاستيراد | الاسم في الوحدة `CVR` دون بادئة الوحدة. |
| المالك / النطاق | الأقنعة الممرّرة إلى `CheckAccess`. تعني `none` أن الربط لا يستدعي `CheckAccess` أصلًا. |

تُكتب صيغ الاستدعاء بأنواع WASM. النوع `i32` قيمة من 32 بت، ويُستخدم أيضًا لمؤشّرات ذاكرة الضيف وأطوال البيانات. والنوع `i64` قيمة من 64 بت، ويُستخدم لمراجع الكائنات. ويمثّل `f32` و`f64` قيمًا عشرية.

## المراجع والذاكرة

تنتقل كائنات المضيف إلى الضيف على هيئة مراجع من 64 بت. يحمل المرجع فهرس الخانة في الـ32 بت الأقل وزنًا، ورقم نسختها في الـ32 بت الأعلى وزنًا. ويحتفظ `WasmAccessManager` بجدول ربط هذه المراجع بالكائنات.

تجنّب إجراء عمليات حسابية على المرجع أو حفظه لاستخدامه لاحقًا، فهو ليس مؤشّرًا إلى الذاكرة. يتغيّر رقم نسخة الخانة عند تحريرها، فإذا استخدمت المرجع القديم طُرح استثناء `WasmInvalidHandleException` ("Handle ... is stale"). القيمة `-1` هي المرجع الفارغ.

إذا كانت النتيجة متغيّرة الطول، مثل السلاسل النصية والمصفوفات، يستدعي المضيف الدالة التي يصدّرها الضيف `scripting_alloc(size)`، ثم يكتب في مخزن البيانات الذي تعيده ويمرّر إلى الضيف المؤشّر والطول. تُطرح استثناءات المضيف في الضيف عبر `scripting_raise_exception`، لذا يمكنك معالجتها باستخدام `try` و`catch` في C#.

## المصدر

| النوع | الأعضاء ذات الصلة |
| --- | --- |
| `WasmScripting.BindingManager` | `BindWorld` و`BindProp` و`BindManualShared`. |
| `WasmManager` | `WorldLinker` و`PropLinker`. |
| `WasmScriptingBridge` | تحديد الرابط لكل نوع محتوى. |
| `CVRScriptContext` | تحديد سياق الكائن وسياق المالك. |
| `WasmAccessManager` | المراجع وتحديد النطاق و`CheckAccess`. |
| `RegisterBindings` | `RegisterWorld` و`RegisterProp`. |

## صفحات ذات صلة

راجع [البنية](../architecture.md) و[الأذونات](../permissions.md) و[الحدود](../limits.md).
