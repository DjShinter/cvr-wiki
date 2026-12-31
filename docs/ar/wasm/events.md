---
title: الأحداث
description: "جميع أحداث نصوص WASM في ChilloutVR: توقيعاتها، ومتى وأين تُطلَق، وأحداث Unity التي لا تُطلَق مطلقًا، وترتيب التنفيذ."
tags: [wasm, events]
source: "WasmScripting.Enums.ScriptEvent (Assembly-CSharp.dll)"
sourceHash: "7af89165bcaf"
---

يتلقّى النص البرمجي الحدث إذا تضمّن دالة تطابق اسمه وتوقيعه، كما يستدعي Unity الدالة `Update` في `MonoBehaviour`. تحصر هذه الصفحة جميع الأحداث التي ترسلها اللعبة، ومتى وأين يُطلَق كل منها، وأحداث Unity التي تُصرّف لكنها لا تُنفّذ في ChilloutVR.

## تلقّي الأحداث في النص البرمجي [#how-your-script-receives-events]

يلزم تعريف دالة مثيل بالاسم والمعاملات الواردة في الجداول أدناه حرفيًا. ويمكن أن تكون `private`. أما وسمها بالكلمة `override` فيؤدّي إلى خطأ تصريف. وتُصرّف أيضًا الدالة التي تحمل الاسم الصحيح لكن تختلف أنواع معاملاتها، إلا أن استدعاءها يفشل وقت التشغيل ويظهر خطأ في السجل، لذا يلزم الالتزام بالتوقيعات حرفيًا.

يمكن تعريف دوال الأحداث في صنف أساسي مشترك بين عدة نصوص برمجية. ويلزم أن تكون `protected` في هذه الحالة، لأن عملية البناء لا تستطيع استدعاء دالة `private` من الصنف الأساسي وتفشل بالخطأ `CS0122`.

