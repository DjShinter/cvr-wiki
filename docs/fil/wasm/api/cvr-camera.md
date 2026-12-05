---
title: Mga Camera ng CVR
description: "Ang mga CCK stub ng mga camera na pinamamahalaan ng CVR (CVR.CVRCamera, CVRPlayerCamera at CVRPortableCamera), kung bakit wala silang epekto sa build na ito, at kung ano ang puwede mong gamitin."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Kung kailangan mo ang view ng manlalaro, gamitin ang `UnityEngine.Camera.main` na may binding para sa mga prop at world (tingnan [sa ibaba](#the-players-view-cameramain)). Para sa mga camera sa sarili mong content, gamitin ang type na `UnityEngine.Camera` na may binding.

Kasama pa rin sa CCK ang `CVR.CVRCamera` pati ang `PlayerCamera` at `PortableCamera`. Walang host binding para sa mga ito sa CCK 4.0.3-Preview.2-WASM, at wala ring nirerehistro ang build ng laro (public-scripting 2026-11-28, build 27001621). Nagko-compile ang mga script na gumagamit ng mga type na ito, pero walang nag-uugnay sa mga ito sa mga aktuwal na camera sa host. Hintaying bumalik ang mga binding bago mo gamitin ang mga type na ito sa feature mo.

## Mga deklarasyon sa stub

Ito ang mga deklarasyon ng mga CCK stub sa namespace na `CVR` (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` at ang enum na `CVR.CVRCameraRenderingMode`, na nasa `Assembly-CSharp.dll` ng CCK).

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

Nasa loob ng `#if !CVR_CLIENT` ang lahat ng ito, kaya para lang ito sa pag-compile sa editor. Galing sa WASM module ng CCK ang aktuwal na tinatawag ng module mo.

## Kalagayan sa build na ito

Walang function para sa `CVRCamera` sa mga binder class ng CCK at ng laro. Wala ring host function para sa camera sa module na `CVR`. Sa mga naunang preview, may mano-manong ginawang mga link para sa camera sa lumang ayos ng binder. Naiwan ang mga iyon nang muling isulat ang binder para sa Preview.3.

May mga wrapper class pa rin ang laro sa namespace na `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Ina-assign ng `CVRWrappersHelper` ang `CVRCamera.PlayerCamera` (mga camera sa desktop at VR) at `CVRCamera.PortableCamera` kapag sine-set up ang lokal na manlalaro. Gumagamit ang mga binding ng `LocalPlayer.CharacterController` ng mga wrapper mula sa parehong namespace. Puwedeng gamitin ang mga camera wrapper sa binding sa susunod na build. Sa build na ito, wala pang access ang WASM sa mga wrapper na iyon.

Kapag nag-import ang module ng camera function na walang depinisyon sa laro, gagawan ito ng `WasmVM.FillNonLinkedWithEmptyStubs` ng stub na puro zero ang ibinabalik. Ituring na `null` ang `PlayerCamera` at `PortableCamera`. Walang epekto ang mga setter nila.

## Mga puwedeng gamitin

Para sa sarili mong camera, maglagay ng `Camera` sa content mo at kontrolin ito gamit ang mga miyembro ng `UnityEngine.Camera` na may binding (clip planes, culling mask, clear flags, `targetTexture`, at iba pa). Gumagana lang ang mga setter kung nasa sarili mong saklaw ang camera. Para lang sa world ang `Camera.Render`, `RenderWithShader`, mga method ng command buffer at `RenderToCubemap`. Tingnan ang [Saklaw ng mga Binding](bindings-surface.mdx).

Para itago ang ulo ng lokal na manlalaro sa sarili mong camera, tawagin ang `LocalPlayer.SetHeadHiddenCamera(camera, true)` (tingnan ang [Mga Host Function ng CVR](cvr-bindings.md#localplayer)).

## View ng manlalaro gamit ang Camera.main [#the-players-view-cameramain]

May binding ang `UnityEngine.Camera.main` sa parehong linker, kaya puwede itong tawagin ng mga world at prop script. Ibinabalik nito ang pangunahing camera ng laro, na siyang view ng lokal na manlalaro sa desktop at VR. Dito rin ibinabatay ng laro ang tutok ng desktop pointer nito (`ABI_RC.Core.InteractionSystem.ControllerRay` sa `Assembly-CSharp.dll`). Sinusuri ng binding ang owner mask na `Any` para sa isang static na target. Pumapasa rito ang mga world at prop script. Bagsak dito ang mga avatar script, gaya ng sa lahat ng tawag na may pagsusuri ng access, dahil sa context ng may-ari na ipinaliwanag sa [Mga Pahintulot](../permissions.md).

Nasa labas ng content mo ang camera, kaya `ExternalContent` ang saklaw ng handle nito. Mula sa prop, puwede mong basahin ang `transform.position`, `transform.forward` at `fieldOfView`, o tawagin ang `ScreenPointToRay` at `ViewportPointToRay`. Magti-throw ng `WasmAccessDeniedException` ang bawat setter dito dahil kailangan nito ng saklaw na `Self`. Ibinabalik ng `Camera.main` ang `null` kapag walang naka-enable na camera na naka-tag bilang main, kaya suriin mo muna ang resulta. Hindi pa kumpirmado kung napapalitan ang object ng pangunahing camera kapag lumilipat ang manlalaro sa desktop o VR. Kung naka-cache ang reference mo, i-refresh ito kada isa o dalawang segundo.

Puwede mo ring tawagin ang `Player.GetViewPoint()` sa `LocalPlayer.PlayerObject`. Sumusunod ito sa bone sa ulo ng avatar. Kung kailangang eksaktong tumugma sa desktop crosshair ang tutok, gamitin ang `Camera.main` at gawing fallback ang viewpoint. Tingnan ang [Gabay sa Pag-script ng Prop](../prop-scripting.md#aim-from-the-players-view) at [Mga Host Function ng CVR](cvr-bindings.md#avatarpoint).

## Kaugnay na mga page

Tingnan ang [Mga Host Function ng CVR](cvr-bindings.md), [Saklaw ng UnityEngine](unity-surface.md) at [Mga Hindi Available](not-exposed.md).
