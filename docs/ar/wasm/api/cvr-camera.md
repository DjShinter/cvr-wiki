---
title: كاميرات CVR
description: "تصريحات CCK الصورية لكاميرات CVR المُدارة (CVR.CVRCamera وCVRPlayerCamera وCVRPortableCamera)، وسبب غياب أثرها في النسخة الحالية والبدائل المتاحة."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

يتوفّر منظور اللاعب من خلال الخاصية `UnityEngine.Camera.main`، التي يمكن قراءتها من نصوص العناصر القابلة للاستدعاء والعوالم، كما يبيّن قسم [منظور اللاعب](#the-players-view-cameramain). أمّا الكاميرات التي يتضمّنها المحتوى نفسه، فيُتحكَّم فيها عبر النوع المربوط `UnityEngine.Camera`.

ما زال CCK يوفّر النوع `CVR.CVRCamera` مع الخاصيتين `PlayerCamera` و`PortableCamera`، إلا أن الربط بالمضيف غائب عن CCK 4.0.3-Preview.2-WASM، ولا تسجّل نسخة اللعبة public-scripting المؤرّخة في 2026-12-08 (معرّف النسخة 27217775، الإصدار المستقر 2026.4.0 الذي يدعم البرمجة النصية) أي ربط لها. ويمكن تصريف النصوص التي تستخدم هذه الأنواع، لكن استخدامها يظلّ بلا أثر لأن المضيف لا يصل الأنواع بالكاميرات الفعلية. لذلك ينبغي تأجيل الاعتماد عليها في بناء الميزات إلى أن يُستعاد الربط.

## تصريحات الأنواع في التنفيذ الصوري [#what-the-stub-declares]

في نطاق الأسماء `CVR`، يضمّ التنفيذ الصوري في CCK التصريحات التالية للأنواع `CVR.CVRCamera` و`CVR.CVRPlayerCamera` و`CVR.CVRPortableCamera` والتعداد `CVR.CVRCameraRenderingMode`، وترد جميعها في `Assembly-CSharp.dll` التابع لطقم CCK.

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

تندرج التصريحات كلّها تحت الشرط `#if !CVR_CLIENT`، لذا يقتصر استخدامها على التصريف في المحرّر، بينما تأتي الدوال التي تستدعيها الوحدة فعليًا من وحدة WASM التابعة لـCCK.

## حالة الربط في النسخة الحالية [#status-in-this-build]

تخلو أصناف الربط في CCK واللعبة من دوال `CVRCamera`، كما تخلو الوحدة `CVR` من دوال مضيف للكاميرات. وكانت النسخ التجريبية السابقة تربط الكاميرات بتعريفات كُتبت يدويًا ضمن آلية الربط القديمة، ولم تُنقل هذه التعريفات عند إعادة كتابة الآلية في Preview.3.

تحتفظ اللعبة بالأنواع المغلّفة للكاميرات في نطاق الأسماء `CVR.Wrappers`، وهي `CVR.Wrappers.CVRCamera` و`CVR.Wrappers.CVRPlayerCamera` و`CVR.Wrappers.CVRPortableCamera` و`CVR.Wrappers.CVRCameraRenderingMode`. وعند تهيئة اللاعب المحلي، يضبط `CVRWrappersHelper` قيمة `CVRCamera.PlayerCamera` لكاميرات سطح المكتب والواقع الافتراضي، ويضبط أيضًا قيمة `CVRCamera.PortableCamera`. ويعتمد ربط `LocalPlayer.CharacterController` على أصناف مغلّفة من نطاق الأسماء نفسه. وقد تُربط الكاميرات عبر أنواعها المغلّفة في نسخة لاحقة، علمًا بأنها غير متاحة من WASM حاليًا.

إذا استوردت الوحدة دالة كاميرا تغيب عن تعريفات اللعبة، وفّرت لها `WasmVM.FillNonLinkedWithEmptyStubs` تنفيذًا صوريًا يعيد أصفارًا. وعمليًا، تُعامَل قيمتا الخاصيتين `PlayerCamera` و`PortableCamera` على أنهما `null`، وتُستدعى دوال الضبط المرتبطة بهما بلا أثر.

## البدائل المتاحة [#what-to-use-instead]

للتحكّم في كاميرا داخل المحتوى نفسه، يُضاف إليه المكوّن `Camera` وتُستخدم أعضاء `UnityEngine.Camera` المربوطة لضبط إعداداته، ومنها مستويات القصّ وخيارا Culling Mask وClear Flags والخاصية `targetTexture`. وتشترط دوال الضبط أن تقع الكاميرا ضمن نطاق المحتوى الذي يشغّل النص البرمجي، فيما تقتصر `Camera.Render` و`RenderWithShader` ودوال مخزن الأوامر و`RenderToCubemap` على العوالم. وترد تفاصيل الربط في صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx).

