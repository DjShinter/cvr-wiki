---
title: نطاق وصول النص البرمجي
description: "الكائنات التي يقرأها ويعدّلها نص WASM في ChilloutVR في العوالم والعناصر القابلة للاستدعاء والأفاتارات، والاستدعاء المخصّص للمالك والاستثناء عند الرفض."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

يمكن للنص البرمجي قراءة معظم الكائنات التي يستطيع الحصول على مرجع إليها، لكن التعديل يقتصر على كائنات المحتوى الخاص به. وهناك استدعاء واحد، هو `Prop.Destroy()`، لا يعمل إلا على عميل مالك المحتوى. توضّح هذه الصفحة ما يدخل ضمن المحتوى الخاص بالنص البرمجي في العوالم والعناصر القابلة للاستدعاء والأفاتارات، وما يحدث عند رفض الاستدعاء، وكيفية كتابة شيفرة تراعي هذه القواعد.

تختلف هذه القواعد عن [أذونات العالم](world-permissions.md)، وهي الطلب الذي يظهر للاعب للسماح للعالم باستخدام تخزين الملفات أو معرّف المستخدم أو طلبات الويب.

## قواعد الوصول [#the-rules-at-a-glance]

| | نص عالم | نص عنصر قابل للاستدعاء | نص أفاتار (نسخة اللعبة الحالية) |
| --- | --- | --- | --- |
| الواجهة البرمجية المتاحة | جميع الأعضاء | باستثناء إنشاء الكائنات والإعدادات العامة والمدخلات وخدمات العالم (انظر [الاستدعاءات المخصّصة للعوالم](architecture.md#what-only-world-scripts-can-call)) | مثل العنصر القابل للاستدعاء |
| الكائنات التي يمكن تعديلها | جميع كائنات مشهد العالم | كائنات العنصر نفسه | لا شيء |
| الكائنات التي يمكن قراءتها | كل ما يمكن الوصول إليه باستثناء أصول Prefab | القواعد نفسها | عبر دوال قراءة CVR التي لا تخضع للتحقّق من صلاحية الوصول فقط |
| `Prop.Destroy()`، الاستدعاء الوحيد المخصّص للمالك | مسموح على جميع العملاء | على عميل اللاعب الذي استدعى العنصر فقط | غير مسموح |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` للاعب الذي استدعى العنصر، و`Other` لدى العملاء الآخرين | `None` |

## المحتوى الخاص بالنص البرمجي [#what-counts-as-your-own-content]

يُعدّ كل كائن في مشهد العالم جزءًا من المحتوى الخاص بنص العالم. ولا يدخل اللاعبون وأفاتاراتهم والعناصر القابلة للاستدعاء والبوابات والكائنات التي تضيفها اللعبة لقوائمها وأنظمتها ضمن مشهد العالم، حتى عند وجودها فيه. لذا يستطيع نص العالم قراءتها دون تعديلها.

أما في نص العنصر القابل للاستدعاء، فيشمل محتواه الكائن الذي يحمل مكوّن CVR Spawnable وكل ما يتفرّع منه. ويقع العالم والعناصر الأخرى واللاعبون والأفاتارات خارج هذا النطاق.

تدخل الأصول المسندة إلى الحقول في لوحة Inspector، مثل المواد والمجسّمات الشبكية والأنسجة والمقاطع الصوتية، ضمن المحتوى الخاص بالنص البرمجي. أما أصل من نوع Prefab في المشروع فلا ينتمي إلى أي محتوى. يفشل كل استدعاء يخضع للتحقّق من صلاحية الوصول إليه، فلا يمكن قراءته أو استنساخه باستخدام `Instantiate`. ويمكن وضع الكائن المراد نسخه في المشهد أو العنصر القابل للاستدعاء (مع إبقائه غير نشط إن لزم) والإشارة إليه. وتنتمي النسخ المنشأة باستخدام `Instantiate` إلى المحتوى نفسه الذي ينتمي إليه الأصل.

تحدّد اللعبة ما إذا كان الكائن ينتمي إلى محتوى النص البرمجي عندما يحصل النص على مرجع إليه لأول مرة، ولا تتغيّر النتيجة لاحقًا حتى لو نُقل الكائن إلى كائن آخر يعلوه في التسلسل الهرمي. تُعيد `WasmUtils.GetScopeContext(obj)` هذه النتيجة، وهي `CVRScriptScopeContext.Self` للكائنات التابعة للمحتوى نفسه، و`ExternalContent` لسائر الكائنات التي يمكن الوصول إليها، و`None` لأصول Prefab.

## القراءة والتعديل [#reading-and-changing]

تعمل معظم دوال قراءة كائنات Unity، مثل `transform.position` أو `renderer.enabled` أو `light.color`، على كائنات المحتوى نفسه وجميع الكائنات الأخرى التي يمكن الوصول إليها. وتقتصر دوال الضبط والدوال التي تُحدث تغييرًا، مثل ضبط `transform.position` و`SetActive` و`Destroy` و`AudioSource.Play`، على كائنات المحتوى نفسه. وتختلف القواعد بالنسبة إلى بعض الأعضاء، وترد قاعدة كل عضو في صفحته ضمن [مرجع الأنواع](/wasm/api/types/).

لا تخضع معظم دوال قراءة CVR (`Player` و`Avatar` و`AvatarPoint` و`Prop` و`Portal` ودوال قراءة `LocalPlayer.CharacterController`) واستدعاءات `Networking` لأي تحقّق. وتقبل بعض استدعاءات CVR أي هدف بغض النظر عن مالكه، إذ تعمل `LocalPlayer.Respawn()` واستدعاءات الحركة في `LocalPlayer.CharacterController` و`Portal.SetPosition` و`SetRotation` واستدعاءات طبقات التصادم في `Avatar` و`Prop` من نصوص العوالم والعناصر القابلة للاستدعاء على كل عميل. ويعمل نص العنصر على كل عميل حمّل العنصر ويسمح بتشغيل نصوصه البرمجية (افتراضيًا عميل اللاعب الذي استدعاه وعملاء أصدقائه). لذلك فإن استدعاء `LocalPlayer.CharacterController.MoveTo(...)` في العنصر دون شرط يحرّك اللاعب المحلي لدى كل عميل من هؤلاء. ويُفترض قصر تنفيذ هذه الاستدعاءات على العميل المعني بالإجراء، مثل تنفيذها عند الضغط على زر، فالحدث يعمل فقط لدى اللاعب الذي ضغط عليه، أو بعد التحقّق من `WasmUtils.GetOwnerContext()`.

## رفض الاستدعاء [#when-a-call-is-refused]

يؤدي رفض الاستدعاء إلى طرح استثناء. تسجّل اللعبة أولًا السطر التالي.

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

ثم تطرح استثناءً داخل النص البرمجي. وفي نسخة اللعبة الحالية يكون نوع الاستثناء `WasmScripting.WasmRemoteException` (وليس `WasmAccessDeniedException`)، لذا يمكن التقاط `Exception` وقراءة رسالته. وتذكر الرسالة اسم الاستدعاء والقاعدة التي منعته.

| الرسالة | المعنى |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | محاولة تعديل كائن خارج المحتوى الخاص بالنص البرمجي. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | الكائن أصل من نوع Prefab، ولا يُسمح بالوصول إليه. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | لا يعمل الاستدعاء إلا على عميل المالك، وهو هنا اللاعب الذي استدعى العنصر. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | خضع استدعاء من نص أفاتار للتحقّق من صلاحية الوصول (انظر أدناه). |

الكلمة الأولى في كل رسالة هي الاسم الذي تستخدمه اللعبة للعضو المستدعى، وينتهي برقم يميّز صيغ التحميل الزائد. يشير `Transform_set_position_1` إلى دالة ضبط `transform.position`، ويشير `Transform_get_position_1` إلى دالة قراءتها، ويشير `Prop_fn_Destroy_1` إلى `Prop.Destroy()`.

إذا لم يلتقط النص البرمجي الاستثناء، يُتخطّى ما تبقّى من تنفيذ الحدث، وتسجّل الوحدة الاستثناء مرة أخرى بصفته خطأً (انظر [كيفية تشغيل النصوص البرمجية](architecture.md#when-your-script-throws)). ولا يظهر شيء للاعبين.

أما الاستدعاء غير المتاح لنوع المحتوى، مثل `FileStorage.WriteFile` أو ضبط `RenderSettings.fog` في عنصر قابل للاستدعاء، فلا يطرح استثناءً ولا يكتب شيئًا في السجلّ ولا يُحدث أي أثر. وإذا كان يعيد قيمة، فإنه يعيد القيمة الافتراضية. لذا يلزم التحقّق من نوع المحتوى قبل هذه الاستدعاءات، بدلًا من فحص النتيجة بعدها.

## نصوص الأفاتارات [#avatar-scripts]

في نسخة اللعبة الحالية، يعمل نص الأفاتار دون مالك على الإطلاق لدى جميع العملاء، بمن فيهم عميل اللاعب الذي يستخدم الأفاتار. ولا يقبل أي تحقّق من صلاحية الوصول هذه الحالة، لذلك يطرح كل عضو يجري هذا التحقّق استثناءً. ويشمل ذلك جميع أعضاء Unity تقريبًا، بما في ذلك دوال قراءة مثل `transform.position` و`Time.deltaTime`، وكذلك `Player.GetUsername()`. تفشل دوال القراءة برسالة `... requires Any owner context, this script runs as None.`، وتفشل تعديلات كائنات الأفاتار نفسه برسالة `... requires Self scope, the target object is ExternalContent.`، لأن كائنات الأفاتار لا تُعدّ جزءًا من المحتوى الخاص بنصه البرمجي أيضًا. ولا يحاكي وضع اختبار CCK في المحرّر هذا السلوك، لذا قد يفشل داخل اللعبة نص أفاتار يعمل في المحرّر.

لا تزال تعمل `Debug.Log` والدوال المشابهة لها، و`Object.ToString` و`Object.GetHashCode` ودوال قراءة CVR التي لا تخضع للتحقّق (`Player.GetAllPlayers` و`Player.GetNetworkId` و`Player.GetViewPoint` ودوال قراءة `Avatar` و`AvatarPoint` و`Prop` و`Portal` و`LocalPlayer.PlayerObject`)، و`WasmUtils.GetOwnerContext()` واستدعاءات `Networking` والعمليات الحسابية بشيفرة C# العادية على `Vector3` و`Quaternion` و`Mathf`. ولتنفيذ أي سلوك مرئي أو عبر الشبكة، يمكن وضع شيفرته في عنصر قابل للاستدعاء يستدعيه اللاعب الذي يستخدم الأفاتار أو يثبّته عليه (انظر [تبديل الملحقات](/wasm/examples/avatar/accessory-toggle/)).

يقتصر نص الأفاتار التالي على الاستدعاءات التي تعمل.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## أمثلة تطبيقية [#worked-examples]

### تحريك أجزاء العنصر القابل للاستدعاء [#a-prop-moving-its-own-parts]

يمكن للعنصر تحريك كائناته الفرعية وقراءة سائر الكائنات. ويتحقّق النص التالي من انتماء الكائن إلى العنصر قبل الكتابة إليه، كما يلتقط الاستثناء تحسّبًا لعدم صحة نتيجة التحقّق.

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### الاستدعاءات المخصّصة للمالك [#owner-only-calls]

`Prop.Destroy()` هو الاستدعاء الوحيد المخصّص للمالك، ولا يمكن استدعاؤه إلا من نسخة نص العنصر لدى اللاعب الذي استدعاه أو من نص عالم. يحذف العنصر لدى الجميع عند تنفيذه على عميل اللاعب الذي استدعاه. أما على أي عميل آخر، كما في نص عالم يستجيب لضغط لاعب على زر، فلا يفعل سوى إخفاء العنصر لدى ذلك العميل. ويمنع التحقّق من المالك أولًا طرح استثناء لدى العملاء الآخرين.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### قراءة بيانات اللاعبين وتحريك كائنات العالم [#a-world-reading-players-and-moving-its-own-objects]

يمكن لنص العالم قراءة بيانات جميع اللاعبين، لكن تحريك الكائنات يقتصر على كائنات العالم. يوجّه النص التالي سهمًا نحو اللاعب الموجود على أعلى ارتفاع.

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## إرشادات لمعالجة المشكلات [#rules-of-thumb]

| العارض | السبب والحل |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | محاولة تعديل شيء خارج محتوى النص البرمجي. يمكن الإشارة إلى كائن فرعي من العالم أو العنصر نفسه أو إرسال طلب إلى مالكه عبر الشبكة. |
| `the target object is None` | يشير المرجع إلى أصل من نوع Prefab. يلزم الإشارة إلى كائن موجود في المشهد أو العنصر القابل للاستدعاء. |
| `requires Self owner context, this script runs as Other` | لا يعمل الاستدعاء إلا على عميل اللاعب الذي استدعى العنصر. يلزم التحقّق من `WasmUtils.GetOwnerContext()` أولًا أو إرسال رسالة إلى ذلك اللاعب. |
| `this script runs as None` | خضع استدعاء من نص أفاتار للتحقّق من صلاحية الوصول. يمكن الاقتصار على الاستدعاءات المذكورة في قسم [نصوص الأفاتارات](#avatar-scripts) أو نقل الشيفرة إلى عنصر قابل للاستدعاء. |
| لا استثناء ولا أثر | الاستدعاء مخصّص للعوالم والنص البرمجي موجود في عنصر قابل للاستدعاء أو أفاتار. يمكن استخدام `#if CVR_SCRIPTING_CONTEXT_WORLD` (انظر [كتابة النصوص البرمجية](authoring.md#compile-defines)). |
| تعمل الشيفرة في المحرّر وتفشل في اللعبة | يشغّل وضع اختبار المحرّر كل نص بصفة المالك مع صلاحية وصول كاملة. يلزم الاختبار في اللعبة، واختبار الشيفرة المخصّصة للمالك بنسخة مرفوعة وعميل ثانٍ، لأن محتوى Build & Test لا يوجد إلا على العميل المحلي. |

## صفحات ذات صلة [#related]

تشرح صفحة [كيفية تشغيل النصوص البرمجية](architecture.md) أنواع المحتوى ومراجع الكائنات، وصفحة [أذونات العالم](world-permissions.md) الإمكانات التي يوافق عليها اللاعب، وصفحة [واجهة CVR البرمجية](api/cvr-bindings.md) قواعد كل استدعاء في CVR.
