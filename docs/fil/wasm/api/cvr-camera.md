---
title: Mga camera ng CVR
description: "Camera.main para sa view ng manlalaro at Camera component para sa iba pa. Hindi magagamit ang mga type na CVR.CVRCamera sa CCK sa build na ito."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "6cbf98fef009"
---

Para tumutok mula sa view ng manlalaro o malaman kung saan siya nakatingin, gamitin ang `UnityEngine.Camera.main`. Para sa sariling camera ng content, gaya ng camera para sa security monitor o salamin, maglagay ng `Camera` sa content at kontrolin ito gamit ang mga member ng Unity na may binding. Ipinapakita rin ng CCK sa Unity ang class na `CVR.CVRCamera` na may `PlayerCamera` at `PortableCamera`, pero papalya ang pag-build ng script na gumagamit nito.

## View ng manlalaro mula sa Camera.main [#the-players-view-cameramain]

Gumagana ang `Camera.main` sa mga script ng world at prop at ibinabalik nito ang pangunahing camera ng laro, kung saan tumitingin ang manlalaro. Sa camera ring ito nanggagaling ang mga ray na inilalabas ng mismong laro mula sa screen. Nakukuha ng bawat client ang camera ng sarili nitong manlalaro, kaya sa isang prop, sumusunod ang bawat kopya sa view ng manlalaro sa computer na iyon. Sa mga script ng avatar, naglalabas ng exception ang tawag, gaya ng bawat tawag na may pagsusuri ng access sa kasalukuyang build ng laro.

Nasa labas ng sariling content ng script ang camera, kaya mababasa ito pero hindi maaaring baguhin. Mula sa isang prop, puwedeng basahin ang `transform.position`, `transform.forward` at `fieldOfView`, o tawagin ang `ScreenPointToRay` at `ViewportPointToRay`. Naglalabas ng exception na `... requires Self scope, the target object is ExternalContent.` ang bawat setter ng camera.

Ang `Camera.main` ay nagbabalik ng `null` kapag walang naka-enable na camera na naka-tag bilang main. Suriin ang resulta at hanapin muli ang camera kada isa o dalawang segundo sa halip na gamitin nang tuloy-tuloy ang iisang reference.

Pinapalutang ng sumusunod na script ng prop ang object nito nang dalawang metro sa harap ng view ng lokal na manlalaro, na nakaturo sa direksiyon ng tingin ng manlalaro:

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

Inililipat ng bawat client ang prop sa harap ng sarili nitong manlalaro, kaya magkakaiba ang makikita ng bawat manlalaro. Kung dapat makita ng lahat ang direksiyon ng pagtutok ng nag-spawn, ipadala ang resulta mula sa kopya sa client ng nag-spawn gamit ang [Networking](../networking.md).

May isa pang paraan upang malaman kung saan nakatingin ang manlalaro, ang `Player.GetViewPoint()`, na sumusunod sa bone sa ulo ng avatar sa halip na sa camera at gumagana rin para sa mga remote na manlalaro. Gamitin ang `Camera.main` kapag kailangang tumugma ang direksiyon ng pagtutok sa crosshair sa desktop, at gamitin ang viewpoint para sa ibang manlalaro (tingnan ang [AvatarPoint](cvr-bindings.md#avatarpoint) at ang [Gabay sa pag-script para sa mga prop](../prop-scripting.md)).

## Mga camera sa sariling content [#cameras-in-your-own-content]

Bahagi ng sariling content ng script ang `Camera` na nasa loob ng world o prop nito, kaya puwedeng itakda mula sa script ang mga clip plane, culling mask, clear flag, field of view at `targetTexture` nito. Magagawa rin ito sa mga prop. Para lamang sa world ang direktang pag-render. Walang epekto sa mga prop ang `Camera.Render`, `RenderWithShader`, `RenderToCubemap` at mga method ng command buffer (tingnan ang [Mga member na para lamang sa world](unity-surface.md#world-only-members)).

Upang hindi makita ang ulo ng avatar ng lokal na manlalaro sa output ng ganitong camera, tawagin ang `LocalPlayer.SetHeadHiddenCamera(camera, true)` (tingnan ang [LocalPlayer](cvr-bindings.md#localplayer)). Kailangang bahagi ng sariling content ng script ang camera, at gumagana ang tawag sa mga script ng world at prop.

## CVR.CVRCamera sa CCK [#cvrcvrcamera-in-the-cck]

Idinedeklara sa kopya ng API ng CCK para sa Unity ang mga type na ito, kaya lumalabas ang mga ito sa autocomplete ng editor:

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

Wala ang alinman sa mga ito sa API na ginagamit sa pag-build ng script, ang CCK WASM module 0.0.86, at wala rin itong katumbas na gumaganang API sa laro. Nako-compile sa Unity ang script na bumabanggit sa mga ito pero pumapalya sa pag-build. Nagdudulot ang `CVRCamera.PlayerCamera` ng CS0103 (`The name 'CVRCamera' does not exist in the current context`), ang variable na gumagamit ng isa sa mga type na ito ng CS0246, at ang buong pangalang `CVR.CVRCamera` ng CS0234. Gamitin ang `Camera.main` at ang mga camera sa sariling content.

## Mga kaugnay na pahina [#related]

Tingnan ang [API ng CVR](cvr-bindings.md), [Saklaw ng mga binding ng UnityEngine](unity-surface.md) at [Mga API na hindi available](not-exposed.md).
