---
title: بنى الإصدار 4.0.0
description: بنى CCK التي تدعم WASM من 4.0.0 Release-WASM.28 إلى Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

هذه بنى `Release-WASM.N` من CCK 4.0.0. أبرز تغيير فيها جاء في Release-WASM.32، حيث أُعيدت صياغة آلية الحفظ بالتسلسل.

## 4.0.0-Release-WASM.28

أول بنية نُشرت باسم `CCK_4.0.0_Release-WASM.28.unitypackage` (بلا بادئة `Preview.N`). لم يُذكر الفرع ولا معرّف البنية في الإعلان.

**إعلان المطوّر:** أصبحت الاستثناءات أسهل في الفهم. تُغلّف الآن كلها في `ScriptException`، الذي يقدّم ناتجًا أوضح من `ToString`. يعرض الناتج مسار الملف المصدري ورقم السطر والسطر الذي تسبّب في الاستثناء ومكدّس الاستدعاءات مع تفاصيل كل إطار:

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[مؤكّد]** تُظهر مقارنة `CCK_4.0.0_Preview.27-WASM.27.unitypackage` مع `CCK_4.0.0_Release-WASM.28.unitypackage` أن التغيير الفعلي الوحيد في شيفرة CCK يقع في `WasmBuildUtility`:

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

يحدّد CCK إصدار وحدة التشغيل الجديد فحسب. تعمل آلية تغليف الاستثناءات داخل وحدة WASM التي تُنزّل تلقائيًا إلى `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`. لذلك لن تجد تعريف `ScriptException` في شيفرة حزمة CCK.

كل الاختلافات الأخرى في قيم تجزئة المحتوى (نحو 194 ملفًا من ملفات `*Links` إلى جانب `RegisterLinks.TMPro`) ناتجة عن إعادة توليد ملفات الربط. تتطابق الشيفرة مع WASM.27 سطرًا بسطر، وتقتصر الفروق على البيانات الوصفية للملفات. لم تُضف أو تُحذف ملفات بين WASM.27 وWASM.28، إذ تضمّ كل حزمة 1135 مدخلًا.

**[لم يُذكر في الإعلان]** تغيّر اسم الحزمة من `CCK_4.0.0_Preview.27-WASM.27.unitypackage` إلى `CCK_4.0.0_Release-WASM.28.unitypackage`. هذه أول بنية في الأرشيف لا يحمل اسمها البادئة `Preview.N`.

## 4.0.0-Release-WASM.29

نشرها Exterrata في 2026-05-12 دون ذكر الفرع أو معرّف البنية.

**إعلان المطوّر:** أُصلح خلل كان يعطّل معالجة الاستثناءات في المشاريع التي تحتوي على قدر كبير من الشيفرة.

يستكمل هذا الإصلاح عمل `ScriptException` الذي ظهر في WASM.28، إذ كانت الوحدات الضيفة الكبيرة تتسبّب في تعطل آلية تغليف الاستثناءات الجديدة.

**[مؤكّد]** عند مقارنة `CCK_4.0.0_Release-WASM.28.unitypackage` مع `CCK_4.0.0_Release-WASM.29.unitypackage`، يظهر أن الملف الوحيد الذي تغيّر هو `WasmBuildUtility`:

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

لم يُعد توليد **أيّ** ملف من ملفات `*Links` هذه المرة. تتطابق الواجهات المربوطة مع WASM.28 بايتًا ببايت (مثلًا، بقيت قيمة تجزئة `AnimatorLinks` كما هي). أُضيف 0 ملف وحُذف 0 ملف. تضمّ كل حزمة 1135 مدخلًا. يقع الإصلاح بالكامل في وحدة التشغيل `0.0.67` التي يحدّد CCK استخدامها.

## 4.0.0-Release-WASM.30

نشرها Exterrata في 2026-05-12 (بعد نحو 3 ساعات من WASM.29) دون ذكر الفرع أو معرّف البنية.

**إعلان المطوّر:** أُصلحت مشكلات كثيرة كانت تعطل الأنواع الرياضية في Unity.

يتعلّق الإصلاح بأنواع `Unity.Mathematics` (مثل `float3` و`quaternion`) التي أُضيفت إلى الوحدة في Preview.16-WASM.19. ظهر خلل في تهيئة بيانات هذه الأنواع لنقلها بين الضيف والمضيف، وعالجته هذه البنية.

