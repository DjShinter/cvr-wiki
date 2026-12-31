---
title: كاميرات CVR
description: "يُستخدم Camera.main لمنظور اللاعب ومكوّنات Camera لسائر الاستخدامات. يتعذّر استخدام أنواع CVR.CVRCamera التي يعرضها CCK في هذه النسخة."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

للتصويب من منظور اللاعب أو لمعرفة اتجاه نظره، يُستخدم `UnityEngine.Camera.main`. أمّا الكاميرات الخاصة بالمحتوى، مثل كاميرا مراقبة أو كاميرا مرآة، فيُضاف مكوّن `Camera` إلى المحتوى ويُتحكّم فيه من خلال أعضاء Unity المربوطة. ويعرض CCK في Unity أيضًا الصنف `CVR.CVRCamera` مع `PlayerCamera` و`PortableCamera`، لكن بناء نص برمجي يستخدمه يفشل.

## منظور اللاعب عبر Camera.main [#the-players-view-cameramain]

تعمل `Camera.main` في نصوص العوالم والعناصر القابلة للاستدعاء، وتعيد كاميرا اللعبة الرئيسية التي يرى اللاعب المشهد من خلالها وتطلق اللعبة منها أشعّتها عبر الشاشة. يحصل كل عميل على كاميرا لاعبه المحلي، لذا تتبع كل نسخة من العنصر القابل للاستدعاء منظور اللاعب على ذلك الحاسوب. وفي نصوص الأفاتارات يطرح الاستدعاء استثناءً، شأنه شأن كل استدعاء يتحقّق من صلاحية الوصول في نسخة اللعبة الحالية.

تقع الكاميرا خارج المحتوى الخاص بالنص البرمجي، فتتاح قراءة خصائصها دون تعديلها. ويمكن قراءة `transform.position` و`transform.forward` و`fieldOfView` أو استدعاء `ScreenPointToRay` و`ViewportPointToRay` من عنصر قابل للاستدعاء. وتطرح كل دالة ضبط على الكاميرا استثناءً بالرسالة `... requires Self scope, the target object is ExternalContent.`

تعيد `Camera.main` القيمة `null` عند غياب كاميرا مفعّلة تحمل وسم الكاميرا الرئيسية. لذا يلزم فحص القيمة وإعادة الحصول على مرجع الكاميرا كل ثانية أو ثانيتين، عوضًا عن الاحتفاظ بمرجع واحد طوال الوقت.

يضع نص العنصر القابل للاستدعاء التالي كائنه على بعد مترين أمام منظور اللاعب المحلي، ويوجّهه نحو ما ينظر إليه اللاعب:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class LookPointer : WasmBehaviour
{
    Camera view;
    float refreshAt;

    void Update()
    {
        if (view == null || Time.time > refreshAt)
        {
            view = Camera.main;          // the local player's view, or null
            refreshAt = Time.time + 2f;
        }
        if (view == null) return;

        Ray ray = view.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        transform.SetPositionAndRotation(ray.origin + ray.direction * 2f, Quaternion.LookRotation(ray.direction));
    }
}
```

ينقل كل عميل العنصر أمام لاعبه المحلي، لذا يراه كل لاعب بصورة مختلفة. وإذا كان المطلوب أن يرى الجميع تصويب اللاعب الذي استدعى العنصر، تُرسل النتيجة عبر [الاتصال عبر الشبكة](../networking.md) من نسخة النص التي تعمل لدى ذلك اللاعب.

وتتيح `Player.GetViewPoint()` أيضًا معرفة اتجاه نظر اللاعب، فهي تتبع عظمة رأس الأفاتار بدلًا من الكاميرا، وتعمل مع اللاعبين البعيدين أيضًا. ويُفضّل استخدام `Camera.main` عندما يلزم أن يطابق التصويب علامة التصويب في وضع سطح المكتب، واستخدام نقطة الرؤية للاعبين الآخرين (راجع [AvatarPoint](cvr-bindings.md#avatarpoint) و[دليل برمجة العناصر القابلة للاستدعاء](../prop-scripting.md)).

## الكاميرات في المحتوى الخاص بالنص البرمجي [#cameras-in-your-own-content]

يقع مكوّن `Camera` داخل العالم أو العنصر القابل للاستدعاء ضمن المحتوى الخاص بالنص البرمجي الذي يشغّله، لذا يمكن ضبط مستويات القصّ وقناع الاستبعاد وإعدادات مسح الكاميرا ومجال الرؤية والخاصية `targetTexture` من النص. ويشمل ذلك العناصر القابلة للاستدعاء أيضًا. أمّا التصيير اليدوي فيقتصر على العوالم، إذ لا يكون لاستدعاء `Camera.Render` و`RenderWithShader` و`RenderToCubemap` ودوال مخزن الأوامر أثر في العناصر القابلة للاستدعاء (راجع [الأعضاء المتاحة في العوالم فقط](unity-surface.md#world-only-members)).

ولإخفاء رأس الأفاتار المحلي من الصورة التي تعرضها مثل هذه الكاميرا، تُستدعى `LocalPlayer.SetHeadHiddenCamera(camera, true)` (راجع [LocalPlayer](cvr-bindings.md#localplayer)). يجب أن تكون الكاميرا جزءًا من المحتوى الخاص بالنص البرمجي، ويعمل الاستدعاء في نصوص العوالم والعناصر القابلة للاستدعاء.

## CVR.CVRCamera في CCK [#cvrcvrcamera-in-the-cck]

تصرّح نسخة الواجهة البرمجية التي يوفّرها CCK في Unity بالأنواع التالية، لذا تظهر في الإكمال التلقائي في محرّر الشيفرة:

```csharp
public abstract class CVRCamera
{
    public static CVRPlayerCamera   PlayerCamera   { get; internal set; }
    public static CVRPortableCamera PortableCamera { get; internal set; }
    public Camera GetCamera();

