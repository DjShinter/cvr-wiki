---
title: "السياق والأذونات"
description: "التحكّم في الوصول وفق أربعة محاور (البيئة × الكائن × المالك × النطاق)، ويطبّقه BaseScriptedWrapper عند قراءة أي خاصية أو ضبطها وعند استدعاء أي دالة."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

تستدعي كل دالة في الأصناف المغلّفة المولّدة لواجهة Lua الدالة المناسبة من `CheckIfCanAccess{Property,Method,Constructor}` قبل الوصول إلى الكائن المغلّف. وتقارن دوال التحقق قناع الاستدعاء المطلوب بقيم `CVRLuaContext` الحالية باستخدام عملية «و» على مستوى البتات في أربعة محاور. يحدّد محور البيئة ما إذا كانت الآلة الافتراضية تعمل على العميل أو الخادم. ويحدّد محور الكائن ما إذا كان النص البرمجي تابعًا لشخصية افتراضية أو عنصر قابل للاستدعاء أو عالم، أو كان التنفيذ ضمن قائمة سماح الأحداث. ويبيّن محور المالك ما إذا كان المستخدم المحلي هو من يرتدي الشخصية أو من استدعى العنصر. أما النطاق فيحدّد ما إذا كان الكائن المغلّف تابعًا لمحتوى النص البرمجي نفسه أو لمحتوى خارجي أو للمحرّك داخليًا. إذا كانت نتيجة العملية صفرًا في أي محور، يثير الصنف المغلّف استثناء `ScriptRuntimeException` ويذكر المحور المعني في الرسالة لتعرف أي قاعدة من القواعد الأربع منعت الوصول.

## المحاور الأربعة

تستخدم المحاور الأربعة تعدادات `[Flags]`، لذا يمكن أن يسمح التحقق الواحد بعدّة قيم في آن واحد.

### البيئة التي تعمل فيها الآلة الافتراضية

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

يقابله تعداد لأعلام البيئة يحدّد البيئات التي *يُسمح* للنص البرمجي بالاشتراك في أحداثها. أما بيئة التنفيذ الحالية فيحدّدها التعداد السابق.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

في البنية الحالية للعبة، كل `CVRLuaContextPolicy` مضبوطة على `allowOnClient: true, allowOnServer: false`، لذا تعمل النصوص البرمجية على العميل فقط. يتيح هذا المحور إضافة منطق Lua خاص بالخادم مستقبلًا دون إعادة إصدار الأصناف المغلّفة.

### نوع الكائن الذي يستضيف النص البرمجي

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

يُضبط سياق الكائن مرةً واحدة حين يفحص `LuaScriptFactory.ForLuaBehaviour` جذر المحتوى عند إنشاء `CVRLuaContext`.

| جذر المحتوى | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| مشهد العالم | `WORLD` |

لا يضبط المحرّك السياق على `EVENT_WHITELIST` إلا أثناء الاستدعاء عبر مسار مخصّص للأحداث. وتستبعد دوال الأصناف المغلّفة العادية هذا السياق باستخدام القناع `ALL_BUT_EVENTS`.

### المالك الذي يتحكّم في المحتوى

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| المحتوى | قيمة المالك |
| --- | --- |
| شخصية افتراضية | تكون القيمة `LOCAL` إذا كان اللاعب المحلي يرتدي الشخصية، وفي هذه الحالة فقط. وتوافق هذه القيمة ما يدلّ عليه الاسم العمومي `IsWornByMe`. |
| عنصر قابل للاستدعاء | تكون القيمة `LOCAL` إذا كان اللاعب المحلي هو من استدعى العنصر، وفي هذه الحالة فقط. وتوافق ما يدلّ عليه `IsSpawnedByMe`. |
| عالم | القيمة دائمًا `LOCAL` عمليًا، لأن اللاعب المحلي وحده يقرّر ما تفعله النصوص البرمجية للعالم. |

### نطاق الكائن الذي يصل إليه الاستدعاء

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

يُسنَد النطاق إلى الصنف المغلّف عندما يمرّر المضيف كائنًا إلى Lua. تطبّق أصناف Lua المغلّفة الواجهة `IScriptedWrapper`، التي تحمل الخاصية `ScopeContext`.

| النطاق | المعنى |
| --- | --- |
| `SELF` | كائن `GameObject` أو `Component` المغلّف يقع ضمن العناصر المتفرّعة من مكوّن Transform الجذري للنص البرمجي. هذه هي الحالة المعتادة. يبدأ كلٌّ من `gameObject` و`transform`، وكل ما تصل إليه عبر `BoundObjects`، وكل ما ينشئه الصنف المغلّف لصالح النص البرمجي، بالنطاق `SELF`. |
| `EXTERNAL_CONTENT` | جاء المرجع المغلّف من خارج جذر النص البرمجي. قد يكون `Avatar` للاعب بعيد، أو عنصرًا آخر وجدته عبر `SpawnableAPI.AllSpawnables`، أو مكوّن Transform خارجيًا أعادته واجهة مساعدة للعالم. |
| `INTERNAL` | مخصّص لأصناف المحرّك المغلّفة الداخلية التي ينبغي ألا يصل إليها النص البرمجي على الإطلاق. |
| `NONE` | الكائن جزء من أصل من نوع Prefab، وليس كائنًا في المشهد. يقتصر ربط Prefab على النصوص البرمجية للعوالم. |
| `NOT_AVAILABLE` | قيمة خاصة لواجهات المثيل الوحيد، مثل `PlayerAPI` و`InstancesAPI`، إذ لا ينطبق عليها نطاق خاص بها. إذا حمل الصنف المغلّف القيمة `NOT_AVAILABLE`، *يتخطّى* التحقق من النطاق كما يبيّن المقطع التالي. |

