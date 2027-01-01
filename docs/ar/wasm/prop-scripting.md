---
title: "دليل برمجة العناصر القابلة للاستدعاء"
description: "إمكانات نص WASM لعناصر ChilloutVR القابلة للاستدعاء، وملكيتها ومصيرها عند مغادرة من استدعاها، ووصفات التصويب والنقر وفحص الإصابة بشعاع والمزامنة."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "dadb70bfd1c1"
---

يعمل نص العنصر القابل للاستدعاء على كل عميل حمّل العنصر ويسمح بتشغيل نصوصه البرمجية (افتراضيًا اللاعب الذي استدعاه وأصدقاؤه)، ولا يقتصر على اللاعب الذي استدعاه. ويمكنه إجراء الاستعلامات الفيزيائية واستخدام `Camera.main` ونقطة رؤية اللاعب و`CVRInput` و`Networking`، وتعديل الكائنات داخل العنصر نفسه. وأكثر ما يلتبس على منشئي العناصر هو قراءة المدخلات، إذ تعيد عمليات القراءة باستخدام `UnityEngine.Input` القيمة `0` أو `false` دون خطأ، ولا ترسل اللعبة أحداث `OnMouse*` إلى النصوص البرمجية مطلقًا. والطريقة التي تعمل هي التصويب باستخدام `Camera.main` والرجوع إلى `GetViewPoint()` عند غيابها، وقراءة النقرات عبر `CVRInput.InteractRight` (زر الفأرة الأيسر في وضع سطح المكتب) و`CVRInput.GripRight` (زر الفأرة الأيمن)، وقصر معالجة المدخلات على النسخة لدى اللاعب الذي استدعى العنصر.

جرى التحقّق من كل ما يرد في هذه الصفحة على نسخة اللعبة الحالية (public-scripting بتاريخ 2027-01-01، معرّف النسخة 27823568) وCCK 4.0.3-Preview.2-WASM (وحدة WASM بالإصدار 0.0.86). تتاح لنصوص الأفاتارات مجموعة الاستدعاءات نفسها المتاحة للعناصر القابلة للاستدعاء، لكن نسخة اللعبة الحالية لا تعيّن لها مالكًا. لذلك تطرح استدعاءات Unity في الأفاتار جميعها تقريبًا استثناءً (لا تعمل سوى `Debug.Log*` و`Object.ToString` و`Object.GetHashCode`)، ولا تعمل من بقية الاستدعاءات إلا دوال قراءة CVR و`Networking` و`WasmUtils.GetOwnerContext` (انظر [نطاق وصول النص البرمجي](/wasm/permissions/)).

## ملكية العنصر القابل للاستدعاء [#who-owns-a-prop]

تبيّن `WasmUtils.GetOwnerContext()` لكل نسخة السياق الذي تعمل فيه.

| النسخة | `GetOwnerContext()` | ما يمكنها فعله |
| --- | --- | --- |
| عميل اللاعب الذي استدعى العنصر | `CVRScriptOwnerContext.Self` | كل ما يرد أدناه، بالإضافة إلى الاستدعاءات المخصّصة للمالك مثل `Prop.Destroy()`. |
| كل عميل آخر | `CVRScriptOwnerContext.Other` | عمليات القراءة والكتابة نفسها على نسخته الخاصة من العنصر. وتطرح الاستدعاءات المخصّصة للمالك استثناءً برسالة `requires Self owner context, this script runs as Other`. |

تنفّذ كل نسخة `Start` و`Update` وسائر الأحداث، ويمكن لكل نسخة تحريك الكائنات داخل نسختها من العنصر أو تبديل حالتها. وتظل هذه التغييرات محلية لدى العميل ما لم تنقلها آلية مزامنة العناصر في اللعبة أو يرسلها النص البرمجي باستخدام `Networking`. لذلك تقتصر قراءة المدخلات وتعديل الحالة المشتركة وإرسال الرسائل التي تعتمدها النسخ الأخرى على نسخة اللاعب الذي استدعى العنصر، وتتبع النسخ الأخرى ما يرسله. وتعيد `Prop.GetCurrentProp().GetSpawner()` اللاعب الذي استدعى العنصر على هيئة `Player`، وتقارن النسخ الأخرى مرسِل الرسالة بهذه القيمة.