    public virtual float GetNearClipPlane();   public virtual void SetNearClipPlane(float v);
    public virtual float GetFarClipPlane();    public virtual void SetFarClipPlane(float v);
    public virtual bool GetAllowHDR();         public virtual void SetAllowHDR(bool v);
    public virtual DepthTextureMode GetDepthTextureMode(); public virtual void SetDepthTextureMode(DepthTextureMode v);
    public virtual bool GetUseOcclusionCulling(); public virtual void SetUseOcclusionCulling(bool v);
    public virtual bool GetAllowMSAA();        public virtual void SetAllowMSAA(bool v);
    public virtual LayerMask GetCullingMask(); public virtual void SetCullingMask(LayerMask v);
    public virtual CameraClearFlags GetClearFlags(); public virtual void SetClearFlags(CameraClearFlags v);
    public virtual Color GetBackgroundColor(); public virtual void SetBackgroundColor(Color v);
    public virtual bool GetLayerCullSpherical(); public virtual void SetLayerCullSpherical(bool v);
    public virtual float[] GetLayerCullDistances(); public virtual void SetLayerCullDistances(float[] arr);
    public virtual void CopyFrom(Camera source);
    public virtual void ResetToDefault();
    public virtual void CopyPostProcessing(Camera sourceCamera);
    public virtual void ClearPostProcessing();
    public Vector3 GetEyePosition(Camera.StereoscopicEye eye);
    public Quaternion GetEyeRotation(Camera.StereoscopicEye eye);
}

public sealed class CVRPlayerCamera : CVRCamera { public CVRCameraRenderingMode GetRenderingMode(); }
public sealed class CVRPortableCamera : CVRCamera { public bool IsActive(); }
public enum CVRCameraRenderingMode { Normal, FakeMultiPass, MockHMD }
```

تخلو الواجهة البرمجية التي يُبنى النص بالاعتماد عليها، وهي وحدة WASM في CCK بالإصدار 0.0.86، من هذه الأنواع جميعًا، ولا توفّر اللعبة أي تنفيذ لها. ينجح تصريف نص يذكرها في Unity ثم يفشل عند البناء. يؤدّي `CVRCamera.PlayerCamera` إلى الخطأ CS0103 (`The name 'CVRCamera' does not exist in the current context`)، ويؤدّي تعريف متغيّر من أحد هذه الأنواع إلى الخطأ CS0246، ويؤدّي الاسم الكامل `CVR.CVRCamera` إلى الخطأ CS0234. والبديل هو `Camera.main` والكاميرات الخاصة بالمحتوى.

## صفحات ذات صلة [#related]

راجع صفحات [واجهة CVR البرمجية](cvr-bindings.md) و[الواجهات المربوطة من UnityEngine](unity-surface.md) و[الواجهات غير المتاحة](not-exposed.md).
