---
title: CVR-kameraer
description: "Stubbene i CCK for CVRs egne kameraer (CVR.CVRCamera, CVRPlayerCamera og CVRPortableCamera), hvorfor de ikke virker i dette bygget, og hva du kan bruke i stedet."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Bruk `UnityEngine.Camera.main` for å få spillerens syn. Den har bindinger for rekvisitter og verdener (se [lenger ned](#the-players-view-cameramain)). For kameraer i ditt eget innhold bruker du den bundne typen `UnityEngine.Camera`.

CCK leverer fortsatt `CVR.CVRCamera` med `PlayerCamera` og `PortableCamera`. Disse mangler vertsbindinger både i CCK 4.0.3-Preview.2-WASM og i spillbygget public-scripting 2026-11-28 (bygg 27001621). Skript som bruker typene, kompilerer, men verten kobler dem ikke til de faktiske kameraene. Vent derfor med å bygge funksjoner på dem til bindingene er tilbake.

## Deklarasjoner i stubbene

Stubbene i navnerommet `CVR` (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` og enum-typen `CVR.CVRCameraRenderingMode` i CCKs `Assembly-CSharp.dll`) har disse deklarasjonene.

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

Alt dette ligger innenfor `#if !CVR_CLIENT`, så deklarasjonene brukes bare når du kompilerer i editoren. Det modulen din faktisk kaller, kommer fra WASM-modulen i CCK.

## Status i dette bygget

Bindingsklassene i både CCK og spillet mangler funksjoner for `CVRCamera`, og modulen `CVR` har ingen vertsfunksjoner for kameraer. Tidligere forhåndsversjoner hadde håndskrevne kamerabindinger i den gamle strukturen. De ble utelatt da bindingskoden ble skrevet om til Preview.3.

Spillet har fortsatt innpakningsklassene i navnerommet `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Når den lokale spilleren settes opp, tilordner `CVRWrappersHelper` `CVRCamera.PlayerCamera` (kameraene i skrivebordsmodus og VR) og `CVRCamera.PortableCamera`. Bindingene for `LocalPlayer.CharacterController` bruker innpakningsklasser fra samme navnerom. Et senere bygg kan bruke kameraklassene i bindingene, men de er foreløpig utilgjengelige fra WASM.

Hvis en modul importerer en kamerafunksjon som spillet mangler, erstatter `WasmVM.FillNonLinkedWithEmptyStubs` den med en stub som returnerer nullverdier. Regn derfor med at `PlayerCamera` og `PortableCamera` er `null`, og at setterne deres ikke gjør noe.

## Hva du kan bruke i stedet

Legg en `Camera` i ditt eget innhold og styr den gjennom de bundne medlemmene i `UnityEngine.Camera` (klippeplan, maske for hvilke lag som vises, valg for tømming av buffere, `targetTexture`, ...). Settere krever at kameraet ligger innenfor ditt eget tilgangsområde. `Camera.Render`, `RenderWithShader`, kommandobuffermetodene og `RenderToCubemap` fungerer bare i verdensskript. Se [Bindingsoversikt](bindings-surface.mdx).

For å skjule den lokale spillerens hode i et kamera i ditt eget innhold kaller du `LocalPlayer.SetHeadHiddenCamera(camera, true)` (se [Vertsfunksjoner i CVR](cvr-bindings.md#localplayer)).

## Spillerens syn med Camera.main [#the-players-view-cameramain]

`UnityEngine.Camera.main` er bundet i begge lenkerne, så verdensskript og rekvisittskript kan kalle den. Den returnerer spillets hovedkamera, som gir den lokale spilleren bildet i både skrivebordsmodus og VR. Spillet bruker også kameraet til å sikte med pekeren i skrivebordsmodus (`ABI_RC.Core.InteractionSystem.ControllerRay` i `Assembly-CSharp.dll`). Bindingen sjekker eiermasken `Any` for et statisk mål. Sjekken går gjennom i verdener og rekvisitter. I avatarskript blir kallet avvist, som alle andre kall med tilgangskontroll. Se forklaringen om eierkontekst for avatarer under [Tillatelser](../permissions.md).

Kameraet ligger utenfor innholdet ditt, så håndtaket har tilgangsområdet `ExternalContent`. Fra et rekvisittskript kan du lese `transform.position`, `transform.forward` og `fieldOfView` eller kalle `ScreenPointToRay` og `ViewportPointToRay`. Hver setter kaster derimot `WasmAccessDeniedException`, fordi settere krever tilgangsområdet `Self`. Sjekk om `Camera.main` returnerer `null`. Det skjer hvis ingen aktive kameraer er merket som hovedkamera. Det er uavklart om spillet bytter ut kameraobjektet når spilleren veksler mellom skrivebordsmodus og VR, så hent referansen på nytt hvert eller annethvert sekund hvis du mellomlagrer den.

Du kan også kalle `Player.GetViewPoint()` på `LocalPlayer.PlayerObject`. Synspunktet følger hodebeinet på avataren, så bruk `Camera.main` når sikteretningen må stemme med trådkorset i skrivebordsmodus. Bruk synspunktet som reserve. Se [Veiledning for rekvisittskript](../prop-scripting.md#aim-from-the-players-view) og [Vertsfunksjoner i CVR](cvr-bindings.md#avatarpoint).

## Se også

Se [Vertsfunksjoner i CVR](cvr-bindings.md), [Bindingsoversikt for UnityEngine](unity-surface.md) og [API-er som ikke er tilgjengelige](not-exposed.md).