## التحقق من الوصول عبر `CheckIfCanAccess`

يستدعي كل صنف مغلّف مولّد إحدى ثلاث دوال مساعدة من صنفه الأساسي.

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

تعمل الدالتان `CheckIfCanAccessProperty` و`CheckIfCanAccessConstructor` بالطريقة نفسها. وتضيف دالة التحقق من الخاصية وحدها العلم `isSet` حتى تذكر رسالة الخطأ نوع العملية، `get` أو `set`.

يتوقّف التحقق من النطاق مبكرًا عندما تكون قيمة `ScopeContext` هي `NOT_AVAILABLE`. لذلك تستطيع استدعاء واجهات المثيل الوحيد المغلّفة مثل `PlayerAPI` أو `InstancesAPI` بصرف النظر عن النطاق.

## السياق والسياسة

تُحفَظ حالة كل آلة افتراضية في `CVRLuaContext`.

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

تُستمدّ `Policy` من `CVRLuaContextPolicy.AVATAR` أو `...PROP` أو `...WORLD`.

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

السياسات الثلاث متطابقة حاليًا، وكلّها تقتصر على العميل. يحدّد `CVRLuaContextTypeExtensions` السياسة المقابلة لكل قيمة في التعداد.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

إذا كان السياق `EVENT_WHITELIST`، فلن يجد تعبير الاختيار حالةً مطابقة، لأن السياسة تنطبق على أنواع المحتوى الثلاثة فقط.

## أمثلة تطبيقية

تأتي الأمثلة كلها من الصنف المغلّف للنوع `Camera` في اللعبة، واسمه `_LUAINSTANCE_ScriptedCamera`.

### قراءة الخاصية `Camera.allowHDR` (get)

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

تعمل القراءة مع أي آلة افتراضية وأي نوع محتوى وأي مالك، باستثناء ما يجري أثناء استدعاء راجع ضمن قائمة سماح الأحداث. النطاق الافتراضي هو `ANY`، لذا يمكنك قراءة `allowHDR` حتى من كاميرا في محتوى خارجي عثرت عليها لتوّك في بنية المشهد.

### ضبط الخاصية `Camera.allowHDR` (set)

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

تبقى المحاور الثلاثة الأولى كما هي، لكن يجب أن يكون النطاق الآن `SELF`. يمكنك قراءة علم HDR لأي كاميرا، ويقتصر *تغييره* على كاميرا داخل جذر محتواك.

ينطبق نمط القراءة من أي نطاق وقصر الكتابة على `SELF` في وحدة `UnityEngine` كلها.

### قراءة مرجع RenderTexture من `Camera.activeTexture`

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

يخضع بعض دوال قراءة الخصائص للتحقق من النطاق أيضًا. تمنحك قراءة `activeTexture` مرجعًا مباشرًا إلى الكائن، لذا يحصر الصنف المغلّف الوصول في `SELF`. يرث مثيل `_LUAINSTANCE_ScriptedRenderTexture` الجديد نطاقه من `Context`.

## القيود على النص البرمجي في كل سياق

| موضع ارتباط النص البرمجي | `objContext` | القيمة المعتادة لـ `ownerContext` | ملاحظات |
| --- | --- | --- | --- |
| الشخصية الافتراضية التي ترتديها | `AVATAR` | `LOCAL` | `IsWornByMe == true`. يشير `PlayerAPI.LocalPlayer` إليك. تقصر الأصناف المغلّفة لأشكال الفم الصوتية وAAS الكتابة على `SELF`. |
| الشخصية الافتراضية للاعب بعيد | `AVATAR` | `OTHER` | `IsWornByMe == false`. ترفض قاعدة التحقق من المالك عمليات الكتابة عبر واجهة لاعبك، ومنها `SetFlight` وما شابهها. |
| عنصر استدعيته | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. يمكنك تغيير مكوّنات Transform وخامات عنصرك (النطاق `SELF`)، ولا يمكنك دفع عنصر يملكه لاعب آخر. |
| عنصر استدعاه لاعب آخر | `PROP` | `OTHER` | يمكنك القراءة، ويرفض التحقق من المالك أي تعديل لحالة العنصر التي يديرها النص البرمجي. |
| جذر عالم | `WORLD` | `LOCAL` | القيمة دائمًا `LOCAL` للاعب المحلي. ويتيح هذا السياق أوسع وصول بين الحالات الخمس. |

