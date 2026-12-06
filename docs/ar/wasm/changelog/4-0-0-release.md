---
title: نسخ الإصدار 4.0.0
description: نسخ CCK الداعمة لـ WASM، من 4.0.0 Release-WASM.28 إلى Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

يجمع هذا السجلّ نسخ `Release-WASM.N` من CCK 4.0.0، وأبرز تغييراتها إعادة تصميم آلية التسلسل في Release-WASM.32.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

هذه أول نسخة نُشرت باسم `CCK_4.0.0_Release-WASM.28.unitypackage`، من دون البادئة `Preview.N`. ولم يذكر الإعلان الفرع أو معرّف النسخة.

**إعلان المطوّر.** قد تصبح رسائل الاستثناءات أسهل فهمًا بعدما صار النظام يغلّفها جميعًا في `ScriptException`، الذي يقدّم تمثيلًا نصيًا أوضح عبر `ToString`. يتضمّن الناتج مسار الملف المصدري ورقم السطر الذي تسبّب في الاستثناء ونصّه، إلى جانب تتبّع مكدّس الاستدعاءات بتفاصيل كل إطار، كما في المثال الآتي.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[مؤكّد]** تبيّن مقارنة `CCK_4.0.0_Preview.27-WASM.27.unitypackage` و`CCK_4.0.0_Release-WASM.28.unitypackage` أن التغيير الوحيد ذي الأثر في شيفرة CCK يقتصر على السطر الآتي في `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

يقتصر دور CCK على تحديد الإصدار الجديد من وحدة التشغيل. فتغليف الاستثناءات يتمّ داخل وحدة WASM التي تُنزَّل تلقائيًا إلى `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`، ولهذا لا يظهر `ScriptException` في شيفرة حزمة CCK.

ترجع بقية الفروق في قيم تجزئة المحتوى إلى إعادة توليد ملفات الربط، وتشمل نحو 194 ملفًا من ملفات `*Links` إلى جانب `RegisterLinks.TMPro`. ومحتوى هذه الملفات مطابق لمحتواها في WASM.27 سطرًا بسطر، إذ اقتصر التغيير على بياناتها الوصفية. وبقي عدد المدخلات 1135 في كلتا الحزمتين، من دون إضافة ملفات أو حذفها.

**[لم يُذكر في الإعلان]** تغيّرت تسمية الحزمة من `CCK_4.0.0_Preview.27-WASM.27.unitypackage` إلى `CCK_4.0.0_Release-WASM.28.unitypackage`، فأصبحت هذه أول نسخة في الأرشيف يخلو اسمها من البادئة `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

نشر Exterrata هذه النسخة في 2026-05-12 من دون ذكر الفرع أو معرّف النسخة.

**إعلان المطوّر.** صارت معالجة الاستثناءات تعمل في المشاريع التي تحتوي على قدر كبير من الشيفرة.

يستكمل التغيير العمل على `ScriptException` الذي ظهر في WASM.28، فقد كانت الوحدات الضيفة الكبيرة تتسبّب في تعطّل آلية تغليف الاستثناءات الجديدة.

**[مؤكّد]** تكشف مقارنة `CCK_4.0.0_Release-WASM.28.unitypackage` و`CCK_4.0.0_Release-WASM.29.unitypackage` أن التغيير اقتصر على ملف `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

لم يُعَد توليد **أيّ ملف** من ملفات `*Links` هذه المرّة، فتطابقت تعريفات الربط مع WASM.28 بايتًا ببايت، وظلّت قيمة تجزئة `AnimatorLinks` مثلًا على حالها. وبقي عدد المدخلات 1135 في كلتا الحزمتين من دون إضافة ملفات أو حذفها، لأن الإصلاح كلّه في وحدة التشغيل `0.0.67` التي حدّد CCK استخدامها.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

نشر Exterrata هذه النسخة في 2026-05-12، بعد نحو ثلاث ساعات من WASM.29، من دون ذكر الفرع أو معرّف النسخة.

**إعلان المطوّر.** عولجت مشكلات عديدة في عمل الأنواع الرياضية في Unity.

يتناول الإصلاح أنواع `Unity.Mathematics`، مثل `float3` و`quaternion`، التي أُضيفت إلى الوحدة في Preview.16-WASM.19، إذ طرأ خلل على تهيئة بياناتها للنقل بين البيئة الضيفة والمضيف.

**[مؤكّد]** عند مقارنة `CCK_4.0.0_Release-WASM.29.unitypackage` و`CCK_4.0.0_Release-WASM.30.unitypackage`، يتبيّن أن الفرق يماثل ما حدث عند الانتقال من .28 إلى .29، إذ يقتصر التغيير على ملف `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

