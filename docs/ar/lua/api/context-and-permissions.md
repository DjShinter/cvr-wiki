---
title: "السياق والأذونات"
description: "محاور التحكّم في الوصول الأربعة (البيئة × الكائن × المالك × النطاق) التي يعتمدها BaseScriptedWrapper عند قراءة خاصية أو ضبطها أو استدعاء دالة."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

قبل الوصول إلى الكائن المغلّف، تستدعي كل دالة يولّدها نظام الربط لأصناف Lua المغلّفة دالة التحقّق المناسبة من `CheckIfCanAccess{Property,Method,Constructor}`. وتتحقّق هذه الدالة من صلاحية الوصول على أربعة محاور، إذ تطبّق عملية «و» على مستوى البتات بين قناع الاستدعاء المطلوب والقيمة الحالية للمحور في `CVRLuaContext`. يبيّن محور البيئة ما إذا كانت الآلة الافتراضية تعمل على العميل أم الخادم، ويحدّد محور الكائن ما إذا كان النص البرمجي يعمل ضمن أفاتار أو عنصر قابل للاستدعاء أو عالم، أو في سياق قائمة سماح الأحداث. ويبيّن محور المالك ما إذا كان المستخدم المحلي هو اللاعب الذي يستخدم الأفاتار أو الذي استدعى العنصر، بينما يبيّن النطاق ما إذا كان الكائن المغلّف يتبع محتوى النص البرمجي نفسه أو محتوى خارجيًا أو جزءًا داخليًا من المحرّك. وإذا أعطت العملية صفرًا في أي محور، يطرح الصنف المغلّف استثناء `ScriptRuntimeException` ويسمّي ذلك المحور في الرسالة، فتتّضح القاعدة التي حالت دون الوصول.

## المحاور الأربعة [#the-four-axes]

يُمثَّل كل محور بتعداد من نوع `[Flags]`، لذلك يمكن لعملية تحقّق واحدة أن تسمح بعدّة قيم في آن واحد.

### بيئة تشغيل الآلة الافتراضية [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

يقابل هذا التعدادَ تعدادٌ لمؤشّرات البيئة يحدّد البيئات التي *يُسمح* للنص البرمجي بالاشتراك في أحداثها، بينما يحدّد التعداد الأول بيئة التنفيذ الفعلية.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

تضبط النسخة الحالية من اللعبة كل سياسة من نوع `CVRLuaContextPolicy` على `allowOnClient: true, allowOnServer: false`، لذلك لا تعمل النصوص البرمجية إلا على العميل. ويتيح محور البيئة إضافة منطق بلغة Lua يقتصر تشغيله على الخادم مستقبلًا من دون إعادة إصدار الأصناف المغلّفة.

### سياق الكائن ونوع المحتوى [#object-what-kind-of-content-hosts-the-script]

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

يضبط `LuaScriptFactory.ForLuaBehaviour` سياق الكائن مرةً واحدة، بناءً على جذر المحتوى الذي يفحصه عند إنشاء `CVRLuaContext`.

| جذر المحتوى | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| مشهد العالم | `WORLD` |

لا يعيّن المحرّك القيمة `EVENT_WHITELIST` للسياق إلا أثناء استدعاء يمرّ عبر المسار المخصّص للأحداث، أما الدوال العادية في الأصناف المغلّفة فتستخدم القناع `ALL_BUT_EVENTS`، الذي يستبعد تلك القيمة.

### سياق المالك والتحكّم في المحتوى [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| المحتوى | قيمة سياق المالك |
| --- | --- |
| أفاتار | لا تكون القيمة `LOCAL` إلا إذا كان اللاعب المحلي هو من يستخدم الأفاتار، وهو الشرط نفسه الذي يعبّر عنه الاسم العمومي `IsWornByMe`. |
| عنصر قابل للاستدعاء | لا تكون القيمة `LOCAL` إلا إذا كان اللاعب المحلي هو من استدعى العنصر، وهو الشرط الذي يعبّر عنه `IsSpawnedByMe`. |
| عالم | تكون القيمة عمليًا `LOCAL` دائمًا، لأن اللاعب المحلي وحده يقرّر ما تفعله نصوص العالم البرمجية. |

### نطاق الكائن المستهدَف بالاستدعاء [#scope-what-object-is-the-call-touching]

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