**[مؤكّد]** تُظهر مقارنة `CCK_4.0.0_Release-WASM.29.unitypackage` مع `CCK_4.0.0_Release-WASM.30.unitypackage` النمط نفسه الذي ظهر بين .28 و.29. الملف الوحيد الذي تغيّر هو `WasmBuildUtility`:

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

لم تُعد عملية البناء توليد ملفات الربط. أُضيف 0 ملف وحُذف 0 ملف، وبقي العدد 1135 مدخلًا. الإصلاح في وحدة التشغيل `0.0.68`.

**[ملاحظة]** تقتصر تغييرات WASM.28 و.29 و.30 على تحديث إصدار وحدة التشغيل من `0.0.66` إلى `0.0.67` ثم إلى `0.0.68`. التغيير الوظيفي الوحيد في شيفرة حزم CCK الثلاث هو السطر الذي يحدّد إصدار الوحدة. لذلك تبقى نسخة [الأنواع والأعضاء المربوطة](/wasm/api/bindings-surface/) الموسومة لـ WASM.28 دقيقة أيضًا في .29 و.30. ستجد أدناه أن WASM.31 أول بنية منذ .28 تغيّر الواجهات المربوطة فعليًا.

## 4.0.0-Release-WASM.31

نشرها NotAKid على الفرع `feature_wasm` بمعرّف البنية **23402374**.

**إعلان المطوّر:** أُضيف ربط الأنواع `UnityEngine.JointSpring` و`UnityEngine.WheelFrictionCurve` و`UnityEngine.WheelCollider`، إلى جانب السمة `UnityEngine.RequireComponent`. أُعيدت صياغة آلية إعادة توصيل أحداث Unity للتعامل مع الحالات التي تكون فيها الخاصية المستهدفة على مكوّن `Behaviour` نفسه. يظهر أثر هذا التغيير عمليًا عند استهداف `enabled`. أصبحت إعادة التوصيل تتخطّى عدة أحداث غير مدعومة، بعد أن كانت تتركها في حالة معطّلة.

**[مؤكّد]** تُظهر مقارنة `CCK_4.0.0_Release-WASM.30.unitypackage` مع `CCK_4.0.0_Release-WASM.31.unitypackage` إضافة **3 ملفات**:

| الملف | ملاحظات |
| --- | --- |
| `JointSpringLinks` | يُولّد تلقائيًا ويُسجّل عبر `JointSpringLink.BindFunctions` في `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | كُتب يدويًا ويتضمّن أيضًا ربط `WheelFrictionCurve`، لذلك لا يوجد ملف مستقل باسم `WheelFrictionCurve`. |
| `WheelHitLinksManual` | كُتب يدويًا، ويربط البنية التي تعيدها `WheelCollider.GetGroundHit`. لم يذكرها إعلان المطوّر، لكنها أُرفقت في البنية. |

أُضيف بذلك **4** أنواع مربوطة (`JointSpring` و`WheelCollider` و`WheelFrictionCurve` و`WheelHit`). ارتفع العدد في [الأنواع والأعضاء المربوطة](/wasm/api/bindings-surface/) من 285 إلى 289.

**التغييرات الفعلية في الشيفرة إلى جانب إعادة التوليد** شملت `WasmBuildProcessor` لإعادة توصيل الأحداث، و`BindingManager` و`TypeMap` و`WasmAccessManager` لتسجيل الأنواع الجديدة والسمة `RequireComponent` وإتاحة الوصول إليها، وكذلك `RegisterLinks.UnityEngine` و`RegisterLinks.CVR`. أُضيف أيضًا مكوّن CCK الجديد `ABI.CCK.Components.CVRWheelController` في `Assembly-CSharp.dll`، وهو يستخدم `WheelFrictionCurve`.

أُعيد توليد 126 ملفًا من ملفات `*Links` لأن إدراج أنواع جديدة يغيّر معرّفات الأنواع. حُذف 0 ملف وارتفع إجمالي عدد المدخلات من 1135 إلى 1138. انتقل إصدار وحدة التشغيل المحدّد من `0.0.68` إلى **`0.0.71`**، مع تخطّي الإصدارين الداخليين `0.0.69` و`0.0.70`.

**[ملاحظة]** رُبط النوعان `WheelCollider` و`WheelHit` بتعريفات وسيطة مكتوبة **يدويًا** (`*LinksManual`)، شأنها شأن `Debug` و`GameObject` و`GraphicsBuffer` و`Object`. يتعذّر على مولّد الشيفرة ربطهما تلقائيًا، إذ يحتوي WheelCollider على دوال ذات صيغ تحميل زائد أو معاملات `out` مثل `GetGroundHit(out WheelHit)`. السمة `RequireComponent` قابلة للاستخدام في التحقّق من المكوّنات المطلوبة أثناء البناء. وبما أنها سمة، لا تظهر في قائمة الأنواع المربوطة القابلة للاستدعاء.

## 4.0.0-Release-WASM.32

لم يُذكر `Build ID` في الإعلان، ولم يُحفظ نص الإعلان بحروفه. يستند هذا القسم إلى مقارنة الحزمة بحزمة WASM.31.

**التغييرات المرصودة** (القائمة الكاملة من مقارنة `CCK_4.0.0_Release-WASM.31.unitypackage` مع `CCK_4.0.0_Release-WASM.32.unitypackage`):

**ارتفع الإصدار الأساسي لـ CCK من `4.0.0` إلى `4.0.1`.** يظهر التغيير في `CVRCommon`:

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

حلّت الدالة `GetUnityPackageName(bool isWasm = false)` محلّ الخاصية القديمة `CCK_UNITYPACKAGE_NAME` التي كانت معرّفة على مستوى النوع. تضيف الدالة اللاحقة `_WASM` عند استدعائها من أدوات WASM، واللاحقة `.<PreviewNumber>` عندما يكون نوع الإصدار `Preview`. لذلك قد تحمل **البنية التجريبية التالية** اسم `CCK_WASM_4.0.1_Preview.1.unitypackage` بدلًا من الصيغة التاريخية `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. تحتفظ بنى `Release` الحالية باسم الملف `CCK_4.0.0_Release-WASM.<n>.unitypackage` لأن الشرط `ReleaseType == Release` يسلك مسار التسمية الذي لا يضيف رقم البنية التجريبية.