يمرّر المضيف كل هذه القيم إلى `CVRLuaContext` عند إنشاء الآلة الافتراضية، ولا يغيّرها بعد ذلك. يؤدّي تبديل الشخصية الافتراضية إلى إعادة تشغيل الآلة الافتراضية بالكامل.

## عند رفض الوصول

`ScriptRuntimeException` استثناء عادي من MoonSharp يثيره الصنف المغلّف في C# ويصل إلى Lua بوصفه خطأ في وقت التشغيل. لا تتوفّر لنصوص CVR البرمجية دوال معالجة الأخطاء (`pcall` و`xpcall` و`error`)، لذا لا يمكنك التقاط هذا الاستثناء. تحقّق من السياق قبل الاستدعاء باستخدام `IsWornByMe` أو `IsSpawnedByMe` أو `RunningIn*`. يَظهر الخطأ في السجل مع مكدّس استدعاءات النص البرمجي.

تذكر الرسالة المحور الذي مُنع الوصول بسببه، كما في الأمثلة التالية.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

يُستدعى `Debug.Log(Context)` قبيل إثارة الاستثناء مباشرة، لذا تُكتب قيم السياق كاملةً في سجل اللاعب أيضًا.

## قواعد عامة

تنطبق هذه الأنماط على نحو 95% من واجهة الربط، وقد تفرض بعض الأصناف المغلّفة قيودًا أشد.

| نوع الاستدعاء | القيم المعتادة للبيئة × الكائن × المالك × النطاق |
| --- | --- |
| قراءة خاصية من قيمة في Unity، مثل `transform.position` | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`، لقراءة أي كائن في المشهد. |
| ضبط خاصية لقيمة في Unity، مثل `transform.position =` | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`، لتغيير محتواك فقط. |
| دالة مثيل تكتب إلى الحالة (`AudioSource:Play` و`Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| دوال مساعدة على مستوى النوع (`UnityEngine.Mathf.Sin` و`UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`، إذ لا يوجد `this` يستلزم التحقق من النطاق. |
| مُنشئات مخصّصة للعوالم، مثل `UnityEngine.NewMesh()` | `(ANY, WORLD, ANY, SELF)`، ولا يمكنك استدعاؤها إلا من نص برمجي تابع لعالم. |
| واجهات المثيل الوحيد (`PlayerAPI` و`InstancesAPI` و`AvatarAPI` و`SpawnableAPI` و`WorldAPI` و`DebugAPI`) | النطاق `NOT_AVAILABLE`، لذا يُتخطّى التحقق منه بالكامل. معظم أعضاء هذه الواجهات متاح في `CLIENT` فقط. |

القاعدة هي نفسها في بيئة WASM المعزولة. يمكنك قراءة محتويات المشهد بحرية، مثل فحص الإصابة بشعاع من شخصية افتراضية إلى العالم، أو الاستعلام عن موضع لاعب بعيد، أو تعداد العناصر القابلة للاستدعاء. وتقتصر الكتابة على محتواك.

عندما يفشل استدعاء الصنف المغلّف بسبب `ScriptRuntimeException`، ابحث في الرسالة عن المحور المذكور وراجعه في الجدول التالي.

| المحور في الرسالة | المعنى والإجراء |
| --- | --- |
| `environment context` | الاستدعاء غير مسموح به حاليًا في `CLIENT` أو `SERVER`. لا يصبح هذا الفرق مهمًا إلا إذا أُصدرت بيئة تشغيل على الخادم. |
| `object context` | الواجهة مخصّصة للعوالم أو الشخصيات الافتراضية أو العناصر القابلة للاستدعاء. انقل المنطق إلى نص برمجي يتبع نوع المحتوى المناسب. |
| `owner context` | هذا المحتوى ليس ملكك. تحقّق من الملكية قبل الاستدعاء باستخدام شرط مثل `if IsWornByMe then ...` أو `if IsSpawnedByMe then ...`. |
| `scope context` | حاولت الوصول إلى كائن خارج جذر محتواك. اجعل المرجع يشير إلى كائن ضمن هذا الجذر، باستخدام `BoundObjects` أو مكوّن Transform فرعي أو محرّر CCK، أو استخدم واجهة للقراءة فقط. |

## المصدر

تحدّد اللعبة هذا النموذج في `CVRLuaContext` و`CVRLuaContextPolicy` و`CVRLuaContextTypeExtensions`، وفي التعدادات `CVRLuaEnvironmentContext` و`CVRLuaEnvironmentFlags` و`CVRLuaObjectContext` و`CVRLuaOwnerContext` و`CVRLuaScopeContext`. وتنفّذ `BaseScriptedWrapper` عمليات التحقق في `CheckIfCanAccessConstructor` و`CheckIfCanAccessMethod` و`CheckIfCanAccessProperty`.

## صفحات ذات صلة

يسرد [دليل الربط](./bindings) كل نوع مغلّف بحسب وحدته، وتجد إرشادات عامة لمنشئي المحتوى في صفحة [الأمان](../security). تستخدم بيئة تشغيل WASM نموذجًا مماثلًا بثلاثة محاور دون تقسيم بحسب البيئة، وتجد شرحه في صفحة [الأذونات](/wasm/permissions) في مرجع WASM.