يُحدَّد المالك عند تحميل النسخة ولا يتغيّر طوال تشغيلها، وهو أمر يؤثر في سلوك العنصر عند مغادرة اللاعب الذي استدعاه.

## مغادرة اللاعب الذي استدعى العنصر [#when-the-spawner-leaves]

تزيل اللعبة عناصر اللاعب عندما يطلب منها الخادم ذلك. وإذا بقي عنصر بعد مغادرة اللاعب الذي استدعاه، تستمر نسخه المتبقّية في العمل بصفة `Other`. فلا تصبح أي نسخة مالكة، وتتوقّف الشيفرة المشروطة بالملكية لدى جميع العملاء، وتعيد `GetSpawner()` لاعبًا يساوي `null` عند المقارنة. وتظل النسخ تتلقّى الحدث `OnPlayerLeft` مع اللاعب الذي استدعى العنصر، ويمكن عندها تجميد العنصر أو إخفاء أدوات التحكّم التي لم يعد لها أثر.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## الاستدعاءات التي تعمل في العنصر القابل للاستدعاء [#what-works-in-a-prop]

تشمل عمليات القراءة دوال القراءة والدوال التي لا تعدّل الكائن، وهي تعمل على أي كائن في المشهد باستثناء أصول Prefab. وتشمل عمليات الكتابة دوال الضبط والتعديل، وهي تعمل على الكائنات داخل العنصر نفسه فقط، وتطرح استثناءً عند استدعائها على أي كائن آخر. أما الاستدعاء المخصّص للعوالم فيُصرَّف ويُحمَّل في العنصر القابل للاستدعاء لكنه بلا أثر، إذ يعيد `0` أو `false` أو قيمة فارغة أو كائنًا لا يساوي `null` لكن تفشل أول محاولة لاستخدامه، دون استثناء أو سطر في السجلّ. وترد حالة دعم كل عضو يحمل شارة خاصة به في صفحات [مرجع الأنواع](/wasm/api/types/).