لم يُعَد توليد ملفات الربط ولم يُضف أو يُحذف أيّ ملف، فظلّ عدد المدخلات 1135. ويقع الإصلاح في وحدة التشغيل `0.0.68`.

**[ملاحظة]** اقتصر التغيير في WASM.28 و.29 و.30 على تحديث وحدة التشغيل من `0.0.66` إلى `0.0.67` ثم `0.0.68`. وبما أن التغيير الوحيد المؤثّر في شيفرة حزم CCK الثلاث هو السطر الذي يحدّد إصدار الوحدة، تظلّ نسخة صفحة [الأنواع والأعضاء المربوطة](/wasm/api/bindings-surface/) الموسومة لـ WASM.28 دقيقة في .29 و.30 أيضًا. أما WASM.31، فهي أول نسخة منذ .28 تتغيّر فيها الواجهات المربوطة.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

نشر NotAKid هذه النسخة على فرع `feature_wasm` بمعرّف النسخة **23402374**.

**إعلان المطوّر.** شملت الإضافات ربط الأنواع `UnityEngine.JointSpring` و`UnityEngine.WheelFrictionCurve` و`UnityEngine.WheelCollider` والسمة `UnityEngine.RequireComponent`. وعُدّلت آلية إعادة توصيل أحداث Unity لتتعامل مع الحالات التي تكون فيها الخاصية المستهدفة على مكوّن `Behaviour` نفسه، وهو تغيير يهمّ عمليًا عند استهداف `enabled`. وصارت عدة أحداث غير مدعومة تمرّ بلا أثر بعدما كانت تتعطّل عند إعادة توصيلها.

**[مؤكّد]** يتبيّن من مقارنة `CCK_4.0.0_Release-WASM.30.unitypackage` و`CCK_4.0.0_Release-WASM.31.unitypackage` أن الحزمة تضمّ **ثلاثة ملفات إضافية**.

| الملف | ملاحظات |
| --- | --- |
| `JointSpringLinks` | يُولّد تلقائيًا ويُسجّل عبر `JointSpringLink.BindFunctions` في `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | كُتب يدويًا ويتضمّن أيضًا ربط `WheelFrictionCurve`، لذلك لا يوجد ملف مستقل باسم `WheelFrictionCurve`. |
| `WheelHitLinksManual` | كُتب يدويًا، ويربط البنية التي تعيدها `WheelCollider.GetGroundHit`. لم يذكرها إعلان المطوّر، لكنها أُرفقت في البنية. |

أضافت الملفات الثلاثة **أربعة أنواع** إلى الواجهات المربوطة، هي `JointSpring` و`WheelCollider` و`WheelFrictionCurve` و`WheelHit`، فارتفع العدد من 285 إلى 289 في صفحة [الأنواع والأعضاء المربوطة](/wasm/api/bindings-surface/).

**تغييرات الشيفرة المصاحبة لإعادة التوليد.** عُدّل `WasmBuildProcessor` لإعادة توصيل الأحداث، وطالت التعديلات `BindingManager` و`TypeMap` و`WasmAccessManager` لتسجيل الأنواع الجديدة والسمة `RequireComponent` وإتاحة الوصول إليها. وشملت التغييرات `RegisterLinks.UnityEngine` و`RegisterLinks.CVR`، إلى جانب إضافة مكوّن CCK جديد هو `ABI.CCK.Components.CVRWheelController` في `Assembly-CSharp.dll`، ويستخدم `WheelFrictionCurve`.

غيّر إدراج الأنواع الجديدة معرّفات الأنواع، لذا أعادت أداة الربط توليد 126 ملفًا من ملفات `*Links`. وارتفع إجمالي المدخلات من 1135 إلى 1138 من دون حذف أيّ ملف. وانتقل إصدار وحدة التشغيل المحدّد للبناء من `0.0.68` إلى **`0.0.71`**، بعد تجاوز الإصدارين الداخليين `0.0.69` و`0.0.70`.

**[ملاحظة]** جرى ربط النوعين `WheelCollider` و`WheelHit` بتعريفات وسيطة مكتوبة **يدويًا** (`*LinksManual`)، كما في `Debug` و`GameObject` و`GraphicsBuffer` و`Object`. ويتعذّر على مولّد الشيفرة ربطهما تلقائيًا، ففي WheelCollider دوال لها صيغ تحميل زائد أو معاملات `out`، مثل `GetGroundHit(out WheelHit)`. أما `RequireComponent` فسمة تقع خارج قائمة الأنواع القابلة للاستدعاء، ومع ذلك صارت عملية البناء تتعرّف عليها عند التحقّق من وجود المكوّنات المطلوبة.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

لم يذكر الإعلان `Build ID`، ولم تُحفَظ صياغته الأصلية. ويستند وصف هذه النسخة إلى الفروق بين حزمتها وحزمة WASM.31.

**التغييرات المرصودة** في المقارنة الكاملة بين `CCK_4.0.0_Release-WASM.31.unitypackage` و`CCK_4.0.0_Release-WASM.32.unitypackage`.

**تحديث الإصدار الأساسي لـ CCK من `4.0.0` إلى `4.0.1`.** يظهر التغيير الآتي في `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