لا تُزامن الأحداث عبر الشبكة، بل يطلقها كل عميل لنسخته الخاصة من المحتوى. وتحدّد الجداول العملاء الذين يصل إليهم كل حدث. وما لم يُذكر خلاف ذلك، تُطلَق جميع الأحداث في نصوص العوالم والعناصر القابلة للاستدعاء والأفاتارات، مع مراعاة أن نصوص الأفاتارات لا تستطيع استدعاء معظم الواجهة البرمجية من داخلها (انظر [النصوص البرمجية في الأفاتارات](permissions.md#avatar-scripts)). وتتجاوز اللعبة الأحداث التي لا يعرّفها أي نص في المحتوى، باستثناء أنها تستدعي وحدة النصوص البرمجية لأحداث `Update` و`LateUpdate` و`FixedUpdate` وأحداث `Post` الثلاثة ما دام أي نص في المحتوى مفعّلًا، سواء عرّف أحد النصوص هذه الأحداث أم لا.

## أحداث دورة الحياة [#lifecycle-events]

| الحدث | التوقيع | وقت الإطلاق |
| --- | --- | --- |
| `Awake` | `void Awake()` | مرة واحدة عندما يصبح الكائن نشطًا لأول مرة. وتكون قيم لوحة Inspector قد أُسنِدت إلى جميع النصوص البرمجية في المحتوى. |
| `OnEnable` | `void OnEnable()` | في كل مرة يُفعّل فيها المكوّن على كائن نشط. |
| `Start` | `void Start()` | مرة واحدة قبل أول استدعاء لـ `Update` في نص برمجي مفعّل. |
| `OnDisable` | `void OnDisable()` | في كل مرة يُعطّل فيها المكوّن أو الكائن الذي يحمله، وقبل `OnDestroy`. |
| `OnDestroy` | `void OnDestroy()` | عند إتلاف الكائن أو إزالة المحتوى. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | في اللعبة، مرة واحدة عند التحميل، عقب تطبيق قيم لوحة Inspector مباشرةً وقبل `Awake`. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | في محرّر Unity أثناء البناء، قبل حفظ قيم لوحة Inspector مباشرةً. ولا يُطلَق في اللعبة. |

توضّح صفحة [دورة حياة النص البرمجي](runtime-lifecycle.md) الترتيب الكامل وما يحدث عند إزالة المحتوى. وتضمّ صفحة [التسلسل](serialization.md#running-code-around-serialization) مثالًا لحدثَي التسلسل.

## أحداث الإطارات [#frame-events]

| الحدث | التوقيع | وقت الإطلاق |
| --- | --- | --- |
| `Update` | `void Update()` | مرة في كل إطار. |
| `LateUpdate` | `void LateUpdate()` | مرة في كل إطار بعد تطبيق الحركات. |
| `FixedUpdate` | `void FixedUpdate()` | مع كل خطوة محاكاة فيزيائية، أي صفر مرة أو أكثر في الإطار الواحد. وتعتمد مدّة الخطوة على إعداد معدل الإطارات لدى اللاعب أو معدل تحديث نظّارة الواقع الافتراضي، لذا تُقرأ من `Time.fixedDeltaTime`. |
| `PostUpdate` | `void PostUpdate()` | بعد انتهاء اللعبة وجميع النصوص البرمجية الأخرى من تنفيذ `Update`. |
| `PostLateUpdate` | `void PostLateUpdate()` | بعد `LateUpdate`، عندما تنتهي اللعبة من تحديد وضعية كل لاعب في الإطار. وهو الموضع المناسب لقراءة المواضع النهائية للعظام ومنظور الرؤية. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | بعد كل خطوة محاكاة فيزيائية، عند اكتمال جميع استدعاءات `FixedUpdate`. |
| `OnInputReady` | `void OnInputReady()` | مرة في كل إطار عند انتهاء اللعبة من جمع المدخلات. وهنا تُقرأ `CVRInput`، ولا تُطبّق قيم استبدال المدخلات المضبوطة في هذا الحدث إلا من نصوص العوالم (انظر [CVR Input](api/cvr-input.md)). |

تصل أحداث الإطارات إلى كل نص برمجي مفعّل على كائن نشط، لدى كل عميل.

## أحداث الفيزياء [#physics-events]

يرسل Unity هذه الأحداث إلى النصوص البرمجية على GameObject الذي يحمل مكوّن Collider، أو على GameObject الذي يحمل مكوّن `Rigidbody` الذي يتبعه Collider. وكما في Unity، تصل الأحداث أيضًا إلى النصوص البرمجية المعطّلة.

| الحدث | التوقيع | الإطلاق في النسخة الحالية من اللعبة |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | نعم، لمكوّنات Collider التي لا تنتمي إلى لاعب أو عنصر قابل للاستدعاء. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | نعم، للمكوّنات نفسها في كل خطوة محاكاة فيزيائية ما دامت داخل حيّز التشغيل. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | نعم، للمكوّنات نفسها. |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision collision)` | نعم، لمكوّنات Collider التي لا تنتمي إلى لاعب أو عنصر قابل للاستدعاء. |
| `OnCollisionStay` | `void OnCollisionStay(Collision collision)` | نعم، للمكوّنات نفسها. |
| `OnCollisionExit` | `void OnCollisionExit(Collision collision)` | نعم، للمكوّنات نفسها. |
| `OnTriggerEnter2D`، `OnTriggerStay2D`، `OnTriggerExit2D` | `void OnTriggerEnter2D(Collider2D other)` وبالتوقيع نفسه للأحداث الأخرى | أبدًا. |
| `OnCollisionEnter2D`، `OnCollisionStay2D`، `OnCollisionExit2D` | `void OnCollisionEnter2D(Collision2D collision)` وبالتوقيع نفسه للأحداث الأخرى | أبدًا. |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | أبدًا. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | أبدًا. |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | أبدًا. |
| `OnParticleTrigger` | `void OnParticleTrigger()` | أبدًا. |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | أبدًا. |

عندما يلامس مكوّن Collider تابع للاعب أو لأي كائن داخل عنصر قابل للاستدعاء مكوّن Collider في المحتوى، ترسل اللعبة [أحداث اللاعبين](#player-events) أو [أحداث العناصر القابلة للاستدعاء](#prop-events) الموضّحة أدناه، فلا يُطلَق `OnTriggerEnter` أو `OnCollisionEnter` لذلك التلامس.

## أحداث التصيير [#rendering-events]

| الحدث | التوقيع | الإطلاق في النسخة الحالية من اللعبة |
| --- | --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` | نعم، على الكائن الذي يحمل مكوّن التصيير، عندما تبدأ أي كاميرا برؤيته. |
| `OnBecameInvisible` | `void OnBecameInvisible()` | نعم، عندما لا يعود الكائن مرئيًا لأي كاميرا. |
| `OnWillRenderObject` | `void OnWillRenderObject()` | نعم، لكل كاميرا على وشك تصيير الكائن. |
| `OnRenderObject` | `void OnRenderObject()` | نعم، بعد أن تصيّر كاميرا المشهد. |
| `OnPreCull`، `OnPreRender`، `OnPostRender` | `void OnPreCull()` وبالتوقيع نفسه للأحداث الأخرى | أبدًا. |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` | أبدًا. |

تُنفّذ أحداث التصيير مرة لكل كاميرا، وقد يشمل الإطار الواحد التصيير بعدة كاميرات (المرايا والكاميرا المحمولة)، لذا يلزم أن تقتصر معالجتها على عمليات بسيطة جدًا.

## أحداث الحركة والصوت وTransform [#animation-audio-and-transform-events]

| الحدث | التوقيع | الإطلاق في النسخة الحالية من اللعبة |
| --- | --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` | نعم، على الكائن الذي يحمل مكوّن `Animator`. وكما في Unity، يتوقّف Animator عندئذٍ عن تطبيق حركة الجذر تلقائيًا. |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` | أبدًا. |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` | أبدًا. |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` | أبدًا. |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` | أبدًا. |

## أحداث الفأرة [#mouse-events]

تُصرّف الدوال `OnMouseEnter` و`OnMouseOver` و`OnMouseExit` و`OnMouseDown` و`OnMouseUp` و`OnMouseUpAsButton` و`OnMouseDrag`، لكن أحداثها لا تُطلَق أبدًا في أي نوع من المحتوى، سواء في وضع سطح المكتب أو الواقع الافتراضي. ولمعالجة النقرات، يمكن استخدام مكوّن `Button` في الواجهة أو مكوّن CVR Interactable يستدعي إحدى دوال النص البرمجي (انظر [استدعاء النصوص البرمجية من أحداث Unity](unity-events-rewiring.md))، أو قراءة `CVRInput` وإجراء فحص الإصابة بشعاع من النص نفسه (انظر [دليل برمجة العناصر القابلة للاستدعاء](prop-scripting.md#raycasting-from-a-prop)).

## أحداث اللاعبين [#player-events]

| الحدث | التوقيع | وقت الإطلاق |
| --- | --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` | لدى كل عميل عند انضمام لاعب إلى الجلسة. ويتلقّاه نص العالم أيضًا للاعب المحلي ولكل لاعب موجود مسبقًا في الجلسة، إذ يحمّل العميل العالم قبل الاتصال بالجلسة. وأما نص العنصر القابل للاستدعاء أو الأفاتار فلا يتلقّاه إلا للاعبين المنضمّين بعد تحميل المحتوى. ويمكن الوصول إلى بقية اللاعبين باستدعاء `Player.GetAllPlayers()` في `Start` وتجاوز اللاعبين الذين سبق تسجيلهم. |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` | لدى كل عميل عند مغادرة لاعب، وللاعب المحلي أيضًا عندما ينقطع اتصال العميل المحلي بالجلسة. |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` | لدى كل عميل عند إعادة ظهور أي لاعب. |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` | عند دخول مكوّن Collider تابع للاعب إلى حيّز تشغيل على GameObject نفسه الذي يحمل النص البرمجي، لدى كل عميل يكتشف Unity فيه العبور. |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` | في كل خطوة محاكاة فيزيائية ما دام اللاعب داخل الحيّز. ويلزم أن يعرّف النص أيضًا `OnTriggerStay(Collider)` ولو كانت دالة فارغة، وإلا فلن يُطلَق هذا الحدث أبدًا. |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` | عند خروج اللاعب من حيّز التشغيل. |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` | عند اصطدام مكوّن Collider تابع للاعب بمكوّن Collider على GameObject الذي يحمل النص البرمجي. |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` | طوال استمرار التلامس. ويلزم أن يعرّف النص أيضًا `OnCollisionStay(Collision)`. |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` | عند انتهاء التلامس. |

تصل الأحداث الثلاثة الأولى إلى كل نص برمجي مفعّل يعرّفها. أما أحداث العبور والتصادم فلا تصل إلا إلى النص البرمجي على GameObject الذي حدث التلامس معه، ولا تحدّد أيًّا من مكوّنات Collider فيه كان طرفًا في التلامس، لذا يمكن وضع كل حيّز على GameObject مستقل عند الحاجة إلى تمييزها. وقد يكون مرجع `Player` الوارد تابعًا للاعب غادر الجلسة بالفعل وقت استخدامه، لذا يلزم بدء المعالج بالشيفرة `if (player == null) return;`.

## أحداث العناصر القابلة للاستدعاء [#prop-events]

| الحدث | التوقيع | وقت الإطلاق |
| --- | --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` | لدى كل عميل عند اكتمال استدعاء أي عنصر في الجلسة. |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` | لدى كل عميل عند إزالة أي عنصر قابل للاستدعاء. |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` | عند دخول مكوّن Collider داخل عنصر قابل للاستدعاء إلى حيّز تشغيل على GameObject الذي يحمل النص البرمجي. ويمثّل `other` مكوّن Collider التابع للعنصر. |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` | ما دام داخل الحيّز. ويلزم أن يعرّف النص أيضًا `OnTriggerStay(Collider)`. |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` | عند خروجه من الحيّز. |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision collision)` | عند اصطدام مكوّن Collider داخل عنصر قابل للاستدعاء بمكوّن Collider على GameObject الذي يحمل النص البرمجي. |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision collision)` | طوال استمرار التلامس. ويلزم أن يعرّف النص أيضًا `OnCollisionStay(Collision)`. |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision collision)` | عند انتهاء التلامس. |

فيما يلي نص برمجي لحيّز تشغيل في عالم أو عنصر قابل للاستدعاء يعالج دخول اللاعبين والعناصر القابلة للاستدعاء وسائر الكائنات.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

// Put this on the GameObject that has the trigger collider.
public partial class TriggerZone : WasmBehaviour
{
    void OnPlayerTriggerEnter(Player player)
    {
        if (player == null) return;   // the player may already be gone
        Debug.Log("[Zone] player entered: " + player.GetNetworkId());
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player == null) return;
        Debug.Log("[Zone] player left: " + player.GetNetworkId());
    }

    void OnPropTriggerEnter(Prop prop, Collider other)
    {
        Debug.Log("[Zone] prop " + prop.GetName() + " entered with " + other.name);
    }

    // Only colliders that belong to neither a player nor a prop arrive here.
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("[Zone] collider entered: " + other.name);
    }

    // Needed as well when you use OnPlayerTriggerStay or OnPropTriggerStay.
    void OnTriggerStay(Collider other) { }

    void OnPlayerTriggerStay(Player player) { }
}
```

## أحداث البوابات [#portal-events]

| الحدث | التوقيع | وقت الإطلاق |
| --- | --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` | لدى كل عميل عند ظهور بوابة في الجلسة. |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` | لدى كل عميل عند إغلاق بوابة. |

## مالك الجلسة ورسائل الشبكة [#instance-owner-and-network-messages]

| الحدث | التوقيع | وقت الإطلاق |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | لدى كل عميل عندما يُبلغ خادم اللعبة عن تغيّر مالك الجلسة. |

لا يصلح استخدام `OnInstanceOwnerChange` أو `Networking.GetInstanceOwner()` لاختيار عميل يتولّى سلطة التحكّم، إذ لا تُرجع `GetInstanceOwner()` لاعبًا فعليًا في النسخة الحالية من اللعبة، ولا يُبلغ الحدث إلا عن التغييرات التي يعلنها خادم اللعبة، وقد لا يعرف النص البرمجي المالك أبدًا. وتوضّح صفحة [الاتصال عبر الشبكة](networking.md#authority-patterns) الطريقة التي تعمل.

لا توجد دالة حدث لرسائل الشبكة. ويلزم الاشتراك صراحةً في `Networking.OnReceiveMessage` وإلغاء الاشتراك عند إزالة النص البرمجي.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class NetListener : WasmBehaviour
{
    void Start()
    {
        Networking.OnReceiveMessage += HandleMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        BufferReader reader = new BufferReader(message);
        reader.Read(out int value);
        Debug.Log("[Net] " + sender.GetNetworkId() + " sent " + value);
    }
}
```

يُستدعى المفوّض لكل رسالة يتلقّاها المحتوى، سواء كان النص البرمجي المشترك مفعّلًا أم لا. وتتناول صفحة [الاتصال عبر الشبكة](networking.md) الإرسال والحدود واللاعبين الذين ينضمون متأخّرين.

## حدث أذونات العالم [#world-permissions-event]

| الحدث | التوقيع | وقت الإطلاق |
| --- | --- | --- |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` أو `void OnWorldPermissionsChanged(WorldPermissions permissions)` | في نصوص العوالم، مرة عند تحميل العالم بالخيارات التي حفظها اللاعب، ثم كلما طبّق اللاعب خيارات جديدة. وفي النسخة الحالية من اللعبة تتلقّاه أيضًا نسخة الأفاتار لدى اللاعب الذي يستخدمه، ولا تتلقّاه العناصر القابلة للاستدعاء أو نسخ الأفاتار لدى اللاعبين الآخرين (انظر [أذونات العالم](world-permissions.md#props-and-avatars)). |

يصل `OnWorldPermissionsChanged` إلى كل نص برمجي في العالم، سواء كان مفعّلًا أم لا. ولا تلتقط الوحدة الاستثناءات المطروحة في هذا الحدث، فينتهي الاستدعاء عند طرح استثناء وتظهر رسالة `TrapException` في السجل، لذا يلزم التقاط الاستثناءات داخل الحدث. وتوضّح صفحة [أذونات العالم](world-permissions.md) مطالبة الأذونات وحقولها.

```csharp
using UnityEngine;
using WasmScripting;

public partial class PermissionsWatcher : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true });
    }

    // Also allowed without the parameter: void OnWorldPermissionsChanged()
    void OnWorldPermissionsChanged(WorldPermissions permissions)
    {
        Debug.Log("[Perms] file storage allowed: " + permissions.FileStorageApiAllowed);
    }
}
```

## الأحداث التي لا تُنفّذ أبدًا [#events-that-never-run]

الدوال `OnServerInitialized()` و`OnConnectedToServer()` و`OnGUI()` و`OnApplicationQuit()` و`OnApplicationFocus(bool)` و`OnApplicationPause(bool)` فارغة في `WasmBehaviour`، لذا لا أثر لتعريفها. أما استدعاءات المحرّر الراجعة، مثل `OnValidate` و`Reset` و`OnDrawGizmos`، فتُنفّذ على المكوّن في محرّر Unity حيث يعمل النص البرمجي كمكوّن عادي، لكنها لا تُنفّذ في اللعبة أبدًا.

## ترتيب التنفيذ [#execution-order]

تُصرّف السمة `[DefaultExecutionOrder]` لكنها بلا أثر في CCK الحالي، إذ تمنح عملية البناء جميع النصوص البرمجية الترتيب نفسه، فلا يمكن الاعتماد على ترتيب تنفيذ النصوص ضمن الحدث الواحد. وينطبق ذلك على أحداث الإطارات وأحداث `Post` و`OnInputReady` و`OnInstanceOwnerChange` وأحداث اللاعبين والعناصر القابلة للاستدعاء والبوابات التي تصل إلى جميع النصوص، وكذلك `Awake` و`OnEnable` و`Start` و`OnDisable` و`OnDestroy` وأحداث العبور والتصادم التي يستدعيها Unity لكل كائن على حدة. ولا يوجد أيضًا ترتيب محدّد للنصوص البرمجية بالنسبة إلى أنظمة اللعبة نفسها أو المحتوى الآخر. وعندما يلزم تنفيذ نص قبل آخر، يمكن جعل الأول يستدعي الثاني أو تنفيذ الجزء الثاني في حدث `Post` الذي يأتي بعد انتهاء جميع النصوص من المرحلة المقابلة. وفي هذا المثال المخصّص لعالم أو عنصر قابل للاستدعاء، يتولّى المدير تشغيل المكوّنات التابعة له بنفسه.

```csharp
using UnityEngine;
using WasmScripting;

// For a world or prop. The manager calls its followers itself, so they always
// run after it, whatever order the game sends Update in.
public partial class OrderedManager : WasmBehaviour
{
    public Follower[] followers;   // drag the objects with a Follower here
    public static int Tick;

    void Update()
    {
        Tick++;
        foreach (Follower follower in followers)
        {
            if (follower != null) follower.Step();
        }
    }
}
```

```csharp
using UnityEngine;
using WasmScripting;

// Has no Update of its own: OrderedManager calls Step once per frame.
public partial class Follower : WasmBehaviour
{
    public int lastTick;

    public void Step()
    {
        lastTick = OrderedManager.Tick;
    }
}
```

إذا طرح نص برمجي استثناءً في أحد الأحداث المشتركة ولم يلتقطه، فلن يصل حدث ذلك الإطار إلى النصوص التي لم يحن دورها بعد (انظر [كيفية تشغيل النصوص البرمجية](architecture.md#when-your-script-throws)).

## استدعاء الدوال من أحداث Unity [#calling-your-methods-from-unity-events]

في العالم أو العنصر القابل للاستدعاء، يمكن لمكوّن `Button` أو `Toggle` أو `Slider` في الواجهة أو مكوّن CVR Interactable استدعاء دالة في النص البرمجي عبر إعداد الربط في لوحة Inspector. ويجب أن تكون الدالة `public` وتحمل السمة `[ExternallyVisible]`، وأن تكون بلا وسائط أو تتلقّى وسيطًا واحدًا من نوع `int` أو `float` أو `string` أو `bool` أو `UnityEngine.Object`. ولا تستطيع أحداث الحركة استدعاءها مباشرةً. وتوضّح صفحة [استدعاء النصوص البرمجية من أحداث Unity](unity-events-rewiring.md) طريقة الإعداد وما يلزم التحقّق منه عندما لا يكون للاستدعاء أثر.

## مراجع ذات صلة [#related]

ترتّب صفحة [دورة حياة النص البرمجي](runtime-lifecycle.md) هذه الأحداث من التحميل إلى الإزالة، وتوضّح صفحة [ما يمكن للنص البرمجي الوصول إليه](permissions.md) سبب احتمال طرح استدعاء داخل حدث استثناءً، فيما توضّح صفحة [الأداء](performance.md) كيفية الحدّ من تكلفة تنفيذ أحداث الإطارات.
