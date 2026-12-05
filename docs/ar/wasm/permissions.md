---
title: الأذونات والتحكّم في الوصول
description: كيف يحدّد CVR ما يمكن لنص WASM الوصول إليه باستخدام رابط العوالم أو رابط العناصر القابلة للاستدعاء، وسياق المالك وسياق النطاق، والتحقّق من صلاحية الوصول في كل ربط.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

يتحدّد ما يمكن لنص WASM الوصول إليه على مستويين. يحدّد نوع المحتوى الرابط المستخدم أولًا، ولذلك تغيب واجهات العوالم كليًا عن العناصر القابلة للاستدعاء والشخصيات الافتراضية. ثم يقارن `WasmAccessManager.CheckAccess` داخل كل ربط سياق مالك النص البرمجي ونطاق الكائن المستهدف بأقنعة مكتوبة مباشرةً في شيفرة الربط، ويطرح `WasmAccessDeniedException` إذا لم تتطابق.

## المستوى 1: الرابط

منذ CCK 4.0.2 Preview.3، توقّف التحقّق من سياق الكائن وقت التشغيل. تُنشأ مثيلات العوالم باستخدام رابط العوالم، ومثيلات العناصر القابلة للاستدعاء والشخصيات الافتراضية باستخدام رابط العناصر القابلة للاستدعاء (انظر [البنية](architecture.md#two-linkers-world-and-prop)). يغيب عن رابط العناصر القابلة للاستدعاء تعريف ما يقتصر على العوالم، مثل `Object.Instantiate` أو `FileStorage.WriteFile` أو `RenderSettings.fog = ...`. يضع الرابط تنفيذًا صوريًا فارغًا مكان الاستيراد عند التحميل. لذلك إذا استدعيت إحدى هذه الواجهات من عنصر قابل للاستدعاء أو شخصية افتراضية، فستحصل على قيمة افتراضية دون استثناء، وقد يصعب عليك معرفة السبب عند أول اختبار.

| المحتوى | الرابط | هل تتوفّر واجهات العوالم؟ |
| --- | --- | --- |
| عالم | رابط العوالم | نعم |
| عنصر قابل للاستدعاء | رابط العناصر القابلة للاستدعاء | لا |
| شخصية افتراضية | رابط العناصر القابلة للاستدعاء | لا |

لاختيار الشيفرة بحسب نوع المحتوى وقت التصريف، استخدم رموز التصريف `CVR_SCRIPTING_CONTEXT_WORLD` و`CVR_SCRIPTING_CONTEXT_PROP` و`CVR_SCRIPTING_CONTEXT_AVATAR` (انظر [كتابة النصوص البرمجية](authoring.md#compile-defines)).

## المستوى 2: سياق النص البرمجي

يصنّف `CVRScriptContext` الآلة الافتراضية بحسب مكوّن `ICleanableContent` في الجذر.

| مكوّن الجذر | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` استدعاه اللاعب المحلي | `Prop` | `Self` |
| `CVRSpawnable` استدعاه لاعب آخر | `Prop` | `Other` |
| أي مكوّن آخر، بما في ذلك `CVRAvatar` | `None` | `None` |

تستخدم هذه السياقات التعداد `CVRScriptObjectContext` والتعدادات المرتبطة به. تجد نسخة CCK منه في `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

لم تعد `Avatar` من قيم `CVRScriptObjectContext`. ولا يزال سياق الكائن هو ما يحدّد ميزانية الحوسبة (انظر [الحدود](limits.md#compute-budget)).

:::caution[نصوص الشخصيات الافتراضية في هذه البنية]
يأخذ جذر الشخصية الافتراضية سياق المالك `None`، ولا يطابق أي قناع للمالك القيمة `None`، حتى القناع `Any`. لذلك تفشل جميع عمليات الربط التي تستدعي `CheckAccess` عند استخدامها من نصوص الشخصيات الافتراضية في بنية اللعبة public-scripting بتاريخ 2026-11-28 (البنية 27001621). لا يزال بإمكانك في تلك النصوص استخدام عمليات الربط التي تتخطّى التحقّق، ومنها معظم دوال القراءة في CVR مثل `Player.GetAllPlayers` و`Avatar.GetWearer`، وكذلك استدعاءات الاتصال عبر الشبكة. وعند استخدام واجهات Unity المربوطة آليًا، حتى لقراءة خاصية بسيطة مثل `Transform.position`، يُطرح الاستثناء `WasmAccessDeniedException`. يستخدم وضع الاختبار في محرّر CCK دائمًا `Self` و`Any`، لذلك لن يظهر هذا السلوك إلا عند الاختبار في العميل.
:::

## نطاق الكائن المستهدف

عندما يغلّف المضيف كائنًا في مرجع، يسجّل `WasmAccessManager.GetWrappedObjectScope` نطاقه باستخدام أول قاعدة تنطبق عليه.

1. إذا كان جزءًا من أصل من نوع Prefab، فنطاقه `None`، ولا يقبله أي قناع.
2. إذا كان كائنًا داخليًا في CVR بحسب `ContentTools.IsInternalObject`، فنطاقه `ExternalContent`.
3. إذا كانت الآلة الافتراضية تخصّ عنصرًا قابلًا للاستدعاء وكان الكائن تابعًا لجذر العنصر، فنطاقه `Self`.
4. إذا كانت الآلة الافتراضية تخصّ عالمًا وكان الكائن في مشهد العالم (خارج `DontDestroyOnLoad`)، فنطاقه `Self`.
5. ما عدا ذلك نطاقه `ExternalContent`، مثل اللاعبين الآخرين والشخصيات الافتراضية والعناصر القابلة للاستدعاء.

تُغلّف مراجع مكوّنات التشغيل التي يتلقّاها نصّك البرمجي دائمًا بنطاق `Self`. وتظهر `GameInternal` في التعداد ورسائل الخطأ، لكن لا يسندها أي مسار تنفيذ في هذه البنية.

استخدم `WasmUtils.GetScopeContext(obj)` لمعرفة نطاق الكائن من النص البرمجي، و`WasmUtils.GetOwnerContext()` لمعرفة سياق مالك النص نفسه.

## CheckAccess

تجد دالة التحقّق في `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

تتحقّق الدالة من النطاق أولًا وتطرح استثناءً إذا كانت نتيجة `scopeContextMask & targetScopeContext` صفرًا، ثم تتحقّق من المالك وتطرح استثناءً إذا كانت نتيجة `ownerContextMask & OwnerContext` صفرًا. قد تظهر رسالة مثل `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` عند فشل التحقّق من النطاق، أو `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` عند فشل التحقّق من المالك.

تستدعي عمليات الربط هذه الدالة عبر `WasmBindingUtils.CheckAccess`. تلتقط عملية الربط الاستثناء وتمرّره إلى الضيف باستخدام `WasmBindingUtils.RaiseException`، لذلك يمكنك معالجته باستخدام `try` و`catch`. ويسجّل المضيف كل استثناء يمرّره بوصفه خطأً.

## أمثلة تطبيقية

### Transform.position

في `TransformLinks`، تستخدم دالتا القراءة والضبط قناعين مختلفين للنطاق.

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

يمكنك قراءة موضع أي مكوّن Transform تستطيع الحصول على مرجع له، باستثناء أصول Prefab. ويقتصر تغيير الموضع على مكوّنات Transform داخل محتواك.

### Prop.Destroy

يشترط `PropBindings` سياق المالك `Self` ويقبل أي نطاق. يمكنك إجراء الاستدعاء من نص عالم (سياق المالك `Any`) أو من نص عنصر قابل للاستدعاء يعمل على عميل اللاعب الذي استدعاه. ويُرفض الاستدعاء من نسخ العنصر نفسه على بقية العملاء.

### LocalPlayer.Respawn

يتحقّق `LocalPlayerBindings` باستخدام `(Any, Any, Any)`. والدالة متاحة في كلا الرابطين، لذا يمكنك إعادة إظهار اللاعب المحلي من نص عالم أو عنصر قابل للاستدعاء.

## قواعد عامة

تنطبق هذه القواعد على معظم الواجهات المربوطة آليًا، وقد تختلف بعض عمليات الربط.

| نوع الاستدعاء | المالك | النطاق |
| --- | --- | --- |
| دوال قراءة خصائص المثيل | `Any` | `Self` أو `ExternalContent` |
| دوال ضبط خصائص المثيل ودوال تعديله | `Any` | `Self` |
| المعاملات التي تستقبل كائنات مغلّفة | `Any` | تُفحص عادةً بالقناع نفسه المستخدم للكائن المستهدف |
| الدوال المساعدة على مستوى نوع القيمة (`Vector3` و`Mathf` و`Quaternion`) | بلا تحقّق | بلا تحقّق، فالدوال تعمل داخل الضيف |
| دوال القراءة في CVR (`Player` و`Avatar` و`Prop` و`Portal` و`Networking`) | بلا تحقّق في الغالب | بلا تحقّق في الغالب |
| دوال التعديل في CVR (`Portal.SetPosition` و`Prop.SetCollisionExcludeLayers` و`LocalPlayer.CharacterController.*`) | `Any`، أو `Self` في حالة `Prop.Destroy` | `Any` أو نطاق الكائن المستهدف |

يمكنك القراءة بحرية عمومًا، أما الكتابة فتقتصر على محتواك. إذا فشل الاستدعاء، فاستدلّ من العرض على التحقّق الذي أوقفه.

| العرض | السبب والحل |
| --- | --- |
| "requires Self scope" | حاولت الوصول إلى كائن خارج جذر محتواك. استخدم مرجعًا إلى كائن تابع لجذرك. |
| "requires Self owner context" | الاستدعاء يعمل فقط على عميل مالك المحتوى. تحقّق أولًا باستخدام `WasmUtils.GetOwnerContext()`. |
| لا يظهر استثناء ولا يحدث شيء | الدالة مخصّصة للعوالم، وأنت تستدعيها من عنصر قابل للاستدعاء أو شخصية افتراضية. |

## المصدر

| النوع | الدور |
| --- | --- |
| `CVRScriptContext` | يحدّد سياقي الكائن والمالك من مكوّن الجذر. |
| `WasmAccessManager` | جدول المراجع، و`GetWrappedObjectScope`، و`CheckAccess`. |
| `WasmBindingUtils` | دالة تغليف `CheckAccess`، و`RaiseException`، وأسماء النطاقات وسياقات المالك. |
| `WasmAccessDeniedException` | نوع الاستثناء. |
| `WasmScripting.CVRScriptContext` | نسخة CCK، وفيها القيمتان البديلتان `Self` و`Any` في المحرّر فقط. |

## صفحات ذات صلة

تشرح [أذونات العالم](world-permissions.md) الإمكانات التي تتطلّب موافقة المستخدم بالإضافة إلى عمليات التحقّق المذكورة هنا، وتوضّح [البنية](architecture.md) الفرق بين الرابطين، وتعرض [دوال مضيف CVR](api/cvr-bindings.md) الأقنعة التي تستخدمها كل دالة.