لإخفاء رأس اللاعب المحلي من منظور كاميرا ضمن المحتوى، تُستدعى الدالة `LocalPlayer.SetHeadHiddenCamera(camera, true)`، كما تبيّن صفحة [دوال مضيف CVR](cvr-bindings.md#localplayer).

## منظور اللاعب عبر Camera.main [#the-players-view-cameramain]

تتوفّر الخاصية `UnityEngine.Camera.main` عبر أداتَي الربط، لذا يمكن قراءتها من نصوص العوالم والعناصر القابلة للاستدعاء. وهي تعيد كاميرا اللعبة الرئيسية التي يرى اللاعب المحلي المشهد من خلالها على سطح المكتب وفي الواقع الافتراضي، وتتّخذها اللعبة أيضًا مرجعًا لتوجيه مؤشّر سطح المكتب عبر `ABI_RC.Core.InteractionSystem.ControllerRay` في `Assembly-CSharp.dll`. وعند التحقّق من قناع المالك `Any` لهدف على مستوى النوع، يسمح الربط بالاستدعاء في العوالم والعناصر القابلة للاستدعاء. أمّا استدعاؤها من نص أفاتار فيفشل، شأنه شأن كل استدعاء يخضع للتحقّق، بسبب قيد سياق المالك المفصّل في صفحة [الأذونات](../permissions.md).

تقع الكاميرا خارج المحتوى الذي يستعلم عنها، ولذلك يكون نطاق مرجعها `ExternalContent`. ويتيح هذا النطاق لنص العنصر القابل للاستدعاء قراءة `transform.position` و`transform.forward` و`fieldOfView` أو استدعاء `ScreenPointToRay` و`ViewportPointToRay`، في حين تطرح كل دالة ضبط الاستثناء `WasmAccessDeniedException` لاشتراطها النطاق `Self`. وتعيد الخاصية `Camera.main` القيمة `null` عند غياب كاميرا مفعّلة تحمل الوسم MainCamera، لذا يلزم فحص القيمة قبل استخدام المرجع. ولأن استبدال كائن الكاميرا الرئيسية عند انتقال اللاعب بين سطح المكتب والواقع الافتراضي أمر لم يُحسم بعد، يُجدَّد المرجع المُخزَّن كل ثانية أو ثانيتين.

تتوفّر نقطة الرؤية أيضًا باستدعاء `Player.GetViewPoint()` على `LocalPlayer.PlayerObject`، لكنها تتبع عظمة رأس الأفاتار عوضًا عن الكاميرا. لذلك يُفضّل استخدام `Camera.main` عندما يلزم أن يطابق اتجاه التصويب موضع علامته على سطح المكتب، مع إبقاء نقطة الرؤية خيارًا احتياطيًا. وترد التفاصيل في [دليل برمجة العناصر القابلة للاستدعاء](../prop-scripting.md#aim-from-the-players-view) وصفحة [دوال مضيف CVR](cvr-bindings.md#avatarpoint).

## صفحات ذات صلة [#related]

ترد معلومات إضافية في صفحات [دوال مضيف CVR](cvr-bindings.md) و[الواجهات المربوطة من UnityEngine](unity-surface.md) و[الواجهات غير المتاحة](not-exposed.md).