| النوع | يعمل في العنصر | مخصّص للعوالم (بلا أثر في العنصر) | غير متاح |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | جميع الاستعلامات: `Raycast` و`RaycastAll` و`RaycastNonAlloc` و`SphereCast*` و`BoxCast*` و`CapsuleCast*` و`Linecast` و`CheckSphere` و`CheckBox` و`CheckCapsule` و`OverlapSphere` و`OverlapBox` و`OverlapCapsule` و`ClosestPoint` و`ComputePenetration` و`GetIgnoreCollision` و`GetIgnoreLayerCollision` و`BakeMesh`. تتطلّب `IgnoreCollision` وجود مكوّنَي Collider داخل العنصر نفسه. وتتاح قراءة `gravity` والإعدادات الأخرى | ضبط `Physics.gravity` | `OverlapSphereNonAlloc` و`OverlapBoxNonAlloc` و`OverlapCapsuleNonAlloc` و`IgnoreLayerCollision` و`Simulate` و`SyncTransforms` (غير موجودة في وحدة CCK، ولذلك يفشل التصريف أثناء البناء) |
| `UnityEngine.RaycastHit` | `point` و`normal` و`distance` و`collider` و`transform` و`rigidbody` و`articulationBody` و`triangleIndex` و`barycentricCoordinate` و`textureCoord` و`textureCoord2` و`lightmapCoord`. كل واحد منها استدعاء منفصل إلى اللعبة | | |
| `UnityEngine.Camera` | `Camera.main` و`Camera.current` و`Camera.allCameras` وجميع دوال القراءة و`ScreenPointToRay` و`ViewportPointToRay` و`WorldToScreenPoint` والتحويلات الأخرى. تقتصر دوال الضبط على الكاميرات داخل العنصر نفسه | `Render` و`RenderWithShader` و`RenderToCubemap` و`CopyFrom` ومخازن الأوامر | `CVR.CVRCamera` (انظر [كاميرات CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform` و`GameObject` | القراءة من أي كائن في المشهد (`position` و`rotation` و`forward` و`parent` و`Find` و`activeSelf` و`GetComponent`). والكتابة داخل العنصر نفسه (`position` و`SetActive` و`SetParent`) | `Object.Instantiate` و`GameObject.AddComponent` و`new GameObject()` | |
| المُنشئات | القيم والكائنات المساعدة: `new MaterialPropertyBlock()` و`new Keyframe(...)` و`new AnimationCurve(...)` و`new Gradient()` و`new NavMeshPath()`، بالإضافة إلى `new PhysicMaterial(...)` ومُنشئ واحد للأنسجة، وهو `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (يلزم تمرير `false` للوسيط `createUninitialized`، لأن اللعبة ترفض الأنسجة غير المهيّأة) | `new Material(...)` و`new Mesh()` وسائر صيغ `new Texture2D(...)` و`new RenderTexture(...)` و`new Texture3D(...)` و`new Cubemap(...)` و`new AnimationClip()` و`new GameObject()`. تعيد هذه الاستدعاءات كائنًا لا يساوي `null` لكنه لا يمثّل كائنًا فعليًا | |
| `UnityEngine.Rigidbody` | القراءة من أي جسم في المشهد، بما في ذلك `velocity` و`drag` و`angularDrag`، التي تربطها اللعبة بأعضاء Unity 6 وهي `linearVelocity` و`linearDamping` و`angularDamping` على الترتيب. وتقتصر الكتابة و`AddForce` على الأجسام داخل العنصر نفسه | | `linearVelocity` و`linearDamping` وسائر أسماء Unity 6 (غير موجودة في وحدة CCK، ولذلك يفشل التصريف أثناء البناء) |
| `UnityEngine.Animator` | `GetFloat` و`GetBool` و`GetInteger` على أي مكوّن Animator في المشهد. و`SetFloat` و`SetBool` و`SetTrigger` على مكوّنات Animator داخل العنصر نفسه | | |
| `UnityEngine.AudioSource` | `Play` و`Stop` و`PlayOneShot` و`PlayClipAtPoint` وجميع دوال القراءة ودوال الضبط مثل `volume` و`pitch` و`spatialBlend` و`spread` على مصادر الصوت داخل العنصر نفسه | ضبط `priority` و`spatialize`. وتعمل قراءة كلتا الخاصيتين | `SetSpatializerFloat` (تعيد `false` في جميع أنواع المحتوى) |
| `UnityEngine.Input` | | جميع الأعضاء. تعيد `0` أو `false` أو سلسلة نصية فارغة | |
| `CVR.CVRInput` | جميع عمليات القراءة: `InteractRight` و`GripRight` و`Movement` و`Look` و`GetButtonDown` و`WasButtonDown`. ترد بعض القيود في صفحة [مدخلات CVR](/wasm/api/cvr-input/) | تغيّر دوال `Set*` النسخة المحلية وحدها | |
| `CVR.Player` و`CVR.LocalPlayer` | `LocalPlayer.PlayerObject` و`GetViewPoint` و`GetVoicePoint` و`GetNetworkId` و`GetUsername` و`GetCurrentHeight` و`GetSpawnedProps` و`LocalPlayer.Respawn` و`LocalPlayer.CharacterController` | | تطرح `SetOriginPosition` و`SetOriginRotation` الاستثناء `NotImplementedException` |
| `CVR.AvatarPoint` | جميع دوال القراءة العشر (انظر [واجهة CVR البرمجية](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp` و`GetSpawner` و`GetRootTransform` و`SetCollisionExcludeLayers`. تعمل `Destroy` على عميل اللاعب الذي استدعى العنصر فقط | | |
| `CVR.Networking` | `SendMessage` و`OnReceiveMessage` و`WillMessageBeDropped` و`NetworkCloggedPercentage` و`Ping` | | |
| أحداث Unity | `Start` و`Update` و`FixedUpdate` وأحداث حيّز التشغيل والتصادم و`OnInputReady` وأحداث اللاعبين والعناصر القابلة للاستدعاء | | لا تُرسل اللعبة `OnMouseDown` و`OnMouseUp` و`OnMouseEnter` وسائر أحداث `OnMouse*` مطلقًا (انظر [الأحداث](/wasm/events/#mouse-events)) |
| `CVR.World` و`WorldSettings` و`WorldPermissions` و`FileStorage` | | جميع الأعضاء (انظر [أذونات العالم](world-permissions.md#props-and-avatars)) | |

تعمل صيغ التحميل الزائد لاستعلامات الأشعة أيضًا. تتاح `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` والصيغ التي تستقبل نقطة البداية والاتجاه، وكل استعلام يقبل `QueryTriggerInteraction` في Unity يقبلها هنا ويمرّرها دون تغيير.

لم تُدرج `Player.GetUserId()` في الجدول لأن نتيجتها تعتمد على العالم. فهي تعيد معرّفات المستخدمين الفعلية فقط بعد منح العالم الحالي إذن استخدامها، وتعيد معرّفًا مكوّنًا من أصفار في سائر الحالات.

## التصويب من منظور اللاعب [#aim-from-the-players-view]

تعمل `Camera.main` في العناصر القابلة للاستدعاء وتعيد الكاميرا الرئيسية للعبة، وهي منظور اللاعب المحلي. تستخدمها اللعبة لتوجيه مؤشرها في وضع سطح المكتب، ويمرّ متّجهها الأمامي في هذا الوضع عبر علامة التصويب. وتقع الكاميرا خارج العنصر القابل للاستدعاء، لذا يمكن قراءة `transform.position` و`transform.forward` منها، لكن ضبط أي شيء عليها يطرح استثناءً.

والبديل عند غياب الكاميرا هو `LocalPlayer.PlayerObject.GetViewPoint()`، وهي نقطة تقع على عظمة رأس الأفاتار في موضع رؤيته، لذا يدور متّجهها الأمامي مع عظمة الرأس. وفي غياب أفاتار بهيكل بشري تعود نقطة الرؤية إلى موضع يرتفع 1.6 متر فوق جذر اللاعب، وتتجه إلى الأمام وفق اتجاه الجذر دون أي ميل عمودي. وعندما يلزم تطابق التصويب مع علامة التصويب، تُستخدم `Camera.main`.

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

تربط تعيينات الأزرار الافتراضية في وضع سطح المكتب زر الفأرة الأيسر بإجراء Interact، والزر الأيمن بإجراء Grab. وتصل قيمهما إلى `CVRInput.InteractRight` و`CVRInput.GripRight`، وإلى البتّات `CVRButton.InteractRight` و`CVRButton.GripRight`. وفي الواقع الافتراضي تأتي قيم الحقول نفسها من الزناد وزر القبضة في وحدة التحكّم اليمنى. وتتلقّى جميع النصوص البرمجية، بما فيها نصوص العناصر القابلة للاستدعاء، قيمًا محدّثة من `CVRInput` مرة واحدة في كل إطار إدخال.

يمكن اكتشاف الضغط على الأزرار بمقارنة الإطار الحالي بالسابق. ففي وحدة CCK الحالية تعيد `WasPressedThisFrame` و`WasReleasedThisFrame` كلتاهما القيمة true عند حدوث أي تغيير، فلا يمكنهما التمييز بين الضغط والتحرير (انظر [مدخلات CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

لا تحتوي `CVRInput` على قيمة تشير إلى فتح قائمة أو كتابة المستخدم نصًا. ولتجاهل النقرات الموجّهة إلى القوائم، يمكن وضع مكوّن `CVRParameterStream` داخل العنصر ليكتب المعاملات `IsAnyMenuOpen` و`ChatBoxIsTyping` و`GrippedObjectRight` في مكوّن Animator، ثم قراءتها من النص البرمجي باستخدام `Animator.GetFloat`. ويمكن للمكوّن نفسه كتابة `TriggerRightValue` و`GripRightValue` اللذين تأتي قيمهما من المدخلات نفسها التي تغذّي `CVRInput.InteractRight` و`CVRInput.GripRight`. ولا تصفّر اللعبة هذه المدخلات أثناء فتح قائمة، ولذلك تصل النقرة على القائمة إلى `CVRInput.InteractRight` أيضًا.

لا تُحدث `UnityEngine.Input.GetMouseButton` أي أثر في العنصر القابل للاستدعاء وتعيد دائمًا `false`.

## فحص الإصابة بشعاع من عنصر قابل للاستدعاء [#raycasting-from-a-prop]

يجمع المثال التالي الخطوات السابقة. تقتصر معالجة المدخلات على نسخة اللاعب الذي استدعى العنصر، ويُحدَّد التصويب من منظور اللاعب، ويتحقّق النص البرمجي من كل إصابة قبل المرور عبر التسلسل الهرمي للكائنات.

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

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

يلزم كتابة `UnityEngine.Object` كاملة كما في المثال، لأن عملية البناء في CCK تضيف `using System;` وبعض مساحات الأسماء الأخرى إلى كل نص برمجي. لذا يصبح الاسم `Object` وحده ملتبسًا ويفشل البناء.

يعالج التحقّق من النطاق الحالات الاستثنائية. ففي نسخة اللعبة الحالية يُرجع كل كائن فعلي في المشهد، بما في ذلك اللاعبون وكائنات اللعبة نفسها، النطاق `ExternalContent`، لذا يُسمح بقراءة مكوّن Transform الخاص به. أما أصل Prefab فيُرجع `None` وتطرح كل قراءة منه استثناءً. وإذا دُمّر مكوّن Collider بعد الحصول على نتيجة الإصابة، تظل `GetScopeContext` تعيد نطاقه السابق ويطرح الاستدعاء التالي عليه استثناءً (يذكر السجلّ `NullReferenceException`). ويكون الشرط `o == null` صحيحًا للكائن المدمّر، ولهذا تتحقّق منه `Readable` أولًا. ويكلّف التحقّق استدعاءً واحدًا، ويمنع طرح استثناء في منتصف شيفرة معالجة المدخلات عند إصابة كائن غير متوقّع. وتظل عمليات الكتابة تتطلّب النطاق `Self`، لذا يلزم فحص هذا البتّ قبل تحريك الكائن المصاب أو تبديل حالته.

يذكر بعض منشئي العناصر القابلة للاستدعاء ظهور أخطاء في صلاحية الوصول عند استخدام مكوّن Transform للاعب أو لكائن أصابه شعاع. ولا تنتج نسخة اللعبة الحالية هذا الخطأ عند القراءة، لذا عند ظهوره يلزم التحقّق مما إذا كان الاستدعاء عملية كتابة. وإذا دُمّر الكائن منذ وقوع الإصابة، يظهر استثناء `NullReferenceException` بدلًا من ذلك.

## مزامنة الحالة واللاعبون المنضمّون لاحقًا [#syncing-state-and-late-joiners]

تعمل آلية مزامنة العناصر الخاصة باللعبة بصورة مستقلة عن الاتصال عبر الشبكة في النصوص البرمجية، ولا تكلّف النص البرمجي شيئًا. ويلزم اختبارها باستخدام عميلين قبل الاعتماد عليها لنقل الحركة التي يحدثها النص البرمجي. وإذا كان من الضروري أن يرى اللاعبون الآخرون موضع العنصر، فيمكن أيضًا إرسال الموضع باستخدام `Networking`.

تظل أي حالة أخرى يحدّدها النص البرمجي (مثل اختيار أو نتيجة أو ترتيب) لدى عميل واحد حتى يرسلها باستخدام `Networking.SendMessage`. ولكل عنصر مستدعى ميزانية مستقلة بمعدل إرسال مستمر قدره 8 كيلوبايت في الثانية، وحدّ إرسال لحظي قدره 32 كيلوبايت وطابور بسعة 256 كيلوبايت، ولا تصل رسائله إلا إلى نسخ العنصر المستدعى نفسه. ولا يُعاد إرسال الرسائل السابقة، فلا يتلقّى العميل الذي يحمّل العنصر لاحقًا أيًا مما أُرسل من قبل. لذلك يُفترض أن تطلب النسخة المتأخرة الحالة الحالية من اللاعب الذي استدعى العنصر في `Start`، وأن تقبل نسخته الطلبات وتردّ على مرسِلها. وتقدّم صفحة [الاتصال عبر الشبكة](networking.md#late-joiners) مثالًا كاملًا لعنصر قابل للاستدعاء، ويطبّق [رمي النرد](/wasm/examples/prop/dice-roller/) الأسلوب نفسه في نص برمجي أكبر.

## لماذا لا يُحدث الاستدعاء أي أثر ولا يظهر خطأ؟ [#why-a-call-silently-does-nothing]

يمكن التحقّق من الأسباب المحتملة بالترتيب التالي.

1. الاستدعاء مخصّص للعوالم، ولذلك فهو بلا أثر في العنصر القابل للاستدعاء (`Input` ودالة ضبط `Physics.gravity` ودالتا ضبط `AudioSource.priority` و`spatialize` و`Instantiate` و`new Material(...)` و`FileStorage`)، أو أن اللعبة لا تتيحه أصلًا (`AudioSource.SetSpatializerFloat`).
2. اللعبة لا ترسل الحدث مطلقًا (`OnMouse*`).
3. تستهدف دالة الضبط كائنًا خارج العنصر نفسه. يؤدي ذلك إلى طرح استثناء، لذا ابحث عنه في `Player.log`.
4. أُسقطت الرسالة بسبب حدود الاتصال عبر الشبكة (تتيح `Networking.WillMessageBeDropped` معرفة ذلك مسبقًا).
5. تعمل الشيفرة في نسخة ينهي فيها شرط التحقّق من الملكية التنفيذ مبكرًا، أو أن اللاعب الذي استدعى العنصر قد غادر ولم تعد أي نسخة مالكة.

ترد أسباب المشكلات التي تظهر أثناء البناء في صفحة [استكشاف الأخطاء وإصلاحها](/wasm/troubleshooting/).

## الكلفة في كل إطار [#cost-per-frame]

يُخصّص لنص العنصر القابل للاستدعاء من 2 إلى 50 ملّي ثانية لكل استدعاء من رصيد قدره 500 ملّي ثانية يتجدّد بمعدل 50 ملّي ثانية في الثانية (انظر [الحدود](/wasm/limits/)). ويؤدي استخدام أي عضو من Unity إلى استدعاء اللعبة، بما في ذلك كل دالة قراءة في `RaycastHit`، لذا تكفي قراءة `hit.point` مرة واحدة في متغيّر محلي. وتخصّص `Physics.OverlapSphere` و`OverlapBox` و`OverlapCapsule` مصفوفة جديدة عند كل استدعاء، ولا تتاح لها صيغ NonAlloc هنا، لذا يُستحسن تنفيذها وفق مؤقّت عوضًا عن كل إطار متى أمكن. وعند الحاجة إلى نتائج إصابة كثيرة في كل إطار، تعمل `RaycastNonAlloc` و`SphereCastNonAlloc` و`BoxCastNonAlloc` و`CapsuleCastNonAlloc`.

يمكن تخزين `Camera.main` و`LocalPlayer.PlayerObject` ونقطة الرؤية لإعادة استخدامها، مع تحديثها كل ثانية أو ثانيتين، فقد تتغيّر الكاميرا الرئيسية عند انتقال اللاعب بين وضع سطح المكتب والواقع الافتراضي. وترد تفاصيل إضافية في صفحة [الأداء](/wasm/performance/).

## اختبار نص العنصر القابل للاستدعاء [#testing-a-prop-script]

يشغّل وضع اختبار CCK في المحرّر كل نص برمجي بصفة مالكه، إذ تعيد `GetOwnerContext()` دائمًا `Self` فيه، فلا تُنفَّذ شيفرة النسخ الأخرى مطلقًا. ويُختبر هذا الجزء في اللعبة باستخدام العنصر المرفوع وعميل ثانٍ على حساب آخر في جلسة العالم نفسها. ويجب أن يكون الحساب الآخر ضمن قائمة أصدقاء الحساب الأول، أو أن يكون مرشّح Scripts للعناصر القابلة للاستدعاء لديه مضبوطًا على Show، لأن المرشّح الافتراضي يمنع عميل اللاعب الغريب من تشغيل نسخة من نص العنصر البرمجي.

1. استدعِ العنصر على العميل الأول وتحقّق من أن النسخة لدى العميل الثاني تتبع اللاعب الذي استدعاه.
2. استدعِ العنصر قبل انضمام العميل الثاني، وتحقّق من أن النسخة المتأخرة تطلب الحالة وتتلقّاها.
3. إذا كان العنصر يعالج مغادرة اللاعب الذي استدعاه، فغادر باستخدام حساب ذلك اللاعب بينما لا يزال العنصر موجودًا لدى العميل الثاني.

يمكن تسجيل `WasmUtils.GetOwnerContext()` في `Start` مع وسم مميّز، ليظهر في `Player.log` لدى كل عميل سياق النسخة التي يعمل بها.

## صفحات ذات صلة [#related]

توضّح صفحة [أمثلة في سياق العناصر القابلة للاستدعاء](/wasm/examples/prop/) الممارسات المناسبة وما ينبغي تجنّبه مع أمثلة، وتتيح صفحة [الأنواع والأعضاء المربوطة](/wasm/api/bindings-surface/) البحث عن كل عضو، وتتناول صفحة [الاتصال عبر الشبكة](networking.md) الرسائل بين النسخ، وتقدّم صفحة [كتابة نصوص WASM بمساعدة الذكاء الاصطناعي](/wasm/ai-assisted-authoring/) معلومات تمهيدية لمساعدي كتابة الشيفرة.
