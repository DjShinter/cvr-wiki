---
title: CVR-kameraer
description: "CCK-stubbe til CVR's egne kameraer (CVR.CVRCamera, CVRPlayerCamera og CVRPortableCamera), de manglende bindinger i det aktuelle build og de kamera-API'er, der er tilgængelige."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Et script, der skal bruge spillerens udsyn, kan hente spillets hovedkamera via `UnityEngine.Camera.main`, som er bundet for verdensscripts og propscripts (se [spillerens udsyn](#the-players-view-cameramain)). Til kameraer i dit eget indhold kan du bruge den bundne type `UnityEngine.Camera`.

CCK leverer stadig `CVR.CVRCamera` med `PlayerCamera` og `PortableCamera`, så scripts, der bruger typerne, kan kompileres. CCK 4.0.3-Preview.2-WASM har ingen værtsbindinger til dem, og klientbuildet public-scripting fra 2026-12-08 (build 27217775, den stabile udgave 2026.4.0 med scripting) registrerer heller ingen. Vent med at bruge typerne i nye funktioner, til værtsbindingerne igen forbinder dem med spillets kameraer.

## CCK-stubbenes deklarationer [#what-the-stub-declares]

I navnerummet `CVR` deklarerer CCK stubbe for `CVR.CVRCamera`, `CVR.CVRPlayerCamera` og `CVR.CVRPortableCamera` samt enumtypen `CVR.CVRCameraRenderingMode`. Deklarationerne ligger i CCK's `Assembly-CSharp.dll`.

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

Direktivet `#if !CVR_CLIENT` betyder, at deklarationerne kun indgår ved kompilering i editoren. Scriptets modul kalder de funktioner, som CCK's WASM-modul leverer.

## Kamerabindinger i det aktuelle build [#status-in-this-build]

Funktioner til `CVRCamera` mangler i både CCK's og spillets bindingsklasser, og modulet `CVR` indeholder ingen værtsfunktioner til kameraerne. De håndskrevne kamerabindinger fra de tidlige previewversioner lå i den gamle bindingsstruktur og blev udeladt, da bindingskoden blev skrevet om til Preview.3.

Spillet indeholder stadig wrappertyperne i navnerummet `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Når spillet initialiserer den lokale spiller, sætter `CVRWrappersHelper` både `CVRCamera.PlayerCamera` (kameraer til skrivebordstilstand og VR) og `CVRCamera.PortableCamera`. Bindingerne til `LocalPlayer.CharacterController` bruger wrappere fra samme navnerum. Kamerawrapperne kan danne grundlag for bindinger i et senere build, men de er endnu ikke tilgængelige for WASM.

Hvis et modul importerer en kamerafunktion, som spillet ikke definerer, udfylder `WasmVM.FillNonLinkedWithEmptyStubs` importen med en stub, der returnerer nuller. Behandl derfor i praksis `PlayerCamera` og `PortableCamera` som `null`, og regn med, at deres skrivemetoder er uden virkning.

## Kameraadgang via UnityEngine [#what-to-use-instead]

Tilføj en `Camera`-komponent til dit indhold, og styr kameraet via de bundne medlemmer af `UnityEngine.Camera`, f.eks. klippeplaner, lagmasken til frasortering, flag til rydning og `targetTexture`. Skrivemetoderne virker kun, når kameraet ligger i dit eget adgangsområde, og `Camera.Render`, `RenderWithShader`, metoderne til kommandobuffere og `RenderToCubemap` er forbeholdt verdener. Se [Bindingskatalog](bindings-surface.mdx).

Kald `LocalPlayer.SetHeadHiddenCamera(camera, true)` for at skjule den lokale spillers hoved i visningen fra et kamera, du ejer (se [CVR-værtsfunktioner](cvr-bindings.md#localplayer)).

## Spillerens udsyn via Camera.main [#the-players-view-cameramain]

Begge linkere binder `UnityEngine.Camera.main`, så både verdensscripts og propscripts kan hente spillets hovedkamera. Hovedkameraet bestemmer den lokale spillers udsyn i både skrivebordstilstand og VR. I skrivebordstilstand bruger spillet også kameraet til at sigte med sin pointer (`ABI_RC.Core.InteractionSystem.ControllerRay` i `Assembly-CSharp.dll`). Bindingen kontrollerer ejermasken `Any` for et statisk mål, og verdensscripts og propscripts består kontrollen. Kaldet afvises fra avatarscripts, hvor ejerkonteksten spærrer for alle kald med adgangskontrol. Se [Tilladelser](../permissions.md).

Da kameraet ligger uden for dit indhold, har referencen adgangsområdet `ExternalContent`. Et propscript kan læse `transform.position`, `transform.forward` og `fieldOfView` og kalde `ScreenPointToRay` og `ViewportPointToRay`. Skrivekald til kameraet udløser `WasmAccessDeniedException`, fordi de kræver adgangsområdet `Self`. Kontrollér returværdien fra `Camera.main`, som er `null`, hvis intet aktiveret kamera er markeret som hovedkamera. Da det endnu er uvist, om spillet udskifter hovedkameraet ved skift mellem skrivebordstilstand og VR, bør du hente referencen på ny med et eller to sekunders mellemrum, hvis du gemmer den.

Et script kan også kalde `Player.GetViewPoint()` på `LocalPlayer.PlayerObject` for at hente synspunktet, som følger avatarens hovedknogle. Brug `Camera.main`, når sigtet skal flugte med sigtekornet i skrivebordstilstand, og brug synspunktet som reserve. Se [Guiden til propscripts](../prop-scripting.md#aim-from-the-players-view) og [CVR-værtsfunktioner](cvr-bindings.md#avatarpoint).

## Relaterede sider [#related]

Se også [CVR-værtsfunktioner](cvr-bindings.md), [UnityEngine-grænsefladen](unity-surface.md) og [API'er uden bindinger](not-exposed.md).