حين يمرّر المضيف كائنًا إلى Lua، يسند النطاق إلى مثيل الصنف المغلّف. وتطبّق أصناف Lua المغلّفة الواجهة `IScriptedWrapper`، التي تتيح الوصول إلى النطاق عبر `ScopeContext`.

| النطاق | المعنى |
| --- | --- |
| `SELF` | يقع الكائن المغلّف، سواء أكان من نوع `GameObject` أم `Component`، ضمن الفروع التابعة لمكوّن Transform الجذري للنص البرمجي. وهذا هو النطاق المعتاد، إذ يبدأ كل من `gameObject` و`transform`، وكل ما يصل إليه النص البرمجي عبر `BoundObjects` أو ينشئه الصنف المغلّف لحسابه، بالنطاق `SELF`. |
| `EXTERNAL_CONTENT` | يشير المرجع المغلّف إلى شيء من خارج جذر النص البرمجي، مثل `Avatar` للاعب بعيد، أو عنصر آخر يعثر عليه النص البرمجي عبر `SpawnableAPI.AllSpawnables`، أو مكوّن Transform خارجي تعيده واجهة مساعدة للعالم. |
| `INTERNAL` | نطاق مخصّص لأصناف المحرّك الداخلية المغلّفة، التي ينبغي ألّا يصل إليها النص البرمجي إطلاقًا. |
| `NONE` | ينتمي الكائن إلى أصل من نوع Prefab خارج المشهد، ولا يمكن ربط هذه الأصول إلا في النصوص البرمجية للعوالم. |
| `NOT_AVAILABLE` | قيمة تُستخدم مع الأصناف المغلّفة لواجهات المثيل الوحيد، مثل `PlayerAPI` و`InstancesAPI`، إذ لا نطاق خاص لهذه الواجهات. وعندما يحمل مثيل الصنف المغلّف القيمة `NOT_AVAILABLE`، *يتخطّى* النظام فحص النطاق، كما يبيّن المقطع التالي. |

## التحقّق من صلاحية الوصول عبر `CheckIfCanAccess` [#the-checkifcanaccess-gate]

يستدعي كل صنف مغلّف مولَّد إحدى الدوال المساعدة الثلاث التي يوفّرها صنفه الأساسي.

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

يجري التحقّق بالطريقة نفسها في `CheckIfCanAccessProperty` و`CheckIfCanAccessConstructor`، مع فرق واحد في دالة التحقّق من الخاصية، فهي تضيف المؤشّر `isSet` كي تحدّد رسالة الخطأ ما إذا كانت العملية `get` أم `set`.

إذا كانت قيمة `ScopeContext` هي `NOT_AVAILABLE`، يتجاوز التحقّقُ مقارنةَ النطاق، ولذلك يمكن استدعاء أعضاء واجهات المثيل الوحيد المغلّفة، مثل `PlayerAPI` و`InstancesAPI`، أيًا كان النطاق.

## سياق التشغيل وسياسة الأذونات [#context--policy]

يحتفظ `CVRLuaContext` بحالة كل آلة افتراضية على حدة.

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

تأخذ `Policy` قيمتها من `CVRLuaContextPolicy.AVATAR` أو `...PROP` أو `...WORLD` بحسب نوع المحتوى.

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

تتطابق السياسات الثلاث في النسخة الحالية، فلا تتيح أيٌّ منها التشغيل إلا على العميل، ويبيّن `CVRLuaContextTypeExtensions` السياسة التي تقابل كل قيمة من قيم التعداد.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

يرفض تعبير الاختيار السياق `EVENT_WHITELIST`، إذ لا تُعرّف السياسة إلا لأنواع المحتوى الثلاثة.

## أمثلة تطبيقية [#worked-examples]

ترد الأمثلة كلها في الصنف الذي يغلّف نوع `Camera` في اللعبة، وهو `_LUAINSTANCE_ScriptedCamera`.

### قراءة الخاصية `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

تُتاح القراءة لأي آلة افتراضية ونوع محتوى ومالك، إلا أثناء استدعاء راجع ضمن قائمة سماح الأحداث. وبما أن النطاق الافتراضي هو `ANY`، يمكن للنص البرمجي قراءة `allowHDR` حتى من كاميرا في محتوى خارجي عثر عليها عبر بنية المشهد.

