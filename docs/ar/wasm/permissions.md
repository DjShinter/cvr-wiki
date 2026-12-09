---
title: الأذونات والتحكّم في الوصول
description: آلية التحكّم في وصول نصوص WASM في ChilloutVR، من اختيار أداة الربط بحسب نوع المحتوى إلى التحقّق من سياق المالك وسياق النطاق عند كل ربط.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "12ac8b74d05c"
---

يتحدّد ما يستطيع نص WASM الوصول إليه على مستويين. ففي المستوى الأول يحدّد نوع المحتوى أداة الربط، فلا تتوفّر الواجهات المخصّصة للعوالم في العناصر القابلة للاستدعاء أو الأفاتارات. وفي المستوى الثاني، يقارن `WasmAccessManager.CheckAccess` سياق مالك النص البرمجي ونطاق الكائن المستهدف بالأقنعة المحدّدة في شيفرة كل ربط، ويطرح `WasmAccessDeniedException` إذا لم يُجِز القناع المقابل السياق أو النطاق.

## أداة الربط في المستوى الأول [#layer-1-the-linker]

منذ CCK 4.0.2 Preview.3، لم يعد النظام يتحقّق من سياق الكائن وقت التشغيل. فعند إنشاء مثيل، تُستخدم أداة ربط العوالم للعالم، وأداة ربط العناصر القابلة للاستدعاء للعنصر أو الأفاتار، كما توضّح صفحة [البنية](architecture.md#two-linkers-world-and-prop). ولا تتضمّن أداة ربط العناصر القابلة للاستدعاء تعريفات الواجهات المخصّصة للعوالم، مثل `Object.Instantiate` أو `FileStorage.WriteFile` أو `RenderSettings.fog = ...`. وعند التحميل يحلّ تنفيذ صوري فارغ محلّ الاستيراد، لذا تعيد العملية قيمة افتراضية من غير طرح استثناء إذا استُدعيت من عنصر قابل للاستدعاء أو أفاتار، وقد يصعب تبيّن السبب عند مصادفة هذا السلوك لأول مرة.

| المحتوى | الرابط | هل تتوفّر واجهات العوالم؟ |
| --- | --- | --- |
| عالم | رابط العوالم | نعم |
| عنصر قابل للاستدعاء | رابط العناصر القابلة للاستدعاء | لا |
| شخصية افتراضية | رابط العناصر القابلة للاستدعاء | لا |

يمكن اختيار مسار الشيفرة وقت التصريف بحسب نوع المحتوى باستخدام رموز المعالج المسبق `CVR_SCRIPTING_CONTEXT_WORLD` و`CVR_SCRIPTING_CONTEXT_PROP` و`CVR_SCRIPTING_CONTEXT_AVATAR`. وترد طريقة استخدامها في صفحة [كتابة النصوص البرمجية](authoring.md#compile-defines).

## سياق النص البرمجي في المستوى الثاني [#layer-2-the-script-context]

يحدّد `CVRScriptContext` تصنيف الآلة الافتراضية استنادًا إلى مكوّن `ICleanableContent` على جذر المحتوى.

| مكوّن الجذر | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` استدعاه اللاعب المحلي | `Prop` | `Self` |
| `CVRSpawnable` استدعاه لاعب آخر | `Prop` | `Other` |
| أي مكوّن آخر، بما في ذلك `CVRAvatar` | `None` | `None` |

تُمثَّل هذه السياقات بالتعداد `CVRScriptObjectContext` والتعدادات النظيرة له، وترد نسخة CCK من هذا التعداد باسم `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

لم تعد `Avatar` قيمةً ضمن التعداد `CVRScriptObjectContext`، وما زال سياق الكائن هو الذي يحدّد ميزانية الحوسبة، كما توضّح صفحة [الحدود](limits.md#compute-budget).

:::caution[نصوص الأفاتارات في نسخة اللعبة الحالية]
يُسنَد إلى جذر الأفاتار سياق المالك `None`، ولا يقبل أيٌّ من أقنعة المالك القيمة `None`، حتى القناع `Any`. لذلك يفشل أي ربط يستدعي `CheckAccess` عند استخدامه في نصوص الأفاتارات على فرع public-scripting بتاريخ 2026-12-08 (النسخة 27217775). وتظلّ النصوص قادرة على استدعاء الواجهات المربوطة التي تتخطّى التحقّق، ومنها معظم دوال القراءة في CVR، مثل `Player.GetAllPlayers` و`Avatar.GetWearer`، فضلًا عن استدعاءات الاتصال عبر الشبكة. في المقابل، تطرح الواجهات التي يُنشأ ربطها مع Unity آليًا، حتى عند قراءة خاصية بسيطة مثل `Transform.position`، الاستثناء `WasmAccessDeniedException`. ولأن وضع الاختبار في محرّر CCK يستخدم دائمًا `Self` و`Any`، فلا يظهر هذا السلوك إلا عند الاختبار في عميل اللعبة.
:::

## نطاق الكائن المستهدف [#scope-of-a-target-object]

عندما يغلّف المضيف كائنًا ويمنحه مرجعًا، يسجّل `WasmAccessManager.GetWrappedObjectScope` نطاق الكائن وفق أول قاعدة تنطبق عليه.

1. إذا كان الكائن جزءًا من أصل من نوع Prefab، يُسجَّل نطاقه على أنه `None`، وهي قيمة لا يقبلها أي قناع.
2. إذا صنّف `ContentTools.IsInternalObject` الكائن على أنه داخلي في CVR، يُسنَد إليه النطاق `ExternalContent`.
3. إذا كانت الآلة الافتراضية تخصّ عنصرًا قابلًا للاستدعاء وكان الكائن من الكائنات المتفرّعة من جذر العنصر، يُسنَد إليه النطاق `Self`.
4. إذا كانت الآلة الافتراضية تخصّ عالمًا وكان الكائن ضمن مشهد العالم (أي خارج `DontDestroyOnLoad`)، يُسنَد إليه النطاق `Self`.
5. في سائر الحالات، يُسنَد النطاق `ExternalContent`، كما في حالة اللاعبين الآخرين والأفاتارات والعناصر القابلة للاستدعاء.

يسند المضيف دائمًا النطاق `Self` إلى مراجع مكوّنات التشغيل التي يمرّرها إلى النص البرمجي. وتظهر القيمة `GameInternal` في التعداد ورسائل الخطأ، مع أن أيًّا من مسارات التنفيذ في هذه النسخة لا يسندها إلى كائن.

يمكن للنص البرمجي معرفة نطاق كائن باستدعاء `WasmUtils.GetScopeContext(obj)` ومعرفة سياق مالكه هو باستدعاء `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

يرد تعريف دالة التحقّق في `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

تفحص الدالة نطاق الكائن أولًا، فإذا كانت نتيجة `scopeContextMask & targetScopeContext` صفرًا طرحت استثناءً. ثم تفحص سياق المالك وتطرح استثناءً إذا كانت نتيجة `ownerContextMask & OwnerContext` صفرًا. ومن رسائل فشل التحقّق من النطاق `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`، ومن رسائل فشل التحقّق من سياق المالك `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

يستدعي الربط دالة التحقّق عبر `WasmBindingUtils.CheckAccess`، ويلتقط أي استثناء تطرحه ليمرّره إلى الوحدة الضيفة باستخدام `WasmBindingUtils.RaiseException`. وبذلك يمكن للنص البرمجي معالجته باستخدام `try` و`catch`، فيما يسجّل المضيف كل استثناء يمرّره بوصفه خطأً.

## أمثلة تطبيقية [#worked-examples]

### Transform.position [#transformposition]

يخصّص `TransformLinks` لكلٍّ من دالتَي قراءة الموضع وضبطه قناع نطاق مختلفًا.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

يستطيع النص البرمجي قراءة موضع أي مكوّن Transform يتوفّر له مرجع إليه، باستثناء مكوّنات Transform التابعة لأصول Prefab. أمّا تغيير الموضع فلا يُسمح به إلا لمكوّنات Transform داخل المحتوى الذي ينتمي إليه النص.

### Prop.Destroy [#propdestroy]

يشترط `PropBindings` سياق المالك `Self` ويقبل أي نطاق، لذا يكون الاستدعاء متاحًا لنصوص العوالم (سياق المالك `Any`) ولنص العنصر القابل للاستدعاء عندما يعمل على عميل اللاعب الذي استدعاه. ويُرفض الاستدعاء من نسخ العنصر لدى بقية العملاء.

### LocalPlayer.Respawn [#localplayerrespawn]

يجري `LocalPlayerBindings` التحقّق باستخدام `(Any, Any, Any)`، ولأن الدالة متاحة في أداتَي الربط، فيمكن لنصوص العوالم والعناصر القابلة للاستدعاء إعادة إظهار اللاعب المحلي.

## قواعد الوصول العامة [#rules-of-thumb]

تسري القواعد الواردة في الجدول على معظم الواجهات المربوطة آليًا، وقد تختلف القاعدة في بعض عمليات الربط.

| نوع الاستدعاء | المالك | النطاق |
| --- | --- | --- |
| دوال قراءة خصائص المثيل | `Any` | `Self` أو `ExternalContent` |
| دوال ضبط خصائص المثيل ودوال تعديله | `Any` | `Self` |
| المعاملات التي تستقبل كائنات مغلّفة | `Any` | تُفحص عادةً بالقناع نفسه المستخدم للكائن المستهدف |
| الدوال المساعدة على مستوى نوع القيمة (`Vector3` و`Mathf` و`Quaternion`) | بلا تحقّق | بلا تحقّق، فالدوال تعمل داخل الضيف |
| دوال القراءة في CVR (`Player` و`Avatar` و`Prop` و`Portal` و`Networking`) | بلا تحقّق في الغالب | بلا تحقّق في الغالب |
| دوال التعديل في CVR (`Portal.SetPosition` و`Prop.SetCollisionExcludeLayers` و`LocalPlayer.CharacterController.*`) | `Any`، أو `Self` في حالة `Prop.Destroy` | `Any` أو نطاق الكائن المستهدف |

تتاح القراءة عمومًا، ويقتصر التعديل على المحتوى الذي ينتمي إليه النص البرمجي. وعند فشل الاستدعاء، يساعد ما يظهر من أعراض في تحديد التحقّق الذي منعه.

| العرض | السبب والحل |
| --- | --- |
| "requires Self scope" | حاولت الوصول إلى كائن خارج جذر محتواك. استخدم مرجعًا إلى كائن تابع لجذرك. |
| "requires Self owner context" | الاستدعاء يعمل فقط على عميل مالك المحتوى. تحقّق أولًا باستخدام `WasmUtils.GetOwnerContext()`. |
| لا يظهر استثناء ولا يحدث شيء | الدالة مخصّصة للعوالم، وأنت تستدعيها من عنصر قابل للاستدعاء أو شخصية افتراضية. |

## المصدر [#source]

| النوع | الدور |
| --- | --- |
| `CVRScriptContext` | يحدّد سياقي الكائن والمالك من مكوّن الجذر. |
| `WasmAccessManager` | جدول المراجع، و`GetWrappedObjectScope`، و`CheckAccess`. |
| `WasmBindingUtils` | دالة تغليف `CheckAccess`، و`RaiseException`، وأسماء النطاقات وسياقات المالك. |
| `WasmAccessDeniedException` | نوع الاستثناء. |
| `WasmScripting.CVRScriptContext` | نسخة CCK، وفيها القيمتان البديلتان `Self` و`Any` في المحرّر فقط. |

## صفحات ذات صلة [#related]

تشرح صفحة [أذونات العالم](world-permissions.md) الإمكانات التي تشترط موافقة المستخدم إلى جانب عمليات التحقّق المذكورة هنا، وتوضّح صفحة [البنية](architecture.md) توزيع الواجهات بين أداتَي الربط، وتبيّن صفحة [دوال مضيف CVR](api/cvr-bindings.md) الأقنعة التي تستخدمها كل دالة.
