---
title: "دليل برمجة العناصر القابلة للاستدعاء"
description: "الاستدعاءات المتاحة لنصوص WASM البرمجية في عناصر CVR القابلة للاستدعاء، مع وصفات للتصويب من منظور اللاعب وقراءة النقرات وفحص الإصابة بشعاع وتنفيذ منطق المالك ومزامنة الحالة."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

تستخدم النصوص البرمجية للعناصر القابلة للاستدعاء رابطًا يتيح لها الاستعلامات الفيزيائية و`Camera.main` و`Player.GetViewPoint()` و`CVR.CVRInput` و`Networking`. أكثر ما يسبّب الالتباس هو قراءة المدخلات. تعيد قراءات `UnityEngine.Input` القيمة `0` أو `false` من دون خطأ، ولا ترسل اللعبة أحداث `OnMouse*` إلى النصوص البرمجية. للتصويب، استخدم `Camera.main` أو `GetViewPoint()` عند غياب الكاميرا. واقرأ النقرات من `CVRInput.InteractRight` (زر الفأرة الأيسر في وضع سطح المكتب) و`CVRInput.GripRight` (زر الفأرة الأيمن)، ولا تعالج المدخلات إلا إذا تحقّق الشرط `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

جرى التحقّق من كل ما في هذه الصفحة على بنية اللعبة الحالية (فرع public-scripting بتاريخ 2026-11-28، معرّف البنية 27001621) وعلى CCK 4.0.3-Preview.2-WASM (وحدة WASM بالإصدار 0.0.86). تستخدم نصوص الشخصيات الافتراضية الرابط نفسه، لذلك ينطبق عليها أيضًا عمود الاستدعاءات المخصّصة للعوالم. ومع ذلك، تكاد كل الاستدعاءات في عمود «يعمل في العنصر» تتعطّل في الشخصية الافتراضية، لأن بنية اللعبة الحالية لا تمنح نصوص الشخصيات سياق مالك، فيطرح كل عضو يتحقّق من صلاحية الوصول استثناءً. ويشمل ذلك كل أعضاء Unity باستثناء `Debug.Log*` و`Object.ToString` و`Object.GetHashCode`. ومن واجهات CVR وWASM، لا يعمل في الشخصيات الافتراضية سوى دوال القراءة في CVR التي لا تتحقّق من صلاحية الوصول، و`Networking` و`WasmUtils.GetOwnerContext` (انظر الملاحظة عن مالك الشخصية في صفحة [الأذونات والتحكّم في الوصول](/wasm/permissions/)).

## ماذا يعني أن الاستدعاء لا يُحدث أثرًا

تسجّل `WasmScripting.BindingManager.BindProp` الواجهات المربوطة للعناصر القابلة للاستدعاء. وقبل بدء تشغيل الوحدة، تضيف `WasmScripting.WasmVM` تنفيذًا صوريًا فارغًا لكل استيراد لا يعرّفه رابط العناصر. يعيد هذا التنفيذ نتيجة مصفّرة مثل `0` أو `false` أو متّجه صفري أو سلسلة نصية فارغة أو المرجع الخام `0` إذا كان الاستدعاء يعيد كائنًا. في البيئة الضيفة، المرجع `-1` وحده يُعامل على أنه `null`، لذا لا يكون الكائن الذي يعيده التنفيذ الصوري `null`، ويفشل عند أول محاولة لاستخدامه. التنفيذ الصوري نفسه لا يطرح استثناءً ولا يكتب شيئًا في السجل، ولذلك يبدو استدعاء دالة مخصّصة للعوالم من داخل عنصر قابل للاستدعاء وكأنه لم يُحدث أي أثر.

يختلف الأمر إذا كان العضو مربوطًا لكن التحقّق من صلاحية الوصول يرفض الاستدعاء. في هذه الحالة، يُطرح `WasmAccessDeniedException` داخل نصك البرمجي ويسجّل المضيف الخطأ في `Player.log` (انظر [أخطاء المصرّف وتنقيح الأخطاء](/wasm/errors-and-debugging/)).

## جدول الإمكانات في العناصر القابلة للاستدعاء

تشمل القراءة في الجدول دوال القراءة والدوال المخصّصة للقراءة فقط. وتقبل هذه الدوال أيّ كائن في المشهد باستثناء الأصول من نوع Prefab، أي الكائنات ذات النطاق `Self` أو `ExternalContent`. وتشمل الكتابة دوال الضبط والتعديل، وهي تقبل الكائنات داخل عنصرك وحده، أي ذات النطاق `Self`. لمعرفة صلاحيات الأعضاء التي لها شارات خاصة بها، راجع صفحات الأنواع في [مرجع الأنواع](/wasm/api/types/).

| النوع | يعمل في العنصر | مخصّص للعوالم فقط (تنفيذ صوري في العنصر) | غير مربوط في أي سياق |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | جميع الاستعلامات، وهي `Raycast` و`RaycastAll` و`RaycastNonAlloc` و`SphereCast*` و`BoxCast*` و`CapsuleCast*` و`Linecast` و`CheckSphere` و`CheckBox` و`CheckCapsule` و`OverlapSphere` و`OverlapBox` و`OverlapCapsule` و`ClosestPoint` و`ComputePenetration` و`GetIgnoreCollision` و`GetIgnoreLayerCollision` و`BakeMesh`. تتطلّب `IgnoreCollision` وجود مكوّنَي Collider داخل عنصرك. ويمكن قراءة `gravity` والإعدادات الأخرى | ضبط `Physics.gravity` | `OverlapSphereNonAlloc` و`OverlapBoxNonAlloc` و`OverlapCapsuleNonAlloc` و`IgnoreLayerCollision` و`Simulate` و`SyncTransforms` (تغيب عن وحدة CCK، لذلك يفشل التصريف أثناء البناء) |
| `UnityEngine.RaycastHit` | `point` و`normal` و`distance` و`collider` و`transform` و`rigidbody` و`articulationBody` و`triangleIndex` و`barycentricCoordinate` و`textureCoord` و`textureCoord2` و`lightmapCoord`. قراءة أيّ منها تستدعي المضيف | | |
| `UnityEngine.Camera` | `Camera.main` و`Camera.current` و`Camera.allCameras` وجميع دوال القراءة و`ScreenPointToRay` و`ViewportPointToRay` و`WorldToScreenPoint` والتحويلات الأخرى. تقتصر دوال الضبط على الكاميرات داخل عنصرك | `Render` و`RenderWithShader` و`RenderToCubemap` و`CopyFrom` ومخازن الأوامر | `CVR.CVRCamera` (انظر [كاميرات CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform` و`GameObject` | القراءة من أيّ كائن في المشهد (`position` و`rotation` و`forward` و`parent` و`Find` و`activeSelf` و`GetComponent`). والكتابة داخل عنصرك (`position` و`SetActive` و`SetParent`) | `Object.Instantiate` و`GameObject.AddComponent` و`new GameObject()` | |
| المُنشئات | القيم والكائنات المساعدة مثل `new MaterialPropertyBlock()` و`new Keyframe(...)` و`new AnimationCurve(...)` و`new Gradient()` و`new NavMeshPath()` | `new Material(...)` و`new Mesh()` وكل صيغ `new Texture2D(...)` و`new PhysicMaterial(...)` (لم يعد مربوطًا في أي سياق) و`new RenderTexture(...)` و`new Texture3D(...)` و`new Cubemap(...)` و`new AnimationClip()` و`new GameObject()`. يعيد التنفيذ الصوري للمُنشئ كائنًا بمرجع `0`، فتبدو قيمته غير فارغة مع أنه لا يشير إلى كائن فعلي | |
| `UnityEngine.Animator` | `GetFloat` و`GetBool` و`GetInteger` على أيّ مكوّن Animator في المشهد. وتعمل `SetFloat` و`SetBool` و`SetTrigger` على مكوّنات Animator داخل عنصرك | | |
| `UnityEngine.Input` | | جميع الأعضاء. تعيد `0` أو `false` أو سلسلة نصية فارغة | |
| `CVR.CVRInput` | جميع القراءات، ومنها `InteractRight` و`GripRight` و`Movement` و`Look` و`GetButtonDown` و`WasButtonDown`. راجع الملاحظات في [مدخلات CVR](/wasm/api/cvr-input/) | تغيّر دوال `Set*` نسختك وحدها | |
| `CVR.Player` و`CVR.LocalPlayer` | `LocalPlayer.PlayerObject` و`GetViewPoint` و`GetVoicePoint` و`GetNetworkId` و`GetUsername` و`GetCurrentHeight` و`GetSpawnedProps` و`LocalPlayer.Respawn` و`LocalPlayer.CharacterController` | | الدالتان `SetOriginPosition` و`SetOriginRotation` مربوطتان لكنهما تطرحان `NotImplementedException` |
| `CVR.AvatarPoint` | جميع دوال القراءة العشر (انظر [دوال مضيف CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp` و`GetSpawner` و`GetRootTransform` و`SetCollisionExcludeLayers`. تعمل `Destroy` على عميل اللاعب الذي استدعى العنصر فقط | | |
| `WasmScripting.Networking` | `SendMessage` و`OnReceiveMessage` و`WillMessageBeDropped` و`NetworkCloggedPercentage` و`Ping` | | |
| أحداث Unity | `Start` و`Update` و`FixedUpdate` وأحداث أحياز التشغيل والتصادم و`OnInputReady` وأحداث اللاعبين والعناصر القابلة للاستدعاء | | لا تُرسل أحداث `OnMouseDown` أو `OnMouseUp` أو `OnMouseEnter` أو سائر أحداث `OnMouse*` (انظر [الأحداث](/wasm/events/#mouse-events)) |
| `CVR.World` و`WorldSettings` و`WorldPermissions` و`FileStorage` | | جميع الأعضاء | |

تعمل أيضًا صيغ التحميل الزائد التي تأخذ شعاعًا. تتوفّر صيغة `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` والصيغ التي تأخذ نقطة منشأ واتجاهًا. و`Ray` و`RaycastHit` بنيتان بسيطتان تُنسخان عبر الذاكرة الخطية. وكل استعلام يقبل `QueryTriggerInteraction` في Unity يقبله هنا ويمرّره كما هو.

## صوّب من منظور اللاعب

ترتبط `Camera.main` بالعناصر القابلة للاستدعاء وتعيد الكاميرا الرئيسية للعبة، وهي كاميرا منظور اللاعب المحلي. توجّه اللعبة مؤشّرها في وضع سطح المكتب باستخدام `Camera.main` (`ABI_RC.Core.InteractionSystem.ControllerRay`)، ويمرّ متّجه الكاميرا الأمامي عبر علامة التصويب في هذا الوضع. بما أن الكاميرا خارج عنصرك، فنطاقها `ExternalContent`. يمكنك قراءة `transform.position` و`transform.forward`، لكن أي محاولة لضبط خصائصها تطرح استثناءً.

استخدم `LocalPlayer.PlayerObject.GetViewPoint()` عند غياب الكاميرا. تعيد الدالة مكوّن Transform تابعًا لعظمة رأس الشخصية الافتراضية عند موضع رؤيتها، فيدور متّجهه الأمامي مع العظمة. تعتمد مطابقة زاوية ميل عظمة الرأس لزاوية ميل كاميرا سطح المكتب على الشخصية الافتراضية والحركيات العكسية (IK)، ولم تُؤكَّد المطابقة التامة. إذا لم تستخدم الشخصية هيكلًا بشريًا، تقع نقطة الرؤية البديلة على ارتفاع 1.6 m فوق جذر اللاعب، وتتّجه إلى الأمام في اتجاه الجذر من دون ميل. استخدم `Camera.main` عندما تحتاج إلى مطابقة علامة التصويب.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## اقرأ النقرات في وضع سطح المكتب وفي الواقع الافتراضي

في وضع سطح المكتب، تربط إعدادات اللعبة الافتراضية زر الفأرة الأيسر بالإجراء Interact والأيمن بالإجراء Grab (عبر `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` والإجراءات من `DesktopControls`). تغذّي هذه الإجراءات `CVRInput.InteractRight` و`CVRInput.GripRight`، إلى جانب البتّين `CVRButton.InteractRight` و`CVRButton.GripRight`. وفي الواقع الافتراضي، تأتي قيم الحقول نفسها من زر الزناد وزر القبضة في وحدة التحكّم اليمنى. تُكتب `CVRInput` في كل آلة افتراضية، بما فيها الآلات الخاصة بالعناصر القابلة للاستدعاء، مرة واحدة لكل إطار إدخال.

اكتشف لحظة الضغط بمقارنة الإطار الحالي بالسابق. في وحدة CCK الحالية، تعيد `WasPressedThisFrame` و`WasReleasedThisFrame` كلتاهما القيمة true عند أيّ تغيّر، فلا تميّزان الضغط من الإفلات (انظر [مدخلات CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

لا يتضمّن `CVRInput` علمًا يدلّ على أن قائمة مفتوحة أو أن المستخدم يكتب. إذا احتجت إلى تجاهل النقرات الموجّهة إلى قائمة، أضف `CVRParameterStream` داخل العنصر كي يكتب `IsAnyMenuOpen` و`ChatBoxIsTyping` و`GrippedObjectRight` في مكوّن Animator، ثم اقرأها من النص البرمجي باستخدام `Animator.GetFloat`. يمكن للمكوّن نفسه أن يكتب `TriggerRightValue` و`GripRightValue` أيضًا. تقرأ اللعبة هاتين القيمتين من حقول مدير المدخلات نفسها التي تأتي منها `CVRInput.InteractRight` و`CVRInput.GripRight`. ولم يتأكّد ما إذا كانت اللعبة تصفّر هذه المدخلات أصلًا عندما يكون التركيز على قائمة.

لا يُحدث `UnityEngine.Input.GetMouseButton` أثرًا داخل العنصر القابل للاستدعاء. لا يربط رابط العناصر أيّ عضو من `Input`، لذلك يعيد هذا الاستدعاء `false` دائمًا.

## افحص الإصابة بشعاع من عنصر قابل للاستدعاء

يجمع المثال الطرق السابقة. نسخة اللاعب الذي استدعى العنصر هي الوحيدة التي تعالج المدخلات، ويأتي اتجاه التصويب من منظور اللاعب. ويتحقّق النص البرمجي من كل إصابة قبل تتبّع التسلسل الهرمي للكائنات.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

يعالج فحص النطاق الحالات الاستثنائية. في بنية اللعبة الحالية، يأخذ كل كائن موجود في المشهد، بما في ذلك اللاعبون وكائنات اللعبة الموسومة بـ `ABI_INTERNAL_OBJECT`، النطاق `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`)، ولذلك يمكنك قراءة مكوّن Transform الخاص به. ترفض جميع دوال القراءة مرجعًا بنطاق `None`، كما في حالة أصل من نوع Prefab. وإذا أُتلف مكوّن Collider بعد أن حصلت على نتيجة الإصابة، فسيطرح الاستدعاء التالي عليه `WasmInvalidHandleException`، بينما تعيد `GetScopeContext` له `None`. يكلّف الفحص استدعاءً واحدًا للمضيف ويمنع طرح استثناء في أثناء معالجة المدخلات إذا أصاب الشعاع شيئًا غير متوقّع. لا تزال الكتابة تتطلّب النطاق `Self`، لذا افحص هذا البت قبل تحريك الكائن المصاب أو تبديل حالته.

يعرّف تعداد النطاقات في اللعبة أيضًا `GameInternal` (القيمة 4)، لكن بنية اللعبة الحالية لا تعيّنه في أي مسار تنفيذ، ولا تتضمّن نسخة التعداد في وحدة CCK هذا الاسم. أفاد بعض منشئي العناصر بظهور أخطاء وصول عند استخدام مكوّن Transform للاعب أو لكائن في اللعبة أصابه شعاع. لا تطرح بنية اللعبة الحالية هذا الخطأ عند القراءة، فإذا ظهر لك فتحقّق ممّا إذا كان الاستدعاء يكتب قيمة أو كان الكائن قد أُتلف بالفعل.

## منطق يقتصر على المالك

يعمل النص البرمجي للعنصر على كل عميل حمّل العنصر. تعيد `WasmUtils.GetOwnerContext()` القيمة `CVRScriptOwnerContext.Self` على عميل اللاعب الذي استدعى العنصر، و`Other` على سائر العملاء. لذا لا تقرأ المدخلات أو تحرّك العنصر أو ترسل رسائل الحالة المعتمدة إلا إذا كانت القيمة `Self`. ويُرفض استدعاء `Prop.Destroy()` على أيّ عميل سياقه `Other`. راجع صفحة [الأذونات والتحكّم في الوصول](/wasm/permissions/) للاطّلاع على جميع عمليات التحقّق.

## مزامنة الحالة لمن ينضمّ لاحقًا

تعمل مزامنة العناصر في اللعبة بصورة مستقلّة عن الاتصال عبر الشبكة في النصوص البرمجية، ولا تستهلك شيئًا من ميزانية نصك. ولم يتأكّد من الشيفرة ما إذا كانت المزامنة تلتقط حركة الجذر عندما يحرّكه نصك البرمجي وحده. يفيد بعض المنشئين بأنها تلتقط الحركة عندما يشغّل العنصر أيضًا `CVRParameterStream` على عميل اللاعب الذي استدعاه، لذا اختبرها في جلسة قبل الاعتماد عليها.

يبقى أيّ قرار آخر يتّخذه نصك البرمجي محليًا، سواء كان اختيارًا أو نتيجةً أو ترتيبًا، إلى أن ترسله باستخدام `Networking.SendMessage`. لكل آلة افتراضية لعنصر ميزانية مستقلة بمعدل مستمرّ قدره 8 KB/s، وحدّ إرسال لحظي قدره 32 KB، وطابور يسع 256 KB. لا يحتفظ المضيف بسجل للرسائل، لذلك لا يتلقّى العميل الذي يحمّل العنصر لاحقًا أيّ رسالة أُرسلت قبل تحميله. اجعل النسخة التي تأخّر تحميلها تطلب الحالة الحالية من اللاعب الذي استدعى العنصر داخل `Start`، كما في مثال [رمي النرد](/wasm/examples/prop/dice-roller/). تجد التفاصيل وقواعد إسقاط الرسائل من دون تنبيه في صفحة [الاتصال عبر الشبكة](/wasm/networking/#props).

## لماذا لا يُحدث الاستدعاء أثرًا

تحقّق من الأسباب المحتملة بالترتيب التالي.

1. الاستدعاء مخصّص للعوالم فقط، فيعطيه رابط العناصر تنفيذًا صوريًا (`Input` ودالة ضبط `Physics.gravity` و`Instantiate` و`new Material(...)` و`FileStorage`).
2. الحدث لا يُرسل أصلًا (`OnMouse*`).
3. تستهدف دالة الضبط كائنًا خارج عنصرك. يطرح الاستدعاء استثناءً في هذه الحالة، فابحث عنه في `Player.log`.
4. أُسقطت الرسالة بسبب ميزانية الاتصال عبر الشبكة. تخبرك `Networking.WillMessageBeDropped` مسبقًا إذا كانت ستُسقط.
5. تعمل الشيفرة على نسخة أحد المشاهدين، فينهي شرط التحقّق من المالك التنفيذ مبكرًا.

لمشكلات مرحلة البناء، راجع [استكشاف الأخطاء وإصلاحها](/wasm/troubleshooting/).

## تكلفة كل إطار

تحصل الآلة الافتراضية للعنصر على 2 إلى 50 ms لكل استدعاء من رصيد حوسبة قدره 500 ms، يتجدّد بمعدل 50 ms في الثانية (انظر [الحدود](/wasm/limits/)). يستدعي كل عضو من Unity المضيف، بما في ذلك كل دالة قراءة في `RaycastHit`، فاقرأ `hit.point` مرة واحدة واحفظه في متغيّر محلي. تخصّص `Physics.OverlapSphere` و`OverlapBox` و`OverlapCapsule` مصفوفة جديدة عند كل استدعاء، ولا توجد صيغة NonAlloc لاستعلامات التداخل. لذا شغّلها على فترات باستخدام مؤقّت متى أمكن. وإذا احتجت إلى نتائج إصابة كثيرة في كل إطار، فالدوال `RaycastNonAlloc` و`SphereCastNonAlloc` و`BoxCastNonAlloc` و`CapsuleCastNonAlloc` مربوطة ومتاحة.

احتفظ بمراجع `Camera.main` و`LocalPlayer.PlayerObject` ونقطة الرؤية لإعادة استخدامها، وحدّثها كل ثانية أو ثانيتين، لأن الكاميرا الرئيسية قد تتغيّر عندما ينتقل اللاعب بين سطح المكتب والواقع الافتراضي. تشرح صفحة [الأداء](/wasm/performance/) تفاصيل تكلفة الاستدعاءات.

## صفحات ذات صلة

تبيّن صفحة [أمثلة سياق العناصر القابلة للاستدعاء](/wasm/examples/prop/) ما يمكنك فعله وما ينبغي تجنّبه مع أمثلة، وتتيح لك صفحة [الواجهات المربوطة](/wasm/api/bindings-surface/) البحث في جميع الأعضاء، وتضمّ صفحة [كتابة النصوص البرمجية بمساعدة الذكاء الاصطناعي](/wasm/ai-assisted-authoring/) موجزًا لمساعدي البرمجة.