**أُعيدت كتابة `WasmSerializer`** لمراعاة طريقة Unity في مقارنة الكائنات بالقيمة الفارغة. تخضع الحقول من نوع كائن الآن للشيفرة الآتية:

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

(لاحظ `return` هنا، إذ تستبدلها WASM.33 أدناه بـ `continue`.) كان التطبيق السابق يحوّل النوع مباشرةً إلى `UnityEngine.Object` ويستخدم `obj == null`، ما سمح بمرور القيمة الخاصة التي يستخدمها Unity لتمثيل كائن أُتلف مع بقاء مرجعه غير فارغ عبر الحفظ بالتسلسل دون تنبيه.

**أُعيد تنظيم `WasmSerializedObject`** (تغيّر نحو 40 سطرًا). أصبحت المراجع تُغلّف. يظهر ذلك في التغيير التالي على معالج البناء.

**إعادة توجيه المراجع في `WasmBuildProcessor`.** أصبحت مصفوفة `serializedObject.references[i]` تعرض عناصر مغلّفة لها خاصية `.Value`. يوضّح المقتطف كيف تغيّرت إعادة توجيه المراجع:

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

أصبح التحويل إلى النوع الأعمّ `object`، ويُقرأ معرّف المثيل من `WasmBehaviour b` بعد التعرّف عليه، ويجري الإسناد عبر `.Value`. وعلى الشيفرة التي تقرأ الحقل لاحقًا، أي بيئة التشغيل التي تحمّل الكائن المحفوظ بالتسلسل، أن تقرأه أيضًا عبر الخاصية `.Value`.

**تصحيح اسم `CVRLineRendererHelper` في القائمة:**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

يصحّح هذا التغيير اسمًا نُسخ بالخطأ من `CVRLeg` في إصدار سابق.

حُدّثت مكتبة **`WasmSourceGenerator.dll`**. وهي ملف ثنائي يتعذّر إجراء مقارنة نصية له. يُرجّح أن التحديث يواكب تغليف المراجع عبر `.Value` وتغييرات آلية الحفظ بالتسلسل.

تختلف قيم تجزئة الملفات التالية، لكن محتواها متطابق سطرًا بسطر. تعود الفروق إلى إعادة التوليد دون تغيّر الشيفرة. الملفات هي `RegisterLinks.UnityEngine` و`RegisterLinks.CVR` و`TypeMap` و`WheelColliderLinksManual` و`WheelHitLinksManual` و`CVRParameterStream` و`CCK_CVRParameterStreamEditorEntries`.

