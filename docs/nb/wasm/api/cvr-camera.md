---
title: CVR-kameraer
description: "Kamerastubbene i CCK (CVR.CVRCamera, CVRPlayerCamera og CVRPortableCamera), manglende bindinger i denne spillbuilden og kamera-API-ene som fungerer."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Hvis et skript trenger kameraet spilleren ser gjennom, kan du bruke `UnityEngine.Camera.main`, som har bindinger for både [propper og verdener](#the-players-view-cameramain). For kameraer i ditt eget innhold bruker du bindingene for `UnityEngine.Camera`.

CCK inneholder fremdeles `CVR.CVRCamera` med `PlayerCamera` og `PortableCamera`. CCK 4.0.3-Preview.2-WASM mangler vertsbindinger for dem, og spillbuilden public-scripting fra 2026-12-08 (build 27217775, den stabile utgaven 2026.4.0 med skriptstøtte) registrerer heller ingen. Skript som bruker typene, kan derfor kompileres, men mangler forbindelsen til de faktiske kameraene under kjøring. Vent med å bruke typene i nye funksjoner til bindingene er tilbake.

## Deklarasjoner i stubbene [#what-the-stub-declares]

Stubbene ligger i navnerommet `CVR` og omfatter `CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` og enum-typen `CVR.CVRCameraRenderingMode`. CCKs `Assembly-CSharp.dll` inneholder deklarasjonene nedenfor.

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

Hele deklarasjonsblokken ligger under `#if !CVR_CLIENT` og gjelder dermed bare ved kompilering i Unity-editoren. Funksjonene skriptmodulen kaller, kommer fra WASM-modulen i CCK.

## Status i dette bygget [#status-in-this-build]

Bindingsklassene i både CCK og spillet mangler funksjoner for `CVRCamera`, og modulen `CVR` inneholder ingen vertsfunksjoner for kameraer. De håndskrevne kamerabindingene fra tidligere forhåndsbuilds falt bort da bindingskoden ble skrevet om til Preview.3.

Spillet har fremdeles innpakninger i navnerommet `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Når spillet setter opp den lokale spilleren, setter `CVRWrappersHelper` verdiene for `CVRCamera.PlayerCamera` (kameraene i skrivebordsmodus og VR) og `CVRCamera.PortableCamera`. Bindingene for `LocalPlayer.CharacterController` bruker innpakninger fra samme navnerom. En senere spillbuild kan knytte kamerabindingene til disse innpakningene, som foreløpig er utilgjengelige fra WASM.

Når en modul importerer en kamerafunksjon som spillet mangler, setter `WasmVM.FillNonLinkedWithEmptyStubs` inn en stub som returnerer nuller. I praksis bør du regne med at både `PlayerCamera` og `PortableCamera` er `null`, og at setterne er uten virkning.

## Kameraer i eget innhold [#what-to-use-instead]

Legg til en `Camera` i ditt eget innhold og bruk bindingene for `UnityEngine.Camera` til å styre blant annet klippeplanene, hvilke lag kameraet viser, hvordan det tømmer bufferne, og `targetTexture`. Setterne virker bare når kameraet ligger innenfor skriptets eget tilgangsområde, mens `Camera.Render`, `RenderWithShader`, kommandobuffermetodene og `RenderToCubemap` bare er tilgjengelige for verdensskript. Du finner bindingene i [bindingsoversikten](bindings-surface.mdx).

Hvis kameraet i ditt eget innhold skal gjengi scenen uten hodet til den lokale spillerens avatar, kaller du `LocalPlayer.SetHeadHiddenCamera(camera, true)`. Metoden er beskrevet under [Vertsfunksjoner i CVR](cvr-bindings.md#localplayer).

## Spillerens kamerabilde med Camera.main [#the-players-view-cameramain]

Begge lenkerne har bindingen for `UnityEngine.Camera.main`, så både verdensskript og propskript kan hente hovedkameraet som gir den lokale spilleren bildet i skrivebordsmodus og VR. I skrivebordsmodus bruker spillet det samme kameraet til å styre pekerens sikteretning (`ABI_RC.Core.InteractionSystem.ControllerRay` i `Assembly-CSharp.dll`). Bindingen kontrollerer eiermasken `Any` for et statisk mål. Verdensskript og propskript passerer kontrollen, mens avatarskript får avslag som ved alle andre kall med tilgangskontroll. Grunnen ligger i eierkonteksten for avatarskript, som er forklart under [Tillatelser](../permissions.md).

Siden hovedkameraet ligger utenfor skriptets eget innhold, får håndtaket tilgangsområdet `ExternalContent`. Et propskript kan lese `transform.position`, `transform.forward` og `fieldOfView` eller kalle `ScreenPointToRay` og `ViewportPointToRay`. Alle setterne kaster `WasmAccessDeniedException`, fordi de krever tilgangsområdet `Self`. Sjekk om `Camera.main` returnerer `null`, slik den gjør hvis ingen aktive kameraer har taggen for hovedkamera. Det er uavklart om spillet bytter ut kameraobjektet når spilleren veksler mellom skrivebordsmodus og VR. Hvis du mellomlagrer referansen, bør du derfor hente den på nytt hvert eller annethvert sekund.

Et annet alternativ er å kalle `Player.GetViewPoint()` på `LocalPlayer.PlayerObject`. Synspunktet følger avatarens hodebein, uavhengig av kameraet. Bruk derfor `Camera.main` når sikteretningen må samsvare med trådkorset i skrivebordsmodus, med synspunktet som reserve. Du finner flere detaljer i [veiledningen for propskript](../prop-scripting.md#aim-from-the-players-view) og under [Vertsfunksjoner i CVR](cvr-bindings.md#avatarpoint).

## Relaterte sider [#related]

[Vertsfunksjoner i CVR](cvr-bindings.md), [Bindingsoversikt for UnityEngine](unity-surface.md) og [API-er som ikke er tilgjengelige](not-exposed.md).
