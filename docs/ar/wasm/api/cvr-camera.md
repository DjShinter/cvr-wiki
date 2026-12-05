---
title: كاميرات CVR
description: "التنفيذ الصوري في CCK للكاميرات التي تديرها CVR (CVR.CVRCamera وCVRPlayerCamera وCVRPortableCamera)، وسبب غياب تأثيرها في البنية الحالية والبدائل المتاحة."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

إذا أردت استخدام منظور اللاعب، فاستدعِ `UnityEngine.Camera.main`، فهي مربوطة للعناصر القابلة للاستدعاء والعوالم (راجع [الشرح أدناه](#the-players-view-cameramain)). أمّا الكاميرات داخل محتواك، فاستخدم لها النوع المربوط `UnityEngine.Camera`.

يتضمّن CCK حتى الآن `CVR.CVRCamera` مع `PlayerCamera` و`PortableCamera`، لكن CCK 4.0.3-Preview.2-WASM يخلو من عمليات ربط المضيف لهما، ولا تسجّل بنية اللعبة أي ربط لهما أيضًا (public-scripting بتاريخ 2026-11-28، البنية 27001621). تُصرّف النصوص التي تستخدم هذه الأنواع بنجاح، لكن المضيف لا يصلها بالكاميرات الفعلية. أجّل استخدام هذه الأنواع في ميزاتك إلى أن يعود ربطها.

## تصريحات التنفيذ الصوري

في نطاق الأسماء `CVR`، يوفّر CCK التصريحات التالية للأنواع `CVR.CVRCamera` و`CVR.CVRPlayerCamera` و`CVR.CVRPortableCamera` والتعداد `CVR.CVRCameraRenderingMode`. تجدها في التنفيذ الصوري داخل `Assembly-CSharp.dll` الخاص بـCCK.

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

ترد هذه التصريحات كلها داخل `#if !CVR_CLIENT`، لذا فهي مخصّصة للتصريف في المحرّر فقط. تستدعي وحدتك فعليًا الدوال التي توفّرها وحدة WASM في CCK.

## حالة الربط في هذه البنية

تخلو أصناف الربط في CCK وفي اللعبة من دوال `CVRCamera`، ولا تضم الوحدة `CVR` أي دوال مضيف للكاميرات. تضمّنت الإصدارات التجريبية السابقة عمليات ربط مكتوبة يدويًا للكاميرات ضمن بنية الربط القديمة، لكنها غابت عند إعادة كتابة الربط في Preview.3.

لا تزال اللعبة تضم أصنافًا مغلّفة في نطاق الأسماء `CVR.Wrappers`، وهي `CVR.Wrappers.CVRCamera` و`CVR.Wrappers.CVRPlayerCamera` و`CVR.Wrappers.CVRPortableCamera` و`CVR.Wrappers.CVRCameraRenderingMode`. وعند تهيئة اللاعب المحلي، يعيّن `CVRWrappersHelper` الخاصيتين `CVRCamera.PlayerCamera` (لكاميرات سطح المكتب والواقع الافتراضي) و`CVRCamera.PortableCamera`. تستخدم عمليات ربط `LocalPlayer.CharacterController` أصنافًا مغلّفة من نطاق الأسماء نفسه. قد تربط بنية لاحقة الكاميرات باستخدام أصنافها المغلّفة، لكن WASM لا يصل إليها حاليًا.

إذا استوردت وحدة دالة كاميرا لا تعرّفها اللعبة، فتعرّفها `WasmVM.FillNonLinkedWithEmptyStubs` كتنفيذ صوري يعيد أصفارًا. عمليًا، تعامل مع `PlayerCamera` و`PortableCamera` على أنهما `null`، ومع دوال الضبط فيهما على أنها بلا أثر.

## البدائل المتاحة

أضف مكوّن `Camera` داخل محتواك وتحكّم فيه باستخدام أعضاء `UnityEngine.Camera` المربوطة، مثل مستويات القصّ وقناع طبقات التصيير وأعلام المسح و`targetTexture`. تعمل دوال الضبط فقط عندما تكون الكاميرا ضمن نطاقك، وتقتصر `Camera.Render` و`RenderWithShader` ودوال مخزن الأوامر و`RenderToCubemap` على العوالم. راجع [الأنواع والأعضاء المربوطة](bindings-surface.mdx).

لإخفاء رأس اللاعب المحلي في إحدى كاميراتك، استدعِ `LocalPlayer.SetHeadHiddenCamera(camera, true)` (راجع [دوال مضيف CVR](cvr-bindings.md#localplayer)).

## منظور اللاعب عبر Camera.main

ترتبط `UnityEngine.Camera.main` بكلا الرابطين، لذا يمكنك استدعاؤها من نصوص العوالم والعناصر القابلة للاستدعاء. تعيد الخاصية كاميرا اللعبة الرئيسية، وهي منظور اللاعب المحلي على سطح المكتب وفي الواقع الافتراضي. وتستخدم اللعبة هذه الكاميرا أيضًا لتوجيه مؤشّرها على سطح المكتب، عبر `ABI_RC.Core.InteractionSystem.ControllerRay` في `Assembly-CSharp.dll`. يتحقّق الربط من قناع المالك `Any` مع هدف على مستوى النوع، فينجح التحقق في العوالم والعناصر القابلة للاستدعاء. يرفض الفحص الاستدعاء من نص الشخصية الافتراضية، شأنه شأن أي استدعاء يخضع لفحص الوصول، بسبب قيد المالك الموضّح في [الأذونات](../permissions.md).

الكاميرا خارج محتواك، لذا يحمل مرجعها النطاق `ExternalContent`. من عنصر قابل للاستدعاء، يمكنك قراءة `transform.position` و`transform.forward` و`fieldOfView`، أو استدعاء `ScreenPointToRay` و`ViewportPointToRay`. وتطرح كل دالة ضبط للكاميرا الاستثناء `WasmAccessDeniedException` لأنها تتطلّب النطاق `Self`. قد تعيد `Camera.main` القيمة `null` إذا لم توجد كاميرا مفعّلة تحمل وسم الكاميرا الرئيسية، فتحقّق من القيمة قبل استخدامها. ولم يتأكّد بعد ما إذا كان كائن الكاميرا الرئيسية يتبدّل عند انتقال اللاعب بين سطح المكتب والواقع الافتراضي، لذا جدّد المرجع المخزّن كل ثانية أو ثانيتين.

يمكنك أيضًا استدعاء `Player.GetViewPoint()` على `LocalPlayer.PlayerObject`. تتبع نقطة الرؤية عظم رأس الشخصية الافتراضية. عندما تحتاج إلى تصويب يطابق علامة التصويب على سطح المكتب، استخدم `Camera.main` واجعل نقطة الرؤية خيارًا احتياطيًا. راجع [دليل برمجة العناصر القابلة للاستدعاء](../prop-scripting.md#aim-from-the-players-view) و[دوال مضيف CVR](cvr-bindings.md#avatarpoint).

## صفحات ذات صلة

راجع [دوال مضيف CVR](cvr-bindings.md) و[واجهات UnityEngine المربوطة](unity-surface.md) و[الواجهات غير المتاحة](not-exposed.md).
