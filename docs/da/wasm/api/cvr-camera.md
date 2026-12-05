---
title: CVR-kameraer
description: "CCK-stubbene til kameraer, som CVR styrer (CVR.CVRCamera, CVRPlayerCamera og CVRPortableCamera), hvorfor de er uden virkning i det aktuelle build, og hvad du kan bruge i stedet."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a15713160538"
---

Hvis du vil bruge spillerens kameravisning, så brug `UnityEngine.Camera.main`, som er bundet for props og verdener (se [nedenfor](#the-players-view-cameramain)). Brug den bundne type `UnityEngine.Camera` til kameraer i dit eget indhold.

CCK leverer stadig `CVR.CVRCamera` med `PlayerCamera` og `PortableCamera`. CCK 4.0.3-Preview.2-WASM har dog ingen værtsbindinger til dem, og spilbuildet (public-scripting 2026-11-28, build 27001621) registrerer heller ingen. Scripts, der bruger typerne, kan godt kompileres, men værten forbinder dem ikke med de faktiske kameraer. Vent derfor med at bygge funktioner på dem, til bindingerne er tilbage.

## Hvad stubben deklarerer

Stubklasserne i CCK's navnerum `CVR` (`CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` og enumtypen `CVR.CVRCameraRenderingMode`, i CCK's `Assembly-CSharp.dll`) har følgende deklarationer.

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

Det hele ligger inde i `#if !CVR_CLIENT` og er derfor kun med, når der kompileres i editoren. De medlemmer, dit modul faktisk kalder, kommer fra CCK's WASM-modul.

## Status i dette build

Hverken CCK's eller spillets bindingsklasser indeholder funktioner til `CVRCamera`, og modulet `CVR` har ingen værtsfunktioner til kameraer. Tidligere previewversioner havde håndskrevne kamerabindinger i den gamle bindingsstruktur. De kom ikke med, da bindingskoden blev skrevet om til Preview.3.

Spillet har stadig wrapperklasser i navnerummet `CVR.Wrappers` (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). `CVRWrappersHelper` tildeler `CVRCamera.PlayerCamera` (kameraer til desktop og VR) og `CVRCamera.PortableCamera`, når den lokale spiller sættes op. Bindingerne til `LocalPlayer.CharacterController` bruger wrappere fra samme navnerum. Et senere build kan bruge kamerawrapperne til bindinger, men i dette build er de utilgængelige for WASM.

Hvis et modul importerer en kamerafunktion, som spillet ikke definerer, opretter `WasmVM.FillNonLinkedWithEmptyStubs` en stub, der returnerer nuller. Du kan derfor regne med, at `PlayerCamera` og `PortableCamera` er `null`, og at kald, der forsøger at ændre dem, er uden virkning.

## Hvad du kan bruge i stedet

Placer en `Camera`-komponent i dit eget indhold, og styr den via de bundne medlemmer af `UnityEngine.Camera` (klippeplaner, maske til frasortering af lag, flag for rydning, `targetTexture` osv.). Du kan kun ændre værdier, når kameraet er i dit eget adgangsområde. `Camera.Render`, `RenderWithShader`, metoderne til kommandobuffere og `RenderToCubemap` virker kun i verdener. Se [Bindingskatalog](bindings-surface.mdx).

Hvis du vil skjule den lokale spillers hoved for et kamera, du ejer, så kald `LocalPlayer.SetHeadHiddenCamera(camera, true)` (se [CVR-værtsfunktioner](cvr-bindings.md#localplayer)).

## Spillerens kameravisning med Camera.main [#the-players-view-cameramain]

`UnityEngine.Camera.main` er bundet i begge linkere, så du kan kalde det fra både verdensscripts og prop-scripts. Det giver dig spillets hovedkamera, som viser det, den lokale spiller ser på desktop og i VR. Spillet bruger også kameraet til at sigte med sin pointer på desktop (`ABI_RC.Core.InteractionSystem.ControllerRay` i `Assembly-CSharp.dll`). Bindingen kontrollerer ejermasken `Any` for et statisk mål, og det tillades i verdener og på props. Kaldet afvises i avatarscripts, ligesom alle andre kald med adgangskontrol, på grund af avatarens ejerkontekst. Se [Tilladelser](../permissions.md).

Da kameraet ligger uden for dit indhold, har referencen adgangsområdet `ExternalContent`. Fra en prop kan du læse `transform.position`, `transform.forward` og `fieldOfView` eller kalde `ScreenPointToRay` og `ViewportPointToRay`. Alle forsøg på at ændre kameraets værdier kaster `WasmAccessDeniedException`, fordi de kræver adgangsområdet `Self`. `Camera.main` returnerer `null`, hvis der ikke er et aktiveret kamera markeret som hovedkamera, så tjek returværdien. Det er endnu uvist, om spillet udskifter hovedkameraet, når spilleren skifter mellem desktop og VR. Hvis du gemmer referencen, så opdatér den hvert eller hvert andet sekund.

Du kan også kalde `Player.GetViewPoint()` på `LocalPlayer.PlayerObject`. Synspunktet følger avatarens hovedknogle. Brug `Camera.main`, når sigtet skal passe præcist til sigtekornet på desktop, og brug synspunktet som reserve. Se [Guiden til scripting på props](../prop-scripting.md#aim-from-the-players-view) og [CVR-værtsfunktioner](cvr-bindings.md#avatarpoint).

## Relaterede sider

Se [CVR-værtsfunktioner](cvr-bindings.md), [UnityEngine-grænsefladen](unity-surface.md) og [API'er uden bindinger](not-exposed.md).