### ضبط الخاصية `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

تسري على المحاور الثلاثة الأولى الشروط نفسها، لكن ضبط الخاصية يتطلّب أن يكون النطاق `SELF`. وهكذا يمكن قراءة قيمة إعداد HDR لأي كاميرا، فيما يقتصر *تغييرها* على الكاميرات الواقعة تحت جذر محتوى النص البرمجي.

تتكرّر قاعدة القراءة من أي نطاق وقصر الكتابة على `SELF` في أنحاء وحدة `UnityEngine`.

### قراءة مرجع RenderTexture من `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

تشترط بعض دوال القراءة اجتياز التحقّق من النطاق أيضًا. فقراءة `activeTexture` تعيد مرجعًا مباشرًا إلى الكائن الفعلي، ولهذا يقصر الصنف المغلّف الوصول على `SELF`، ويرث المثيل الجديد من `_LUAINSTANCE_ScriptedRenderTexture` نطاقه من `Context`.

## القيود على النص البرمجي في كل سياق [#how-a-script-is-narrowed-in-each-context]

| موضع ارتباط النص البرمجي | `objContext` | القيمة المعتادة لـ `ownerContext` | ملاحظات |
| --- | --- | --- | --- |
| أفاتار اللاعب المحلي | `AVATAR` | `LOCAL` | `IsWornByMe == true`، ويشير `PlayerAPI.LocalPlayer` إلى اللاعب المحلي، فيما تقصر الأصناف المغلّفة لأشكال الفم الصوتية وAAS الكتابة على `SELF`. |
| أفاتار لاعب بعيد | `AVATAR` | `OTHER` | `IsWornByMe == false`، ويرفض التحقّق من المالك عمليات الكتابة إلى واجهة اللاعب المحلي، مثل `SetFlight` وما شابهها. |
| عنصر استدعاه اللاعب المحلي | `PROP` | `LOCAL` | `IsSpawnedByMe == true`، لذا يمكن للنص البرمجي تعديل مكوّنات Transform وخامات العنصر نفسه ضمن النطاق `SELF`، لكن لا يمكنه تحريك عنصر استدعاه لاعب آخر. |
| عنصر استدعاه لاعب آخر | `PROP` | `OTHER` | تُتاح القراءة، لكن التحقّق من المالك يمنع أي تعديل لحالة العنصر التي يديرها النص البرمجي. |
| جذر عالم | `WORLD` | `LOCAL` | تكون القيمة دائمًا `LOCAL` للاعب المحلي، ويتيح هذا السياق أوسع صلاحيات وصول بين الحالات الخمس. |

عندما ينشئ المضيف الآلة الافتراضية، يمرّر هذه القيم كلها إلى `CVRLuaContext`، فتبقى ثابتة طوال عمل الآلة. وعند تبديل الأفاتار، يُعاد تشغيل الآلة الافتراضية بالكامل.

## أخطاء رفض الوصول [#failure-mode]

`ScriptRuntimeException` استثناء عادي من MoonSharp يطرحه الصنف المغلّف في C#، ويصل إلى Lua في صورة خطأ وقت التشغيل. ولأن اللعبة لا تتيح دوال معالجة الأخطاء (`pcall` و`xpcall` و`error`)، يتعذّر التقاط الاستثناء في النص البرمجي، لذا يُفحص السياق قبل الاستدعاء باستخدام `IsWornByMe` أو `IsSpawnedByMe` أو `RunningIn*`. وتسجّل اللعبة الخطأ مع تتبّع مكدّس استدعاءات النص البرمجي.

تسمّي رسالة الخطأ المحور الذي لم يجتز الاستدعاء شروطه، كما في الأمثلة الآتية.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

وقبل طرح الاستثناء مباشرةً، يستدعي الصنف المغلّف `Debug.Log(Context)`، فتظهر قيم السياق كاملةً في سجل اللاعب أيضًا.

## قواعد الوصول العامة [#rules-of-thumb]

تغطّي الأنماط الآتية نحو 95% مما يتيحه الربط، مع إمكان فرض قيود أشد في بعض الأصناف المغلّفة.

