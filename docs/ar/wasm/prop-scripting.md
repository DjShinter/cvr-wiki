---
title: "برمجة العناصر القابلة للاستدعاء"
description: "حدود استدعاءات WASM في العناصر القابلة للاستدعاء في ChilloutVR، مع أمثلة على التصويب من منظور اللاعب وقراءة النقرات وفحص الإصابة بشعاع وقصر التنفيذ على المالك ومزامنة الحالة."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

تتيح أداة ربط العناصر القابلة للاستدعاء لنصوصها البرمجية إجراء الاستعلامات الفيزيائية واستخدام `Camera.main` و`Player.GetViewPoint()` و`CVR.CVRInput` و`Networking`. وقد تلتبس قراءة المدخلات، إذ تعيد عمليات القراءة عبر `UnityEngine.Input` القيمة `0` أو `false` من دون الإبلاغ عن خطأ، ولا ترسل اللعبة أحداث `OnMouse*` إلى النصوص البرمجية أصلًا. لذلك يعتمد التصويب على `Camera.main`، مع الرجوع إلى `GetViewPoint()` عند غياب الكاميرا. وتُقرأ النقرات عبر `CVRInput.InteractRight` لزر الفأرة الأيسر في وضع سطح المكتب، وعبر `CVRInput.GripRight` للزر الأيمن، على أن تقتصر معالجة المدخلات على الحالة التي يتحقّق فيها الشرط `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

جرى التحقّق من جميع التفاصيل الواردة هنا على نسخة اللعبة الحالية (فرع public-scripting بتاريخ 2026-12-08، معرّف النسخة 27217775، الإصدار المستقر 2026.4.0 الذي يدعم البرمجة النصية)، وباستخدام CCK 4.0.3-Preview.2-WASM (وحدة WASM بالإصدار 0.0.86). وتستخدم نصوص الأفاتارات أداة الربط نفسها، فتسري عليها أيضًا القيود الواردة في عمود الاستدعاءات المخصّصة للعوالم. ومع ذلك، لا يكاد يعمل على الأفاتار شيء ممّا يرد في عمود «يعمل في العنصر»، فالنسخة الحالية من اللعبة لا تمنح نصوص الأفاتارات سياق مالك، ولذلك يطرح كل استدعاء يخضع للتحقّق من صلاحية الوصول استثناءً. ويشمل ذلك جميع أعضاء Unity باستثناء `Debug.Log*` و`Object.ToString` و`Object.GetHashCode`. ومن واجهات ChilloutVR وWASM، يقتصر ما يعمل على الأفاتار على دوال القراءة في ChilloutVR التي لا تخضع للتحقّق من صلاحية الوصول، وعلى `Networking` و`WasmUtils.GetOwnerContext`. وترد تفاصيل هذا القيد في الملاحظة عن سياق مالك الأفاتار في صفحة [الأذونات والتحكّم في الوصول](/wasm/permissions/).

## سلوك الاستدعاءات التي تبدو بلا أثر [#what-does-nothing-means]

تسجّل `WasmScripting.BindingManager.BindProp` الواجهات المتاحة للعناصر القابلة للاستدعاء، وقبل تشغيل الوحدة يزوّد `WasmScripting.WasmVM` كل استيراد لا تعرّفه أداة ربط العناصر بتنفيذ صوري فارغ. تكون النتيجة التي يعيدها هذا التنفيذ مصفّرة بحسب نوعها، فتكون `0` أو `false` أو متّجهًا صفريًا أو سلسلة نصية فارغة، أو المرجع الخام `0` إذا كان الاستدعاء يعيد كائنًا. ولا تعامل البيئة الضيفة إلا المرجع `-1` على أنّه `null`، لذلك لا يظهر الكائن الذي يعيده التنفيذ الصوري على أنّه `null`، وتفشل أوّل محاولة لاستخدامه. ولأن التنفيذ الصوري نفسه لا يطرح استثناءً ولا يكتب شيئًا في السجلّ، يبدو استدعاء دالة مخصّصة للعوالم من عنصر قابل للاستدعاء كأنه مرّ بلا أثر.

أمّا إذا كان العضو مربوطًا ورفض التحقّق من صلاحية الوصول استدعاءه، فيُطرح الاستثناء `WasmAccessDeniedException` داخل النص البرمجي ويسجّل المضيف الخطأ في `Player.log`. وترد تفاصيل هذه الحالة في صفحة [الأخطاء وتنقيحها](/wasm/errors-and-debugging/).

## جدول دعم الواجهات في العناصر القابلة للاستدعاء [#capability-matrix-for-props]

تشمل عمليات القراءة في الجدول دوال قراءة الخصائص والدوال التي لا تعدّل الكائن، وهي تقبل أيّ كائن في المشهد باستثناء أصول Prefab، أي الكائنات ذات النطاق `Self` أو `ExternalContent`. أمّا عمليات الكتابة فتشمل دوال الضبط والتعديل، ولا تقبل إلا الكائنات التابعة للعنصر الذي يشغّل النص البرمجي، أي ذات النطاق `Self`. وتبيّن الشارات في صفحات [مرجع الأنواع](/wasm/api/types/) حالة الدعم لكل عضو يحمل شارة خاصة به.

| النوع | يعمل في العنصر | مخصّص للعوالم فقط (تنفيذ صوري في العنصر) | غير مربوط في أي سياق |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | جميع الاستعلامات، وهي `Raycast` و`RaycastAll` و`RaycastNonAlloc` و`SphereCast*` و`BoxCast*` و`CapsuleCast*` و`Linecast` و`CheckSphere` و`CheckBox` و`CheckCapsule` و`OverlapSphere` و`OverlapBox` و`OverlapCapsule` و`ClosestPoint` و`ComputePenetration` و`GetIgnoreCollision` و`GetIgnoreLayerCollision` و`BakeMesh`. تتطلّب `IgnoreCollision` وجود مكوّنَي Collider داخل عنصرك. ويمكن قراءة `gravity` والإعدادات الأخرى | ضبط `Physics.gravity` | `OverlapSphereNonAlloc` و`OverlapBoxNonAlloc` و`OverlapCapsuleNonAlloc` و`IgnoreLayerCollision` و`Simulate` و`SyncTransforms` (تغيب عن وحدة CCK، لذلك يفشل التصريف أثناء البناء) |
| `UnityEngine.RaycastHit` | `point` و`normal` و`distance` و`collider` و`transform` و`rigidbody` و`articulationBody` و`triangleIndex` و`barycentricCoordinate` و`textureCoord` و`textureCoord2` و`lightmapCoord`. قراءة أيّ منها تستدعي المضيف | | |
| `UnityEngine.Camera` | `Camera.main` و`Camera.current` و`Camera.allCameras` وجميع دوال القراءة و`ScreenPointToRay` و`ViewportPointToRay` و`WorldToScreenPoint` والتحويلات الأخرى. تقتصر دوال الضبط على الكاميرات داخل عنصرك | `Render` و`RenderWithShader` و`RenderToCubemap` و`CopyFrom` ومخازن الأوامر | `CVR.CVRCamera` (انظر [كاميرات CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform` و`GameObject` | القراءة من أيّ كائن في المشهد (`position` و`rotation` و`forward` و`parent` و`Find` و`activeSelf` و`GetComponent`). والكتابة داخل عنصرك (`position` و`SetActive` و`SetParent`) | `Object.Instantiate` و`GameObject.AddComponent` و`new GameObject()` | |
| المُنشئات | القيم والكائنات المساعدة مثل `new MaterialPropertyBlock()` و`new Keyframe(...)` و`new AnimationCurve(...)` و`new Gradient()` و`new NavMeshPath()`، إلى جانب `new PhysicMaterial(...)` وصيغة التحميل الزائد ذات الوسائط الثمانية من `new Texture2D(...)`، إذ تربط اللعبة هذين المُنشئين عبر استيرادات التوافق مع Unity 2022 | `new Material(...)` و`new Mesh()` وسائر صيغ `new Texture2D(...)` و`new RenderTexture(...)` و`new Texture3D(...)` و`new Cubemap(...)` و`new AnimationClip()` و`new GameObject()`. يعيد التنفيذ الصوري للمُنشئ كائنًا بمرجع `0`، فتبدو قيمته غير فارغة مع أنه لا يشير إلى كائن فعلي | |
| `UnityEngine.Rigidbody` | القراءة من أيّ جسم في المشهد، بما في ذلك `velocity` و`drag` و`angularDrag`، إذ تُحيلها اللعبة إلى `linearVelocity` و`linearDamping` و`angularDamping` في Unity 6 على الترتيب. وتقتصر الكتابة واستدعاء `AddForce` على الأجسام داخل العنصر الذي يشغّل النص البرمجي | | `linearVelocity` و`linearDamping` وسائر أسماء Unity 6 (تغيب عن وحدة CCK، لذلك يفشل التصريف أثناء البناء) |
| `UnityEngine.Animator` | `GetFloat` و`GetBool` و`GetInteger` على أيّ مكوّن Animator في المشهد. وتعمل `SetFloat` و`SetBool` و`SetTrigger` على مكوّنات Animator داخل عنصرك | | |
| `UnityEngine.Input` | | جميع الأعضاء. تعيد `0` أو `false` أو سلسلة نصية فارغة | |
| `CVR.CVRInput` | جميع القراءات، ومنها `InteractRight` و`GripRight` و`Movement` و`Look` و`GetButtonDown` و`WasButtonDown`. راجع الملاحظات في [مدخلات CVR](/wasm/api/cvr-input/) | تغيّر دوال `Set*` نسختك وحدها | |
| `CVR.Player` و`CVR.LocalPlayer` | `LocalPlayer.PlayerObject` و`GetViewPoint` و`GetVoicePoint` و`GetNetworkId` و`GetUsername` و`GetCurrentHeight` و`GetSpawnedProps` و`LocalPlayer.Respawn` و`LocalPlayer.CharacterController` | | الدالتان `SetOriginPosition` و`SetOriginRotation` مربوطتان لكنهما تطرحان `NotImplementedException` |
| `CVR.AvatarPoint` | جميع دوال القراءة العشر (انظر [دوال مضيف CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp` و`GetSpawner` و`GetRootTransform` و`SetCollisionExcludeLayers`. تعمل `Destroy` على عميل اللاعب الذي استدعى العنصر فقط | | |
| `WasmScripting.Networking` | `SendMessage` و`OnReceiveMessage` و`WillMessageBeDropped` و`NetworkCloggedPercentage` و`Ping` | | |
| أحداث Unity | `Start` و`Update` و`FixedUpdate` وأحداث أحياز التشغيل والتصادم و`OnInputReady` وأحداث اللاعبين والعناصر القابلة للاستدعاء | | لا تُرسل أحداث `OnMouseDown` أو `OnMouseUp` أو `OnMouseEnter` أو سائر أحداث `OnMouse*` (انظر [الأحداث](/wasm/events/#mouse-events)) |
| `CVR.World` و`WorldSettings` و`WorldPermissions` و`FileStorage` | | جميع الأعضاء | |

تعمل أيضًا صيغ التحميل الزائد التي تستقبل شعاعًا، إذ تتوفّر صيغة `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` إلى جانب الصيغ التي تستقبل نقطة انطلاق واتجاهًا. وكلّ من `Ray` و`RaycastHit` بنية بسيطة تُنسخ عبر الذاكرة الخطية. وإذا كان الاستعلام يقبل `QueryTriggerInteraction` في Unity، فإنه يقبله هنا أيضًا ويمرّره دون تغيير.

## التصويب من منظور اللاعب [#aim-from-the-players-view]

تتيح واجهات الربط للعناصر القابلة للاستدعاء الوصول إلى `Camera.main`، التي تعيد كاميرا اللعبة الرئيسية المعنيّة بعرض منظور اللاعب المحلي. وتستخدم اللعبة `Camera.main` نفسها لتوجيه مؤشّرها في وضع سطح المكتب (`ABI_RC.Core.InteractionSystem.ControllerRay`)، إذ يمرّ متّجه الكاميرا الأمامي عبر علامة التصويب في هذا الوضع. ولأنّ الكاميرا تقع خارج العنصر القابل للاستدعاء، يكون نطاقها `ExternalContent`، فتُتاح قراءة `transform.position` و`transform.forward`، بينما تطرح أيّ محاولة لضبط خاصية في الكاميرا استثناءً.

عند غياب الكاميرا، تُستخدم الدالة `LocalPlayer.PlayerObject.GetViewPoint()` بديلًا عنها، فهي تعيد مكوّن Transform عند نقطة رؤية الأفاتار، يتبع عظمة الرأس في التسلسل الهرمي ويدور متّجهه الأمامي معها. ويتوقّف توافق زاوية ميل عظمة الرأس مع زاوية ميل كاميرا سطح المكتب على الأفاتار والحركيات العكسية (IK)، ولم تُؤكَّد المطابقة التامّة بينهما. وإذا لم يكن للأفاتار هيكل بشري، تقع نقطة الرؤية البديلة على ارتفاع 1.6 متر فوق جذر اللاعب، وتتّجه إلى الأمام في اتجاه الجذر من دون أيّ ميل. وعند اشتراط مطابقة علامة التصويب، يكون التصويب عبر `Camera.main`.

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

## قراءة النقرات في وضع سطح المكتب والواقع الافتراضي [#read-clicks-on-desktop-and-in-vr]

تربط إعدادات اللعبة الافتراضية في وضع سطح المكتب زر الفأرة الأيسر بالإجراء Interact والأيمن بالإجراء Grab، وذلك عبر `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` الذي يستخدم الإجراءين من `DesktopControls`. وتحدّد هذه الإجراءات قيم `CVRInput.InteractRight` و`CVRInput.GripRight` والبتّين `CVRButton.InteractRight` و`CVRButton.GripRight`. وفي الواقع الافتراضي، يحدّد الزناد وزرّ القبضة في وحدة التحكّم اليمنى قيم الحقول نفسها. وتكتب اللعبة بيانات `CVRInput` في كل آلة افتراضية، بما في ذلك الآلات الخاصّة بالعناصر القابلة للاستدعاء، مرّةً واحدة في كل إطار إدخال.

يمكن رصد لحظة الضغط بمقارنة حالة الزرّ في إطار الإدخال الحالي بحالته في الإطار السابق. ففي وحدة CCK الحالية، تعيد كلٌّ من `WasPressedThisFrame` و`WasReleasedThisFrame` القيمة true عند أيّ تغيّر في الحالة، فلا يمكن التمييز بين الضغط والإفلات بالاعتماد عليهما. وترد تفاصيل هذا القيد في صفحة [مدخلات CVR](/wasm/api/cvr-input/#caveats-in-module-0086).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

لا يوفّر `CVRInput` مؤشّر حالة يدلّ على وجود قائمة مفتوحة أو على أنّ المستخدم يكتب. وعند الحاجة إلى تجاهل النقرات الموجّهة إلى قائمة، يُضاف مكوّن `CVRParameterStream` داخل العنصر ليكتب قيم `IsAnyMenuOpen` و`ChatBoxIsTyping` و`GrippedObjectRight` في مكوّن Animator، فيقرأها النص البرمجي باستخدام `Animator.GetFloat`. ويمكن للمكوّن نفسه كتابة `TriggerRightValue` و`GripRightValue` أيضًا، إذ تقرأ اللعبة هاتين القيمتين من حقول مدير المدخلات نفسها التي تستمدّ منها قيم `CVRInput.InteractRight` و`CVRInput.GripRight`. ولم يتأكّد ما إذا كانت اللعبة تصفّر هذه المدخلات أصلًا عندما تكون إحدى القوائم موضع التركيز.

لا يُحدث `UnityEngine.Input.GetMouseButton` أثرًا داخل العنصر القابل للاستدعاء، فأداة ربط العناصر لا تتيح أيّ عضو من `Input`، ولذلك يعيد هذا الاستدعاء `false` دائمًا.

## فحص الإصابة بشعاع من عنصر قابل للاستدعاء [#raycasting-from-a-prop]

يجمع المثال الخطوات السابقة، فتقتصر معالجة المدخلات على نسخة العنصر لدى اللاعب الذي استدعاه، ويُستمدّ اتجاه التصويب من منظور اللاعب. ويتحقّق النص البرمجي من كلّ إصابة قبل تتبّع التسلسل الهرمي للكائنات.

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

يفيد فحص النطاق في الحالات الاستثنائية. ففي نسخة اللعبة الحالية، يحصل كل كائن موجود فعليًا في المشهد، بما في ذلك اللاعبون وكائنات اللعبة نفسها الموسومة بـ `ABI_INTERNAL_OBJECT`، على النطاق `ExternalContent` (وفقًا للدالة `WasmScripting.WasmAccessManager.GetWrappedObjectScope`)، وهو ما يتيح قراءة مكوّن Transform الخاص به. وفي المقابل، ترفض جميع عمليات القراءة أيّ مرجع نطاقه `None`، كما في حالة أصل من نوع Prefab. وإذا أُتلف مكوّن Collider بعد تسجيل نتيجة الإصابة، يطرح الاستدعاء التالي عليه الاستثناء `WasmInvalidHandleException`، بينما تعيد `GetScopeContext` القيمة `None` لهذا المكوّن. ويضيف الفحص استدعاءً واحدًا للمضيف، لكنه يحول دون طرح استثناء وسط معالجة المدخلات إذا أصاب الشعاع كائنًا غير متوقّع. ولأن الكتابة تظلّ مشروطة بالنطاق `Self`، يلزم التحقّق من البتّ المقابل له قبل تحريك الكائن الذي أصابه الشعاع أو تبديل حالته.

يتضمّن تعداد النطاقات في اللعبة أيضًا `GameInternal` (القيمة 4)، لكن لا يوجد في النسخة الحالية مسار تنفيذ يُسنِد هذا النطاق، كما لا يرد اسمه في نسخة التعداد ضمن وحدة CCK. وقد أبلغ بعض منشئي العناصر عن أخطاء في صلاحية الوصول عند التعامل مع مكوّن Transform للاعب أو لكائن في اللعبة أصابه شعاع. وبما أنّ القراءة لا تسبّب هذا الخطأ في النسخة الحالية، فعند ظهوره يكون موضع التحقّق هو ما إذا كان الاستدعاء يكتب قيمة أو ما إذا كان الكائن قد أُتلف بالفعل.

## التنفيذ على عميل المالك فقط [#owner-only-logic]

يشغّل كل عميل حمّل العنصر نصّه البرمجي، لكن `WasmUtils.GetOwnerContext()` تعيد `CVRScriptOwnerContext.Self` على عميل اللاعب الذي استدعى العنصر و`Other` على بقية العملاء. لذا تقتصر قراءة المدخلات وتحريك العنصر وإرسال الرسائل التي تصدر عن صاحب سلطة التحكّم على الحالة التي تكون فيها القيمة `Self`. وترفض اللعبة أصلًا استدعاء `Prop.Destroy()` من أيّ عميل سياقه `Other`. وترد جميع عمليات التحقّق في صفحة [الأذونات والتحكّم في الوصول](/wasm/permissions/).

## مزامنة الحالة لمن ينضمّ لاحقًا [#syncing-state-and-late-joiners]

تزامن اللعبة العناصر القابلة للاستدعاء بمعزل عن اتصال النصوص البرمجية عبر الشبكة، فلا تُحتسب هذه المزامنة ضمن ميزانية النص البرمجي. ولم يتأكّد من الشيفرة ما إذا كانت اللعبة تزامن حركة جذر العنصر إذا كان النص البرمجي وحده هو الذي يحرّكه. ويفيد بعض المنشئين بأنّ الحركة تتزامن إذا شغّل العنصر أيضًا مكوّن `CVRParameterStream` على عميل اللاعب الذي استدعاه، لذا يُستحسن اختبار ذلك في جلسة قبل الاعتماد عليه.

يظلّ ما يحدّده النص البرمجي من حالة أخرى، كالاختيار أو النقاط أو الترتيب، محليًا إلى أن يُرسَل باستخدام `Networking.SendMessage`. ولكل آلة افتراضية خاصّة بعنصر ميزانية مستقلّة تتيح معدل إرسال مستمرًّا قدره 8 KB/s، وحدّ إرسال لحظيًا قدره 32 KB، وطابورًا يسع 256 KB. ولأنّ المضيف لا يحتفظ بسجلّ للرسائل، لا تصل إلى العميل الذي يحمّل العنصر لاحقًا أيّ رسالة أُرسلت قبل التحميل. ولحصوله على الحالة الراهنة، يُضبط النص البرمجي بحيث تطلب نسخة العنصر لدى ذلك العميل الحالة من اللاعب الذي استدعاه داخل `Start`، كما في مثال [رمي النرد](/wasm/examples/prop/dice-roller/). وترد التفاصيل وقواعد إسقاط الرسائل من دون إشعار في صفحة [الاتصال عبر الشبكة](/wasm/networking/#props).

## لماذا لا يُحدث الاستدعاء أثرًا؟ [#why-a-call-silently-does-nothing]

تُراجَع الأسباب المحتملة بالترتيب الآتي.

1. إذا كان الاستدعاء مخصّصًا للعوالم، تضع أداة ربط العناصر تنفيذًا صوريًا مكانه، كما في `Input` ودالة ضبط `Physics.gravity` و`Instantiate` و`new Material(...)` و`FileStorage`.
2. قد لا ترسل اللعبة الحدث أصلًا، كما هي الحال مع أحداث `OnMouse*`.
3. ابحث في `Player.log` عن الاستثناء الذي تطرحه دالة الضبط إذا استهدفت كائنًا خارج العنصر الذي يشغّل النص البرمجي.
4. قد تُسقِط اللعبة الرسالة بسبب ميزانية الاتصال عبر الشبكة، وتبيّن `Networking.WillMessageBeDropped` مسبقًا ما إذا كانت الرسالة ستُسقَط.
5. عندما تعمل الشيفرة على نسخة العنصر لدى أحد المشاهدين، ينهي شرط التحقّق من المالك التنفيذ مبكرًا.

أمّا أسباب المشكلات التي تظهر أثناء البناء، فترد في صفحة [استكشاف الأخطاء وإصلاحها](/wasm/troubleshooting/).

## تكلفة كل إطار [#cost-per-frame]

يُتاح للآلة الافتراضية الخاصّة بالعنصر ما بين 2 و50 ملّي ثانية لكل استدعاء، من رصيد حوسبة قدره 500 ملّي ثانية يتجدّد بمعدّل 50 ملّي ثانية في الثانية. وترد تفاصيل الميزانية في صفحة [الحدود](/wasm/limits/). ويتطلّب استخدام أيّ عضو من Unity استدعاءً للمضيف، بما في ذلك كلّ دالة قراءة في `RaycastHit`، لذا تكفي قراءة `hit.point` مرّةً واحدة وتخزين القيمة في متغيّر محلي. وتخصّص دوال `Physics.OverlapSphere` و`OverlapBox` و`OverlapCapsule` مصفوفة جديدة عند كل استدعاء. ولغياب صيغة NonAlloc لاستعلامات التداخل، يُفضّل تشغيلها على فترات يحدّدها مؤقّت متى أمكن. أمّا عند الحاجة إلى عدد كبير من الإصابات في كل إطار، فتتيح واجهات الربط الدوال `RaycastNonAlloc` و`SphereCastNonAlloc` و`BoxCastNonAlloc` و`CapsuleCastNonAlloc`.

يمكن تخزين مراجع `Camera.main` و`LocalPlayer.PlayerObject` ونقطة الرؤية مؤقّتًا لإعادة استخدامها، مع تحديثها كلّ ثانية أو ثانيتين، فقد تتغيّر الكاميرا الرئيسية حين ينتقل اللاعب بين وضع سطح المكتب والواقع الافتراضي. وتشرح صفحة [الأداء](/wasm/performance/) بالتفصيل كيفية احتساب تكلفة الاستدعاءات.

## صفحات ذات صلة [#related]

توضّح صفحة [أمثلة سياق العناصر القابلة للاستدعاء](/wasm/examples/prop/) بأمثلة عملية الأساليب التي تصلح في هذا السياق وتلك التي ينبغي تجنّبها، وتتيح صفحة [الواجهات المربوطة](/wasm/api/bindings-surface/) البحث في جميع الأعضاء. وتضمّ صفحة [كتابة النصوص البرمجية بمساعدة الذكاء الاصطناعي](/wasm/ai-assisted-authoring/) موجزًا موجّهًا إلى أدوات المساعدة في البرمجة.
