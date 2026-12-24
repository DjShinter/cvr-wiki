---
title: Mga camera ng CVR
description: "Mga CCK stub para sa mga camera na pinamamahalaan ng CVR (CVR.CVRCamera, CVRPlayerCamera at CVRPortableCamera), ang dahilan kung bakit walang epekto ang mga ito sa kasalukuyang build, at ang mga alternatibong magagamit."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Para makuha ang view ng manlalaro, gamitin ang `UnityEngine.Camera.main`, na may binding para sa mga prop at world (tingnan ang [seksiyon sa ibaba](#the-players-view-cameramain)). Para naman sa mga camera sa loob mismo ng content, gamitin ang type na `UnityEngine.Camera`, na may binding din.

Kasama pa rin sa CCK ang `CVR.CVRCamera` pati ang `PlayerCamera` at `PortableCamera`, pero walang host binding para sa mga ito sa CCK 4.0.3-Preview.2-WASM at wala ring nirerehistro ang laro sa build na public-scripting 2026-12-08 (build 27217775), ang stable release na 2026.4.0 na may suporta sa scripting. Kahit nako-compile ang mga script na gumagamit sa mga type na ito, walang nag-uugnay sa mga ito sa aktuwal na camera sa host, kaya hintaying maibalik ang mga binding bago gamitin ang mga type na ito sa anumang feature.

## Mga deklarasyon sa stub [#what-the-stub-declares]

Ganito ang mga deklarasyon ng CCK stub sa namespace na `CVR` (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` at ang enum na `CVR.CVRCameraRenderingMode` sa `Assembly-CSharp.dll` ng CCK).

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

Nasa loob ng `#if !CVR_CLIENT` ang lahat ng deklarasyong ito, kaya para lamang ang mga ito sa pag-compile sa editor. Sa CCK WASM module nagmumula ang mga function na aktuwal na tinatawag ng module ng script.

## Status ng mga binding sa kasalukuyang build [#status-in-this-build]

Walang function para sa `CVRCamera` sa mga binder class ng CCK o ng laro, at wala ring host function para sa camera sa module na `CVR`. Sa mga naunang preview, may mga link para sa camera na direktang isinulat sa lumang binder, pero hindi na isinama ang mga iyon nang muling isulat ang binder para sa Preview.3.

Nasa laro pa rin ang mga wrapper class sa namespace na `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera` at `CVR.Wrappers.CVRCameraRenderingMode`). Sa pag-set up ng lokal na manlalaro, ina-assign ng `CVRWrappersHelper` ang `CVRCamera.PlayerCamera` (para sa mga camera sa desktop at VR) at ang `CVRCamera.PortableCamera`. Sa namespace ding iyon galing ang mga wrapper na ginagamit ng mga binding ng `LocalPlayer.CharacterController`. Puwedeng gamitin ang mga camera wrapper bilang batayan ng mga binding sa susunod na build, pero sa kasalukuyan ay wala pang access ang WASM sa mga ito.

Kapag nag-import ang module ng camera function na hindi dinefine ng laro, pinapalitan ng `WasmVM.FillNonLinkedWithEmptyStubs` ang nawawalang depinisyon ng stub na puro zero ang ibinabalik. Sa aktuwal na paggamit, ituring na `null` ang `PlayerCamera` at `PortableCamera` at asahang walang epekto ang mga setter ng mga ito.

## Mga alternatibong API para sa camera [#what-to-use-instead]

Para sa camera na bahagi ng content, maglagay ng `Camera` sa loob ng content at kontrolin ito gamit ang mga member ng `UnityEngine.Camera` na may binding (mga clip plane, culling mask, clear flag, `targetTexture` at iba pa). Gumagana lamang ang mga setter kung nasa saklaw ng script ang camera. Para lamang sa world ang `Camera.Render`, `RenderWithShader`, mga method ng command buffer at `RenderToCubemap`. Tingnan ang [Saklaw ng mga Binding](bindings-surface.mdx).

Para hindi makita sa camera sa sariling content ng script ang ulo ng lokal na manlalaro, tawagin ang `LocalPlayer.SetHeadHiddenCamera(camera, true)` (tingnan ang [Mga Host Function ng CVR](cvr-bindings.md#localplayer)).

## View ng manlalaro mula sa Camera.main [#the-players-view-cameramain]

Dahil may binding ang `UnityEngine.Camera.main` sa parehong linker, puwede itong tawagin ng mga script ng world at prop. Ibinabalik nito ang pangunahing camera ng laro, na siyang pinagmumulan ng view ng lokal na manlalaro sa desktop at sa VR. Sa camera ring ito ibinabatay ng laro ang direksiyon ng desktop pointer nito (`ABI_RC.Core.InteractionSystem.ControllerRay` sa `Assembly-CSharp.dll`). Sa binding, sinusuri ang mask ng may-ari na `Any` laban sa isang static na target. Pumapasa sa pagsusuring iyon ang mga world at prop, pero nabibigo ang mga avatar script, gaya ng sa lahat ng tawag na may pagsusuri ng access, dahil sa context ng may-ari na ipinaliliwanag sa [Mga Pahintulot at Pagkontrol sa Access](../permissions.md).

Nasa labas ng content na kinabibilangan ng script ang camera, kaya `ExternalContent` ang saklaw ng handle nito. Mula sa isang prop, puwedeng basahin ang `transform.position`, `transform.forward` at `fieldOfView` o tawagin ang `ScreenPointToRay` at `ViewportPointToRay`, pero naglalabas ng `WasmAccessDeniedException` ang bawat setter dahil kailangan nitong nasa saklaw na `Self` ang camera. Ang `Camera.main` ay nagbabalik ng `null` kapag walang naka-enable na camera na naka-tag bilang main, kaya suriin ang resulta bago gamitin. Hindi pa rin kumpirmado kung napapalitan ang object ng pangunahing camera kapag nagpapalit ang manlalaro sa pagitan ng desktop at VR, kaya i-refresh ang naka-cache na reference kada isa o dalawang segundo sa halip na gamitin ang parehong reference sa buong session.

Isa pang opsyon ang `Player.GetViewPoint()` sa `LocalPlayer.PlayerObject`, na sumusunod sa bone sa ulo ng avatar sa halip na sa camera. Kung kailangang tumugma sa crosshair sa desktop ang direksiyon ng pagtutok, gamitin ang `Camera.main` at gawing fallback ang viewpoint. Tingnan ang [Gabay sa pag-script para sa mga prop](../prop-scripting.md#aim-from-the-players-view) at [Mga Host Function ng CVR](cvr-bindings.md#avatarpoint).

## Mga kaugnay na pahina [#related]

Tingnan din ang [Mga Host Function ng CVR](cvr-bindings.md), [Saklaw ng mga Binding ng UnityEngine](unity-surface.md) at [Mga API na Hindi Available](not-exposed.md).
