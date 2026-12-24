---
title: CVR-camera’s
description: "De CCK-stubs voor de camera’s die CVR beheert (CVR.CVRCamera, CVRPlayerCamera en CVRPortableCamera), het ontbreken van camerabindings in deze build en de beschikbare camera-API."
tags: [wasm, api, camera]
source: "CVR.CVRCamera (Assembly-CSharp.dll)"
sourceHash: "a49f4c9fecbd"
---

Gebruik `UnityEngine.Camera.main` voor [het camerabeeld van de speler](#the-players-view-cameramain). Die eigenschap is beschikbaar voor props en werelden. Gebruik voor camera’s in de eigen content van het script het type `UnityEngine.Camera`, waarvoor bindings beschikbaar zijn.

De CCK levert nog steeds `CVR.CVRCamera` met `PlayerCamera` en `PortableCamera`, hoewel CCK 4.0.3-Preview.2-WASM en het spel (public-scripting, 8 december 2026, build 27217775, de stabiele release 2026.4.0 met scripting) hiervoor geen hostbindings registreren. Scripts met deze typen compileren wel, maar de host heeft geen koppeling met de daadwerkelijke camera’s. Wacht met het ontwikkelen van functies die deze typen nodig hebben totdat de bindings terug zijn.

## Declaraties in de CCK-stubs [#what-the-stub-declares]

De stubs in de naamruimte `CVR` declareren `CVR.CVRCamera`, `CVR.CVRPlayerCamera`, `CVR.CVRPortableCamera` en de enum `CVR.CVRCameraRenderingMode`, zoals hieronder weergegeven. Ze staan in `Assembly-CSharp.dll` van de CCK.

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

Omdat deze declaraties binnen `#if !CVR_CLIENT` staan, dienen ze uitsluitend voor compilatie in de editor. De functies die de module aanroept, komen uit de WASM-module van de CCK.

## Beschikbaarheid in deze build [#status-in-this-build]

Zowel in de CCK als in het spel ontbreken functies voor `CVRCamera` in de bindingklassen, en de module `CVR` bevat geen hostfuncties voor camera’s. Eerdere previews hadden handgeschreven camerabindings in de oude opzet van de bindingklassen. Die bindings zijn bij de herziening voor Preview.3 vervallen.

De wrapperklassen bestaan nog in de naamruimte `CVR.Wrappers` van het spel (`CVR.Wrappers.CVRCamera`, `CVR.Wrappers.CVRPlayerCamera`, `CVR.Wrappers.CVRPortableCamera`, `CVR.Wrappers.CVRCameraRenderingMode`). Bij het initialiseren van de lokale speler wijst `CVRWrappersHelper` de camera’s toe aan `CVRCamera.PlayerCamera` (desktop en VR) en `CVRCamera.PortableCamera`. De bindings voor `LocalPlayer.CharacterController` gebruiken wrappers uit dezelfde naamruimte. Een toekomstige build kan op dezelfde manier camerabindings aanbieden, maar in deze build heeft WASM geen toegang tot de camerawrappers.

Importeert een module een camerafunctie waarvoor het spel geen definitie heeft, dan maakt `WasmVM.FillNonLinkedWithEmptyStubs` een stub die nullen teruggeeft. Ga er in de praktijk van uit dat `PlayerCamera` en `PortableCamera` de waarde `null` hebben en dat hun setters geen effect hebben.

## Camera-API voor eigen content [#what-to-use-instead]

Plaats een `Camera` in de content en stuur die aan via de beschikbare bindings van `UnityEngine.Camera`, bijvoorbeeld voor Clipping Planes (Near en Far), Culling Mask, Clear Flags en `targetTexture`. Setters werken alleen als de camera binnen de eigen scope van het script valt. Voor `Camera.Render`, `RenderWithShader`, de methoden voor commandobuffers en `RenderToCubemap` zijn er alleen bindings voor werelden. Zie [Beschikbare bindings](bindings-surface.mdx).

Roep `LocalPlayer.SetHeadHiddenCamera(camera, true)` aan om het hoofd van de lokale speler te verbergen voor een camera in de eigen content (zie [CVR-hostfuncties](cvr-bindings.md#localplayer)).

## Camerabeeld van de speler via Camera.main [#the-players-view-cameramain]

Omdat beide linkers een binding voor `UnityEngine.Camera.main` hebben, kunnen zowel wereldscripts als propscripts de hoofdcamera van het spel opvragen. Die bepaalt wat de lokale speler in desktopmodus en in VR ziet. Het spel gebruikt die camera ook om de desktopaanwijzer te richten (`ABI_RC.Core.InteractionSystem.ControllerRay` in `Assembly-CSharp.dll`). De binding toetst de eigenaarscontext voor een statisch doelobject aan het masker `Any`, wat bij werelden en props slaagt. Bij avatarscripts mislukt deze controle, net als bij elke andere aanroep met een toegangscontrole, door de beperking van de eigenaarscontext die onder [Rechten](../permissions.md) staat beschreven.

De camera valt buiten de eigen content van het script, waardoor de referentie scope `ExternalContent` heeft. Een propscript kan `transform.position`, `transform.forward` en `fieldOfView` uitlezen en `ScreenPointToRay` en `ViewportPointToRay` aanroepen. Elke setter leidt tot een `WasmAccessDeniedException`, omdat setters scope `Self` vereisen. Controleer of `Camera.main` de waarde `null` teruggeeft, wat gebeurt als er geen ingeschakelde camera als hoofdcamera is gemarkeerd. Het is nog niet bevestigd of het spel het cameraobject vervangt bij een wissel tussen desktopmodus en VR. Haal een bewaarde referentie daarom om de één à twee seconden opnieuw op.

Een andere mogelijkheid is `Player.GetViewPoint()` op `LocalPlayer.PlayerObject`. Dat kijkpunt volgt de bone van het hoofd van de avatar in plaats van de camera. Gebruik `Camera.main` als de richting moet overeenkomen met het richtkruis in desktopmodus en gebruik het kijkpunt als terugvaloptie. Zie [Handleiding voor propscripts](../prop-scripting.md#aim-from-the-players-view) en [CVR-hostfuncties](cvr-bindings.md#avatarpoint).

## Verwante onderwerpen [#related]

Zie [CVR-hostfuncties](cvr-bindings.md), [Beschikbare UnityEngine-API](unity-surface.md) en [Niet beschikbaar](not-exposed.md).