| نوع الاستدعاء | القيم المعتادة للبيئة × الكائن × المالك × النطاق |
| --- | --- |
| قراءة خاصية لقيمة في Unity، مثل `transform.position` | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`، ما يتيح قراءة الخاصية لأي كائن في المشهد. |
| ضبط خاصية لقيمة في Unity، مثل `transform.position =` | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`، ما يحصر التعديل في محتوى النص البرمجي نفسه. |
| دالة مثيل تعدّل الحالة (`AudioSource:Play` و`Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| دوال مساعدة على مستوى النوع (`UnityEngine.Mathf.Sin` و`UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`، لأن الاستدعاء لا يتضمّن `this` لفحص نطاقه. |
| مُنشئات مخصّصة للعوالم، مثل `UnityEngine.NewMesh()` | `(ANY, WORLD, ANY, SELF)`، لذا يقتصر استدعاؤها على النصوص البرمجية للعوالم. |
| واجهات المثيل الوحيد (`PlayerAPI` و`InstancesAPI` و`AvatarAPI` و`SpawnableAPI` و`WorldAPI` و`DebugAPI`) | يُتخطّى فحص النطاق بالكامل لأن قيمته `NOT_AVAILABLE`، ويقتصر معظم أعضاء هذه الواجهات على `CLIENT`. |

يسري هنا المبدأ نفسه المتّبع في بيئة WASM المعزولة، حيث تُتاح القراءة بحرية وتخضع التعديلات لقيود. فيمكن للنص البرمجي قراءة أي شيء في المشهد، كفحص الإصابة بشعاع ينطلق من الأفاتار نحو العالم، أو الاستعلام عن موضع لاعب بعيد، أو تعداد العناصر القابلة للاستدعاء، بينما تقتصر الكتابة على المحتوى الذي يتبعه النص البرمجي.

إذا فشل استدعاء إحدى دوال الصنف المغلّف وطرح `ScriptRuntimeException`، يبيّن الجدول الآتي معنى الخطأ والإجراء المناسب بحسب المحور المذكور في الرسالة.

| المحور في الرسالة | المعنى والإجراء |
| --- | --- |
| `environment context` | السياق الحالي، سواء أكان `CLIENT` أم `SERVER`، لا يسمح بالاستدعاء. ولا يكون لهذا الفرق أثر عملي إلا إذا توفّرت مستقبلًا بيئة تشغيل على الخادم. |
| `object context` | تقتصر الواجهة على نوع معيّن من المحتوى، سواء أكان العوالم أم الأفاتارات أم العناصر القابلة للاستدعاء، لذا يلزم نقل المنطق إلى نص برمجي في محتوى من النوع المناسب. |
| `owner context` | المحتوى ليس ملكًا للاعب المحلي، لذا يُشترط التحقّق من الملكية قبل الاستدعاء، مثل استخدام `if IsWornByMe then ...` أو `if IsSpawnedByMe then ...`. |
| `scope context` | حاول النص البرمجي الوصول إلى كائن خارج جذر محتواه. يمكن توجيه المرجع إلى كائن داخل الجذر عبر `BoundObjects` أو مكوّن Transform فرعي أو محرّر CCK، أو استخدام واجهة برمجية للقراءة فقط. |

## المصدر [#source]

يُعرَّف النموذج في `CVRLuaContext` و`CVRLuaContextPolicy` و`CVRLuaContextTypeExtensions`، وفي التعدادات `CVRLuaEnvironmentContext` و`CVRLuaEnvironmentFlags` و`CVRLuaObjectContext` و`CVRLuaOwnerContext` و`CVRLuaScopeContext`. أما منطق التحقّق نفسه فينفّذه الصنف `BaseScriptedWrapper` من خلال `CheckIfCanAccessConstructor` و`CheckIfCanAccessMethod` و`CheckIfCanAccessProperty`.

## صفحات ذات صلة [#related]

يجمع [دليل الربط](./bindings) الأنواع المغلّفة بحسب وحداتها، وتعرض صفحة [الأمان](../security) الإرشادات العامة لمنشئي المحتوى. وتطبّق بيئة تشغيل WASM نسخةً من النموذج نفسه تقتصر على ثلاثة محاور باستثناء محور البيئة، كما توضّح صفحة [الأذونات](/wasm/permissions) في مرجع WASM.