حلّت الدالة `GetUnityPackageName(bool isWasm = false)` محلّ الخاصية الساكنة القديمة `CCK_UNITYPACKAGE_NAME`. وتضيف الدالة اللاحقة `_WASM` عند استدعائها من أدوات WASM، واللاحقة `.<PreviewNumber>` إذا كان نوع الإصدار `Preview`. ولذلك قد تحمل **النسخة التجريبية التالية** الاسم `CCK_WASM_4.0.1_Preview.1.unitypackage` عوضًا عن الصيغة السابقة `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. وتحتفظ نسخ `Release` الحالية بصيغة الاسم `CCK_4.0.0_Release-WASM.<n>.unitypackage`، لأن تحقق الشرط `ReleaseType == Release` يستبعد رقم النسخة التجريبية من الاسم.

**إعادة كتابة `WasmSerializer`.** تراعي الآلية الجديدة طريقة Unity في مقارنة الكائنات بالقيمة الفارغة، وتعالج الحقول من نوع كائن على النحو الآتي.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

تستبدل WASM.33 أدناه `return` في هذا المقتطف بـ `continue`. وكانت الآلية السابقة تحوّل قيمة الحقل مباشرةً إلى النوع `UnityEngine.Object` وتستخدم المقارنة `obj == null`، فكانت القيمة الخاصة التي تمثّل بها Unity كائنًا أُتلف مع بقاء مرجعه غير فارغ تمرّ عبر التسلسل من دون تنبيه.

**إعادة تنظيم `WasmSerializedObject`.** تغيّر نحو 40 سطرًا، وصارت المراجع تُخزَّن في عناصر مغلّفة، كما يظهر في تعديل معالج البناء الآتي.

**إعادة توجيه المراجع في `WasmBuildProcessor`.** صار `serializedObject.references[i]` يشير إلى عنصر مغلّف له خاصية `.Value`، فتغيّرت طريقة إعادة توجيه المراجع على النحو الآتي.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

تُقرأ القيمة الآن بالنوع الأعمّ `object`، ويُؤخذ معرّف المثيل من `WasmBehaviour b` بعد التحقّق من نوعه، ويجري الإسناد عبر `.Value`. وعند تحميل الكائن المتسلسل لاحقًا، تقرأ بيئة التشغيل المرجع من خلال الخاصية `.Value` أيضًا.

**تصحيح اسم المكوّن `CVRLineRendererHelper` في القائمة**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

كان اسم القائمة قد نُسخ سهوًا من `CVRLeg` في إصدار سابق، وصُحّح في هذه النسخة.

حُدّثت مكتبة **`WasmSourceGenerator.dll`**، ويُرجَّح أن التحديث يواكب تغليف المراجع عبر `.Value` وتغييرات آلية التسلسل. ويتعذّر التحقّق من ذلك بمقارنة نصية لأن المكتبة ملف ثنائي.

تطابقت الملفات `RegisterLinks.UnityEngine` و`RegisterLinks.CVR` و`TypeMap` و`WheelColliderLinksManual` و`WheelHitLinksManual` و`CVRParameterStream` و`CCK_CVRParameterStreamEditorEntries` سطرًا بسطر، إذ نتج اختلاف قيم تجزئتها عن إعادة توليدها من دون تغيير في الشيفرة.

ارتفع إصدار وحدة التشغيل المحدّد للبناء من `0.0.71` إلى **`0.0.72`**، بفارق إصدار واحد هذه المرّة. وأُعيد توليد 127 ملفًا من ملفات `*Links`، وبقي عدد المدخلات 1138 من دون إضافة ملفات أو حذفها.

**[ملاحظة]** ظلّت الواجهات المربوطة على حالها منذ WASM.31، إذ لم يُضف أو يُحذف أيّ ملف من ملفات `*Links`. لذا تظلّ نسخة صفحة [الأنواع والأعضاء المربوطة](/wasm/api/bindings-surface/) الموسومة لـ WASM.31 دقيقة، وفيها 289 نوعًا.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

صدرت هذه النسخة إصلاحًا عاجلًا لـ WASM.32. ولم يُذكر `Build ID` في الإعلان، كما لم تُحفَظ صياغته الأصلية.

**التغييرات المرصودة** عند مقارنة الملفين سطرًا بسطر.

**إصلاح خلل في `WasmSerializer` باستبدال `return` بـ `continue`.** كانت WASM.32 تعالج القيم الفارغة باستخدام `return` داخل الحلقات التي تسلسل عناصر المصفوفات والقوائم، كما في المقتطف الآتي.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

مع `return`، كان أول عنصر فارغ في القائمة يوقف التسلسل *بأكمله*، فتسقط العناصر التالية من دون أيّ تنبيه. لذلك كانت بيانات الحفظ تُقتطَع عند أول عنصر فارغ في المصفوفة. أما `continue` فتتخطّى هذا العنصر وحده. **وهذا أكثر تغييرات .32 و.33 وضوحًا للمستخدم**، إذ يعالج سبب فقدان بعض عناصر بيانات الحفظ بعد الترقية إلى .32.

**تسلسل جميع مكوّنات التشغيل مسبقًا في `WasmBuildProcessor` ثم استرجاع النتائج.** كان الاستدعاء المباشر لدالة التسلسل يجري على النحو الآتي.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

كان هذا الاستدعاء يتكرّر عند معالجة كل هدف. وصار المعالج يجمع النتائج مسبقًا على النحو الآتي.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

يجري تسلسل كل مكوّن تشغيل مرة واحدة فقط، ثم تُستخدم النتيجة مجدّدًا. ويمنع ذلك تكرار العمل، ويضمن اتّساق النتائج بين الأهداف حتى لو أعطت آلية التسلسل نتائج مختلفة باختلاف حالتها.

**[مؤكّد]** بقي الإصدار المحدّد لوحدة التشغيل **`0.0.72`** لأن `WasmBuildUtility` لم يتغيّر. ويقتصر إصلاح WASM.33 على محرّر CCK، لذا يعمل مع نسخة التشغيل الحالية.

**[ملاحظة]** ظلّت الواجهات المربوطة كما كانت في WASM.31 و.32، ولذلك تظلّ النسخة المؤرشفة من صفحة الأنواع والأعضاء المربوطة دقيقة.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

نشر Exterrata النسخة في 2026-06-13 من دون ذكر معرّفها.

**إعلان المطوّر.** يعمل تسلسل `UnityEngine.AnimationCurve` كما ينبغي هذه المرّة. ويكسر هذا التغيير التوافق، لذا يلزم إعادة بناء كل محتوى WASM.

شمل التغيير ملفّين.

**[مؤكّد]** **أصبح تسلسل مراجع `AnimationCurve` و`Gradient` يعمل كما ينبغي.** يضمّ `WasmSerializedObject.ReferenceEntry` الآن خانات تحمل السمة `[SerializeField]` ومخصّصة للنوعين `AnimationCurve` و`Gradient`، إلى جانب قيمتين جديدتين من `ReferenceKind`. وكانت هذه القيم تذهب سابقًا إلى خانة الكائنات المُدارة الموسومة بـ `[SerializeReference]`، التي لا تخزّن فيها Unity قيمًا من هذين النوعين، وهو ما يصفه تعليق في الشيفرة بأنه مثال آخر على حالات Unity الخاصة. ويعالج الإصلاح ظهور حقول منحنيات الحركة أو التدرّج في `WasmBehaviour` فارغةً وقت التشغيل.

انتقل الإصدار المحدّد لوحدة التشغيل من `0.0.72` إلى **`0.0.73`**.