انتقل إصدار وحدة التشغيل المحدّد من `0.0.71` إلى **`0.0.72`**، بزيادة إصدار واحد هذه المرّة. أُعيد توليد 127 ملفًا من ملفات `*Links`. أُضيف 0 ملف وحُذف 0 ملف، فبقي العدد 1138 مدخلًا.

**[ملاحظة]** بقيت الواجهات المربوطة كما كانت في WASM.31. لم تُضف أو تُحذف أيّ ملفات `*Links`، لذلك تظلّ صفحة [الأنواع والأعضاء المربوطة](/wasm/api/bindings-surface/) الموسومة لـ WASM.31 دقيقة (289 نوعًا).

## 4.0.0-Release-WASM.33

إصلاح عاجل لـ WASM.32. لم يُذكر `Build ID` في الإعلان، ولم يُحفظ نص الإعلان بحروفه.

**التغييرات المرصودة** (ملفان، بمقارنة سطرية):

**إصلاح خلل في `WasmSerializer` باستبدال `return` بـ `continue`.** استخدمت WASM.32 ‏`return` عند التعامل مع القيم الفارغة داخل الحلقات التي تحفظ عناصر المصفوفات والقوائم بالتسلسل:

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

مع `return`، كان أول عنصر فارغ في القائمة يوقف الحفظ بالتسلسل *بأكمله*، فلا تُكتب بقية العناصر ولا يظهر أي تنبيه. إذا احتوت بيانات الحفظ على مصفوفة فيها عنصر فارغ، كانت البيانات تنقطع عند ذلك العنصر. تتخطّى `continue` هذا العنصر وحده. **هذا أكثر تغييرات .32 و.33 وضوحًا للمستخدم.** إذا لاحظت فقدان بعض عناصر بيانات الحفظ بعد الترقية إلى .32، فهذا الخلل هو السبب.

**أصبح `WasmBuildProcessor` يحفظ كل مكوّنات التشغيل بالتسلسل مسبقًا ثم يسترجع النتائج.** كانت الشيفرة:

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

تُنفّذ عند معالجة كل هدف. أصبحت الآن:

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

يُحفظ كل مكوّن تشغيل بالتسلسل مرة واحدة بالضبط، ثم تُعاد الاستفادة من النتيجة. يمنع ذلك تكرار العمل وأي تفاوت بين الأهداف إذا تغيّرت النتيجة بتغيّر حالة آلية الحفظ بالتسلسل.

**[مؤكّد]** يظلّ إصدار وحدة التشغيل المحدّد **`0.0.72`**، إذ لم يتغيّر `WasmBuildUtility`. يقتصر إصلاح WASM.33 على محرّر CCK، ويمكنك الاستفادة منه مع بنية التشغيل الحالية.

**[ملاحظة]** بقيت الواجهات المربوطة كما كانت في WASM.31 و.32. تظلّ النسخة المؤرشفة من صفحة الأنواع والأعضاء المربوطة دقيقة.

## 4.0.0-Release-WASM.34

نشرها Exterrata في 2026-06-13 دون ذكر معرّف البنية.

**إعلان المطوّر:** أُصلح أخيرًا الحفظ بالتسلسل للنوع `UnityEngine.AnimationCurve`. يكسر هذا التغيير التوافق، لذا أعِد بناء كل محتوى WASM.

تغيّر ملفان.

**[مؤكّد]** **أصبح الحفظ بالتسلسل لمراجع `AnimationCurve` و`Gradient` يعمل بشكل صحيح.** أُضيفت إلى `WasmSerializedObject.ReferenceEntry` خانات مخصّصة تحمل السمة `[SerializeField]` للنوعين `AnimationCurve` و`Gradient`، مع قيمتين جديدتين من `ReferenceKind`. في السابق كانت تلك القيم تُسند إلى خانة الكائنات المُدارة الموسومة بـ `[SerializeReference]`، التي لا يحفظ Unity فيها هذين النوعين. يصف تعليق في الشيفرة ذلك بأنه حالة خاصة أخرى من حالات Unity. إذا ظهرت حقول منحنيات الحركة أو التدرّج في `WasmBehaviour` فارغة في وقت التشغيل، فهذا الإصلاح يعالج المشكلة.

انتقل إصدار وحدة التشغيل المحدّد من `0.0.72` إلى **`0.0.73`**.
